// PlayerPrefs on Linux: ~/.config/unity3d/DefaultCompany/<product>/prefs, as the Unity player. The browser host keeps
// them in localStorage, so the Wasm build reads and writes nothing here.
#include <stddef.h>
#include <stdint.h>
#ifdef __wasm__
uint64_t prefs_read(const uint8_t *product, size_t product_len, uint8_t *out, size_t out_len) { return 0; }
void prefs_write(const uint8_t *product, size_t product_len, const uint8_t *data, size_t len) {}
#else
#include <stdio.h>
#include <stdlib.h>
#include <sys/stat.h>

// Returns 0 when there is no home folder. Makes the folders of the path.
static int prefs_path(char *path, size_t size, const uint8_t *product, size_t product_len) {
    const char *base = getenv("XDG_CONFIG_HOME"), *home = getenv("HOME");
    int n;
    if (base && *base) n = snprintf(path, size, "%s/unity3d/DefaultCompany/%.*s/prefs", base, (int)product_len, product);
    else if (home && *home) n = snprintf(path, size, "%s/.config/unity3d/DefaultCompany/%.*s/prefs", home, (int)product_len, product);
    else return 0;
    if (n < 0 || (size_t)n >= size) return 0;
    for (char *p = path + 1; *p; p++) if (*p == '/') { *p = 0; mkdir(path, 0700); *p = '/'; }
    return 1;
}

// Gives the size of the file. Copies it only when out holds all of it.
uint64_t prefs_read(const uint8_t *product, size_t product_len, uint8_t *out, size_t out_len) {
    char path[4096];
    if (!prefs_path(path, sizeof path, product, product_len)) return 0;
    FILE *f = fopen(path, "rb");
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
    FILE *f = fopen(temp, "wb");
    if (!f) return;
    int ok = fwrite(data, 1, len, f) == len;
    if (fclose(f) == 0 && ok) rename(temp, path);
}
#endif
