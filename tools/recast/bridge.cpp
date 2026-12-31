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
#include "parallel.h"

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

struct Surface : dtTileCacheMeshProcess {
    dtTileCacheAlloc alloc;
    Layers layers;
    dtTileCache cache;
    dtNavMesh mesh;
    dtNavMeshQuery query;
    dtCrowd crowd;
    struct Motion { float speed; bool brake, automatic, repath; };
    Motion motion[512];
    float horizon=-1;
    int users[DT_CROWD_MAX_QUERY_FILTER_TYPE]{};
    int profile(unsigned mask,const float* costs) {
        int spare=-1;
        for(int i=0;i<DT_CROWD_MAX_QUERY_FILTER_TYPE;i++) {
            auto f=crowd.getFilter(i);
            if(!users[i]) { spare=i; continue; }
            if(static_cast<const AreaFilter*>(f)->mask!=mask) continue;
            int j=0;
            while(j<32 && f->getAreaCost(j)==costs[j]) j++;
            if(j==32) return i;
        }
        if(spare>=0) {
            auto f=crowd.getEditableFilter(spare);
            static_cast<AreaFilter*>(f)->mask=mask;
            for(int j=0;j<32;j++) f->setAreaCost(j,costs[j]);
        }
        return spare;
    }
    AreaFilter filter;
    float* detail=nullptr;
    int detailCount=0;
    ~Surface() { free(detail); }
    void sampleHeight(float* p) const {
        float best=1e6f,y=p[1];
        for(int i=0;i<detailCount;i++) {
            const float* t=detail+i*9;
            float h;
            if(!dtClosestHeightPointTriangle(p,t,t+3,t+6,h)) continue;
            float distance=fabsf(h-p[1]);
            if(distance<best) { y=h; best=distance; }
        }
        p[1]=y;
    }
    // Detour copies the link arrays into each tile it builds.
    static constexpr int capacity=256;
    int links=0;
    float ends[capacity*6],radii[capacity];
    unsigned int ids[capacity];
    float costs[capacity]{};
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
    struct Compressed { unsigned char* data; int size; };
    bool tile(const float* volumes,int numVolumes,rcConfig cfg,int x,int z,const float* vertices,int count,const int* indices,int n,const int* areas,Compressed** out,int* outCount) {
        rcContext ctx(false);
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
        for(int k=0;k<numVolumes;k++) {
            auto v=volumes+k*14;
            if(v[0]<0) continue;
            auto area=v[0]==0?RC_WALKABLE_AREA:v[0]==1?RC_NULL_AREA:(unsigned char)v[0];
            rcMarkConvexPolyArea(&ctx,v+1,4,v[2]-v[13],v[2]+v[13],area,compact);
        }
        if(!rcErodeWalkableArea(&ctx,cfg.walkableRadius,compact)) return false;
        if(cfg.minRegionArea>0) {
            if(!rcBuildRegionsMonotone(&ctx,compact,cfg.borderSize,cfg.minRegionArea,0)) return false;
            for(int j=0;j<compact.spanCount;j++) if(!compact.spans[j].reg) compact.areas[j]=RC_NULL_AREA;
        }
        if(!rcBuildHeightfieldLayers(&ctx,compact,cfg.borderSize,cfg.walkableHeight,set)) return false;
        Compressed* list=(Compressed*)malloc(sizeof(Compressed)*set.nlayers); if(!list && set.nlayers) return false;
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
            if(dtStatusFailed(dtBuildTileCacheLayer(&layers,&h,l.heights,l.areas,l.cons,&data,&size))) { free(list); return false; }
            list[i]={data,size};
        }
        *out=list; *outCount=set.nlayers;
        return true;
    }
    // Probe across exposed polygon edges only on sources that opt into link generation.
    void connect(const float* b,const float* volumes,int count) {
        if(!count || (b[13]<=0 && b[14]<=0)) return;
        const dtNavMesh& nav=mesh;
        const float step=dtMax(b[6],.1f);
        for(int i=0;i<nav.getMaxTiles() && links<capacity;i++) {
            auto t=nav.getTile(i);
            if(!t->header) continue;
            for(int j=0;j<t->header->polyCount && links<capacity;j++) {
                auto ref=nav.getPolyRefBase(t)|j;
                float walls[32*6];
                int n=0;
                query.getPolyWallSegments(ref,&filter,walls,nullptr,&n,32);
                for(int k=0;k<n && links<capacity;k++) {
                    auto edge=walls+6*k;
                    float start[3],dir[3];
                    dtVlerp(start,edge,edge+3,.5f);
                    bool enabled=false;
                    for(int m=0;m<count;m++) {
                        auto v=volumes+14*m;
                        if(v[0]<0 && fabsf(start[1]-v[2])<=v[13]+step && dtPointInPolygon(start,v+1,4)) enabled=true;
                    }
                    if(!enabled) continue;
                    dtVset(dir,edge[2]-edge[5],0,edge[3]-edge[0]);
                    if(dtVlenSqr(dir)<step*step) continue;
                    dtVnormalize(dir);
                    for(float d=step*2;d<=dtMax(b[13],2*b[8]+4*step);d+=step) {
                        float probe[3],end[3],ext[]={step*.7f,dtMax(b[14],b[9])+step,step*.7f};
                        dtVmad(probe,start,dir,d);
                        dtPolyRef target=0;
                        query.findNearestPoly(probe,ext,&filter,&target,end);
                        if(!target || target==ref || dtVdist2D(start,end)<step*1.5f) continue;
                        float drop=start[1]-end[1];
                        bool down=drop>b[9] && drop<=b[14] && d<=2*b[8]+4*step;
                        bool across=fabsf(drop)<=b[9] && d<=b[13];
                        if(!down && (!across || target<ref)) break;
                        int index=links++;
                        dtVcopy(ends+index*6,start);
                        dtVcopy(ends+index*6+3,end);
                        radii[index]=step*2;
                        ids[index]=down?0xfffffffeu:0xffffffffu;
                        directions[index]=down?0:DT_OFFMESH_CON_BIDIR;
                        linkAreas[index]=2;
                        flags[index]=4;
                        break;
                    }
                }
            }
        }
        for(int i=0;i<links;i++) {
            int x,z;
            mesh.calcTileLoc(ends+i*6,&x,&z);
            cache.buildNavMeshTilesAt(x,z,&mesh);
        }
    }
    bool build(const float* volumes,int numVolumes,const float* b,const float* vertices,int count,const int* indices,int n,const int* areas) {
        rcConfig cfg{};
        dtVcopy(cfg.bmin,b); dtVcopy(cfg.bmax,b+3);
        cfg.cs=b[6]; cfg.ch=b[6]*.5f;
        if(!(cfg.cs>0 && b[7]>0 && b[8]>=0 && b[9]>=0 && b[11]>=16 && b[11]<=255)) return false;
        for(int i=0;i<3;i++) if(!(b[i+3]>b[i] && (b[i+3]-b[i])/cfg.cs<65535)) return false;
        if(!(b[7]/cfg.ch<65535 && b[8]/cfg.cs<255 && b[9]/cfg.ch<65535)) return false;
        cfg.minRegionArea=int(dtClamp(b[12]/(cfg.cs*cfg.cs),0.f,1e8f));
        cfg.walkableHeight=ceilf(b[7]/cfg.ch);
        cfg.walkableRadius=ceilf(b[8]/cfg.cs);
        cfg.walkableClimb=floorf(b[9]/cfg.ch);
        cfg.walkableSlopeAngle=b[10];
        if(b[15]) {
            detail=(float*)calloc(n,9*sizeof(float));
            if(!detail) return false;
            for(int i=0;i<n;i++) {
                if(areas[i]==1) continue;
                float a[3],c[3],normal[3];
                auto v=detail+detailCount*9;
                for(int j=0;j<3;j++) dtVcopy(v+3*j,vertices+indices[3*i+j]*3);
                dtVsub(a,v+3,v);
                dtVsub(c,v+6,v);
                dtVcross(normal,a,c);
                if(normal[1]>0) detailCount++;
            }
        }
        cfg.tileSize=int(b[11]);
        cfg.borderSize=cfg.walkableRadius+3;
        cfg.width=cfg.height=cfg.tileSize+2*cfg.borderSize;
        const float span=cfg.tileSize*cfg.cs;
        if(cfg.minRegionArea>0) {
            cfg.bmin[0]=floorf(b[0]/span)*span;
            cfg.bmin[2]=floorf(b[2]/span)*span;
        }
        const int nx=ceilf((b[3]-cfg.bmin[0])/span),nz=ceilf((b[5]-cfg.bmin[2])/span);
        if(nx*nz>1024) return false;
        dtTileCacheParams p{};
        dtVcopy(p.orig,cfg.bmin);
        p.cs=cfg.cs; p.ch=cfg.ch;
        p.width=p.height=cfg.tileSize;
        p.walkableHeight=b[7]; p.walkableRadius=b[8]; p.walkableClimb=b[9];
        p.maxSimplificationError=1.3f; p.maxTiles=nx*nz*4; p.maxObstacles=512;
        dtNavMeshParams m{};
        dtVcopy(m.orig,cfg.bmin);
        m.tileWidth=m.tileHeight=span; m.maxTiles=p.maxTiles; m.maxPolys=1<< (22-dtIlog2(dtNextPow2(m.maxTiles)));
        if(dtStatusFailed(cache.init(&p,&alloc,&layers,this)) || dtStatusFailed(mesh.init(&m))) return false;
        Compressed** layers=(Compressed**)calloc(nx*nz,sizeof(Compressed*)); int* counts=(int*)calloc(nx*nz,sizeof(int)); int ok=layers && counts, used=0;
        if(ok) parallel(nx*nz,[&](int begin,int end,int w) {
            for(int i=begin;i<end;i++) if(!tile(volumes,numVolumes,cfg,i%nx,i/nx,vertices,count,indices,n,areas,&layers[i],&counts[i])) __atomic_store_n(&ok,0,__ATOMIC_RELAXED);
            __atomic_fetch_or(&used,1u<<w,__ATOMIC_RELAXED);
        },int(b[16]),1);
        ((float*)b)[17]=float(__builtin_popcount(used));
        int failed=!ok; for(int i=0;i<nx*nz;i++) for(int j=0;j<counts[i];j++) {
            auto l=layers[i][j]; dtCompressedTileRef ref;
            if(failed || dtStatusFailed(cache.addTile(l.data,l.size,DT_COMPRESSEDTILE_FREE_DATA,&ref))) { if(!failed) dtFree(l.data); failed=1; continue; }
            if(dtStatusFailed(cache.buildNavMeshTile(ref,&mesh))) failed=1;
        }
        for(int i=0;i<nx*nz;i++) free(layers[i]); free(layers); free(counts);
        if(failed) return false;
        if(dtStatusFailed(query.init(&mesh,4096)) || !crowd.init(512,dtMax(.5f,b[8]),&mesh)) return false;
        filter.ids=ids;
        filter.count=&links;
        filter.costs=costs;
        for(int i=0;i<DT_CROWD_MAX_QUERY_FILTER_TYPE;i++) *static_cast<AreaFilter*>(crowd.getEditableFilter(i))=filter;
        connect(b,volumes,numVolumes);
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
// The pose jobs of ThreeBlood (setRigRunner), on the same threads as the crowd.
extern "C" void nav_rigs(uint64_t jobs,uint64_t count,uint64_t stride,void (*run)(uint64_t)) {
    parallel(int(count),[=](int begin,int end,int) { for(int i=begin;i<end;i++) run(jobs+i*stride); });
#ifdef __wasm_atomics__
    parkWorkers();
#endif
}
extern "C" void nav_free(uint64_t id) {
    if(!id) return;
    surface(id)->~Surface();
    free(surface(id));
}
extern "C" uint64_t nav_build(uint64_t bounds,uint64_t vertices,int count,uint64_t indices,int n,uint64_t areas,uint64_t volumes,int numVolumes) {
    if(!count || !n) return 0;
    auto tris=(int*)(uintptr_t)indices;
    for(int i=0;i<n;i++) if(((unsigned*)(uintptr_t)areas)[i]>31) return 0;
    for(int i=0;i<n*3;i++) if(tris[i]<0 || tris[i]>=count) return 0;
    void* memory=malloc(sizeof(Surface));
    if(!memory) return 0;
    Surface* s=new(memory) Surface();
    bool ok=s->build(floats(volumes),numVolumes,floats(bounds),floats(vertices),count,tris,n,(int*)(uintptr_t)areas);
#ifdef __wasm_atomics__
    parkWorkers();
#endif
    if(ok)return (uintptr_t)s;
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
        if(s->detail) s->sampleHeight(out);
        out[6]=dtVdist(out,p);
        if(out[6]>p[6]) return 0;
    } else if(kind==2) {
        dtRaycastHit hit{};
        if(dtStatusFailed(s->query.raycast(from,a,p+3,&s->filter,0,&hit)) || hit.t>=1) return 0;
        // A degenerate intersection at a shared polygon edge can end a cast without a wall.
        // Continue by advancing the distance to the closest wall, still using Detour's filter.
        if(dtVlenSqr(hit.hitNormal)==0) {
            float len=dtVdist2D(a,p+3);
            if(len<.001f) return 0;
            float d=hit.t*len;
            for(int i=0;i<128 && d<len;i++) {
                float point[3],q[3],dist;
                dtVlerp(point,a,p+3,d/len);
                auto poly=s->nearest(point,q);
                if(!poly || dtStatusFailed(s->query.findDistanceToWall(poly,q,len,&s->filter,&dist,out,out+3))) return 0;
                if(dist<.002f) {
                    out[6]=dtVdist(out,a);
                    unsigned char area=0;
                    s->mesh.getPolyArea(poly,&area);
                    return 1u<<area;
                }
                d+=dist-.001f;
            }
            return 0;
        }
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
        // Store the polygon corridor after the corner and filter scratch regions.
        auto polys=(uint32_t*)(out+3112);
        polys[0]=n;
        memcpy(polys+1,path,n*sizeof(dtPolyRef));
        return partial?-corners:corners;
    }
    unsigned char area=0;
    s->mesh.getPolyArea(from,&area);
    return 1u<<area;
}
extern "C" int nav_obstacle(uint64_t id,int old,int shape,uint64_t input) {
    Surface* s=surface(id);
    if(!s) return 0;
    if(shape==2) {
        auto& c=s->crowd;
        if(c.bodies<512) memcpy(c.obstacles[c.bodies++],floats(input),8*sizeof(float));
        return 0;
    }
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
        a.priority=(unsigned char)p[9];
        a.obstacleAvoidanceType=p[7]?int(p[7])-1:0;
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
            s->motion[slot]={a.maxSpeed,p[8]!=0,p[43]!=0,p[44]!=0};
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
        dtVcopy(p,a->npos);
        if(s->detail) s->sampleHeight(p);
        dtVcopy(p+3,a->vel); dtVcopy(p+6,a->dvel);
        dtVcopy(p+9,a->ncorners?a->cornerVerts:a->targetPos);
        dtVcopy(p+12,a->corridor.getTarget());
        bool pending=a->targetState>=DT_CROWDAGENT_TARGET_REQUESTING && a->targetState<=DT_CROWDAGENT_TARGET_WAITING_FOR_PATH;
        return a->state | (pending?16:0) | (a->partial?4:0) | (a->targetState==DT_CROWDAGENT_TARGET_FAILED?8:0);
    }
    if(command==3) {
        c.traversal(slot).active=false;
        s->users[a->params.queryFilterType]--;
        c.removeAgent(slot);
    }
    if(command==4) c.resetMoveTarget(slot);
    if(command==13) {
        dtVcopy(a->npos,a->corridor.getTarget());
        dtVset(a->vel,0,0,0);
        c.resetMoveTarget(slot);
    }
    if(command==5) {
        dtVcopy(a->vel,p);
        c.requestMoveVelocity(slot,p);
    }
    auto& anim=c.traversal(slot);
    if(command==6 || command==7) {
        dtPolyRef ref=0;
        if(command==6 && anim.active) {
            ref=anim.polyRef;
            dtVcopy(p,anim.startPos);
            dtVcopy(p+3,anim.endPos);
        } else if(command==7) {
            auto path=a->corridor.getPath();
            for(int i=1;i<a->corridor.getPathCount();i++) {
                if(!s->mesh.getOffMeshConnectionByRef(path[i])) continue;
                ref=path[i];
                s->mesh.getOffMeshConnectionPolyEndPoints(path[i-1],ref,p,p+3);
                break;
            }
        }
        auto link=ref?s->mesh.getOffMeshConnectionByRef(ref):nullptr;
        if(!link) return 0;
        unsigned short flags=0;
        s->mesh.getPolyFlags(ref,&flags);
        p[6]=flags?1:0;
        return link->userId;
    }
    if(command==8 && anim.active) {
        anim.active=false;
        dtVcopy(a->npos,anim.endPos);
        a->state=DT_CROWDAGENT_STATE_WALKING;
    }
    if(command==9) {
        auto refs=(dtPolyRef*)(p+4);
        int n=int(p[3]);
        if(n<=0 || n>256 || refs[0]!=a->corridor.getFirstPoly()) return 0;
        for(int i=0;i<n;i++) if(!s->mesh.isValidPolyRef(refs[i])) return 0;
        a->corridor.setCorridor(p,refs,n);
        dtVcopy(a->targetPos,p);
        a->targetRef=refs[n-1];
        a->targetState=DT_CROWDAGENT_TARGET_VALID;
        a->partial=p[4+n]!=0;
        return 1;
    }
    if(command==10 && anim.active) {
        unsigned char area=0;
        s->mesh.getPolyArea(anim.polyRef,&area);
        s->mesh.setPolyFlags(anim.polyRef,p[0]?1u<<(area&15):0);
    }
    if(command==11 || command==12) {
        int n=0;
        auto path=a->corridor.getPath();
        const int count=a->corridor.getPathCount();
        dtPolyRef refs[256];
        if(dtStatusFailed(s->query.findStraightPath(a->npos,a->corridor.getTarget(),path,
            count,p,nullptr,refs,&n,256,command==11?DT_STRAIGHTPATH_AREA_CROSSINGS:0))) return 0;
        if(command==12) {
            auto polys=(uint32_t*)(p+3112);
            polys[0]=count;
            memcpy(polys+1,path,count*sizeof(dtPolyRef));
        } else {
            const unsigned mask=*(unsigned*)(p+1024);
            const float limit=p[1025];
            float total=0;
            for(int i=0;i<n;i++) {
                unsigned char area=0;
                s->mesh.getPolyArea(refs[i]?refs[i]:path[count-1],&area);
                unsigned bit=1u<<area;
                bool blocked=!(bit&mask) || i+1==n;
                float dist=blocked?0:dtVdist(p+i*3,p+i*3+3);
                if(blocked || total+dist>=limit) {
                    if(blocked) dtVcopy(p,p+i*3);
                    else dtVlerp(p,p+i*3,p+i*3+3,(limit-total)/dtMax(dist,.00001f));
                    p[3]=blocked?total:limit;
                    memcpy(p+4,&bit,sizeof(bit));
                    return blocked?2:1;
                }
                total+=dist;
            }
        }
        return n;
    }
    return 0;
}
extern "C" void nav_step(uint64_t id,float dt,float prediction,int iterations) {
    if(!id) return;
    if(!(dt>0)) { surface(id)->crowd.bodies=0; return; }
    auto& s=*surface(id);
    s.crowd.iterations=iterations;
    if(s.horizon!=prediction) {
        s.horizon=prediction;
        auto preset=*s.crowd.getObstacleAvoidanceParams(0);
        preset.horizTime=prediction;
        for(int j=0;j<4;j++) {
            preset.adaptiveDepth=j+1;
            preset.adaptiveRings=j<2?1:3;
            s.crowd.setObstacleAvoidanceParams(j,&preset);
        }
    }
    for(int i=0;i<s.crowd.getAgentCount();i++) {
        auto a=s.crowd.getEditableAgent(i);
        if(!a->active || a->targetState!=DT_CROWDAGENT_TARGET_VALID) continue;
        const auto& m=s.motion[i];
        // Crowd normally retries partial routes. Without autoRepath keep the last reachable goal.
        if(a->partial && !m.repath) {
            a->targetRef=a->corridor.getLastPoly();
            dtVcopy(a->targetPos,a->corridor.getTarget());
        }
        const float distance=dtVdist2D(a->npos,a->targetPos);
        float speed=m.speed;
        if(m.brake) {
            speed=dtMin(speed,sqrtf(2*a->params.maxAcceleration*distance));
        } else if(distance<a->params.radius*2) {
            // Crowd scales desired velocity down inside two radii.
            speed*=a->params.radius*2/dtMax(distance,.05f);
        }
        // Leave room to brake when a moving obstacle is about to cross the corridor.
        if((a->params.updateFlags&DT_CROWD_OBSTACLE_AVOIDANCE) && distance>.01f) {
            for(int k=0;k<s.crowd.bodies;k++) {
                auto p=s.crowd.obstacles[k];
                if(fabsf(p[1]-a->npos[1])>=(a->params.height+p[7])*.5f) continue;
                float dir[3],offset[3];
                dtVsub(dir,a->targetPos,a->npos);
                dtVscale(dir,dir,1/distance);
                dtVsub(offset,p,a->npos);
                float cross=dir[0]*p[5]-dir[2]*p[3];
                if(fabsf(cross)<.01f) continue;
                float t=(dir[2]*offset[0]-dir[0]*offset[2])/cross;
                if(t<=0 || t>prediction) continue;
                float ahead=dtVdot2D(offset,dir)+t*dtVdot2D(p+3,dir);
                // Crowd already accounts for the agent radius when choosing lateral clearance.
                float gap=ahead-p[6];
                if(ahead>0 && ahead<distance) speed=dtMin(speed,dtMax(.2f,gap/t));
            }
        }
        a->params.maxSpeed=speed;
    }
    s.crowd.update(dt,nullptr);
#ifdef __wasm_atomics__
    parkWorkers();
#endif
    s.crowd.bodies=0;
    for(int i=0;i<s.crowd.getAgentCount();i++) {
        auto& anim=s.crowd.traversal(i);
        if(!s.crowd.getAgent(i)->active || !anim.active || s.motion[i].automatic) continue;
        anim.t=0;
        dtVcopy(s.crowd.getEditableAgent(i)->npos,anim.startPos);
    }
}
extern "C" int nav_link(uint64_t id,int key,uint64_t input,int area,int both) {
    Surface* s=surface(id);
    if(!s || area<0 || area>31) return 0;
    int x[Surface::capacity],z[Surface::capacity],tiles=0;
    auto touch=[&](const float* p) {
        int tx,tz;
        s->mesh.calcTileLoc(p,&tx,&tz);
        for(int i=0;i<tiles;i++) if(x[i]==tx && z[i]==tz) return;
        x[tiles]=tx; z[tiles++]=tz;
    };
    if(input) {
        auto p=floats(input);
        // A wide link is a strip of parallel connections at most one metre apart.
        float width=dtClamp(p[6],0.f,255.f);
        int steps=int(ceilf(width));
        if(s->links+steps+1>Surface::capacity) return 0;
        float right[]={p[5]-p[2],0,p[0]-p[3]};
        if(dtVlenSqr(right)>0) dtVnormalize(right);
        for(int k=0;k<=steps;k++) {
            int i=s->links++;
            float offset=steps?width*(float(k)/steps-.5f):0;
            dtVmad(s->ends+i*6,p,right,offset);
            dtVmad(s->ends+i*6+3,p+3,right,offset);
            touch(s->ends+i*6);
            s->radii[i]=.5f;
            s->costs[i]=p[7];
            s->ids[i]=key;
            s->directions[i]=both?DT_OFFMESH_CON_BIDIR:0;
            s->linkAreas[i]=area;
            s->flags[i]=1u<<(area&15);
        }
    } else {
        for(int i=s->links-1;i>=0;i--) {
            if(s->ids[i]!=(unsigned)key) continue;
            touch(s->ends+i*6);
            int j=--s->links;
            if(i!=j) {
                memcpy(s->ends+i*6,s->ends+j*6,6*sizeof(float));
                s->radii[i]=s->radii[j]; s->ids[i]=s->ids[j]; s->costs[i]=s->costs[j];
                s->directions[i]=s->directions[j]; s->linkAreas[i]=s->linkAreas[j]; s->flags[i]=s->flags[j];
            }
        }
    }
    for(int i=0;i<tiles;i++) if(dtStatusFailed(s->cache.buildNavMeshTilesAt(x[i],z[i],&s->mesh))) return 0;
    return tiles!=0;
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
