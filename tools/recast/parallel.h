#pragma once
// parallel(count, f) runs f(begin, end, worker) over the agents of a loop of the crowd (crowd.patch). Each such
// loop reads no state that it writes, so the result is the same for every count of threads. The threads stay
// and sleep between steps. Include the caller, up to 8 workers on web and 12 in a native build.
// parallelBegin and parallelEnd split a loop so the caller can do serial work beside the workers.
#ifdef __wasm_atomics__
extern "C" {
    extern int workerCount;
    void parkWorkers();
    void *submit(void (*run)(void *), void *data);
    void finish(void *, void *);
}
inline int parallelWorkers() { return workerCount; }
template<class F> struct WebTask {
    F *body;
    int *next;
    int count, block, index;
};
template<class F> void runWebTask(void *arg) {
    auto& t = *static_cast<WebTask<F>*>(arg);
    for (;;) {
        int i = __atomic_fetch_add(t.next, t.block, __ATOMIC_RELAXED);
        if (i >= t.count) return;
        (*t.body)(i, i+t.block < t.count ? i+t.block : t.count, t.index);
    }
}
template<class F> struct ParallelSplit {
    F body;
    WebTask<F> tasks[8];
    void *handles[8] = {};
    int count = 0, workers = 0, block = 4, next = 0;
    ParallelSplit(F f, int b = 4) : body(f), block(b) {}
};
template<class F> void parallelBegin(ParallelSplit<F>& s, int count, int limit = 0) {
    int workers = limit > 0 && limit < workerCount ? limit : workerCount;
    s.count = count;
    if (workers == 1 || count <= s.block) { s.workers = 1; return; }
    s.workers = workers;
    s.next = 0;
    void (*run)(void *) = &runWebTask<F>;
    for (int i = workers-1; i >= 1; --i) {
        s.tasks[i] = {&s.body, &s.next, count, s.block, i};
        s.handles[i] = submit(run, &s.tasks[i]);
    }
}
template<class F> void parallelEnd(ParallelSplit<F>& s) {
    if (s.workers <= 1) { s.body(0, s.count, 0); return; }
    for (;;) {
        int i = __atomic_fetch_add(&s.next, s.block, __ATOMIC_RELAXED);
        if (i >= s.count) break;
        s.body(i, i+s.block < s.count ? i+s.block : s.count, 0);
    }
    for (int i = 1; i < s.workers; ++i) finish(s.handles[i], nullptr);
}
template<class F> void parallel(int count, F f, int limit = 0, int block = 4) {
    ParallelSplit<F> s(f, block);
    parallelBegin(s, count, limit);
    parallelEnd(s);
}
#elif defined(__wasm__)
inline int parallelWorkers() { return 1; }
template<class F> struct ParallelSplit {
    F body;
    int count = 0;
    ParallelSplit(F f, int = 4) : body(f) {}
};
template<class F> void parallelBegin(ParallelSplit<F>& s, int count, int = 0) { s.count = count; }
template<class F> void parallelEnd(ParallelSplit<F>& s) { s.body(0, s.count, 0); }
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
template<class F> struct ParallelSplit {
    F body;
    int count = 0, workers = 0, block = 4;
    std::atomic<int> next{0};
    ParallelSplit(F f, int b = 4) : body(f), block(b) {}
};
template<class F> void parallelBegin(ParallelSplit<F>& s, int count, int limit = 0) {
    Pool& p = pool();
    if (!p.started) startPool();
    int workers = limit > 0 && limit < p.size ? limit : p.size;
    s.count = count;
    if (workers == 1 || count <= s.block) { s.workers = 1; return; }
    s.workers = workers;
    s.next.store(0, std::memory_order_relaxed);
    p.job = &s;
    p.run = [](void* job, int w) {
        auto& s = *static_cast<ParallelSplit<F>*>(job);
        for (int begin; (begin = s.next.fetch_add(s.block)) < s.count;)
            s.body(begin, begin + s.block < s.count ? begin + s.block : s.count, w);
    };
    for (int w = 1; w < workers; w++) p.start[w].post();
}
template<class F> void parallelEnd(ParallelSplit<F>& s) {
    if (s.workers <= 1) { s.body(0, s.count, 0); return; }
    for (int begin; (begin = s.next.fetch_add(s.block)) < s.count;)
        s.body(begin, begin + s.block < s.count ? begin + s.block : s.count, 0);
    // All blocks are taken. Take back the start of a worker that did not wake yet: it has no work, and on a busy
    // machine the wait for its wake-up is longer than the loop.
    int awake = 0;
    for (int w = 1; w < s.workers; w++) if (!pool().start[w].take()) awake++;
    while (awake-- > 0) pool().done.wait();
}
template<class F> void parallel(int count, F f, int limit = 0, int block = Pool::BLOCK) {
    ParallelSplit<F> s(f, block);
    parallelBegin(s, count, limit);
    parallelEnd(s);
}
#endif
