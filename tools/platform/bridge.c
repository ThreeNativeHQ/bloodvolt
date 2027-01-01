// What a native player asks the system for Application and SystemInfo, its log output and its exit. A browser build
// has no imports, so most calls give nothing there. Its log lines wait in a buffer that tools/web/log.js empties.
#define _GNU_SOURCE // dladdr
#include <stddef.h>
#include <stdint.h>

// number: 0 the RuntimePlatform, 1 the processors, 2 the memory in megabytes, 3 the NetworkReachability,
// 4 a clock in microseconds that only goes up, 6 the top clock of the first processor in MHz or 0, 7 one when
// ENGINE_STATS is set (engine run --stats), 8 the frame of the replay of a playtest, 9 the first failure in the log before
// a playtest starts, or -1. A browser build has no clock and no environment: 0.
// text: 0 operating system, 1 host name, 2 processor, 3 its maker, 4 machine id, 5 folder of the app,
// 6 folder of the settings of the user, 7 temporary folder, 8 locale.
#ifdef __wasm__
// The bytes in use, the lines that did not fit, then for each line its LogType, its length and its text, in whole words.
static uint32_t lines[2 + (1 << 14)];
// number 5: the address of the lines.
int64_t platform_number(int32_t kind) { return kind == 0 ? 17 : kind == 3 ? 2 : kind == 5 ? (intptr_t)lines : 0; }
uint64_t platform_text(int32_t kind, uint8_t *out, size_t cap) { return 0; }
void platform_log(int32_t kind, const uint8_t *text, size_t length) {
    size_t words = 2 + (length + 3) / 4, at = lines[0] / 4;
    if (length > sizeof lines || at + words > (1 << 14)) { lines[1]++; return; }
    uint32_t *line = lines + 2 + at;
    line[0] = kind;
    line[1] = length;
    for (size_t i = 0; i < length; i++) ((uint8_t *)(line + 2))[i] = text[i];
    lines[0] += words * 4;
}
void platform_quit(int32_t code) {}
uint64_t platform_reserve(uint64_t bytes) { (void)bytes; return 0; }
#elif defined(_WIN32)
#define WIN32_LEAN_AND_MEAN
#include <winsock2.h>
#include <windows.h>
#include <iphlpapi.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

int64_t platform_number(int32_t kind) {
    if (kind == 0) return 2;
    if (kind == 1) return GetActiveProcessorCount(ALL_PROCESSOR_GROUPS);
    if (kind == 2) {
        MEMORYSTATUSEX memory = {.dwLength = sizeof memory};
        return GlobalMemoryStatusEx(&memory) ? (int64_t)(memory.ullTotalPhys >> 20) : 0;
    }
    if (kind == 3) {
        static IP_ADAPTER_ADDRESSES list[128];
        ULONG size = sizeof list;
        if (GetAdaptersAddresses(AF_UNSPEC, GAA_FLAG_SKIP_UNICAST | GAA_FLAG_SKIP_DNS_SERVER, NULL, list, &size)) return 0;
        for (IP_ADAPTER_ADDRESSES *at = list; at; at = at->Next)
            if (at->OperStatus == IfOperStatusUp && at->IfType != IF_TYPE_SOFTWARE_LOOPBACK) return 2;
        return 0;
    }
    if (kind == 6) {
        DWORD clock = 0, size = sizeof clock;
        RegGetValueW(HKEY_LOCAL_MACHINE, L"HARDWARE\\DESCRIPTION\\System\\CentralProcessor\\0", L"~MHz", RRF_RT_REG_DWORD, NULL, &clock, &size);
        return clock;
    }
    if (kind != 4) return 0;
    LARGE_INTEGER ticks, rate;
    QueryPerformanceCounter(&ticks);
    QueryPerformanceFrequency(&rate);
    return ticks.QuadPart / rate.QuadPart * 1000000 + ticks.QuadPart % rate.QuadPart * 1000000 / rate.QuadPart;
}

static void registry(const wchar_t *key, const wchar_t *name, wchar_t *out, DWORD cap) {
    DWORD size = cap * sizeof *out;
    if (RegGetValueW(HKEY_LOCAL_MACHINE, key, name, RRF_RT_REG_SZ | RRF_SUBKEY_WOW6464KEY, NULL, out, &size)) out[0] = 0;
}

