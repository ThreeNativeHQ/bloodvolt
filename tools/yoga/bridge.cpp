#include <math.h>
#include <stdarg.h>
#include <stddef.h>
#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <yoga/Yoga.h>

// The Blood runtime supplies malloc, so no C++ library is linked.
// Weak: tools/recast and tools/meshopt define operator new and delete too.
__attribute__((weak)) void* operator new(size_t n) {
    void* p = malloc(n ? n : 1);
    if (!p) abort();
    return p;
}
__attribute__((weak)) void* operator new[](size_t n) { return operator new(n); }
__attribute__((weak)) void operator delete(void* p) noexcept { free(p); }
__attribute__((weak)) void operator delete[](void* p) noexcept { free(p); }
__attribute__((weak)) void operator delete(void* p, size_t) noexcept { free(p); }
__attribute__((weak)) void operator delete[](void* p, size_t) noexcept { free(p); }

#include <ios>
#ifdef __GLIBCXX__
namespace std {
__attribute__((weak)) void terminate() noexcept { abort(); }
__attribute__((weak)) void __throw_bad_alloc() { abort(); }
__attribute__((weak)) void __throw_bad_array_new_length() { abort(); }
__attribute__((weak)) void __throw_length_error(const char*) { abort(); }
__attribute__((weak)) void __throw_bad_function_call() { abort(); }
__attribute__((weak)) void __throw_out_of_range_fmt(const char*, ...) { abort(); }
__attribute__((weak)) ios_base::Init::Init() {}
__attribute__((weak)) ios_base::Init::~Init() {}
}
#endif
#ifdef _LIBCPP_VERSION
// An asm name is the name in the object file. On Apple systems that has one more _ in front.
#define YOGA_TEXT(x) #x
#define YOGA_PREFIX(x) YOGA_TEXT(x)
#if defined(__ANDROID__)
#define YOGA_VERBOSE_ABORT "_ZNSt6__ndk122__libcpp_verbose_abortEPKcz"
#elif _LIBCPP_ABI_VERSION >= 2
#define YOGA_VERBOSE_ABORT "_ZNSt3__222__libcpp_verbose_abortEPKcz"
#else
#define YOGA_VERBOSE_ABORT "_ZNSt3__122__libcpp_verbose_abortEPKcz"
#endif
extern "C" {
__attribute__((weak, noreturn)) void yogaVerboseAbort(const char*, ...) __asm__(YOGA_PREFIX(__USER_LABEL_PREFIX__) YOGA_VERBOSE_ABORT);
__attribute__((weak, noreturn)) void yogaTerminate() __asm__(YOGA_PREFIX(__USER_LABEL_PREFIX__) "_ZSt9terminatev");
}
__attribute__((weak, noreturn)) void yogaVerboseAbort(const char*, ...) { abort(); }
__attribute__((weak, noreturn)) void yogaTerminate() { abort(); }
#endif
#ifdef __wasi__
// Yoga logs through stdio; the module has no WASI imports. Weak: the physics library of a page has its own stdio.
#undef stderr
extern "C" {
__attribute__((weak)) int vfprintf(FILE*, const char*, va_list) { return 0; }
__attribute__((weak)) int vprintf(const char*, va_list) { return 0; }
extern FILE* const stderr __attribute__((weak)) = nullptr;
}
#endif

static YGConfigRef yogaConfig() {
    static YGConfigRef config = nullptr;
    if (!config) {
        config = YGConfigNew();
        YGConfigSetUseWebDefaults(config, false);
        YGConfigSetPointScaleFactor(config, 0.0f);
    }
    return config;
}

static YGNodeRef node(uint64_t handle) {
    return reinterpret_cast<YGNodeRef>(static_cast<uintptr_t>(handle));
}

struct Text {
    float* widths;
    uint32_t words;
    float space;
    float line;
};

