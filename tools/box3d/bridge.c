#define _GNU_SOURCE
#include "box3d/box3d.h"
#include <math.h>
#include <stdatomic.h>
#ifndef __wasm__
#include "../native/threads.h"
#endif
#include <stdlib.h>
#include <string.h>
#ifdef _WIN32
#include <malloc.h>
#define aligned_alloc(alignment, size) _aligned_malloc(size, alignment)
#define freeAligned _aligned_free
#else
#define freeAligned free
#endif

// Matches @repr(C) in solver.blood. Addresses cross Blood's ABI as u64.
typedef struct {
    b3Vec3 p;
    b3Quat q;
    b3Vec3 v, w;
    int asleep, still;
    int type, bullet, locks;
    float mass, sleepSpeed;
} Body;
typedef struct {
    b3Vec3 center, half, arm;
    b3Quat q;
    float radius, friction, staticFriction, bounce;
    int body, kind, sensor, layer, exclude, mix;
    uint64_t mesh;
} Shape;
typedef struct {
    int kind, a, b, collide;
    b3Vec3 anchor, other, axis;
    b3Quat orientation;
    float min, max, spring, damper, motor, force;
    int limits, drive, locks, index;
    float cone, target;
    int springEnabled;
    b3Vec3 reaction, torque;
    float angle, speed;
} Joint;
typedef struct {
    int a, b, kind, count;
    b3Vec3 normal;
    struct {
        b3Vec3 p;
        float gap;
    } points[4];
} Event;
typedef struct {
    int a, b;
} Ignore;

// Box3D transfers bodies between solver sets as islands sleep. Recycle the
// aligned blocks for those transfers. Large or unusually dense scenes can spill.
static unsigned char *storage;
static size_t used, reserved;
static void *bins[16];
static unsigned bucket(size_t size) {
    unsigned i = 0;
    while (i < 16 && (32u << i) < size)
        ++i;
    return i;
}
static atomic_flag pool = ATOMIC_FLAG_INIT; // the workers of a step allocate too
static void *take(size_t size, int alignment) {
    unsigned i = bucket(size);
    void *p = NULL;
    if (i < 16 && alignment == 32) {
        while (atomic_flag_test_and_set_explicit(&pool, memory_order_acquire)) {}
        size_t bytes = 32u << i;
        if (bins[i]) {
            p = bins[i];
            bins[i] = *(void **)p;
        } else if (bytes <= reserved - used) {
            p = storage + used;
            used += bytes;
        }
        atomic_flag_clear_explicit(&pool, memory_order_release);
    }
    return p ? p : aligned_alloc(alignment, size);
}
static void give(void *p, size_t size) {
    if ((uintptr_t)p - (uintptr_t)storage >= reserved) {
        freeAligned(p);
        return;
    }
    unsigned i = bucket(size);
    while (atomic_flag_test_and_set_explicit(&pool, memory_order_acquire)) {}
    *(void **)p = bins[i];
    bins[i] = p;
    atomic_flag_clear_explicit(&pool, memory_order_release);
}

// Unity steps PhysX on its job workers, and Box3D gives the same result with each count. One worker for
// each core that the process may use, at most 8. The web host supplies its count.
#ifdef __wasm_atomics__
extern int workerCount;
void parkWorkers(void);
void *submit(void (*run)(void *), void *data);
void finish(void *, void *);
static void *enqueue(b3TaskCallback *run, void *data, void *context, b3TaskType type) {
    return submit(run, data);
}
#endif
static int workers(void) {
#ifdef __wasm_atomics__
    return workerCount;
#elif defined(__wasm__)
    return 1;
#else
    int cores = usableProcessors() / 2;
    return cores < 1 ? 1 : cores > 8 ? 8 : cores;
#endif
}

// Repeated agent turns can drift past Box3D's unit tolerance, which makes b3CreateBody return a null ID.
static b3Quat rotation(b3Quat q) {
    return b3IsNormalizedQuat(q) ? q : b3NormalizeQuat(q);
}