uint64_t platform_text(int32_t kind, uint8_t *out, size_t cap) {
    wchar_t text[1024] = L"";
    DWORD size = 1024;
    if (kind == 0) {
        // GetVersionEx gives an old number to a program without a manifest.
        OSVERSIONINFOW info = {.dwOSVersionInfoSize = sizeof info};
        LONG(WINAPI *version)(OSVERSIONINFOW *) = (void *)GetProcAddress(GetModuleHandleW(L"ntdll.dll"), "RtlGetVersion");
        if (version) version(&info);
        swprintf(text, 1024, L"Windows %lu  (%lu.%lu.%lu) 64bit", info.dwBuildNumber >= 22000 ? 11 : info.dwMajorVersion, info.dwMajorVersion, info.dwMinorVersion, info.dwBuildNumber);
    } else if (kind == 1) {
        if (!GetComputerNameExW(ComputerNameDnsHostname, text, &size)) text[0] = 0;
    } else if (kind == 2) {
        registry(L"HARDWARE\\DESCRIPTION\\System\\CentralProcessor\\0", L"ProcessorNameString", text, size);
    } else if (kind == 3) {
        registry(L"HARDWARE\\DESCRIPTION\\System\\CentralProcessor\\0", L"VendorIdentifier", text, size);
    } else if (kind == 4) {
        registry(L"SOFTWARE\\Microsoft\\Cryptography", L"MachineGuid", text, size);
    } else if (kind == 5) {
        GetModuleFileNameW(NULL, text, 1024);
        wchar_t *end = wcsrchr(text, L'\\');
        if (end) *end = 0;
    } else if (kind == 6) {
        const wchar_t *home = _wgetenv(L"USERPROFILE");
        if (home) swprintf(text, 1024, L"%ls/AppData/LocalLow", home);
    } else if (kind == 7) {
        DWORD length = GetTempPathW(1024, text);
        if (length && length < 1024) text[length - 1] = 0;
    } else if (kind == 8) {
        GetUserDefaultLocaleName(text, 1024);
    }
    // Paths have the separator of the other systems, as in Unity.
    if (kind >= 5 && kind <= 7) for (wchar_t *at = text; *at; at++) if (*at == L'\\') *at = L'/';
    char bytes[3072];
    int length = WideCharToMultiByte(CP_UTF8, 0, text, -1, bytes, sizeof bytes, NULL, NULL) - 1;
    if (length < 0) length = 0;
    if ((size_t)length > cap) length = (int)cap;
    memcpy(out, bytes, length);
    return length;
}

void platform_log(int32_t kind, const uint8_t *text, size_t length) { fprintf(stderr, "%.*s\n", (int)length, (const char *)text); }
void platform_quit(int32_t code) {
    fflush(NULL);
    TerminateProcess(GetCurrentProcess(), code);
}
uint64_t platform_reserve(uint64_t bytes) { (void)bytes; return 0; }
#else
#include <dlfcn.h>
#include <ifaddrs.h>
#include <stdatomic.h>
#include <net/if.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <sys/utsname.h>
#include <time.h>
#include <unistd.h>
#if defined(__linux__) && !defined(__wasm__)
#include <sys/mman.h>
#endif
#ifdef __APPLE__
#include <TargetConditionals.h>
#include <CoreFoundation/CoreFoundation.h>
#include <mach-o/dyld.h>
#include <sys/sysctl.h>
#include <sys/syslimits.h>
static void fact(const char *name, char *out, size_t cap) { if (sysctlbyname(name, out, &cap, NULL, 0)) out[0] = 0; }
#else
#include <sys/sysinfo.h>
#endif
#ifdef __ANDROID__
#include <sys/system_properties.h>
extern const char *SDL_GetAndroidInternalStoragePath(void);
extern const char *SDL_GetAndroidCachePath(void);
#endif

// One process per test. Startup log capture can stop before the runner's Start.
static atomic_int first_test_failure = -1;

