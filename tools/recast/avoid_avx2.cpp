// Appended to the AVX2 copy of DetourObstacleAvoidance.cpp, which compiles with
// -DdtObstacleAvoidanceQuery=dtObstacleAvoidanceQueryAvx2. The caller keeps the original class.
extern "C" int crowdSampleAdaptiveAvx2(void* query, const float* pos, float rad, float vmax, const float* vel,
                                       const float* dvel, float* nvel, const dtObstacleAvoidanceParams* params,
                                       dtObstacleAvoidanceDebugData* debug) {
    return static_cast<dtObstacleAvoidanceQuery*>(query)->sampleVelocityAdaptive(pos, rad, vmax, vel, dvel, nvel, params, debug);
}
