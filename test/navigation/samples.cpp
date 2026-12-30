// Differential check against the scalar Detour circle loop (zlib, tools/recast/LICENSE-Recast).
struct dtObstacleCircle { float p[3], vel[3], dp[3], np[3], rad; };
#include "../../tools/recast/samples.h"

static unsigned seed = 4242;
static float randomValue() {
    seed = seed * 1664525u + 1013904223u;
    return int(seed >> 8) * 0x1p-21f - 4;
}
extern "C" int check() {
    for (int sample = 0; sample < 100000; ++sample) {
        dtObstacleCircle circles[6];
        float pos[3], vel[3], candidate[3];
        for (int j = 0; j <= 2; j += 2) {
            pos[j] = randomValue();
            vel[j] = randomValue();
            candidate[j] = randomValue();
        }
        int count = sample % 7;
        float radius = randomValue() + 4;
        for (int i = 0; i < count; ++i) {
            auto& c = circles[i];
            c.rad = randomValue() + 4;
            for (int j = 0; j <= 2; j += 2) {
                c.p[j] = randomValue();
                c.vel[j] = sample % 11 ? randomValue() : candidate[j]*2 - vel[j];
                c.dp[j] = randomValue();
                c.np[j] = randomValue();
            }
        }
        float side = 0, time = 3;
        for (int i = 0; i < count; ++i) {
            const auto& c = circles[i];
            float x = candidate[0]*2 - vel[0] - c.vel[0], z = candidate[2]*2 - vel[2] - c.vel[2];
            float u = (c.dp[0]*x + c.dp[2]*z)*.5f + .5f, v = (c.np[0]*x + c.np[2]*z)*2;
            float bias = u < v ? u : v;
            side += bias < 0 ? 0 : bias > 1 ? 1 : bias;
            float dx = c.p[0]-pos[0], dz = c.p[2]-pos[2], r = radius + c.rad;
            float a = x*x + z*z, b = x*dx + z*dz, d = b*b - a*(dx*dx + dz*dz - r*r);
            if (a < .0001f || d < 0) continue;
            float t = (b - __builtin_sqrtf(d))*(1/a);
            if (t < 0 && (b + __builtin_sqrtf(d))*(1/a) > 0) t = -t*.5f;
            if (t >= 0 && t < time) time = t;
        }
        CircleSamples packed(circles, count, pos, radius);
        float sum = 0, hit = 3;
        packed.sample(candidate, vel, count, sum, hit);
        if (__builtin_memcmp(&sum, &side, 4) || __builtin_memcmp(&hit, &time, 4)) return sample+1;
    }
    return 0;
}
#ifndef __wasm__
int main() { return check() != 0; }
#endif
