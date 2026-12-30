// Audio files of assets/Resources: stb_vorbis reads OGG Vorbis, and dr_libs reads WAV, AIFF, MP3 and FLAC.
#include <stdint.h>
#include <stdlib.h>
#include <string.h>

#define DR_WAV_IMPLEMENTATION
#define DR_WAV_NO_STDIO
#include "dr_wav.h"
#define DR_MP3_IMPLEMENTATION
#define DR_MP3_NO_STDIO
#define DR_MP3_FLOAT_OUTPUT
#include "dr_mp3.h"
#define DR_FLAC_IMPLEMENTATION
#define DR_FLAC_NO_STDIO
#include "dr_flac.h"
#define STB_VORBIS_NO_STDIO
#define STB_VORBIS_NO_PUSHDATA_API
#include "stb_vorbis.c"

#define LIMIT (1u << 26) // the samples of all channels

static float *held;
static size_t length;

static float *vorbis(const uint8_t *data, size_t n, uint32_t *channels, uint32_t *rate, uint64_t *frames) {
    stb_vorbis *file = n <= INT32_MAX ? stb_vorbis_open_memory(data, (int)n, NULL, NULL) : NULL;
    if (!file) return NULL;
    stb_vorbis_info info = stb_vorbis_get_info(file);
    uint64_t count = (uint64_t)stb_vorbis_stream_length_in_samples(file) * info.channels;
    float *out = count && count <= LIMIT ? malloc(count * sizeof *out) : NULL;
    if (out) *frames = stb_vorbis_get_samples_float_interleaved(file, info.channels, out, (int)count);
    *channels = info.channels;
    *rate = info.sample_rate;
    stb_vorbis_close(file);
    return out;
}

// Each frame of an MP3 file, the header frame of an encoder too, with no trim of the delay: Unity counts them all.
static float *mp3(const uint8_t *data, size_t n, uint32_t *channels, uint32_t *rate, uint64_t *frames) {
    drmp3dec decoder;
    drmp3dec_init(&decoder);
    float pcm[DRMP3_MAX_SAMPLES_PER_FRAME], *out = NULL;
    size_t count = 0, room = 0;
    while (n) {
        drmp3dec_frame_info info = {0};
        int got = drmp3dec_decode_frame(&decoder, data, n > INT32_MAX ? INT32_MAX : (int)n, pcm, &info);
        if (info.frame_bytes <= 0) break;
        data += info.frame_bytes;
        n -= info.frame_bytes;
        if (got <= 0 || (*channels && (uint32_t)info.channels != *channels)) continue;
        *channels = info.channels;
        *rate = info.sample_rate;
        size_t more = (size_t)got * info.channels;
        if (count + more > LIMIT) break;
        if (count + more > room) {
            room = (count + more) * 2;
            float *grown = realloc(out, room * sizeof *out);
            if (!grown) break;
            out = grown;
        }
        memcpy(out + count, pcm, more * sizeof *out);
        count += more;
    }
    if (count) *frames = count / *channels;
    return out;
}

// Decodes a file of at most 8 channels. Returns 1 and, in out, the channels, the sample rate and the samples of one
// channel. audio_take then gives the samples of all channels.
int32_t audio_open(const uint8_t *data, size_t n, uint32_t *out, size_t m) {
    uint32_t channels = 0, rate = 0;
    uint64_t frames = 0;
    float *samples;
    if (n < 4 || m < 3) return 0;
    if (!memcmp(data, "OggS", 4)) {
        samples = vorbis(data, n, &channels, &rate, &frames);
    } else if (!memcmp(data, "fLaC", 4)) {
        drflac_uint64 count = 0;
        samples = drflac_open_memory_and_read_pcm_frames_f32(data, n, &channels, &rate, &count, NULL);
        frames = count;
    } else if (!memcmp(data, "RIFF", 4) || !memcmp(data, "FORM", 4) || !memcmp(data, "RF64", 4)) {
        drwav_uint64 count = 0;
        samples = drwav_open_memory_and_read_pcm_frames_f32(data, n, &channels, &rate, &count, NULL);
        frames = count;
    } else {
        samples = mp3(data, n, &channels, &rate, &frames);
    }
    if (!samples || !frames || !rate || !channels || channels > 8 || frames > LIMIT / channels) {
        free(samples);
        return 0;
    }
    free(held);
    held = samples;
    length = frames * channels;
    out[0] = channels;
    out[1] = rate;
    out[2] = (uint32_t)frames;
    return 1;
}
void audio_take(float *samples, size_t m) {
    if (held) memcpy(samples, held, (m < length ? m : length) * sizeof *samples);
    free(held);
    held = NULL;
}
