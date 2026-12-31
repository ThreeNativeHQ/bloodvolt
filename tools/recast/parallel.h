#pragma once
// parallel(count, f) runs f(begin, end, worker) over the agents of a loop of the crowd (crowd.patch). Each such
// loop reads no state that it writes, so the result is the same for every count of threads. The threads stay
// and sleep between steps. Include the caller, up to 8 workers on web and 12 in a native build.
#ifdef __wasm_atomics__
extern "C" {
    extern int workerCount;
    void parkWorkers();
    void *submit(void (*run)(void *), void *data);
    void finish(void *, void *);
}
inline int parallelWorkers() { return workerCount; }
template<class F> void parallel(int count, F f, int limit = 0, int block = 4) {
    int workers = limit > 0 && limit < workerCount ? limit : workerCount;
    if (workers == 1 || count <= block) { f(0, count, 0); return; }
    int next = 0;
    struct Task { F *body; int *next; int count, block, index; } tasks[8];
    void *handles[8];
    auto run = [](void *arg) {
        auto& t = *static_cast<Task*>(arg);
        for (;;) {
            int i = __atomic_fetch_add(t.next, t.block, __ATOMIC_RELAXED);
            if (i >= t.count) return;
            (*t.body)(i, i+t.block < t.count ? i+t.block : t.count, t.index);
        }
    };
    for (int i = workers-1; i >= 0; --i) {
        tasks[i] = {&f, &next, count, block, i};
        if (i) handles[i] = submit(run, &tasks[i]);
    }
    run(tasks);
    for (int i = 1; i < workers; ++i) finish(handles[i], nullptr);
}
#elif defined(__wasm__)
inline int parallelWorkers() { return 1; }
template<class F> void parallel(int count, F f, int limit = 0, int block = 4) { f(0, count, 0); }
#else
#include <atomic>
#include "../native/threads.h"

constexpr int crowdWorkerLimit = 12;
inline int parallelWorkers() {
    int threads = usableProcessors();
    return threads < 1 ? 1 : threads > crowdWorkerLimit ? crowdWorkerLimit : threads;
}

struct Pool {
    static const int BLOCK = 4;
    // All parallel<F> instantiations share the same threads and signals. Only the game thread calls them.
    bool started = false;
    int size = 1;
    Signal start[crowdWorkerLimit], done;
    void (*run)(void*, int) = nullptr;
    void* job = nullptr;
};
inline Pool& pool() {
    static Pool p;
    return p;
}
inline void work(int w) {
    for (;;) {
        pool().start[w].wait();
        pool().run(pool().job, w);
        pool().done.post();
    }
}
inline void startPool() {
    Pool& p = pool();
    p.started = true;
    p.done.init();
    for (int w = 1; w < parallelWorkers(); w++) {
        p.start[w].init();
        if (!startThread<work>(w)) break;
        p.size = w + 1;
    }
}
template<class F> void parallel(int count, F f, int limit = 0, int block = Pool::BLOCK) {
    Pool& p = pool();
    if (!p.started) startPool();
    int workers = limit > 0 && limit < p.size ? limit : p.size;
    if (workers == 1 || count <= block) { f(0, count, 0); return; }
    std::atomic<int> next{0};
    auto body = [&](int w) {
        for (int begin; (begin = next.fetch_add(block)) < count;)
            f(begin, begin + block < count ? begin + block : count, w);
    };
    p.job = &body;
    p.run = [](void* job, int w) { (*static_cast<decltype(body)*>(job))(w); };
    for (int w = 1; w < workers; w++) p.start[w].post();
    body(0);
    for (int w = 1; w < workers; w++) p.done.wait();
}
#endif
