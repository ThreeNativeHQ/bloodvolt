#include <stdint.h>
typedef uint64_t U;
#define IMPORT(T, name, args, call) \
    __attribute__((import_module("solver"), import_name(#name))) T web_##name args; \
    T name args { return web_##name call; }

#ifndef NAVIGATION
IMPORT(U, physics_step, (U b,U n,U s,U m,U j,U k,U i,U l,float dt,float threshold,int passes),
       (b,n,s,m,j,k,i,l,dt,threshold,passes))
IMPORT(U, physics_bake, (U p,U n,U i,U m,int c,int o), (p,n,i,m,c,o))
IMPORT(U, physics_height, (float *p,unsigned n,int c,int r,float x,float y,float z), (p,n,c,r,x,y,z))
IMPORT(U, physics_contacts, (void), ())
IMPORT(int, physics_query, (U i,U o,U n), (i,o,n))
#else
// Blood callbacks belong to the app instance.
void nav_rigs(U jobs,U count,U stride,void (*run)(U)) {
    for (U i=0; i<count; ++i) run(jobs+i*stride);
}
IMPORT(U, nav_build, (U b,U v,int count,U i,int n,U a,U volumes,int m), (b,v,count,i,n,a,volumes,m))
IMPORT(void, nav_free, (U id), (id))
IMPORT(int, nav_query, (U id,int kind,int mask,U in,U out), (id,kind,mask,in,out))
IMPORT(int, nav_agent, (U id,int slot,int command,U data), (id,slot,command,data))
IMPORT(int, nav_link, (U id,int key,U in,int area,int both), (id,key,in,area,both))
IMPORT(int, nav_obstacle, (U id,int old,int shape,U in), (id,old,shape,in))
IMPORT(int, nav_triangles, (U id,U vertices,U areas), (id,vertices,areas))
IMPORT(void, nav_step, (U id,float dt,float prediction,int iterations), (id,dt,prediction,iterations))
#endif
