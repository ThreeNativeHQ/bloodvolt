#pragma once
// Runtime dispatch of the avoidance unit to the AVX2 copy (tools/recast/avoid_avx2.cpp). The two copies do
// the same arithmetic in the same order; only the number of circles held in one vector differs.
#include "DetourObstacleAvoidance.h"
#if defined(__x86_64__) && defined(__linux__)
extern "C" int crowdSampleAdaptiveAvx2(void* query, const float* pos, float rad, float vmax, const float* vel,
                                       const float* dvel, float* nvel, const dtObstacleAvoidanceParams* params,
                                       dtObstacleAvoidanceDebugData* debug) __attribute__((noinline));
inline bool crowdHasAvx2() {
    static const bool has = [] {
        unsigned a, b, c, d;
        __asm__ __volatile__("cpuid" : "=a"(a), "=b"(b), "=c"(c), "=d"(d) : "a"(0));
        if (a < 7) return false;
        __asm__ __volatile__("cpuid" : "=a"(a), "=b"(b), "=c"(c), "=d"(d) : "a"(1), "c"(0));
        if (!((c >> 27) & 1) || !((c >> 28) & 1)) return false; // OSXSAVE and AVX
        unsigned lo, hi;
        __asm__ __volatile__("xgetbv" : "=a"(lo), "=d"(hi) : "c"(0));
        if ((lo & 6) != 6) return false; // XMM and YMM state enabled by the system
        __asm__ __volatile__("cpuid" : "=a"(a), "=b"(b), "=c"(c), "=d"(d) : "a"(7), "c"(0));
        return ((b >> 5) & 1) != 0;
    }();
    return has;
}
inline int crowdSampleAdaptive(dtObstacleAvoidanceQuery* query, const float* pos, const float rad, const float vmax,
                               const float* vel, const float* dvel, float* nvel, const dtObstacleAvoidanceParams* params,
                               dtObstacleAvoidanceDebugData* debug) {
    if (crowdHasAvx2())
        return crowdSampleAdaptiveAvx2(query, pos, rad, vmax, vel, dvel, nvel, params, debug);
    return query->sampleVelocityAdaptive(pos, rad, vmax, vel, dvel, nvel, params, debug);
}
#else
inline int crowdSampleAdaptive(dtObstacleAvoidanceQuery* query, const float* pos, const float rad, const float vmax,
                               const float* vel, const float* dvel, float* nvel, const dtObstacleAvoidanceParams* params,
                               dtObstacleAvoidanceDebugData* debug) {
    return query->sampleVelocityAdaptive(pos, rad, vmax, vel, dvel, nvel, params, debug);
}
#endif
