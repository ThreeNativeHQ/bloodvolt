#pragma once
#include "DetourCommon.h"
#include "DetourNavMeshQuery.h"

// Keep all 32 Unity area bits. The 16-bit Detour flags also mark disabled links.
struct AreaFilter : dtQueryFilter {
    unsigned mask=~0u;
    const unsigned* ids=nullptr;
    const float* costs=nullptr;
    const int* count=nullptr;
    bool passFilter(dtPolyRef,const dtMeshTile*,const dtPoly* poly) const override {
        return poly->flags && (mask & (1u<<poly->getArea()));
    }
    float getCost(const float* a,const float* b,dtPolyRef,const dtMeshTile*,const dtPoly*,
                  dtPolyRef,const dtMeshTile* tile,const dtPoly* poly,
                  dtPolyRef,const dtMeshTile*,const dtPoly*) const override {
        if(poly->getType()==DT_POLYTYPE_OFFMESH_CONNECTION && count) {
            int i=int(poly-tile->polys)-tile->header->offMeshBase;
            unsigned id=tile->offMeshCons[i].userId;
            for(int j=0;j<*count;j++) if(ids[j]==id && costs[j]>0) return dtVdist(a,b)*costs[j];
        }
        return dtVdist(a,b)*getAreaCost(poly->getArea());
    }
};
