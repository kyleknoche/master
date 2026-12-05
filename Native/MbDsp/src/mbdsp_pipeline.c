/*
 * MBDSP - downmix, decimation and the STFT frame driver.
 * Conventions are specified in include/mbdsp.h.
 */

#include "mbdsp_internal.h"

#include <math.h>
#include <stddef.h>

/* --------------------------------------------------------------- downmix */

MbDspStatus mbdspDownmix16(const short* interleaved, int frameCount,
                           int channels, float* mono) {
    if (interleaved == NULL || mono == NULL) return mbDspNullPtr;
    if (channels < 1) return mbDspBadArg;
    if (frameCount < 0) return mbDspSize;

    const float inv = 1.0f / 32768.0f;

    if (channels == 1) {
        for (int i = 0; i < frameCount; i++) {
            mono[i] = (float)interleaved[i] * inv;
        }
        return mbDspOk;
    }

    if (channels == 2) {
        /* Specialized: stereo is the overwhelmingly common case and this form
         * vectorizes cleanly. Mean, not sum - see the convention note. */
        const float half = 0.5f * inv;
        for (int i = 0; i < frameCount; i++) {
            mono[i] = ((float)interleaved[2 * i] + (float)interleaved[2 * i + 1]) * half;
        }
        return mbDspOk;
    }

    {
        const float scale = inv / (float)channels;
        for (int i = 0; i < frameCount; i++) {
            float acc = 0.0f;
            for (int c = 0; c < channels; c++) {
                acc += (float)interleaved[i * channels + c];
            }
            mono[i] = acc * scale;
        }
    }
    return mbDspOk;
}

/* ------------------------------------------------------------ decimation */

int mbdspDecimatedLength(int inLen, int factor) {
    if (inLen <= 0 || factor < 1) return 0;
    return (inLen + factor - 1) / factor;   /* ceil */
}

MbDspStatus mbdspDecimate(const MbDspContext* ctx, const float* in,
                          int inLen, float* out) {
    if (ctx == NULL || in == NULL || out == NULL) return mbDspNullPtr;
    if (inLen < 0) return mbDspSize;

    const int M       = ctx->decimFactor;
    const int taps    = ctx->firTaps;
    const int c       = ctx->firCenter;
    const float* restrict h = ctx->fir;
    const int outLen  = mbdspDecimatedLength(inLen, M);

    /*
     * out[t] = sum_j h[j] * x[t*M + c - j], with x zero outside [0, inLen).
     * That is zero-padded 'same'-mode convolution sampled at stride M; the
     * constant group delay c is removed so out[t] lines up in time with the
     * input sample at t*M.
     */
    for (int t = 0; t < outLen; t++) {
        const int centre = t * M + c;
        float acc = 0.0f;

        /* j must satisfy 0 <= centre-j < inLen  and  0 <= j < taps */
        int jLo = centre - (inLen - 1);
        if (jLo < 0) jLo = 0;
        int jHi = centre;
        if (jHi > taps - 1) jHi = taps - 1;

        for (int j = jLo; j <= jHi; j++) {
            acc += h[j] * in[centre - j];
        }
        out[t] = acc;
    }

    return mbDspOk;
}

/* ------------------------------------------------------------------ STFT */

int mbdspFrameCount(int len) {
    if (len < MBDSP_FFT_SIZE) return 0;
    return 1 + (len - MBDSP_FFT_SIZE) / MBDSP_HOP;
}

MbDspStatus mbdspSTFT(MbDspContext* ctx, const float* mono, int len,
                      float* magOut, int* frameCount) {
    if (ctx == NULL || mono == NULL || magOut == NULL) return mbDspNullPtr;
    if (len < 0) return mbDspSize;

    const int frames = mbdspFrameCount(len);
    if (frameCount != NULL) *frameCount = frames;
    if (frames == 0) return mbDspOk;

    /*
     * Re-uses the context's scratch for every frame: no allocation in this
     * loop, which is the whole point of holding a context at all. The real
     * and imaginary bins land in the caller's magnitude row briefly and are
     * collapsed in place, so no per-frame side buffer is needed either.
     */
    for (int t = 0; t < frames; t++) {
        const float* src = mono + (size_t)t * MBDSP_HOP;
        float* row = magOut + (size_t)t * MBDSP_BINS;

        const float* restrict w = ctx->window;
        float* restrict f = ctx->frame;
        for (int i = 0; i < MBDSP_FFT_SIZE; i++) {
            f[i] = src[i] * w[i];
        }

        float* restrict re = ctx->binRe;
        float* restrict im = ctx->binIm;
        const MbDspStatus st = mbdspRealFFT(ctx, f, re, im);
        if (st != mbDspOk) return st;

        for (int k = 0; k < MBDSP_BINS; k++) {
            row[k] = sqrtf(re[k] * re[k] + im[k] * im[k]);
        }
    }

    return mbDspOk;
}
