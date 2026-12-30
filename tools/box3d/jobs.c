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
int workerCount = 1;
unsigned init(int count) {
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
    while (job->busy) help();
}

void parkWorkers(void) { active = 0; }

unsigned drain(void) {
    unsigned end;
    do {
        end = tail;
        if (head != end) help();
    } while (active);
    return end;
}

// The single-page host cannot block in a Wasm futex. Retry short, contended
// allocator and contact locks. Idle helpers sleep outside libc in helper.js.
#include <time.h>
int __wrap___wasilibc_futex_wait(volatile int *addr, int value, clockid_t clock,
                                 const struct timespec *at, unsigned flags) {
    while (__atomic_load_n(addr, __ATOMIC_ACQUIRE) == value) {}
    return 0;
}
int sched_yield(void) { return 0; }
