/*
 * Runs the whole MBDSP pipeline over a real WAV file and dumps every
 * intermediate as raw float32, so verify_real.py can compare each stage
 * against a live SciPy oracle over the ENTIRE file rather than over the
 * committed slice.
 *
 * Usage: mbdsp_dump <input.wav> <output-dir>
 * Writes: mono.f32, decim.f32, stft.f32, meta.txt
 */

#include "mbdsp.h"

#include <stdio.h>
#include <stdlib.h>
#include <string.h>

typedef struct {
    int    channels;
    int    sampleRate;
    int    bitsPerSample;
    long   dataOffset;
    long   dataBytes;
} WavInfo;

static unsigned int rd32(const unsigned char* p) {
    return (unsigned int)p[0] | ((unsigned int)p[1] << 8) |
           ((unsigned int)p[2] << 16) | ((unsigned int)p[3] << 24);
}
static unsigned int rd16(const unsigned char* p) {
    return (unsigned int)p[0] | ((unsigned int)p[1] << 8);
}

/* Minimal RIFF walk: finds 'fmt ' and 'data' without assuming a fixed header. */
static int readWavInfo(FILE* f, WavInfo* info) {
    unsigned char hdr[12];
    if (fread(hdr, 1, 12, f) != 12) return 0;
    if (memcmp(hdr, "RIFF", 4) != 0 || memcmp(hdr + 8, "WAVE", 4) != 0) return 0;

    int haveFmt = 0, haveData = 0;
    for (;;) {
        unsigned char ch[8];
        if (fread(ch, 1, 8, f) != 8) break;
        const unsigned int size = rd32(ch + 4);
        const long here = ftell(f);

        if (memcmp(ch, "fmt ", 4) == 0 && size >= 16) {
            unsigned char fmt[16];
            if (fread(fmt, 1, 16, f) != 16) return 0;
            info->channels      = (int)rd16(fmt + 2);
            info->sampleRate    = (int)rd32(fmt + 4);
            info->bitsPerSample = (int)rd16(fmt + 14);
            haveFmt = 1;
        } else if (memcmp(ch, "data", 4) == 0) {
            info->dataOffset = here;
            info->dataBytes  = (long)size;
            haveData = 1;
        }
        if (fseek(f, here + (long)size + ((long)size & 1), SEEK_SET) != 0) break;
        if (haveFmt && haveData) break;
    }
    return haveFmt && haveData;
}

static int dumpF32(const char* dir, const char* name, const float* v, size_t n) {
    char path[1024];
    snprintf(path, sizeof(path), "%s/%s", dir, name);
    FILE* f = fopen(path, "wb");
    if (f == NULL) { fprintf(stderr, "cannot write %s\n", path); return 0; }
    const size_t w = fwrite(v, sizeof(float), n, f);
    fclose(f);
    if (w != n) { fprintf(stderr, "short write to %s\n", path); return 0; }
    printf("  wrote %-12s %zu float32\n", name, n);
    return 1;
}

