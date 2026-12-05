/*
 * MBDSP - context lifetime, window generation, and the fixed-N real FFT.
 * Conventions are specified in include/mbdsp.h; this file implements them and
 * nothing else. See tools/gen_golden.py for the independent oracle.
 */

#include "mbdsp_internal.h"

#include <math.h>
#include <stdlib.h>
#include <stddef.h>

#ifndef M_PI
#define M_PI 3.14159265358979323846
#endif

const char* mbdspVersion(void) {
    return "MBDSP 0.1.0 (fixed-N=2048 real FFT, periodic Hann, 11 kHz decimation kernel)";
}

/* ------------------------------------------------------------------ window */

void mbdspHannPeriodic(float* w, int n) {
    if (w == NULL || n <= 0) return;
    /* Periodic (fftbins) Hann: denominator n, NOT n-1. w[0] is exactly 0. */
    for (int i = 0; i < n; i++) {
        w[i] = (float)(0.5 - 0.5 * cos(2.0 * M_PI * (double)i / (double)n));
    }
}

/* --------------------------------------------------------- anti-alias FIR */

/* sinc(x) = sin(pi x)/(pi x), sinc(0) = 1. Computed in double. */
static double sincPi(double x) {
    if (x == 0.0) return 1.0;
    const double px = M_PI * x;
    return sin(px) / px;
}

/*
 * Hamming-windowed sinc lowpass, normalized to unity DC gain.
 * Must match gen_golden.py's design_fir() bit for bit in intent; the committed
 * golden vector for the coefficients is what actually proves it does.
 */
static void buildFir(float* h, int taps, int factor) {
    const int    c  = (taps - 1) / 2;
    const double fc = 0.45 / (double)factor;
    double sum = 0.0;

    for (int i = 0; i < taps; i++) {
        const double ham = 0.54 - 0.46 * cos(2.0 * M_PI * (double)i / (double)(taps - 1));
        const double v   = 2.0 * fc * sincPi(2.0 * fc * (double)(i - c)) * ham;
        h[i] = (float)v;
        sum += v;
    }
    /* Normalize in double, then store; guarantees sum(h) == 1 to float precision. */
    for (int i = 0; i < taps; i++) {
        h[i] = (float)((double)h[i] / sum);
    }
}

/* ------------------------------------------------------- context lifetime */

static int bitReverse(int value, int bits) {
    int r = 0;
    for (int i = 0; i < bits; i++) {
        r = (r << 1) | ((value >> i) & 1);
    }
    return r;
}

void mbdspDestroy(MbDspContext* ctx) {
    if (ctx == NULL) return;
    free(ctx->fir);
    free(ctx->window);
    free(ctx->twRe);
    free(ctx->twIm);
    free(ctx->utwRe);
    free(ctx->utwIm);
    free(ctx->brev);
    free(ctx->zRe);
    free(ctx->zIm);
    free(ctx->frame);
    free(ctx->binRe);
    free(ctx->binIm);
    free(ctx);
}

MbDspStatus mbdspCreate(int decimFactor, MbDspContext** out) {
    if (out == NULL) return mbDspNullPtr;
    *out = NULL;
    if (decimFactor < 1) return mbDspBadArg;

    MbDspContext* ctx = (MbDspContext*)calloc(1, sizeof(MbDspContext));
    if (ctx == NULL) return mbDspNoMem;

    ctx->decimFactor = decimFactor;
    ctx->firTaps     = 32 * decimFactor + 1;   /* odd -> Type I linear phase */
    ctx->firCenter   = (ctx->firTaps - 1) / 2;

    ctx->fir    = (float*)malloc(sizeof(float) * (size_t)ctx->firTaps);
    ctx->window = (float*)malloc(sizeof(float) * (size_t)MBDSP_FFT_SIZE);
    ctx->twRe   = (float*)malloc(sizeof(float) * (size_t)(MBDSP_HALF / 2));
    ctx->twIm   = (float*)malloc(sizeof(float) * (size_t)(MBDSP_HALF / 2));
    ctx->utwRe  = (float*)malloc(sizeof(float) * (size_t)MBDSP_HALF);
    ctx->utwIm  = (float*)malloc(sizeof(float) * (size_t)MBDSP_HALF);
    ctx->brev   = (int*)  malloc(sizeof(int)   * (size_t)MBDSP_HALF);
    ctx->zRe    = (float*)malloc(sizeof(float) * (size_t)MBDSP_HALF);
    ctx->zIm    = (float*)malloc(sizeof(float) * (size_t)MBDSP_HALF);
    ctx->frame  = (float*)malloc(sizeof(float) * (size_t)MBDSP_FFT_SIZE);
    ctx->binRe  = (float*)malloc(sizeof(float) * (size_t)MBDSP_BINS);
    ctx->binIm  = (float*)malloc(sizeof(float) * (size_t)MBDSP_BINS);

    if (ctx->fir == NULL || ctx->window == NULL || ctx->twRe == NULL ||
        ctx->twIm == NULL || ctx->utwRe == NULL || ctx->utwIm == NULL ||
        ctx->brev == NULL || ctx->zRe == NULL || ctx->zIm == NULL ||
        ctx->frame == NULL || ctx->binRe == NULL || ctx->binIm == NULL) {
        mbdspDestroy(ctx);
        return mbDspNoMem;
    }

    buildFir(ctx->fir, ctx->firTaps, decimFactor);
    mbdspHannPeriodic(ctx->window, MBDSP_FFT_SIZE);

    /*
     * Twiddles come from a table, evaluated independently in double. The
     * previous FFT in this repo advanced its twiddle by repeated complex
     * multiplication in float, which accumulates error across the inner loop;
     * measured at 1.7e-6 relative to peak, about 14x float eps. A table costs
     * 4 KB and removes that error source entirely.
     */
    for (int k = 0; k < MBDSP_HALF / 2; k++) {
        const double a = -2.0 * M_PI * (double)k / (double)MBDSP_HALF;
        ctx->twRe[k] = (float)cos(a);
        ctx->twIm[k] = (float)sin(a);
    }
    for (int k = 0; k < MBDSP_HALF; k++) {
        const double a = -2.0 * M_PI * (double)k / (double)MBDSP_FFT_SIZE;
        ctx->utwRe[k] = (float)cos(a);
        ctx->utwIm[k] = (float)sin(a);
    }

    int bits = 0;
    while ((1 << bits) < MBDSP_HALF) bits++;
    for (int i = 0; i < MBDSP_HALF; i++) {
        ctx->brev[i] = bitReverse(i, bits);
    }

    *out = ctx;
    return mbDspOk;
}