static b3WorldId world;
static b3BodyId *ids;
static Body *previous;
static Shape *fixtures;
static Joint *links;
static b3JointId *jointIds;
static Ignore *ignored;
static int nb, ns, nj, ni;
static Event *events;
static int capacity;
static int indexOf(b3ShapeId shape) { return (int)(uintptr_t)b3Shape_GetUserData(shape); }
static bool filter(b3ShapeId a, b3ShapeId b, void *ctx) {
    int x = indexOf(a), y = indexOf(b);
    for (int i = 0; i < ni; i++)
        if ((ignored[i].a == x && ignored[i].b == y) || (ignored[i].a == y && ignored[i].b == x))
            return false;
    return true;
}
static float mix(float a, int x, float b, int y) {
    switch (x > y ? x : y) {
    case 1:
        return fminf(a, b);
    case 2:
        return a * b;
    case 3:
        return fmaxf(a, b);
    default:
        return (a + b) * .5f;
    }
}
static float friction(float a, uint64_t x, float b, uint64_t y) {
    const Shape *left = fixtures + x, *right = fixtures + y;
    // Box3D exposes one coefficient per pair. Choose static friction at rest before gravity.
    if (previous[left->body].still && previous[right->body].still) {
        a = left->staticFriction;
        b = right->staticFriction;
    }
    // Unity's broad box contacts have two friction anchors. Box3D uses one center.
    float mu = mix(a, left->mix & 3, b, right->mix & 3);
    if (left->kind == 33 && right->kind == 33) {
        b3Quat q1 = b3MulQuat(previous[left->body].q, left->q);
        b3Quat q2 = b3MulQuat(previous[right->body].q, right->q);
        float alignment = fabsf(b3DotQuat(q1, q2));
        // A free box can rock on a fixed support. Keep the patch through about
        // five degrees of tilt, but cap the extra anchor at unit friction.
        int body = left->body ? left->body : right->body;
        if ((!left->body || !right->body) && !(previous[body].locks & 112))
            return alignment > 0.999f ? fmaxf(mu, fminf(2 * mu, 1)) : mu;
        if (alignment > 0.99995f)
            return 2 * mu;
    }
    return mu;
}
static float bounce(float a, uint64_t x, float b, uint64_t y) {
    return mix(a, fixtures[x].mix >> 2, b, fixtures[y].mix >> 2);
}
static b3JointId joint(Joint j) {
    b3JointDef base = b3DefaultWeldJointDef().base;
    base.bodyIdA = ids[j.b];
    base.bodyIdB = ids[j.a];
    base.localFrameA.p = j.other;
    base.localFrameB.p = j.anchor;
    base.localFrameA.q = j.orientation;
    base.collideConnected = j.collide;
    if (j.kind == 62 || j.kind == 43) {
        base.localFrameB.q = b3ComputeQuatBetweenUnitVectors((b3Vec3){0, 0, 1}, j.axis);
        base.localFrameA.q = b3MulQuat(j.orientation, base.localFrameB.q);
        if (j.kind == 43) {
            b3SphericalJointDef d = b3DefaultSphericalJointDef();
            d.base = base;
            d.enableConeLimit = true;
            d.coneAngle = j.cone;
            d.enableTwistLimit = true;
            d.lowerTwistAngle = j.min;
            d.upperTwistAngle = j.max;
            return b3CreateSphericalJoint(world, &d);
        }
        b3RevoluteJointDef d = b3DefaultRevoluteJointDef();
        d.enableSpring = j.springEnabled;
        d.targetAngle = j.target;
        d.hertz = sqrtf(fmaxf(0, j.spring)) / 6.2831853f;
        d.dampingRatio = j.damper / (2 * sqrtf(fmaxf(.0001f, j.spring)));
        d.base = base;
        d.enableLimit = j.limits;
        d.lowerAngle = j.min;
        d.upperAngle = j.max;
        d.enableMotor = j.drive;
        d.motorSpeed = j.motor;
        d.maxMotorTorque = j.force;
        return b3CreateRevoluteJoint(world, &d);
    } else if (j.kind == 91) {
        b3DistanceJointDef d = b3DefaultDistanceJointDef();
        d.base = base;
        d.length = fmaxf(.0001f, j.max);
        d.enableSpring = true;
        float mass = fmaxf(.0001f, b3Body_GetMass(ids[j.a]));
        d.hertz = sqrtf(j.spring / mass) / 6.2831853f;
        d.dampingRatio = j.damper / (2 * sqrtf(fmaxf(.0001f, j.spring * mass)));
        return b3CreateDistanceJoint(world, &d);
    } else if (j.kind == 50) {
        b3MotionLockJointDef d = b3DefaultMotionLockJointDef();
        d.base = base;
        d.lockLinearX = j.locks & 2;
        d.lockLinearY = j.locks & 4;
        d.lockLinearZ = j.locks & 8;
        int angular = j.locks & 112;
        d.lockAngularXY = angular == 48 || angular == 80 || angular == 96;
        if (d.lockAngularXY) {
            b3Vec3 axis = {angular == 96, angular == 80, angular == 48};
            d.base.localFrameB.q = b3ComputeQuatBetweenUnitVectors((b3Vec3){0, 0, 1}, axis);
            d.base.localFrameA.q = b3MulQuat(j.orientation, d.base.localFrameB.q);
        }
        return b3CreateMotionLockJoint(world, &d);
    } else {
        b3WeldJointDef d = b3DefaultWeldJointDef();
        d.base = base;
        return b3CreateWeldJoint(world, &d);
    }
}
static uint64_t bake(uint64_t points, uint64_t n, uint64_t indices, uint64_t m, int convex, int options) {
    b3Vec3 *v = (b3Vec3 *)(uintptr_t)points;
    int *tri = (int *)(uintptr_t)indices;
    if (convex)
        return n < 4 ? 0 : (uintptr_t)b3CreateHull(v, n, 255);
    if (n < 3 || m < 3 || m % 3)
        return 0;
    for (int i = 0; i < m; i++)
        if (tri[i] < 0 || tri[i] >= n)
            return 0;
    b3MeshDef d = {.vertices = v,
                   .vertexCount = n,
                   .indices = tri,
                   .triangleCount = m / 3,
                   .weldVertices = options & 8,
                   .weldTolerance = .00001f,
                   .identifyEdges = options & 2,
                   .clockWiseWinding = false};
    return (uintptr_t)b3CreateMesh(&d, NULL, 0);
}
uint64_t physics_bake(uint64_t points, uint64_t n, uint64_t indices, uint64_t m, int convex, int options) {
    b3SetAllocator(NULL, NULL);
    uint64_t result = bake(points, n, indices, m, convex, options);
    b3SetAllocator(take, give);
    return result;
}
uint64_t physics_height(const float *samples, size_t count, int columns, int rows, float x, float y,
                        float z) {
    if (columns < 2 || rows < 2 || count > INT32_MAX / 8 || (uint64_t)columns * rows != count ||
        !(x > 0 && y > 0 && z > 0))
        return 0;
    b3HeightFieldDef d = {.heights = (float *)samples, .countX = columns, .countZ = rows, .scale = {x, y, z}};
    for (size_t i = 0; i < count; i++) {
        if (!isfinite(samples[i]))
            return 0;
        d.globalMinimumHeight = fminf(d.globalMinimumHeight, samples[i]);
        d.globalMaximumHeight = fmaxf(d.globalMaximumHeight, samples[i]);
    }
    if (d.globalMinimumHeight == d.globalMaximumHeight)
        d.globalMaximumHeight += 1;
    d.materialIndices = calloc((columns - 1) * (rows - 1), 1);
    b3SetAllocator(NULL, NULL);
    b3HeightFieldData *data = b3CreateHeightField(&d);
    b3SetAllocator(take, give);
    free(d.materialIndices);
    return (uintptr_t)data;
}
static void shape(int i, Shape f) {
    if (!f.kind)
        return;
    b3BodyId id = ids[f.body];
    if (f.kind == 42 && !f.body) {
        // A CharacterController is a kinematic capsule, as in Unity: static triggers see it.
        b3BodyDef d = b3DefaultBodyDef();
        d.type = b3_kinematicBody;
        id = b3CreateBody(world, &d);
    }
    b3ShapeDef s = b3DefaultShapeDef();
    s.userData = (void *)(uintptr_t)i;
    s.baseMaterial.friction = f.friction;
    s.baseMaterial.restitution = f.bounce;
    s.baseMaterial.userMaterialId = i;
    s.isSensor = f.sensor;
    s.enableSensorEvents = true;
    s.enableContactEvents = true;
    s.enableHitEvents = f.bounce > 0;
    s.filter.categoryBits = 1ull << f.layer;
    s.filter.maskBits = ~(uint32_t)f.exclude;
    s.enableCustomFiltering = ni > 0;
    if (f.kind == 70 || f.kind == -70 || f.kind == 71) {
        if (!f.mesh)
            return;
        if (f.kind == -70)
            b3CreateTransformedHullShape(id, &s, (void *)(uintptr_t)f.mesh, (b3Transform){f.center, f.q},
                                         f.arm);
        else {
            if (!f.body) {
                b3BodyDef d = b3DefaultBodyDef();
                d.position = f.center;
                d.rotation = f.q;
                id = b3CreateBody(world, &d);
            }
            if (f.kind == 71)
                b3CreateHeightFieldShape(id, &s, (void *)(uintptr_t)f.mesh);
            else
                b3CreateMeshShape(id, &s, (void *)(uintptr_t)f.mesh, f.arm);
        }
    } else if (f.kind == 33) {
        b3BoxHull h = b3MakeTransformedBoxHull(f.half.x, f.half.y, f.half.z, (b3Transform){f.center, f.q});
        b3CreateHullShape(id, &s, &h.base);
    } else if (b3Dot(f.arm, f.arm) > 0) {
        b3Capsule c = {b3Sub(f.center, f.arm), b3Add(f.center, f.arm), f.radius};
        b3CreateCapsuleShape(id, &s, &c);
    } else {
        b3Sphere ball = {f.center, f.radius};
        b3CreateSphereShape(id, &s, &ball);
    }
}
typedef struct {
    int a, b, kind;
    b3ContactId id;
    bool held; // from before a rebuild of the world, not found again yet
} Pair;
static Pair *pairs;
static int active, held, pending;
static bool steady;
static b3Vec3 *centers;
static void touch(int a, int b, int kind, b3ContactId id) {
    // A pair that was there before a rebuild stays: it does not enter again.
    for (int i = 0; i < held; i++)
        if (pairs[i].held && ((pairs[i].a == a && pairs[i].b == b) || (pairs[i].a == b && pairs[i].b == a))) {
            pairs[i].id = id;
            pairs[i].held = false;
            return;
        }
    if (active >= capacity) {
        capacity = 2 * capacity + 32;
        pairs = realloc(pairs, capacity * sizeof(Pair));
        events = realloc(events, capacity * sizeof(Event));
    }
    pairs[active++] = (Pair){a, b, kind, id};
}
static void leave(int a, int b, int kind) {
    for (int i = 0; i < active; i++)
        if (pairs[i].a == a && pairs[i].b == b) {
            pairs[i].kind = kind;
            break;
        }
}
// Box3D integrates before restitution. Unity advances along the normal with the
// outgoing velocity for the whole step. Keep the solver's tangential motion.
static void rebound(int i, b3Vec3 normal, float dt) {
    if (previous[i].type != b3_dynamicBody)
        return;
    b3Transform t = b3Body_GetTransform(ids[i]);
    b3Vec3 target = b3MulAdd(previous[i].p, dt, b3Body_GetLinearVelocity(ids[i]));
    float delta = b3Dot(b3Sub(target, t.p), normal);
    if (delta > 0)
        b3Body_SetTransform(ids[i], b3MulAdd(t.p, delta, normal), t.q);
}
static int collect(b3ContactEvents c) {
    b3SensorEvents s = b3World_GetSensorEvents(world);
    // Without transitions all pairs stay in order. Expand events only on first read.
    steady = centers && active > 0 && active >= nb - 1 && !held && !c.beginCount && !c.endCount && !s.beginCount && !s.endCount;
    if (steady) {
        for (int i = 0; i < nb; i++)
            centers[i] = previous[i].p;
        return pending = active;
    }
    for (int i = 0; i < c.endCount; i++)
        leave(indexOf(c.endEvents[i].shapeIdA), indexOf(c.endEvents[i].shapeIdB), 3);
    for (int i = 0; i < s.endCount; i++)
        leave(indexOf(s.endEvents[i].sensorShapeId), indexOf(s.endEvents[i].visitorShapeId), 6);
    for (int i = 0; i < c.beginCount; i++)
        touch(indexOf(c.beginEvents[i].shapeIdA), indexOf(c.beginEvents[i].shapeIdB), 1,
              c.beginEvents[i].contactId);
    for (int i = 0; i < s.beginCount; i++)
        touch(indexOf(s.beginEvents[i].sensorShapeId), indexOf(s.beginEvents[i].visitorShapeId), 4,
              (b3ContactId){0});
    int count = active, sent = 0;
    active = 0;
    for (int i = 0; i < count; i++) {
        Pair p = pairs[i];
        if (p.held) {
            // Not found again: it ended. A collider that is gone ends without a message, as in Unity.
            if (!fixtures[p.a].kind || !fixtures[p.b].kind)
                continue;
            p.kind = p.kind <= 2 ? 3 : 6;
        }
        Event *e = events + sent++;
        e->a = p.a;
        e->b = p.b;
        e->kind = p.kind;
        e->count = 0;
        e->normal = (b3Vec3){0};
        if (p.kind == 3 || p.kind == 6)
            continue;
        // Preserve the pre-step center for the contact anchors until the first read.
        e->points[0].p = previous[fixtures[p.a].body].p;
        p.kind = p.kind < 3 ? 2 : 5;
        pairs[active++] = p;
    }
    held = 0;
    pending = sent;
    return sent;
}

