#include <stdatomic.h>
#include <stdlib.h>
#include "box3d/constants.h"

// Only the game thread publishes jobs. Box3D joins every task before returning.
typedef struct {
    void (*run)(void *);
    void *data;
    atomic_int busy;
} Job;
static Job jobs[B3_MAX_TASKS];
static atomic_uint head, tail, active;
static atomic_int failed;
__attribute__((export_name("pool_abort"))) void pool_abort(void) { failed = 1; }
int workerCount = 1;
__attribute__((export_name("pool_init"))) unsigned init(int count) {
    workerCount = count;
    return (unsigned)&tail;
}

void *submit(void (*run)(void *), void *data) {
    unsigned i = tail;
    Job *job = jobs + i % B3_MAX_TASKS;
    job->run = run;
    job->data = data;
    job->busy = 1;
    tail = i + 1;
    // A step contains many short barriers. Wake once and stay available
    // across them until worker zero has joined the last task.
    if (!active) {
        active = 1;
        __builtin_wasm_memory_atomic_notify((int *)&tail, workerCount - 1);
    }
    return job;
}

static void help(void) {
    unsigned i = head;
    if (i != tail && atomic_compare_exchange_strong(&head, &i, i + 1)) {
        Job *job = jobs + i % B3_MAX_TASKS;
        job->run(job->data);
        job->busy = 0;
    }
}

void finish(void *handle, void *context) {
    Job *job = handle;
    while (job->busy) {
        if (failed) __builtin_trap();
        help();
    }
}

void parkWorkers(void) { active = 0; }

__attribute__((export_name("pool_drain"))) unsigned drain(void) {
    unsigned end;
    do {
        end = tail;
        if (head != end) help();
    } while (active);
    return end;
}

// The browser main thread cannot wait on a futex. Blood's pthread stubs
// are single-threaded, so give Box3D its own short contact locks.
int box_mutex_init(volatile int *m, void *attr) { *m = 0; return 0; }
int box_mutex_lock(volatile int *m) {
    while (__atomic_exchange_n(m, 1, __ATOMIC_ACQUIRE)) {}
    return 0;
}
int box_mutex_unlock(volatile int *m) {
    __atomic_store_n(m, 0, __ATOMIC_RELEASE);
    return 0;
}

#include <time.h>
int __wasilibc_futex_wait(volatile int *addr, int value, clockid_t clock,
                          const struct timespec *at, unsigned flags) {
    while (__atomic_load_n(addr, __ATOMIC_ACQUIRE) == value) {}
    return 0;
}
int __wasilibc_futex_wake(volatile int *addr, int count, unsigned flags) { return 0; }