static YGSize measureText(
    YGNodeConstRef ref,
    float width,
    YGMeasureMode widthMode,
    float,
    YGMeasureMode) {
    const Text* text = static_cast<const Text*>(YGNodeGetContext(ref));
    if (!text) return YGSize{0, 0};
    const bool wrap = widthMode != YGMeasureModeUndefined;
    float lineWidth = 0, widest = 0;
    uint32_t lines = 1;
    bool word = false;
    for (uint32_t i = 0; i < text->words; i++) {
        const float w = text->widths[i];
        if (w < 0) {
            if (lineWidth > widest) widest = lineWidth;
            lineWidth = 0;
            word = false;
            lines++;
        } else if (word && wrap && lineWidth + text->space + w > width + 0.01f) {
            if (lineWidth > widest) widest = lineWidth;
            lineWidth = w;
            lines++;
        } else {
            if (word) lineWidth += text->space;
            lineWidth += w;
            word = true;
        }
    }
    if (lineWidth > widest) widest = lineWidth;
    return YGSize{widest, static_cast<float>(lines) * text->line};
}

static void freeText(YGNodeRef ref) {
    Text* text = static_cast<Text*>(YGNodeGetContext(ref));
    if (!text) return;
    free(text->widths);
    free(text);
    YGNodeSetContext(ref, nullptr);
}

extern "C" uint64_t yoga_new() {
    return static_cast<uint64_t>(reinterpret_cast<uintptr_t>(YGNodeNewWithConfig(yogaConfig())));
}

extern "C" void yoga_free(uint64_t handle) {
    YGNodeRef ref = node(handle);
    freeText(ref);
    YGNodeFree(ref);
}

extern "C" void yoga_insert(uint64_t owner, uint64_t child, uint32_t index) {
    YGNodeInsertChild(node(owner), node(child), static_cast<size_t>(index));
}

extern "C" void yoga_remove(uint64_t owner, uint64_t child) {
    YGNodeRemoveChild(node(owner), node(child));
}

extern "C" void yoga_set(
    uint64_t handle,
    uint32_t property,
    uint32_t edge,
    float value,
    uint32_t unit) {
    YGNodeRef ref = node(handle);
    const YGEdge e = static_cast<YGEdge>(edge);
    switch (property) {
        case 0: YGNodeStyleSetFlexDirection(ref, static_cast<YGFlexDirection>(static_cast<int>(value))); break;
        case 1: YGNodeStyleSetJustifyContent(ref, static_cast<YGJustify>(static_cast<int>(value))); break;
        case 2: YGNodeStyleSetAlignItems(ref, static_cast<YGAlign>(static_cast<int>(value))); break;
        case 3: YGNodeStyleSetAlignSelf(ref, static_cast<YGAlign>(static_cast<int>(value))); break;
        case 4: YGNodeStyleSetAlignContent(ref, static_cast<YGAlign>(static_cast<int>(value))); break;
        case 5: YGNodeStyleSetFlexWrap(ref, static_cast<YGWrap>(static_cast<int>(value))); break;
        case 6: YGNodeStyleSetPositionType(ref, static_cast<YGPositionType>(static_cast<int>(value))); break;
        case 7: YGNodeStyleSetDisplay(ref, static_cast<YGDisplay>(static_cast<int>(value))); break;
        case 8: YGNodeStyleSetOverflow(ref, static_cast<YGOverflow>(static_cast<int>(value))); break;
        case 9: YGNodeStyleSetFlexGrow(ref, value); break;
        case 10: YGNodeStyleSetFlexShrink(ref, value); break;
        case 11:
            if (unit == 0) YGNodeStyleSetFlexBasis(ref, YGUndefined);
            else if (unit == 2) YGNodeStyleSetFlexBasisPercent(ref, value);
            else if (unit == 3) YGNodeStyleSetFlexBasisAuto(ref);
            else YGNodeStyleSetFlexBasis(ref, value);
            break;
        case 12:
            if (unit == 0) YGNodeStyleSetWidth(ref, YGUndefined);
            else if (unit == 2) YGNodeStyleSetWidthPercent(ref, value);
            else if (unit == 3) YGNodeStyleSetWidthAuto(ref);
            else YGNodeStyleSetWidth(ref, value);
            break;
        case 13:
            if (unit == 0) YGNodeStyleSetHeight(ref, YGUndefined);
            else if (unit == 2) YGNodeStyleSetHeightPercent(ref, value);
            else if (unit == 3) YGNodeStyleSetHeightAuto(ref);
            else YGNodeStyleSetHeight(ref, value);
            break;
        case 14:
            if (unit == 0 || unit == 3) YGNodeStyleSetMinWidth(ref, YGUndefined);
            else if (unit == 2) YGNodeStyleSetMinWidthPercent(ref, value);
            else YGNodeStyleSetMinWidth(ref, value);
            break;
        case 15:
            if (unit == 0 || unit == 3) YGNodeStyleSetMinHeight(ref, YGUndefined);
            else if (unit == 2) YGNodeStyleSetMinHeightPercent(ref, value);
            else YGNodeStyleSetMinHeight(ref, value);
            break;
        case 16:
            if (unit == 0 || unit == 3) YGNodeStyleSetMaxWidth(ref, YGUndefined);
            else if (unit == 2) YGNodeStyleSetMaxWidthPercent(ref, value);
            else YGNodeStyleSetMaxWidth(ref, value);
            break;
        case 17:
            if (unit == 0 || unit == 3) YGNodeStyleSetMaxHeight(ref, YGUndefined);
            else if (unit == 2) YGNodeStyleSetMaxHeightPercent(ref, value);
            else YGNodeStyleSetMaxHeight(ref, value);
            break;
        case 18:
            if (unit == 0) YGNodeStyleSetMargin(ref, e, YGUndefined);
            else if (unit == 2) YGNodeStyleSetMarginPercent(ref, e, value);
            else if (unit == 3) YGNodeStyleSetMarginAuto(ref, e);
            else YGNodeStyleSetMargin(ref, e, value);
            break;
        case 19:
            if (unit == 0 || unit == 3) YGNodeStyleSetPadding(ref, e, YGUndefined);
            else if (unit == 2) YGNodeStyleSetPaddingPercent(ref, e, value);
            else YGNodeStyleSetPadding(ref, e, value);
            break;
        case 20:
            if (unit == 0 || unit == 3) YGNodeStyleSetBorder(ref, e, YGUndefined);
            else YGNodeStyleSetBorder(ref, e, value);
            break;
        case 21:
            if (unit == 0) YGNodeStyleSetPosition(ref, e, YGUndefined);
            else if (unit == 2) YGNodeStyleSetPositionPercent(ref, e, value);
            else if (unit == 3) YGNodeStyleSetPositionAuto(ref, e);
            else YGNodeStyleSetPosition(ref, e, value);
            break;
        case 22: {
            const YGGutter gutter = static_cast<YGGutter>(edge);
            if (unit == 0 || unit == 3) YGNodeStyleSetGap(ref, gutter, YGUndefined);
            else if (unit == 2) YGNodeStyleSetGapPercent(ref, gutter, value);
            else YGNodeStyleSetGap(ref, gutter, value);
            break;
        }
        case 23: YGNodeStyleSetAspectRatio(ref, value); break;
        case 24: YGNodeStyleSetBoxSizing(ref, static_cast<YGBoxSizing>(static_cast<int>(value))); break;
    }
}