int main(int argc, char** argv) {
    if (argc < 3) {
        fprintf(stderr, "usage: %s <input.wav> <output-dir>\n", argv[0]);
        return 2;
    }
    const char* wavPath = argv[1];
    const char* outDir  = argv[2];

    FILE* f = fopen(wavPath, "rb");
    if (f == NULL) { fprintf(stderr, "cannot open %s\n", wavPath); return 2; }

    WavInfo info;
    memset(&info, 0, sizeof(info));
    if (!readWavInfo(f, &info)) {
        fprintf(stderr, "%s: not a readable RIFF/WAVE file\n", wavPath);
        fclose(f); return 2;
    }
    if (info.bitsPerSample != 16) {
        fprintf(stderr, "%s: only 16-bit PCM supported, got %d-bit\n",
                wavPath, info.bitsPerSample);
        fclose(f); return 2;
    }

    const int frames = (int)(info.dataBytes / (2 * info.channels));
    printf("%s\n", mbdspVersion());
    printf("input: %s\n  %d ch, %d Hz, %d-bit, %d frames (%.1f s)\n",
           wavPath, info.channels, info.sampleRate, info.bitsPerSample,
           frames, (double)frames / info.sampleRate);

    /* Decimation factor chosen to land nearest the target rate. */
    int factor = (int)((double)info.sampleRate / (double)MBDSP_TARGET_RATE + 0.5);
    if (factor < 1) factor = 1;
    printf("  decimation factor %d -> %.2f Hz\n",
           factor, (double)info.sampleRate / factor);

    short* pcm  = (short*)malloc(sizeof(short) * (size_t)frames * info.channels);
    float* mono = (float*)malloc(sizeof(float) * (size_t)frames);
    if (pcm == NULL || mono == NULL) { fprintf(stderr, "out of memory\n"); return 2; }

    fseek(f, info.dataOffset, SEEK_SET);
    if (fread(pcm, sizeof(short), (size_t)frames * info.channels, f)
        != (size_t)frames * (size_t)info.channels) {
        fprintf(stderr, "short read of PCM data\n"); fclose(f); return 2;
    }
    fclose(f);

    MbDspContext* ctx = NULL;
    if (mbdspCreate(factor, &ctx) != mbDspOk) {
        fprintf(stderr, "mbdspCreate failed\n"); return 2;
    }

    if (mbdspDownmix16(pcm, frames, info.channels, mono) != mbDspOk) {
        fprintf(stderr, "downmix failed\n"); return 2;
    }

    const int decLen = mbdspDecimatedLength(frames, factor);
    float* dec = (float*)malloc(sizeof(float) * (size_t)decLen);
    if (dec == NULL) { fprintf(stderr, "out of memory\n"); return 2; }
    if (mbdspDecimate(ctx, mono, frames, dec) != mbDspOk) {
        fprintf(stderr, "decimate failed\n"); return 2;
    }

    const int nFrames = mbdspFrameCount(decLen);
    float* mags = (float*)malloc(sizeof(float) * (size_t)nFrames * MBDSP_BINS);
    if (mags == NULL) { fprintf(stderr, "out of memory\n"); return 2; }
    int got = 0;
    if (mbdspSTFT(ctx, dec, decLen, mags, &got) != mbDspOk) {
        fprintf(stderr, "stft failed\n"); return 2;
    }
    printf("  mono %d -> decim %d -> %d STFT frames x %d bins\n",
           frames, decLen, got, MBDSP_BINS);

    if (!dumpF32(outDir, "mono.f32",  mono, (size_t)frames)) return 2;
    if (!dumpF32(outDir, "decim.f32", dec,  (size_t)decLen)) return 2;
    if (!dumpF32(outDir, "stft.f32",  mags, (size_t)got * MBDSP_BINS)) return 2;

    {
        char path[1024];
        snprintf(path, sizeof(path), "%s/meta.txt", outDir);
        FILE* m = fopen(path, "w");
        if (m != NULL) {
            fprintf(m, "source %s\n", wavPath);
            fprintf(m, "channels %d\n", info.channels);
            fprintf(m, "sampleRate %d\n", info.sampleRate);
            fprintf(m, "frames %d\n", frames);
            fprintf(m, "decimFactor %d\n", factor);
            fprintf(m, "decimLen %d\n", decLen);
            fprintf(m, "stftFrames %d\n", got);
            fprintf(m, "bins %d\n", MBDSP_BINS);
            fprintf(m, "fftSize %d\n", MBDSP_FFT_SIZE);
            fprintf(m, "hop %d\n", MBDSP_HOP);
            fclose(m);
            printf("  wrote meta.txt\n");
        }
    }

    free(pcm); free(mono); free(dec); free(mags);
    mbdspDestroy(ctx);
    return 0;
}
