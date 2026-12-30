#pragma once
// parallel(count, f) runs f(begin, end, worker) over the agents of a loop of the crowd (crowd.patch). Each such
// loop reads no state that it writes, so the result is the same for every count of threads. The threads stay
// and sleep between loops. Include the caller and use up to 12 logical CPUs on Linux.
// The browser build has no threads.
#ifdef __wasm__
inline int parallelWorkers() { return 1; }
template<class F> void parallel(int count, F f) { f(0, count, 0); }
#else
#include <atomic>
#include <errno.h>
#include <pthread.h>
#include <sched.h>
#include <semaphore.h>
#include <stdint.h>

constexpr int crowdWorkerLimit = 12;
inline int parallelWorkers() {
    cpu_set_t set;
    if (sched_getaffinity(0, sizeof set, &set)) return 1;
    int threads = CPU_COUNT(&set);
    return threads < 1 ? 1 : threads > crowdWorkerLimit ? crowdWorkerLimit : threads;
}

struct Pool {
    static const int BLOCK = 4;
    // All parallel<F> instantiations share the same threads and semaphores.
    pthread_once_t once = PTHREAD_ONCE_INIT;
    int size = 1;
    sem_t start[crowdWorkerLimit], done;
    void (*run)(void*, int) = nullptr;
    void* job = nullptr;
};
inline Pool& pool() {
    static Pool p;
    return p;
}
inline void wait(sem_t* s) { while (sem_wait(s) && errno == EINTR) {} }
inline void* work(void* arg) {
    int w = int(intptr_t(arg));
    for (;;) {
        wait(&pool().start[w]);
        pool().run(pool().job, w);
        sem_post(&pool().done);
    }
}
inline void startPool() {
    Pool& p = pool();
    sem_init(&p.done, 0, 0);
    for (int w = 1; w < parallelWorkers(); w++) {
        pthread_t thread;
        sem_init(&p.start[w], 0, 0);
        if (pthread_create(&thread, nullptr, work, (void*)intptr_t(w))) break;
        pthread_detach(thread);
        p.size = w + 1;
    }
}
template<class F> void parallel(int count, F f) {
    Pool& p = pool();
    pthread_once(&p.once, startPool);
    if (p.size == 1 || count <= Pool::BLOCK) { f(0, count, 0); return; }
    std::atomic<int> next{0};
    auto body = [&](int w) {
        for (int begin; (begin = next.fetch_add(Pool::BLOCK)) < count;)
            f(begin, begin + Pool::BLOCK < count ? begin + Pool::BLOCK : count, w);
    };
    p.job = &body;
    p.run = [](void* job, int w) { (*static_cast<decltype(body)*>(job))(w); };
    for (int w = 1; w < p.size; w++) sem_post(&p.start[w]);
    body(0);
    for (int w = 1; w < p.size; w++) wait(&p.done);
}
#endif
