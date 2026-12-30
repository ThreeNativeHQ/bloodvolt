// What the Linux player asks the system for Application and SystemInfo, its log output and its exit. A browser build
// has no imports, so most calls give nothing there. Its log lines wait in a buffer that tools/web/log.js empties.
#define _GNU_SOURCE // dladdr
#include <stddef.h>
#include <stdint.h>

// number: 0 the RuntimePlatform, 1 the processors, 2 the memory in megabytes, 3 the NetworkReachability,
// 4 a clock in microseconds that only goes up. A browser build has no clock: 0.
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
#else
#include <dlfcn.h>
#include <ifaddrs.h>
#include <net/if.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <sys/sysinfo.h>
#include <sys/utsname.h>
#include <time.h>
#include <unistd.h>

int64_t platform_number(int32_t kind) {
    if (kind == 0) return 13;
    if (kind == 4) {
        struct timespec now;
        clock_gettime(CLOCK_MONOTONIC, &now);
        return (int64_t)now.tv_sec * 1000000 + now.tv_nsec / 1000;
    }
    if (kind == 1) return sysconf(_SC_NPROCESSORS_ONLN);
    if (kind == 3) {
        struct ifaddrs *list, *at;
        int up = 0;
        if (getifaddrs(&list)) return 0;
        for (at = list; at; at = at->ifa_next)
            if ((at->ifa_flags & (IFF_UP | IFF_RUNNING | IFF_LOOPBACK)) == (IFF_UP | IFF_RUNNING)) up = 1;
        freeifaddrs(list);
        return up ? 2 : 0;
    }
    if (kind == 4) {
        long khz = 0;
        FILE *file = fopen("/sys/devices/system/cpu/cpu0/cpufreq/cpuinfo_max_freq", "r");
        if (!file) return 0;
        if (fscanf(file, "%ld", &khz) != 1) khz = 0;
        fclose(file);
        return khz / 1000;
    }
    struct sysinfo info;
    return sysinfo(&info) ? 0 : (int64_t)((uint64_t)info.totalram * info.mem_unit >> 20);
}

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

uint64_t platform_text(int32_t kind, uint8_t *out, size_t cap) {
    char text[1024] = "";
    if (kind == 0) {
        struct utsname name;
        char distribution[256], version[64];
        int major = 0, minor = 0;
        value("/etc/os-release", "NAME=", distribution, sizeof distribution);
        value("/etc/os-release", "VERSION_ID=", version, sizeof version);
        if (!uname(&name)) sscanf(name.release, "%d.%d", &major, &minor);
        snprintf(text, sizeof text, "Linux %d.%d %s %s 64bit", major, minor, distribution, version);
    } else if (kind == 1) {
        if (gethostname(text, sizeof text - 1)) text[0] = 0;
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
    } else if (kind == 7) {
        const char *temp = getenv("TMPDIR");
        snprintf(text, sizeof text, "%s", temp && temp[0] ? temp : "/tmp");
    } else if (kind == 8) {
        const char *names[] = {"LC_ALL", "LC_MESSAGES", "LANG"};
        for (int i = 0; i < 3 && !text[0]; i++) {
            const char *locale = getenv(names[i]);
            if (locale) snprintf(text, sizeof text, "%s", locale);
        }
    }
    size_t length = strlen(text);
    if (length > cap) length = cap;
    memcpy(out, text, length);
    return length;
}

void platform_log(int32_t kind, const uint8_t *text, size_t length) { fprintf(stderr, "%.*s\n", (int)length, (const char *)text); }

// The host has no call that closes its window, so the process ends here. _exit skips the handlers of the GPU driver,
// which do not expect an exit from inside a frame.
void platform_quit(int32_t code) {
    fflush(NULL);
    _exit(code);
}
#endif