extern "C" void yoga_text(
    uint64_t handle,
    const float* widths,
    size_t words,
    float space,
    float line) {
    YGNodeRef ref = node(handle);
    if (words == 0) {
        if (YGNodeHasMeasureFunc(ref)) YGNodeMarkDirty(ref);
        YGNodeSetMeasureFunc(ref, nullptr);
        freeText(ref);
        return;
    }
    freeText(ref);
    Text* text = static_cast<Text*>(malloc(sizeof(Text)));
    text->widths = static_cast<float*>(malloc(sizeof(float) * words));
    memcpy(text->widths, widths, sizeof(float) * words);
    text->words = static_cast<uint32_t>(words);
    text->space = space;
    text->line = line;
    YGNodeSetContext(ref, text);
    YGNodeSetMeasureFunc(ref, measureText);
    YGNodeMarkDirty(ref);
}

extern "C" void yoga_layout(uint64_t root, float width, float height) {
    YGNodeCalculateLayout(node(root), width, height, YGDirectionLTR);
}

extern "C" void yoga_read(uint64_t handle, float* p, size_t n) {
    YGNodeRef ref = node(handle);
    if (n < 4) return;
    p[0] = YGNodeLayoutGetLeft(ref);
    p[1] = YGNodeLayoutGetTop(ref);
    p[2] = YGNodeLayoutGetWidth(ref);
    p[3] = YGNodeLayoutGetHeight(ref);
}

extern "C" uint32_t yoga_dirty(uint64_t handle) {
    return YGNodeIsDirty(node(handle)) ? 1 : 0;
}
