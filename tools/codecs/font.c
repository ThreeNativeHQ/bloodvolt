// Fonts: stb_truetype reads the metrics and draws the glyphs of a TrueType font. Only fonts that ship with the app
// reach this code, so the safety checks that stb_truetype leaves out are not turned on.
#include <stdint.h>
#include <stdlib.h>
#include <string.h>

#define STB_TRUETYPE_IMPLEMENTATION
#define STBTT_STATIC
#define STBTT_NO_MALLOC
#include "stb_truetype.h"

static stbtt_fontinfo held_font;
static const uint8_t *held_data;
static size_t held_size;
static int held_ok;
static uint32_t held_head;

// A checksum of the head table: a new font can take the address of a destroyed one.
static uint32_t head_hash(const uint8_t *data, size_t n, int head) {
    if (head < 0 || (size_t)head + 54 > n) return 0;
    uint32_t h = 2166136261u;
    for (int i = 0; i < 54; i++) { h ^= data[head + i]; h *= 16777619u; }
    return h;
}

static int use_font(const uint8_t *data, size_t n) {
    if (data == held_data && n == held_size && held_ok && head_hash(data, n, held_font.head) == held_head) return 1;
    held_data = data;
    held_size = n;
    held_head = 0;
    int offset = stbtt_GetFontOffsetForIndex(data, 0);
    if (offset < 0) { held_ok = 0; return 0; }
    held_ok = stbtt_InitFont(&held_font, data, offset);
    if (held_ok) held_head = head_hash(data, n, held_font.head);
    return held_ok;
}

// The units per em of the head table.
static int units_per_em(stbtt_fontinfo *font) {
    const uint8_t *head = font->data + font->head + 18;
    return (head[0] << 8) | head[1];
}

// 1 when the data is a font.
int32_t font_open(const uint8_t *data, size_t n) {
    if (!use_font(data, n)) return 0;
    return 1;
}

// The number of glyphs and the units per em of the font, and the ascent, descent and line gap as fractions of the em.
int32_t font_shape(const uint8_t *data, size_t n, int32_t *out, size_t m) {
    stbtt_fontinfo *font = &held_font;
    if (!use_font(data, n) || m < 5) return 0;
    out[0] = font->numGlyphs;
    int units = units_per_em(font);
    out[1] = units ? units : 1000;
    int ascent = 0, descent = 0, gap = 0;
    stbtt_GetFontVMetrics(font, &ascent, &descent, &gap);
    out[2] = ascent;
    out[3] = descent;
    out[4] = gap;
    return 1;
}

// The glyph index of a code point.
int32_t font_glyph(const uint8_t *data, size_t n, int32_t code) {
    if (!use_font(data, n)) return 0;
    return (int32_t)stbtt_FindGlyphIndex(&held_font, code);
}

// The advances and bearings of a glyph at a pixel height, in 26.6 fixed point: advance, left side bearing, kerning
// from the previous glyph.
int32_t font_metrics(const uint8_t *data, size_t n, int32_t glyph, int32_t previous, float height, int32_t *out, size_t m) {
    stbtt_fontinfo *font = &held_font;
    if (!use_font(data, n) || m < 3) return 0;
    float scale = stbtt_ScaleForMappingEmToPixels(font, height);
    int advance = 0, bearing = 0;
    stbtt_GetGlyphHMetrics(font, glyph, &advance, &bearing);
    int kern = 0;
    if (previous >= 0) kern = stbtt_GetGlyphKernAdvance(font, previous, glyph);
    out[0] = (int32_t)(advance * scale * 64.0f);
    out[1] = (int32_t)(bearing * scale * 64.0f);
    out[2] = (int32_t)(kern * scale * 64.0f);
    return 1;
}

// Rasterizes the glyph at a pixel height, moved right by a part of a pixel, into a coverage bitmap. out: width, height, x offset, y offset from the
// baseline (up), the advance in 26.6, and the size in bytes that the bitmap takes. 1 when it was drawn.
int32_t font_render(const uint8_t *data, size_t n, int32_t glyph, float height, float shift, uint8_t *pixels, size_t bytes, int32_t *out, size_t m) {
    stbtt_fontinfo *font = &held_font;
    if (!use_font(data, n) || m < 6) return 0;
    float scale = stbtt_ScaleForMappingEmToPixels(font, height);
    int x0 = 0, y0 = 0, x1 = 0, y1 = 0;
    stbtt_GetGlyphBitmapBoxSubpixel(font, glyph, scale, scale, shift, 0, &x0, &y0, &x1, &y1);
    int width = x1 - x0, rows = y1 - y0;
    int advance = 0, bearing = 0;
    stbtt_GetGlyphHMetrics(font, glyph, &advance, &bearing);
    out[0] = width;
    out[1] = rows;
    out[2] = x0;
    out[3] = -y1;
    out[4] = (int32_t)(advance * scale * 64.0f);
    out[5] = width * rows;
    if (width <= 0 || rows <= 0) return 1;
    if ((size_t)width * rows > bytes) return 0;
    stbtt_MakeGlyphBitmapSubpixel(font, pixels, width, rows, width, scale, scale, shift, 0, glyph);
    return 1;
}