int64_t platform_number(int32_t kind) {
    if (kind == 9) return atomic_load(&first_test_failure);
    if (kind == 8) {
        const char *replay = getenv("ENGINE_TEST_REPLAY");
        if (!replay) return 0;
        const char *frames = getenv("STRESS_FRAMES");
        return *replay == '2' && frames ? atoi(frames) : -1;
    }
#if defined(__ANDROID__)
    if (kind == 0) return 11;
#elif defined(__APPLE__)
    if (kind == 0) return TARGET_OS_IPHONE ? 8 : 1;
#else
    if (kind == 0) return 13;
#endif
    if (kind == 4) {
        struct timespec now;
        clock_gettime(CLOCK_MONOTONIC, &now);
        return (int64_t)now.tv_sec * 1000000 + now.tv_nsec / 1000;
    }
    if (kind == 1) return sysconf(_SC_NPROCESSORS_ONLN);
    if (kind == 7) {
        const char *stats = getenv("ENGINE_STATS");
        return stats && stats[0];
    }
    if (kind == 6) {
        long clock = 0;
        FILE *file = fopen("/sys/devices/system/cpu/cpu0/cpufreq/cpuinfo_max_freq", "r");
        if (file && fscanf(file, "%ld", &clock) != 1) clock = 0;
        if (file) fclose(file);
        return clock / 1000;
    }
    if (kind == 3) {
        struct ifaddrs *list, *at;
        int up = 0;
        if (getifaddrs(&list)) return 0;
        for (at = list; at; at = at->ifa_next)
            if ((at->ifa_flags & (IFF_UP | IFF_RUNNING | IFF_LOOPBACK)) == (IFF_UP | IFF_RUNNING)) up = 1;
        freeifaddrs(list);
        return up ? 2 : 0;
    }
#ifdef __APPLE__
    uint64_t bytes = 0;
    size_t size = sizeof bytes;
    return sysctlbyname("hw.memsize", &bytes, &size, NULL, 0) ? 0 : (int64_t)(bytes >> 20);
#else
    struct sysinfo info;
    return sysinfo(&info) ? 0 : (int64_t)((uint64_t)info.totalram * info.mem_unit >> 20);
#endif
}

#ifndef __APPLE__
// The value of the first line of a file that begins with key, without quotes. An empty key takes the first line.
static void value(const char *path, const char *key, char *out, size_t cap) {
    out[0] = 0;
    FILE *file = fopen(path, "r");
    if (!file) return;
    char line[1024];
    while (fgets(line, sizeof line, file)) {
        if (strncmp(line, key, strlen(key))) continue;
        char *from = line + strlen(key);
        while (*from == ' ' || *from == '\t' || *from == ':' || *from == '=' || *from == '"') from++;
        from[strcspn(from, "\"\n")] = 0;
        snprintf(out, cap, "%s", from);
        break;
    }
    fclose(file);
}
#endif

