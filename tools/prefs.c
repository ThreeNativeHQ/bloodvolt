// PlayerPrefs of a native player, on Linux ~/.config/unity3d/DefaultCompany/<product>/prefs, as the Unity player. The browser host keeps
// them in localStorage, so the Wasm build reads and writes nothing here.
#include <stddef.h>
#include <stdint.h>
#ifdef __wasm__
uint64_t prefs_read(const uint8_t *product, size_t product_len, uint8_t *out, size_t out_len) { return 0; }
void prefs_write(const uint8_t *product, size_t product_len, const uint8_t *data, size_t len) {}
#else
#include <stdio.h>
#include <string.h>
#include <sys/stat.h>
#ifdef _WIN32
#include <direct.h>
#include <wchar.h>
__declspec(dllimport) int __stdcall MultiByteToWideChar(unsigned, unsigned long, const char *, int, wchar_t *, int);
__declspec(dllimport) int __stdcall MoveFileExW(const wchar_t *, const wchar_t *, unsigned long);
// A user name can have letters that are not in the code page of the C calls, so the paths are UTF-16.
static wchar_t *wide(const char *path, wchar_t *out) { return MultiByteToWideChar(65001, 0, path, -1, out, 4200) ? out : wcscpy(out, L""); }
static void folder(const char *path) { wchar_t name[4200]; _wmkdir(wide(path, name)); }
static FILE *openFile(const char *path, const char *mode) { wchar_t name[4200]; return _wfopen(wide(path, name), *mode == 'r' ? L"rb" : L"wb"); }
static void replaceFile(const char *from, const char *to) { wchar_t a[4200], b[4200]; MoveFileExW(wide(from, a), wide(to, b), 1); }
#else
static void folder(const char *path) { mkdir(path, 0700); }
static FILE *openFile(const char *path, const char *mode) { return fopen(path, mode); }
static void replaceFile(const char *from, const char *to) { rename(from, to); }
#endif
// tools/platform/bridge.c. Text 6 is the folder for the settings of the user.
uint64_t platform_text(int32_t kind, uint8_t *out, size_t cap);

// Returns 0 when there is no home folder. Makes the folders of the path.
static int prefs_path(char *path, size_t size, const uint8_t *product, size_t product_len) {
    size_t base = (size_t)platform_text(6, (uint8_t *)path, size - 1);
    if (!base) return 0;
    int n = snprintf(path + base, size - base, "/DefaultCompany/%.*s/prefs", (int)product_len, product);
    if (n < 0 || (size_t)n >= size - base) return 0;
    for (char *p = path + 1; *p; p++) if (*p == '/' && p[-1] != ':') { *p = 0; folder(path); *p = '/'; }
    return 1;
}

// Gives the size of the file. Copies it only when out holds all of it.
uint64_t prefs_read(const uint8_t *product, size_t product_len, uint8_t *out, size_t out_len) {
    char path[4096];
    if (!prefs_path(path, sizeof path, product, product_len)) return 0;
    FILE *f = openFile(path, "rb");
    if (!f) return 0;
    long size = fseek(f, 0, SEEK_END) == 0 ? ftell(f) : -1;
    if (size > 0 && (size_t)size <= out_len && (fseek(f, 0, SEEK_SET) != 0 || fread(out, 1, (size_t)size, f) != (size_t)size)) size = 0;
    fclose(f);
    return size > 0 ? (size_t)size : 0;
}

// The old file stays whole until the new one is complete.
void prefs_write(const uint8_t *product, size_t product_len, const uint8_t *data, size_t len) {
    char path[4096], temp[4104];
    if (!prefs_path(path, sizeof path, product, product_len)) return;
    snprintf(temp, sizeof temp, "%s.tmp", path);
    FILE *f = openFile(temp, "wb");
    if (!f) return;
    int ok = fwrite(data, 1, len, f) == len;
    if (fclose(f) == 0 && ok) replaceFile(temp, path);
}
#endif
