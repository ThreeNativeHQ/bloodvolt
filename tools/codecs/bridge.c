// The C codecs of this engine. JPEG: Wuffs reads, because files come from outside, and stb_image_write writes.
// Block compression: stb_dxt.
#include <stdint.h>
#include <stdlib.h>
#include <string.h>

#define WUFFS_IMPLEMENTATION
#define WUFFS_CONFIG__STATIC_FUNCTIONS
#define WUFFS_CONFIG__MODULES
#define WUFFS_CONFIG__MODULE__BASE__CORE
#define WUFFS_CONFIG__MODULE__BASE__INTERFACES
#define WUFFS_CONFIG__MODULE__BASE__PIXCONV
#define WUFFS_CONFIG__MODULE__BASE__UTILITY
#define WUFFS_CONFIG__MODULE__JPEG
#include "wuffs-v0.4.c"

#define STB_IMAGE_WRITE_IMPLEMENTATION
#define STBI_WRITE_NO_STDIO
#define STBIW_ASSERT(x) ((void)0)
#include "stb_image_write.h"

#define STB_DXT_IMPLEMENTATION
#include "stb_dxt.h"

#define SIDE 16384u
#define PIXELS (1u << 26)

// Reads the header. Returns a decoder that is ready for the frame, or NULL.
static wuffs_jpeg__decoder *open_jpeg(wuffs_base__io_buffer *src, wuffs_base__image_config *config) {
    wuffs_jpeg__decoder *decoder = wuffs_jpeg__decoder__alloc();
    if (!decoder) return NULL;
    wuffs_base__status status = wuffs_jpeg__decoder__decode_image_config(decoder, config, src);
    uint32_t width = wuffs_base__pixel_config__width(&config->pixcfg);
    uint32_t height = wuffs_base__pixel_config__height(&config->pixcfg);
    if (!wuffs_base__status__is_ok(&status) || !width || !height || width > SIDE || height > SIDE || (uint64_t)width * height > PIXELS) {
        free(decoder);
        return NULL;
    }
    return decoder;
}
int32_t jpeg_read_size(const uint8_t *data, size_t n, uint32_t *out, size_t m) {
    wuffs_base__io_buffer src = wuffs_base__ptr_u8__reader((uint8_t *)data, n, true);
    wuffs_base__image_config config = {0};
    wuffs_jpeg__decoder *decoder = open_jpeg(&src, &config);
    if (!decoder || m < 2) { free(decoder); return 0; }
    out[0] = wuffs_base__pixel_config__width(&config.pixcfg);
    out[1] = wuffs_base__pixel_config__height(&config.pixcfg);
    free(decoder);
    return 1;
}
int32_t jpeg_read(const uint8_t *data, size_t n, uint8_t *pixels, size_t m) {
    wuffs_base__io_buffer src = wuffs_base__ptr_u8__reader((uint8_t *)data, n, true);
    wuffs_base__image_config config = {0};
    wuffs_jpeg__decoder *decoder = open_jpeg(&src, &config);
    if (!decoder) return 0;
    uint32_t width = wuffs_base__pixel_config__width(&config.pixcfg);
    uint32_t height = wuffs_base__pixel_config__height(&config.pixcfg);
    wuffs_base__pixel_config__set(&config.pixcfg, WUFFS_BASE__PIXEL_FORMAT__RGBA_NONPREMUL, WUFFS_BASE__PIXEL_SUBSAMPLING__NONE, width, height);
    wuffs_base__pixel_buffer buffer = {0};
    wuffs_base__status status = wuffs_base__pixel_buffer__set_from_slice(&buffer, &config.pixcfg, wuffs_base__make_slice_u8(pixels, m));
    uint64_t length = wuffs_jpeg__decoder__workbuf_len(decoder).max_incl;
    // A progressive file keeps its coefficients here: at most 6 bytes a pixel and a margin for the blocks.
    uint8_t *work = length <= (uint64_t)PIXELS * 8 ? malloc(length ? length : 1) : NULL;
    if (wuffs_base__status__is_ok(&status) && work) {
        status = wuffs_jpeg__decoder__decode_frame(decoder, &buffer, &src, WUFFS_BASE__PIXEL_BLEND__SRC, wuffs_base__make_slice_u8(work, length), NULL);
    }
    int ok = work && wuffs_base__status__is_ok(&status);
    free(work);
    free(decoder);
    return ok;
}

typedef struct { uint8_t *out; uint64_t room, length; } Sink;
static void append(void *context, void *data, int size) {
    Sink *sink = context;
    if (sink->length + size <= sink->room) memcpy(sink->out + sink->length, data, size);
    sink->length += size;
}
uint64_t jpeg_write(const uint8_t *pixels, size_t n, int32_t width, int32_t height, int32_t channels, int32_t quality, uint8_t *out, size_t m) {
    if (width <= 0 || height <= 0 || width > 65535 || height > 65535 || n < (uint64_t)width * height * channels) return 0;
    Sink sink = {out, m, 0};
    stbi_flip_vertically_on_write(1);
    return stbi_write_jpg_to_func(append, &sink, width, height, channels, pixels, quality) ? sink.length : 0;
}

// One level of RGBA texels as 4x4 blocks. kind is 1 for DXT1, 5 for DXT5, 4 for BC4 and 2 for BC5 (two channels).
void bc_write(const uint8_t *rgba, size_t n, int32_t width, int32_t height, int32_t kind, int32_t high, uint8_t *out, size_t m) {
    size_t step = kind == 1 || kind == 4 ? 8 : 16;
    if (width <= 0 || height <= 0 || n < (size_t)width * height * 4 || m < (size_t)((width + 3) / 4) * ((height + 3) / 4) * step) return;
    int mode = high ? STB_DXT_HIGHQUAL : STB_DXT_NORMAL;
    for (int y = 0; y < height; y += 4) {
        for (int x = 0; x < width; x += 4, out += step) {
            uint8_t block[64], one[32];
            // A level smaller than a block repeats its last texels.
            for (int i = 0; i < 16; i++) {
                int column = x + i % 4 < width ? x + i % 4 : width - 1;
                int row = y + i / 4 < height ? y + i / 4 : height - 1;
                memcpy(block + i * 4, rgba + ((size_t)row * width + column) * 4, 4);
            }
            if (kind == 4) {
                for (int i = 0; i < 16; i++) one[i] = block[i * 4];
                stb_compress_bc4_block(out, one);
            } else if (kind == 2) {
                for (int i = 0; i < 16; i++) { one[i * 2] = block[i * 4]; one[i * 2 + 1] = block[i * 4 + 1]; }
                stb_compress_bc5_block(out, one);
            } else {
                stb_compress_dxt_block(out, block, kind == 5, mode);
            }
        }
    }
}
