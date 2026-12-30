#include <math.h>
#include <new>
#include <stdint.h>
#include <stdlib.h>
#include <string.h>
#include "Recast.h"
#include "DetourCommon.h"
#include "DetourCrowd.h"
#include "DetourNavMeshBuilder.h"
#include "DetourTileCache.h"
#include "DetourTileCacheBuilder.h"

// Both hosts link the C runtime only. Detour uses placement new and dtFree.
void operator delete(void* p) noexcept { free(p); }
void operator delete(void* p,size_t) noexcept { free(p); }
extern "C" void __cxa_pure_virtual() { __builtin_trap(); }

struct Layers : dtTileCacheCompressor {
    int maxCompressedSize(int n) override { return n; }
    dtStatus compress(const unsigned char* src,int n,unsigned char* dst,int cap,int* size) override {
        if (n>cap) return DT_FAILURE;
        memcpy(dst,src,n);
        *size=n;
        return DT_SUCCESS;
    }
    dtStatus decompress(const unsigned char* src,int n,unsigned char* dst,int cap,int* size) override {
        return compress(src,n,dst,cap,size);
    }
};

struct AreaFilter : dtQueryFilter {
    unsigned mask=~0u;
    bool passFilter(dtPolyRef,const dtMeshTile*,const dtPoly* poly) const override {
        return mask & (1u<<poly->getArea());
    }
};
struct Surface : dtTileCacheMeshProcess {
    dtTileCacheAlloc alloc;
    Layers layers;
    dtTileCache cache;
    dtNavMesh mesh;
    dtNavMeshQuery query;
    dtCrowd crowd;
    struct Motion { float speed; bool brake; };
    Motion motion[512];
    int users[DT_CROWD_MAX_QUERY_FILTER_TYPE]{};
    int profile(unsigned short mask,const float* costs) {
        int spare=-1;
        for(int i=0;i<DT_CROWD_MAX_QUERY_FILTER_TYPE;i++) {
            auto f=crowd.getFilter(i);
            if(!users[i]) { spare=i; continue; }
            if(f->getIncludeFlags()!=mask) continue;
            int j=0;
            while(j<32 && f->getAreaCost(j)==costs[j]) j++;
            if(j==32) return i;
        }
        if(spare>=0) {
            auto f=crowd.getEditableFilter(spare);
            f->setIncludeFlags(mask);
            for(int j=0;j<32;j++) f->setAreaCost(j,costs[j]);
        }
        return spare;
    }
    AreaFilter filter;
    // Detour copies the link arrays into each tile it builds.
    static constexpr int capacity=256;
    int links=0;
    float ends[capacity*6],radii[capacity];
    unsigned int ids[capacity];
    unsigned short flags[capacity];
    unsigned char directions[capacity],linkAreas[capacity];
    void process(dtNavMeshCreateParams* p,unsigned char* areas,unsigned short* flags) override {
        p->offMeshConCount=links;
        p->offMeshConVerts=ends; p->offMeshConRad=radii;
        p->offMeshConFlags=this->flags; p->offMeshConAreas=linkAreas;
        p->offMeshConDir=directions; p->offMeshConUserID=ids;
        for(int i=0;i<p->polyCount;i++) {
            if(areas[i]==DT_TILECACHE_WALKABLE_AREA) areas[i]=0;
            flags[i]=1u<<(areas[i]&15);
        }
    }
    bool tile(rcContext& ctx,rcConfig cfg,int x,int z,const float* vertices,int count,const int* indices,int n,const int* areas) {
        const float span=cfg.tileSize*cfg.cs, border=cfg.borderSize*cfg.cs;
        cfg.bmin[0]+=x*span-border;
        cfg.bmin[2]+=z*span-border;
        cfg.bmax[0]=cfg.bmin[0]+span+2*border;
        cfg.bmax[2]=cfg.bmin[2]+span+2*border;
        rcHeightfield hf;
        if(!rcCreateHeightfield(&ctx,hf,cfg.width,cfg.height,cfg.bmin,cfg.bmax,cfg.cs,cfg.ch)) return false;
        auto tags=(unsigned char*)calloc(n,1);
        if(!tags) return false;
        rcMarkWalkableTriangles(&ctx,cfg.walkableSlopeAngle,vertices,count,indices,n,tags);
        for(int i=0;i<n;i++) if(tags[i] && areas[i]) tags[i]=areas[i]==1?0:areas[i];
        bool ok=rcRasterizeTriangles(&ctx,vertices,count,indices,tags,n,hf,cfg.walkableClimb);
        free(tags);
        if(!ok) return false;
        rcFilterLowHangingWalkableObstacles(&ctx,cfg.walkableClimb,hf);
        rcFilterLedgeSpans(&ctx,cfg.walkableHeight,cfg.walkableClimb,hf);
        rcFilterWalkableLowHeightSpans(&ctx,cfg.walkableHeight,hf);
        rcCompactHeightfield compact;
        if(!rcBuildCompactHeightfield(&ctx,cfg.walkableHeight,cfg.walkableClimb,hf,compact)) return false;
        if(!compact.spanCount) return true;
        rcHeightfieldLayerSet set;
        if(!rcErodeWalkableArea(&ctx,cfg.walkableRadius,compact) ||
           !rcBuildHeightfieldLayers(&ctx,compact,cfg.borderSize,cfg.walkableHeight,set)) return false;
        for(int i=0;i<set.nlayers;i++) {
            const auto& l=set.layers[i];
            dtTileCacheLayerHeader h{};
            h.magic=DT_TILECACHE_MAGIC; h.version=DT_TILECACHE_VERSION;
            h.tx=x; h.ty=z; h.tlayer=i;
            dtVcopy(h.bmin,l.bmin); dtVcopy(h.bmax,l.bmax);
            h.width=l.width; h.height=l.height; h.hmin=l.hmin; h.hmax=l.hmax;
            h.minx=l.minx; h.maxx=l.maxx; h.miny=l.miny; h.maxy=l.maxy;
            unsigned char* data=nullptr;
            int size=0;
            dtCompressedTileRef ref;
            if(dtStatusFailed(dtBuildTileCacheLayer(&layers,&h,l.heights,l.areas,l.cons,&data,&size))) return false;
            if(dtStatusFailed(cache.addTile(data,size,DT_COMPRESSEDTILE_FREE_DATA,&ref))) {
                dtFree(data);
                return false;
            }
            if(dtStatusFailed(cache.buildNavMeshTile(ref,&mesh))) return false;
        }
        return true;
    }
    bool build(const float* b,const float* vertices,int count,const int* indices,int n,const int* areas) {
        rcContext ctx(false);
        rcConfig cfg{};
        dtVcopy(cfg.bmin,b); dtVcopy(cfg.bmax,b+3);
        cfg.cs=b[6]; cfg.ch=b[6]*.5f;
        if(!(cfg.cs>0 && b[7]>0 && b[8]>=0 && b[9]>=0 && b[11]>=16 && b[11]<=255)) return false;
        for(int i=0;i<3;i++) if(!(b[i+3]>b[i] && (b[i+3]-b[i])/cfg.cs<65535)) return false;
        if(!(b[7]/cfg.ch<65535 && b[8]/cfg.cs<255 && b[9]/cfg.ch<65535)) return false;
        cfg.walkableHeight=ceilf(b[7]/cfg.ch);
        cfg.walkableRadius=ceilf(b[8]/cfg.cs);
        cfg.walkableClimb=floorf(b[9]/cfg.ch);
        cfg.walkableSlopeAngle=b[10];
        cfg.tileSize=int(b[11]);
        cfg.borderSize=cfg.walkableRadius+3;
        cfg.width=cfg.height=cfg.tileSize+2*cfg.borderSize;
        const float span=cfg.tileSize*cfg.cs;
        const int nx=ceilf((b[3]-b[0])/span),nz=ceilf((b[5]-b[2])/span);
        if(nx*nz>1024) return false;
        dtTileCacheParams p{};
        dtVcopy(p.orig,b);
        p.cs=cfg.cs; p.ch=cfg.ch;
        p.width=p.height=cfg.tileSize;
        p.walkableHeight=b[7]; p.walkableRadius=b[8]; p.walkableClimb=b[9];
        p.maxSimplificationError=1.3f; p.maxTiles=nx*nz*4; p.maxObstacles=512;
        dtNavMeshParams m{};
        dtVcopy(m.orig,b);
        m.tileWidth=m.tileHeight=span; m.maxTiles=p.maxTiles; m.maxPolys=1<< (22-dtIlog2(dtNextPow2(m.maxTiles)));
        if(dtStatusFailed(cache.init(&p,&alloc,&layers,this)) || dtStatusFailed(mesh.init(&m))) return false;
        for(int z=0;z<nz;z++) for(int x=0;x<nx;x++)
            if(!tile(ctx,cfg,x,z,vertices,count,indices,n,areas)) return false;
        if(dtStatusFailed(query.init(&mesh,4096)) || !crowd.init(512,dtMax(.5f,b[8]),&mesh)) return false;
        auto avoidance=*crowd.getObstacleAvoidanceParams(0);
        avoidance.velBias=.5f;
        avoidance.weightDesVel=3;
        avoidance.adaptiveDivs=7;
        avoidance.adaptiveRings=3;
        avoidance.adaptiveDepth=3;
        crowd.setObstacleAvoidanceParams(0,&avoidance);
        return true;
    }
    dtPolyRef nearest(const float* p,float* out,float distance=2) {
        float ext[]={distance,distance,distance};
        dtPolyRef ref=0;
        query.findNearestPoly(p,ext,&filter,&ref,out);
        return ref;
    }
};
static Surface* surface(uint64_t id) { return (Surface*)(uintptr_t)id; }
static float* floats(uint64_t p) { return (float*)(uintptr_t)p; }
extern "C" void nav_free(uint64_t id) {
    if(!id) return;
    surface(id)->~Surface();
    free(surface(id));
}
extern "C" uint64_t nav_build(uint64_t bounds,uint64_t vertices,int count,uint64_t indices,int n,uint64_t areas) {
    if(!count || !n) return 0;
    auto tris=(int*)(uintptr_t)indices;
    for(int i=0;i<n;i++) if(((unsigned*)(uintptr_t)areas)[i]>31) return 0;
    for(int i=0;i<n*3;i++) if(tris[i]<0 || tris[i]>=count) return 0;
    void* memory=malloc(sizeof(Surface));
    if(!memory) return 0;
    Surface* s=new(memory) Surface();
    if(s->build(floats(bounds),floats(vertices),count,tris,n,(int*)(uintptr_t)areas)) return (uintptr_t)s;
    nav_free((uintptr_t)s);
    return 0;
}
extern "C" int nav_query(uint64_t id,int kind,int mask,uint64_t input,uint64_t output) {
    Surface* s=surface(id);
    if(!s || !mask) return 0;
    s->filter.mask=mask;
    float a[3],b[3],*p=floats(input),*out=floats(output);
    for(int i=0;i<32;i++) s->filter.setAreaCost(i,p[7+i]);
    dtPolyRef from=s->nearest(p,a,kind==1?p[6]:2);
    if(!from) return 0;
    if(kind==1) {
        dtVcopy(out,a);
        out[6]=dtVdist(a,p);
        if(out[6]>p[6]) return 0;
    } else if(kind==2) {
        dtRaycastHit hit{};
        if(dtStatusFailed(s->query.raycast(from,a,p+3,&s->filter,0,&hit)) || hit.t>=1) return 0;
        dtVcopy(out+3,hit.hitNormal);
        dtVlerp(out,a,p+3,hit.t);
        out[6]=dtVdist(out,a);
    } else if(kind==3) {
        if(dtStatusFailed(s->query.findDistanceToWall(from,a,1e5f,&s->filter,out+6,out,out+3))) return 0;
    } else {
        dtPolyRef to=s->nearest(p+3,b);
        dtPolyRef path[1024];
        int n=0,corners=0;
        if(!to || dtStatusFailed(s->query.findPath(from,to,a,b,&s->filter,path,&n,1024)) || !n) return 0;
        bool partial=path[n-1]!=to;
        if(partial && dtStatusFailed(s->query.closestPointOnPoly(path[n-1],p+3,b,nullptr))) return 0;
        if(dtStatusFailed(s->query.findStraightPath(a,b,path,n,out,nullptr,nullptr,&corners,1024))) return 0;
        return partial?-corners:corners;
    }
    unsigned char area=0;
    s->mesh.getPolyArea(from,&area);
    return 1u<<area;
}
extern "C" int nav_obstacle(uint64_t id,int old,int shape,uint64_t input) {
    Surface* s=surface(id);
    if(!s) return 0;
    if(old) s->cache.removeObstacle(old);
    dtObstacleRef ref=0;
    if(input) {
        float* p=floats(input);
        if(shape) s->cache.addBoxObstacle(p,p+3,p[6],&ref);
        else s->cache.addObstacle(p,p[3],p[4],&ref);
    }
    bool done=false;
    while(!done) if(dtStatusFailed(s->cache.update(0,&s->mesh,&done))) return 0;
    return ref;
}
extern "C" int nav_agent(uint64_t id,int slot,int command,uint64_t data) {
    Surface* s=surface(id);
    if(!s) return -1;
    auto& c=s->crowd;
    float* p=floats(data);
    if(command==0) {
        unsigned mask;
        memcpy(&mask,p+10,sizeof(mask));
        if(slot>=0) s->users[c.getAgent(slot)->params.queryFilterType]--;
        int profile=s->profile(mask,p+11);
        if(profile<0 || !(p[3]>0 && p[4]>0 && p[5]>=0 && p[6]>=0)) {
            if(slot>=0) c.removeAgent(slot);
            return -1;
        }
        dtCrowdAgentParams a{};
        a.queryFilterType=profile;
        a.radius=p[3]; a.height=p[4]; a.maxSpeed=p[5]; a.maxAcceleration=p[6];
        a.collisionQueryRange=a.radius*6; a.pathOptimizationRange=a.radius*30;
        a.updateFlags=DT_CROWD_ANTICIPATE_TURNS|DT_CROWD_OPTIMIZE_VIS|DT_CROWD_OPTIMIZE_TOPO;
        if(p[7]) a.updateFlags|=DT_CROWD_OBSTACLE_AVOIDANCE;
        if(slot<0) slot=c.addAgent(p,&a);
        else c.updateAgentParameters(slot,&a);
        if(slot>=0) {
            if(c.getAgent(slot)->state==DT_CROWDAGENT_STATE_INVALID) {
                c.removeAgent(slot);
                return -1;
            }
            s->users[profile]++;
            s->motion[slot]={a.maxSpeed,p[8]!=0};
        }
        return slot;
    }
    if(slot<0 || slot>=c.getAgentCount()) return -1;
    auto a=c.getEditableAgent(slot);
    if(command==1) {
        float target[3],ext[]={2,2,2};
        dtPolyRef ref=0;
        s->query.findNearestPoly(p,ext,c.getFilter(a->params.queryFilterType),&ref,target);
        return ref && c.requestMoveTarget(slot,ref,target);
    }
    if(command==2) {
        dtVcopy(p,a->npos); dtVcopy(p+3,a->vel); dtVcopy(p+6,a->dvel);
        dtVcopy(p+9,a->ncorners?a->cornerVerts:a->targetPos);
        dtVcopy(p+12,a->corridor.getTarget());
        return a->state | (a->partial?4:0) | (a->targetState==DT_CROWDAGENT_TARGET_FAILED?8:0);
    }
    if(command==3) {
        s->users[a->params.queryFilterType]--;
        c.removeAgent(slot);
    }
    if(command==4) c.resetMoveTarget(slot);
    if(command==5) c.requestMoveVelocity(slot,p);
    return 0;
}
extern "C" void nav_step(uint64_t id,float dt) {
    if(!id || !(dt>0)) return;
    auto& s=*surface(id);
    for(int i=0;i<s.crowd.getAgentCount();i++) {
        auto a=s.crowd.getEditableAgent(i);
        if(!a->active || a->targetState!=DT_CROWDAGENT_TARGET_VALID) continue;
        const auto& m=s.motion[i];
        const float distance=dtVdist2D(a->npos,a->targetPos);
        float speed=m.speed;
        if(m.brake) {
            speed=dtMin(speed,sqrtf(2*a->params.maxAcceleration*distance));
        } else if(distance<a->params.radius*2) {
            // Crowd scales desired velocity down inside two radii.
            speed*=a->params.radius*2/dtMax(distance,.05f);
        }
        a->params.maxSpeed=speed;
    }
    s.crowd.update(dt,nullptr);
}
extern "C" int nav_link(uint64_t id,int key,uint64_t input,int area,int both) {
    Surface* s=surface(id);
    if(!s || area<0 || area>31) return 0;
    float start[3];
    if(input) {
        if(s->links==Surface::capacity) return 0;
        int i=s->links++;
        auto p=floats(input);
        memcpy(s->ends+i*6,p,6*sizeof(float));
        dtVcopy(start,p);
        s->radii[i]=dtMax(.5f,p[6]*.5f);
        s->ids[i]=key;
        s->directions[i]=both?DT_OFFMESH_CON_BIDIR:0;
        s->linkAreas[i]=area;
        s->flags[i]=1u<<(area&15);
    } else {
        int i=0;
        while(i<s->links && s->ids[i]!=key) i++;
        if(i==s->links) return 0;
        dtVcopy(start,s->ends+i*6);
        int j=--s->links;
        if(i!=j) {
            memcpy(s->ends+i*6,s->ends+j*6,6*sizeof(float));
            s->radii[i]=s->radii[j]; s->ids[i]=s->ids[j];
            s->directions[i]=s->directions[j]; s->linkAreas[i]=s->linkAreas[j]; s->flags[i]=s->flags[j];
        }
    }
    int x,z;
    s->mesh.calcTileLoc(start,&x,&z);
    return dtStatusSucceed(s->cache.buildNavMeshTilesAt(x,z,&s->mesh));
}
extern "C" int nav_triangles(uint64_t id,uint64_t vertices,uint64_t areas) {
    if(!id) return 0;
    const dtNavMesh& mesh=surface(id)->mesh;
    int count=0;
    for(int i=0;i<mesh.getMaxTiles();i++) {
        auto tile=mesh.getTile(i);
        if(!tile->header) continue;
        for(int j=0;j<tile->header->polyCount;j++) {
            const auto& poly=tile->polys[j];
            if(poly.getType()!=DT_POLYTYPE_GROUND) continue;
            for(int k=2;k<poly.vertCount;k++,count++) {
                if(!vertices) continue;
                auto out=floats(vertices)+count*9;
                dtVcopy(out,tile->verts+poly.verts[0]*3);
                dtVcopy(out+3,tile->verts+poly.verts[k-1]*3);
                dtVcopy(out+6,tile->verts+poly.verts[k]*3);
                ((int*)(uintptr_t)areas)[count]=poly.getArea();
            }
        }
    }
    return count;
}
