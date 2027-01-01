// The caller of a parallel loop does not wait for a worker that got no processor time. All threads share one
// processor here, so a worker wakes only when the caller sleeps. Prints the sleeps of the caller for each 100 loops.
#include <cstdio>
#include <sched.h>
#include <sys/resource.h>
#include "../../tools/recast/parallel.h"

int main() {
    const int loops = 1000, count = 256;
    static int seen[count];
    auto body = [&](int begin, int end, int) { for (int i = begin; i < end; i++) seen[i]++; };
    parallel(count, body);
    cpu_set_t one;
    CPU_ZERO(&one);
    CPU_SET(sched_getcpu(), &one);
    FILE* tasks = popen("ls /proc/$PPID/task", "r");
    for (int id; fscanf(tasks, "%d", &id) == 1;) sched_setaffinity(id, sizeof one, &one);
    pclose(tasks);
    rusage before, after;
    getrusage(RUSAGE_THREAD, &before);
    for (int k = 0; k < loops; k++) parallel(count, body);
    getrusage(RUSAGE_THREAD, &after);
    for (int i = 0; i < count; i++) if (seen[i] != loops + 1) return printf("item %d ran %d times\n", i, seen[i]), 1;
    printf("%d %d\n", pool().size, int(after.ru_nvcsw - before.ru_nvcsw) * 100 / loops);
}
