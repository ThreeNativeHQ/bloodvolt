#include <stddef.h>
int posix_memalign(void **p, size_t a, size_t n);
void *aligned_alloc(size_t a, size_t n) {
    void *p = 0;
    return posix_memalign(&p, a < sizeof(void *) ? sizeof(void *) : a, n) ? 0 : p;
}
typedef unsigned long long u;
void __multi3(void *o, u al, u ah, u bl, u bh);
void __muloti4(void *o, u al, u ah, u bl, u bh, int *v) {
    __multi3(o, al, ah, bl, bh);
    *v = 0;
}
int usleep(unsigned t) {
    (void)t;
    return 0;
}
int nanosleep(const void *a, void *b) {
    (void)a;
    (void)b;
    return 0;
}
int __clock_nanosleep(int id, int flags, const void *a, void *b) { return 0; }
