#include <stddef.h>
#include <stdint.h>
#include "meshoptimizer.h"
extern "C" void* malloc(size_t);
extern "C" void free(void*);
// meshoptimizer allocates with operator new. The Blood runtime supplies malloc, so no C++ library is linked.
// Weak: tools/recast defines operator delete too, and one build links both libraries.
__attribute__((weak)) void* operator new(size_t n) { return malloc(n); }
__attribute__((weak)) void operator delete(void* p) noexcept { free(p); }
// Blood passes addresses and counts as 64-bit integers.
extern "C" void meshopt_cache(uint64_t indices, uint64_t count, uint64_t vertices) {
    unsigned* p = reinterpret_cast<unsigned*>(static_cast<uintptr_t>(indices));
    meshopt_optimizeVertexCache(p, p, static_cast<size_t>(count), static_cast<size_t>(vertices));
}
extern "C" uint64_t meshopt_fetch(uint64_t remap, uint64_t indices, uint64_t count, uint64_t vertices) {
    return meshopt_optimizeVertexFetchRemap(reinterpret_cast<unsigned*>(static_cast<uintptr_t>(remap)), reinterpret_cast<const unsigned*>(static_cast<uintptr_t>(indices)), static_cast<size_t>(count), static_cast<size_t>(vertices));
}
