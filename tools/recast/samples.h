#pragma once
// DetourCrowd accepts six circles. Prepare two groups once for all candidate velocities.
struct CircleSamples {
    using Four = float __attribute__((ext_vector_type(4)));
    struct Group { Four x, z, distance, vx, vz, dx, dz, nx, nz; };
    Group groups[2];

    CircleSamples(const dtObstacleCircle* circles, int count, const float* pos, float radius) {
        for (int i = 0; i < count; i += 4) {
            auto& g = groups[i/4];
            for (int j = 0; j < 4; ++j) {
                const auto& c = circles[i+j < count ? i+j : i];
                g.x[j] = c.p[0] - pos[0];
                g.z[j] = c.p[2] - pos[2];
                float r = radius + c.rad;
                g.distance[j] = g.x[j]*g.x[j] + g.z[j]*g.z[j] - r*r;
                g.vx[j] = c.vel[0]; g.vz[j] = c.vel[2];
                g.dx[j] = c.dp[0]; g.dz[j] = c.dp[2];
                g.nx[j] = c.np[0]; g.nz[j] = c.np[2];
            }
        }
    }

    void sample(const float* candidate, const float* vel, int count, float& side, float& time) const {
        for (int i = 0; i < count; i += 4) {
            const auto& g = groups[i/4];
            Four x = (candidate[0]*2 - vel[0]) - g.vx, z = (candidate[2]*2 - vel[2]) - g.vz;
            Four u = (g.dx*x + g.dz*z)*.5f + .5f, v = (g.nx*x + g.nz*z)*2;
            Four bias = u < v ? u : v;
            bias = bias < 0 ? 0.f : (bias > 1 ? 1.f : bias);
            Four a = x*x + z*z, b = x*g.x + z*g.z, d = b*b - a*g.distance;
            Four inv = 1.f / (a < .0001f ? 1.f : a);
            Four root = __builtin_elementwise_sqrt(d < 0 ? 0.f : d);
            Four t = (b-root)*inv;
            t = ((t < 0) & ((b+root)*inv > 0)) ? -t*.5f : t;
            t = ((a < .0001f) | (d < 0)) ? -1.f : t;
            // Keep Detour's addition order and ignore the duplicated tail lanes.
            for (int j = 0; j < 4 && i+j < count; ++j) {
                side += bias[j];
                if (t[j] >= 0 && t[j] < time) time = t[j];
            }
        }
    }
};