// Each non-exit event retains its pair in order. Most steps have no listeners.
uint64_t physics_contacts(void) {
    int next = 0;
    for (int i = 0; i < pending; i++) {
        Event *e = events + i;
        if (steady) {
            Pair p = pairs[i];
            *e = (Event){.a = p.a, .b = p.b, .kind = p.kind};
            e->points[0].p = centers[fixtures[p.a].body];
        }
        if (e->kind == 3 || e->kind == 6)
            continue;
        Pair p = pairs[next++];
        if (p.kind <= 2 && b3Contact_IsValid(p.id)) {
            b3ContactData data = b3Contact_GetData(p.id);
            if (data.manifoldCount) {
                const b3Manifold *m = data.manifolds;
                e->normal = b3MulSV(-1, m->normal);
                b3Vec3 center = e->points[0].p;
                for (int j = 0; j < m->pointCount && j < 4; j++) {
                    e->points[j].p = b3Add(center, m->points[j].anchorA);
                    e->points[j].gap = m->points[j].separation;
                    e->count++;
                }
            }
        }
    }
    pending = 0;
    return (uintptr_t)events;
}

static void *copy(void *old, const void *src, size_t bytes) {
    free(old);
    if (!bytes)
        return NULL;
    return memcpy(malloc(bytes), src, bytes);
}
uint64_t physics_step(uint64_t bp, uint64_t n, uint64_t sp, uint64_t m, uint64_t jp, uint64_t k, uint64_t ip,
                      uint64_t l, float dt, float threshold, int passes) {
    // SyncTransforms may rebuild the world while the previous events are still readable.
    if (dt == 0 && pending)
        physics_contacts();
    Body *b = (Body *)(uintptr_t)bp;
    Shape *s = (Shape *)(uintptr_t)sp;
    Joint *j = (Joint *)(uintptr_t)jp;
    Ignore *ig = (Ignore *)(uintptr_t)ip;
    bool reset = n != nb || m != ns || k != nj || l != ni || (m && memcmp(s, fixtures, m * sizeof(Shape))) ||
                 (k && memcmp(j, links, k * sizeof(Joint))) || (l && memcmp(ig, ignored, l * sizeof(Ignore)));
    for (int i = 1; !reset && i < n; i++)
        reset = memcmp(&b[i].type, &previous[i].type, sizeof(Body) - offsetof(Body, type)) != 0;
    if (reset) {
        if (nb)
            b3DestroyWorld(world);
        b3SetAllocator(NULL, NULL);
        memset(bins, 0, sizeof bins);
        used = 0;
        if (reserved < n * 8192) {
            freeAligned(storage);
            storage = aligned_alloc(32, n * 8192);
            reserved = storage ? n * 8192 : 0;
        }
        nb = n;
        ns = m;
        nj = k;
        ni = l;
        held = active;
        for (int i = 0; i < held; i++)
            pairs[i].held = true;
        previous = copy(previous, b, n * sizeof(Body));
        fixtures = copy(fixtures, s, m * sizeof(Shape));
        links = copy(links, j, k * sizeof(Joint));
        ignored = copy(ignored, ig, l * sizeof(Ignore));
        free(centers);
        centers = malloc(n * sizeof(b3Vec3));
        ids = realloc(ids, n * sizeof(b3BodyId));
        b3WorldDef d = b3DefaultWorldDef();
        d.gravity = (b3Vec3){0}; // Unity integrates gravity once before the substeps.
        d.workerCount = workers();
#ifdef __wasm_atomics__
        if (d.workerCount > 1) {
            d.enqueueTask = enqueue;
            d.finishTask = finish;
        }
#endif
        d.isotropicInertiaTolerance = 1;
        d.hitEventThreshold = threshold;
        d.restitutionThreshold = threshold;
        d.restitutionIterations = 1;
        d.contactDampingRatio = 2.1f;
        d.contactHertz = 50;
        d.frictionCallback = friction;
        d.restitutionCallback = bounce;
        world = b3CreateWorld(&d);
        if (l)
            b3World_SetCustomFilterCallback(world, filter, NULL);
        for (int i = 0; i < n; i++) {
            b3BodyDef def = b3DefaultBodyDef();
            def.type = b[i].type;
            def.position = b[i].p;
            def.rotation = rotation(b[i].q);
            def.userData = (void *)(uintptr_t)i;
            def.linearVelocity = b[i].v;
            def.angularVelocity = b[i].w;
            def.isBullet = b[i].bullet;
            def.isAwake = !b[i].asleep;
            def.fixedRotation = (b[i].locks & 112) == 112;
            def.angularDamping = 0;
            def.enableSleep = b[i].sleepSpeed > 0;
            def.sleepThreshold = b[i].sleepSpeed;
            ids[i] = b3CreateBody(world, &def);
        }
        for (int i = 0; i < m; i++)
            shape(i, s[i]);
        for (int i = 1; i < n; i++)
            if (b[i].type == 2) {
                b3MassData md = b3Body_GetMassData(ids[i]);
                if (md.mass != b[i].mass) {
                    float ratio = md.mass > 0 ? b[i].mass / md.mass : 1;
                    md.mass = b[i].mass;
                    md.inertia.cx = b3MulSV(ratio, md.inertia.cx);
                    md.inertia.cy = b3MulSV(ratio, md.inertia.cy);
                    md.inertia.cz = b3MulSV(ratio, md.inertia.cz);
                    b3Body_SetMassData(ids[i], md);
                }
                if ((b[i].locks & 14) ||
                    ((b[i].locks & 112) != 112 && __builtin_popcount(b[i].locks & 112) == 2))
                    joint((Joint){
                        .kind = 50, .a = i, .other = b[i].p, .orientation = b[i].q, .locks = b[i].locks});
                if (b[i].asleep)
                    b3Body_SetAwake(ids[i], false);
            }
        if (k)
            jointIds = realloc(jointIds, k * sizeof(b3JointId));
        for (int i = 0; i < k; i++)
            jointIds[i] = joint(j[i]);
    } else {
        b3World_SetHitEventThreshold(world, threshold);
        b3World_SetRestitutionThreshold(world, threshold);
        for (int i = 1; i < n; i++) {
            Body *old = previous + i;
            if (memcmp(b + i, old, offsetof(Body, type)) == 0)
                continue;
            if (memcmp(b + i, old, offsetof(Body, v)))
                b3Body_SetTransform(ids[i], b[i].p, rotation(b[i].q));
            if (old->asleep != b[i].asleep)
                b3Body_SetAwake(ids[i], !b[i].asleep);
            if (memcmp(&b[i].v, &old->v, 12))
                b3Body_SetLinearVelocity(ids[i], b[i].v);
            if (memcmp(&b[i].w, &old->w, 12))
                b3Body_SetAngularVelocity(ids[i], b[i].w);
            *old = b[i];
        }
    }
    if (dt == 0)
        return 0;
    b3SetAllocator(take, give);
    b3World_Step(world, dt, passes);
#ifdef __wasm_atomics__
    parkWorkers();
#endif
    for (int i = 0; i < k; i++) {
        b3JointId id = jointIds[i];
        if (!b3Joint_IsValid(id))
            continue;
        j[i].reaction = b3Joint_GetConstraintForce(id);
        j[i].torque = b3Joint_GetConstraintTorque(id);
        if (j[i].kind == 62) {
            j[i].angle = b3RevoluteJoint_GetAngle(id) * 57.29578f;
            b3Vec3 axis = b3RotateVector(b[j[i].a].q, j[i].axis);
            j[i].speed = b3Dot(axis, b3Sub(b3Body_GetAngularVelocity(ids[j[i].a]),
                                           b3Body_GetAngularVelocity(ids[j[i].b]))) *
                         57.29578f;
        }
    }
    b3ContactEvents contacts = b3World_GetContactEvents(world);
    int count = collect(contacts);
    for (int r = 0; r < contacts.hitCount; r++) {
        const b3ContactHitEvent *hit = contacts.hitEvents + r;
        int a = indexOf(hit->shapeIdA), bIndex = indexOf(hit->shapeIdB);
        if (bounce(fixtures[a].bounce, a, fixtures[bIndex].bounce, bIndex) > 0) {
            rebound(fixtures[a].body, b3MulSV(-1, hit->normal), dt);
            rebound(fixtures[bIndex].body, hit->normal, dt);
        }
    }
    b3BodyEvents moves = b3World_GetBodyEvents(world);
    for (int r = 0; r < moves.moveCount; r++) {
        b3BodyMoveEvent *move = moves.moveEvents + r;
        int i = (uintptr_t)move->userData;
        b[i].p = contacts.hitCount ? b3Body_GetPosition(ids[i]) : move->transform.p;
        b[i].q = move->transform.q;
        b[i].asleep = move->fellAsleep;
        b[i].v = b3Body_GetLinearVelocity(ids[i]);
        b[i].w = b3Body_GetAngularVelocity(ids[i]);
        previous[i] = b[i];
    }
    return count;
}