const float* mbdspWindowCoeffs(const MbDspContext* ctx) {
    return ctx == NULL ? NULL : ctx->window;
}

const float* mbdspFirCoeffs(const MbDspContext* ctx, int* taps) {
    if (ctx == NULL) return NULL;
    if (taps != NULL) *taps = ctx->firTaps;
    return ctx->fir;
}

/* ------------------------------------------------------------------- FFT */

/*
 * In-place complex FFT of length MBDSP_HALF over split real/imaginary arrays.
 * Split (SoA) rather than interleaved so the butterfly inner loop is a pair of
 * unit-stride float streams, which both GCC and MSVC vectorize without help.
 */
static void fftComplexHalf(const MbDspContext* ctx,
                           float* restrict re, float* restrict im) {
    const int   M  = MBDSP_HALF;
    const int*  br = ctx->brev;

    for (int i = 0; i < M; i++) {
        const int j = br[i];
        if (i < j) {
            const float tr = re[i]; re[i] = re[j]; re[j] = tr;
            const float ti = im[i]; im[i] = im[j]; im[j] = ti;
        }
    }

    for (int len = 2, stride = M / 2; len <= M; len <<= 1, stride >>= 1) {
        const int half = len >> 1;
        for (int base = 0; base < M; base += len) {
            for (int k = 0; k < half; k++) {
                const float wr = ctx->twRe[k * stride];
                const float wi = ctx->twIm[k * stride];
                const int   a  = base + k;
                const int   b  = a + half;
                const float xr = re[b];
                const float xi = im[b];
                const float vr = xr * wr - xi * wi;
                const float vi = xr * wi + xi * wr;
                re[b] = re[a] - vr;
                im[b] = im[a] - vi;
                re[a] = re[a] + vr;
                im[a] = im[a] + vi;
            }
        }
    }
}

MbDspStatus mbdspRealFFT(MbDspContext* ctx, const float* in,
                         float* outRe, float* outIm) {
    if (ctx == NULL || in == NULL || outRe == NULL || outIm == NULL) {
        return mbDspNullPtr;
    }

    const int M = MBDSP_HALF;
    float* restrict zr = ctx->zRe;
    float* restrict zi = ctx->zIm;

    /* Pack N reals into M complex: z[n] = x[2n] + i*x[2n+1]. */
    for (int n = 0; n < M; n++) {
        zr[n] = in[2 * n];
        zi[n] = in[2 * n + 1];
    }

    fftComplexHalf(ctx, zr, zi);

    /*
     * Untangle. With E = FFT(even samples), O = FFT(odd samples):
     *     Z[k]              = E[k] + i*O[k]
     *     conj(Z[M-k])      = E[k] - i*O[k]      (E, O conjugate-symmetric)
     * therefore
     *     E[k] = (Z[k] + conj(Z[M-k])) / 2
     *     O[k] = (Z[k] - conj(Z[M-k])) / (2i)
     *     X[k] = E[k] + exp(-2*pi*i*k/N) * O[k]
     * Z[0] is special: E[0] and O[0] are both real, packed as its re and im.
     */
    outRe[0] = zr[0] + zi[0];
    outIm[0] = 0.0f;
    outRe[M] = zr[0] - zi[0];
    outIm[M] = 0.0f;

    for (int k = 1; k < M; k++) {
        const int   mk = M - k;
        const float pr = zr[k],  pi = zi[k];
        const float qr = zr[mk], qi = zi[mk];

        const float ar = 0.5f * (pr + qr);      /* E[k] */
        const float ai = 0.5f * (pi - qi);

        const float dr = pr - qr;               /* Z[k] - conj(Z[M-k]) */
        const float di = pi + qi;
        const float bR =  0.5f * di;            /* O[k] = d * (-i/2)   */
        const float bI = -0.5f * dr;

        const float wr = ctx->utwRe[k];
        const float wi = ctx->utwIm[k];

        outRe[k] = ar + (bR * wr - bI * wi);
        outIm[k] = ai + (bR * wi + bI * wr);
    }

    return mbDspOk;
}

MbDspStatus mbdspWindowedFFT(MbDspContext* ctx, const float* in,
                             float* outRe, float* outIm) {
    if (ctx == NULL || in == NULL || outRe == NULL || outIm == NULL) {
        return mbDspNullPtr;
    }

    const float* restrict w = ctx->window;
    float* restrict f = ctx->frame;
    for (int i = 0; i < MBDSP_FFT_SIZE; i++) {
        f[i] = in[i] * w[i];
    }

    return mbdspRealFFT(ctx, f, outRe, outIm);
}
