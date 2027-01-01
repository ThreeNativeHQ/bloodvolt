#pragma once
// The processors that this process may use, and for C++ the threads and the signal of the crowd (parallel.h).
#include <stdint.h>
#ifdef _WIN32
// windows.h defines names such as near and min, so only the calls in use are here.
#ifdef __cplusplus
extern "C" {
#endif
__declspec(dllimport) void *__stdcall GetCurrentProcess(void);
__declspec(dllimport) int __stdcall GetProcessAffinityMask(void *, unsigned long long *, unsigned long long *);
__declspec(dllimport) void *__stdcall CreateSemaphoreW(void *, long, long, const wchar_t *);
__declspec(dllimport) int __stdcall ReleaseSemaphore(void *, long, long *);
__declspec(dllimport) unsigned long __stdcall WaitForSingleObject(void *, unsigned long);
__declspec(dllimport) void *__stdcall CreateThread(void *, size_t, unsigned long(__stdcall *)(void *), void *, unsigned long, unsigned long *);
__declspec(dllimport) int __stdcall CloseHandle(void *);
#ifdef __cplusplus
}
#endif
static inline int usableProcessors(void) {
    unsigned long long own, all;
    return GetProcessAffinityMask(GetCurrentProcess(), &own, &all) && own ? __builtin_popcountll(own) : 1;
}
#elif defined(__APPLE__)
#include <unistd.h>
static inline int usableProcessors(void) { long n = sysconf(_SC_NPROCESSORS_ONLN); return n < 1 ? 1 : (int)n; }
#else
#include <sched.h>
static inline int usableProcessors(void) {
    cpu_set_t set;
    return sched_getaffinity(0, sizeof set, &set) ? 1 : CPU_COUNT(&set);
}
#endif

#ifdef __cplusplus
#ifdef _WIN32
struct Signal {
    void *handle;
    void init() { handle = CreateSemaphoreW(nullptr, 0, 1 << 20, nullptr); }
    void post() { ReleaseSemaphore(handle, 1, nullptr); }
    void wait() { WaitForSingleObject(handle, 0xffffffff); }
    bool take() { return WaitForSingleObject(handle, 0) == 0; }   // a post that nobody took yet
};
template<void (*run)(int)> bool startThread(int index) {
    void *thread = CreateThread(nullptr, 0, [](void *arg) -> unsigned long { run(int(intptr_t(arg))); return 0; }, (void *)intptr_t(index), 0, nullptr);
    return thread && CloseHandle(thread);
}
#else
#include <errno.h>
#include <pthread.h>
#ifdef __APPLE__
// An Apple system has no semaphore without a name in POSIX.
#include <dispatch/dispatch.h>
struct Signal {
    dispatch_semaphore_t handle;
    void init() { handle = dispatch_semaphore_create(0); }
    void post() { dispatch_semaphore_signal(handle); }
    void wait() { dispatch_semaphore_wait(handle, DISPATCH_TIME_FOREVER); }
    bool take() { return dispatch_semaphore_wait(handle, DISPATCH_TIME_NOW) == 0; }
};
#else
#include <semaphore.h>
struct Signal {
    sem_t handle;
    void init() { sem_init(&handle, 0, 0); }
    void post() { sem_post(&handle); }
    void wait() { while (sem_wait(&handle) && errno == EINTR) {} }
    bool take() { return sem_trywait(&handle) == 0; }
};
#endif
template<void (*run)(int)> bool startThread(int index) {
    pthread_t thread;
    if (pthread_create(&thread, nullptr, [](void *arg) -> void * { run(int(intptr_t(arg))); return nullptr; }, (void *)intptr_t(index))) return false;
    pthread_detach(thread);
    return true;
}
#endif
#endif