typedef struct {
    b3Vec3 center, half, arm;
    b3Quat rotation;
    float radius;
    b3Vec3 direction;
    float limit;
    int mask, mode, ignore;
} Query;
typedef struct {
    int shape;
    float distance;
    b3Vec3 point, normal;
    int triangle;
} Hit;
typedef struct {
    Hit *hits;
    int count, ignore;
    float limit;
} Results;
static bool overlap(b3ShapeId id, void *context) {
    Results *r = context;
    if (r->count < ns)
        r->hits[r->count++] = (Hit){.shape = indexOf(id)};
    return true;
}
static float cast(b3ShapeId id, b3Pos point, b3Vec3 normal, float fraction, uint64_t material, int triangle,
                  int child, void *context) {
    Results *r = context;
    if (r->count < ns)
        r->hits[r->count++] = (Hit){indexOf(id), fraction * r->limit, point, normal, triangle};
    return 1;
}
static bool obstacle(b3ShapeId id, void *context) {
    int i = indexOf(id);
    return i != ((Results *)context)->ignore && !fixtures[i].sensor;
}
typedef struct {
    Results *results;
    b3CollisionPlane planes[16];
    int count;
} Mover;
static bool collectPlanes(b3ShapeId id, const b3PlaneResult *hits, int count, void *context) {
    Mover *m = context;
    if (!obstacle(id, m->results))
        return true;
    for (int i = 0; i < count && m->count < 16; i++) {
        m->planes[m->count++] =
            (b3CollisionPlane){.plane = hits[i].plane, .pushLimit = 1e6f, .clipVelocity = true};
    }
    return m->count < 16;
}
int physics_query(uint64_t input, uint64_t output, uint64_t size) {
    if (!ns || size < ns)
        return 0;
    Query q = *(Query *)(uintptr_t)input;
    Results r = {(Hit *)(uintptr_t)output, 0, q.ignore, fminf(q.limit, 1e6f)};
    b3QueryFilter filter = b3DefaultQueryFilter();
    filter.maskBits = (uint32_t)q.mask;
    b3Vec3 v = b3MulSV(r.limit, q.direction);
    b3Vec3 points[8] = {0};
    b3ShapeProxy proxy = {points, 1, q.radius};
    if (b3Dot(q.half, q.half) > 0) {
        proxy.count = 8;
        for (int i = 0; i < 8; i++)
            points[i] = b3RotateVector(q.rotation,
                                       (b3Vec3){i & 1 ? q.half.x : -q.half.x, i & 2 ? q.half.y : -q.half.y,
                                                i & 4 ? q.half.z : -q.half.z});
    } else if (b3Dot(q.arm, q.arm) > 0) {
        proxy.count = 2;
        points[0] = q.arm;
        points[1] = b3MulSV(-1, q.arm);
    }
    if (q.mode >= 2) {
        b3Capsule capsule = {points[0], points[1], q.radius};
        float fraction =
            r.limit == 0 ? 1 : b3World_CastMover(world, q.center, &capsule, v, filter, obstacle, &r);
        b3Vec3 delta = b3MulSV(fraction, v);
        if (q.mode == 3) {
            Mover m = {.results = &r};
            b3World_CollideMover(world, b3Add(q.center, delta), &capsule, filter, collectPlanes, &m);
            if (m.count)
                delta = b3Add(delta, b3SolvePlanes(b3Vec3_zero, m.planes, m.count).delta);
        }
        r.hits[0].point = b3Sub(delta, v);
        return b3Dot(r.hits[0].point, r.hits[0].point) > 1e-12f;
    }
    if (q.mode)
        b3World_OverlapShape(world, q.center, &proxy, filter, overlap, &r);
    else if (proxy.count == 1 && q.radius == 0)
        b3World_CastRay(world, q.center, v, filter, cast, &r);
    else
        b3World_CastShape(world, q.center, &proxy, v, filter, cast, &r);
    return r.count;
}

#ifdef __wasm_atomics__
// Packed rows shared directly with Blood.
_Static_assert(sizeof(Body)==80 && sizeof(Shape)==104 && sizeof(Joint)==152 && sizeof(Ignore)==8, "step ABI");
_Static_assert(sizeof(Event)==92 && sizeof(Query)==84 && sizeof(Hit)==36, "query ABI");
#endif