uint64_t platform_text(int32_t kind, uint8_t *out, size_t cap) {
    char text[1024] = "";
    if (kind == 9) {
        const char *name = getenv("ENGINE_TEST");
        if (!name) return 0;
        if (!*name || strlen(name) > cap) name = "<invalid>";
        size_t length = strlen(name);
        if (length > cap) return 0;
        memcpy(out, name, length);
        return length;
    }
#if defined(__APPLE__)
    if (kind == 0) {
        char version[64];
        fact("kern.osproductversion", version, sizeof version);
        snprintf(text, sizeof text, TARGET_OS_IPHONE ? "iOS %s" : "Mac OS X %s", version);
    } else if (kind == 2) {
        fact("machdep.cpu.brand_string", text, sizeof text);
    } else if (kind == 3) {
        snprintf(text, sizeof text, "Apple");
    } else if (kind == 4) {
        fact("kern.uuid", text, sizeof text);
    } else if (kind == 5) {
        char path[PATH_MAX], real[PATH_MAX];
        uint32_t size = sizeof path;
        if (!_NSGetExecutablePath(path, &size) && realpath(path, real)) {
            char *end = strrchr(real, '/');
            if (end) *end = 0;
            snprintf(text, sizeof text, "%s", real);
        }
    } else if (kind == 6) {
        const char *home = getenv("HOME");
        if (home) snprintf(text, sizeof text, TARGET_OS_IPHONE ? "%s/Documents" : "%s/Library/Application Support", home);
    } else if (kind == 8) {
        // A program that a user opens has no LANG.
        CFLocaleRef locale = CFLocaleCopyCurrent();
        if (!CFStringGetCString(CFLocaleGetIdentifier(locale), text, sizeof text, kCFStringEncodingUTF8)) text[0] = 0;
        CFRelease(locale);
#elif defined(__ANDROID__)
    if (kind == 0) {
        char release[PROP_VALUE_MAX] = "", level[PROP_VALUE_MAX] = "";
        __system_property_get("ro.build.version.release", release);
        __system_property_get("ro.build.version.sdk", level);
        snprintf(text, sizeof text, "Android OS %s / API-%s", release, level);
    } else if (kind == 2) {
        value("/proc/cpuinfo", "Hardware", text, sizeof text);
        if (!text[0]) snprintf(text, sizeof text, "ARM64");
    } else if (kind == 5) {
        // The files of the app are inside its package.
    } else if (kind == 6) {
        const char *folder = SDL_GetAndroidInternalStoragePath();
        if (folder) snprintf(text, sizeof text, "%s", folder);
    } else if (kind == 7) {
        const char *folder = SDL_GetAndroidCachePath();
        if (folder) snprintf(text, sizeof text, "%s", folder);
    } else if (kind == 8) {
        char locale[PROP_VALUE_MAX] = "";
        if (__system_property_get("persist.sys.locale", locale) < 1) __system_property_get("ro.product.locale", locale);
        snprintf(text, sizeof text, "%s", locale);
#else
    if (kind == 0) {
        struct utsname name;
        char distribution[256], version[64];
        int major = 0, minor = 0;
        value("/etc/os-release", "NAME=", distribution, sizeof distribution);
        value("/etc/os-release", "VERSION_ID=", version, sizeof version);
        if (!uname(&name)) sscanf(name.release, "%d.%d", &major, &minor);
        snprintf(text, sizeof text, "Linux %d.%d %s %s 64bit", major, minor, distribution, version);
    } else if (kind == 2) {
        value("/proc/cpuinfo", "model name", text, sizeof text);
    } else if (kind == 3) {
        value("/proc/cpuinfo", "vendor_id", text, sizeof text);
    } else if (kind == 4) {
        value("/etc/machine-id", "", text, sizeof text);
    } else if (kind == 5) {
        Dl_info info;
        char path[1024];
        if (dladdr((void *)platform_text, &info) && info.dli_fname && realpath(info.dli_fname, path)) {
            char *end = strrchr(path, '/');
            if (end) *end = 0;
            snprintf(text, sizeof text, "%s", path);
        }
    } else if (kind == 6) {
        const char *config = getenv("XDG_CONFIG_HOME"), *home = getenv("HOME");
        if (config && config[0]) snprintf(text, sizeof text, "%s/unity3d", config);
        else if (home) snprintf(text, sizeof text, "%s/.config/unity3d", home);
    } else if (kind == 8) {
        const char *names[] = {"LC_ALL", "LC_MESSAGES", "LANG"};
        for (int i = 0; i < 3 && !text[0]; i++) {
            const char *locale = getenv(names[i]);
            if (locale) snprintf(text, sizeof text, "%s", locale);
        }
#endif
    } else if (kind == 1) {
        if (gethostname(text, sizeof text - 1)) text[0] = 0;
    } else if (kind == 7) {
        const char *temp = getenv("TMPDIR");
        snprintf(text, sizeof text, "%s", temp && temp[0] ? temp : "/tmp");
        size_t end = strlen(text);
        if (end > 1 && text[end - 1] == '/') text[end - 1] = 0;
    }
    size_t length = strlen(text);
    if (length > cap) length = cap;
    memcpy(out, text, length);
    return length;
}

// reserve: bytes of address space, readable and writable, whose pages cost nothing until touched, or 0
// where the system does not map them (macOS keeps the engine's bounds test).
uint64_t platform_reserve(uint64_t bytes) {
#if defined(__linux__) && !defined(__wasm__)
    void *at = mmap(NULL, (size_t)bytes, PROT_READ | PROT_WRITE, MAP_PRIVATE | MAP_ANONYMOUS | MAP_NORESERVE, -1, 0);
    return at == MAP_FAILED ? 0 : (uint64_t)(uintptr_t)at;
#else
    (void)bytes;
    return 0;
#endif
}
void platform_log(int32_t kind, const uint8_t *text, size_t length) {
    if ((kind == 0 || kind == 1 || kind == 4) && getenv("ENGINE_TEST")) {
        int empty = -1;
        atomic_compare_exchange_strong(&first_test_failure, &empty, kind);
    }
    fprintf(stderr, "%.*s\n", (int)length, (const char *)text);
}

// The host has no call that closes its window, so the process ends here. _exit skips the handlers of the GPU driver,
// which do not expect an exit from inside a frame.
void platform_quit(int32_t code) {
    fflush(NULL);
    _exit(code);
}
#endif
