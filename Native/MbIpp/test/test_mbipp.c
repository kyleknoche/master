/* Parity/correctness harness for MBIPP.
 *
 * For the waveform stats, this cross-checks the native mbipp implementation
 * against an INDEPENDENT reference re-implementation of AudioPatternAnalyzer.cs's
 * exact algorithm (same per-sample loop, same 0.001 threshold, same sign
 * tracking), written separately below rather than just calling mbipp twice.
 * For FFT/entropy, it uses known-answer cases with hand-derivable expected
 * values instead of a reference re-implementation.
 */
#include "mbipp.h"

#include <stdio.h>
#include <stdlib.h>
#include <math.h>
#include <string.h>

#ifndef M_PI
#define M_PI 3.14159265358979323846
#endif

static int g_failures = 0;
static int g_checks = 0;

static void checkFloat(const char* label, float actual, float expected, float tol) {
    g_checks++;
    float diff = fabsf(actual - expected);
    int isInfBoth = isinf(actual) && isinf(expected) && (signbit(actual) == signbit(expected));
    if (isInfBoth || diff <= tol) {
        printf("  PASS %-28s actual=%-14g expected=%-14g\n", label, (double)actual, (double)expected);
    } else {
        printf("  FAIL %-28s actual=%-14g expected=%-14g diff=%g (tol=%g)\n", label, (double)actual, (double)expected, (double)diff, (double)tol);
        g_failures++;
    }
}

static void checkDouble(const char* label, double actual, double expected, double tol) {
    g_checks++;
    double diff = fabs(actual - expected);
    if (diff <= tol) {
        printf("  PASS %-28s actual=%-14g expected=%-14g\n", label, actual, expected);
    } else {
        printf("  FAIL %-28s actual=%-14g expected=%-14g diff=%g (tol=%g)\n", label, actual, expected, diff, tol);
        g_failures++;
    }
}

static void checkStatus(const char* label, MbIppStatus actual, MbIppStatus expected) {
    g_checks++;
    if (actual == expected) {
        printf("  PASS %-28s status=%d\n", label, (int)actual);
    } else {
        printf("  FAIL %-28s status actual=%d expected=%d\n", label, (int)actual, (int)expected);
        g_failures++;
    }
}

/* Independent reference re-implementation of AudioPatternAnalyzer.Analyze's math
 * (peak/rms/rmsDb/silence/zero-crossing only - the fingerprint and format-support
 * check are irrelevant to numeric parity). */
typedef struct {
    double peak;
    double rms;
    double rmsDb;
    double silenceFraction;
    double zeroCrossingRate;
} ReferenceStats;

static ReferenceStats referenceAnalyze(const short* samples, int count, double silenceThreshold) {
    ReferenceStats r;
    double peak = 0.0;
    double squareSum = 0.0;
    long long silentCount = 0;
    long long zeroCrossings = 0;
    int previousSign = 0;

    for (int i = 0; i < count; i++) {
        short sample = samples[i];
        double normalized = sample / 32768.0;
        double absolute = fabs(normalized);
        int sign = sample > 0 ? 1 : (sample < 0 ? -1 : 0);

        if (absolute > peak) peak = absolute;
        if (absolute < silenceThreshold) silentCount++;
        if (previousSign != 0 && sign != 0 && sign != previousSign) zeroCrossings++;
        if (sign != 0) previousSign = sign;

        squareSum += normalized * normalized;
    }

    double rms = count == 0 ? 0.0 : sqrt(squareSum / (double)count);
    r.peak = peak;
    r.rms = rms;
    r.rmsDb = rms <= 0.0 ? -INFINITY : 20.0 * log10(rms);
    r.silenceFraction = count == 0 ? 0.0 : (double)silentCount / (double)count;
    r.zeroCrossingRate = count == 0 ? 0.0 : (double)zeroCrossings / (double)count;
    return r;
}

static void runWaveformCase(const char* name, const short* samples, int count) {
    printf("\n[waveform] %s (n=%d)\n", name, count);
    ReferenceStats ref = referenceAnalyze(samples, count, 0.001);

    MbIppWaveStats stats;
    MbIppStatus status = mbippsAnalyzeWaveform_16s(samples, count, 0.001f, &stats);
    checkStatus("status", status, mbIppStsNoErr);
    if (status != mbIppStsNoErr) return;

    /* float vs double reference: tolerance has to absorb float32 precision, not just algorithmic drift. */
    checkFloat("peak", stats.peak, (float)ref.peak, 1e-5f);
    checkFloat("rms", stats.rms, (float)ref.rms, 1e-5f);
    checkFloat("rmsDb", stats.rmsDb, (float)ref.rmsDb, 1e-3f);
    checkFloat("silenceFraction", stats.silenceFraction, (float)ref.silenceFraction, 1e-6f);
    checkFloat("zeroCrossingRate", stats.zeroCrossingRate, (float)ref.zeroCrossingRate, 1e-6f);

    /* Also check the standalone single-purpose primitives agree with the one-pass version. */
    float peak2, rms2, silence2, zcr2;
    mbippsMax_16s(samples, count, &peak2);
    mbippsRMS_16s(samples, count, &rms2);
    mbippsSilenceFraction_16s(samples, count, 0.001f, &silence2);
    mbippsZeroCrossingRate_16s(samples, count, &zcr2);
    checkFloat("Max_16s vs AnalyzeWaveform", peak2, stats.peak, 1e-6f);
    checkFloat("RMS_16s vs AnalyzeWaveform", rms2, stats.rms, 1e-6f);
    checkFloat("SilenceFraction vs AnalyzeWaveform", silence2, stats.silenceFraction, 1e-6f);
    checkFloat("ZeroCrossingRate vs AnalyzeWaveform", zcr2, stats.zeroCrossingRate, 1e-6f);
}

int main(void) {
    printf("MBIPP version: %s\n", mbippGetLibVersion());

    /* 1. Silence */
    {
        short samples[1024];
        memset(samples, 0, sizeof(samples));
        runWaveformCase("silence", samples, 1024);
    }

    /* 2. Impulse at true full-scale negative (-32768) - the exact case v0.1's
     *    clamped short peak would have gotten wrong. */
    {
        short samples[1024];
        memset(samples, 0, sizeof(samples));
        samples[500] = -32768;
        runWaveformCase("impulse full-scale negative", samples, 1024);
    }

    /* 2b. Impulse at max positive (32767) for comparison. */
    {
        short samples[1024];
        memset(samples, 0, sizeof(samples));
        samples[500] = 32767;
        runWaveformCase("impulse full-scale positive", samples, 1024);
    }

    /* 3. Constant amplitude (DC-like, nonzero, no zero crossings) */
    {
        short samples[2048];
        for (int i = 0; i < 2048; i++) samples[i] = 10000;
        runWaveformCase("constant amplitude", samples, 2048);
    }

    /* 4. Alternating polarity (crossings on almost every sample) */
    {
        short samples[2048];
        for (int i = 0; i < 2048; i++) samples[i] = (i % 2 == 0) ? 20000 : -20000;
        runWaveformCase("alternating polarity", samples, 2048);
    }

    /* 5. Clipped audio (sustained at max, simulating hard clipping) */
    {
        short samples[2048];
        for (int i = 0; i < 2048; i++) {
            double t = (double)i;
            double v = 40000.0 * sin(t * 0.05); /* deliberately over range pre-clip */
            if (v > 32767.0) v = 32767.0;
            if (v < -32768.0) v = -32768.0;
            samples[i] = (short)v;
        }
        runWaveformCase("clipped sine", samples, 2048);
    }

    /* 6. Seeded noise (simple deterministic LCG, reproducible across runs/platforms) */
    {
        short samples[4096];
        unsigned int state = 0x2468ace0u;
        for (int i = 0; i < 4096; i++) {
            state = state * 1664525u + 1013904223u;
            samples[i] = (short)((int)(state >> 16) - 32768);
        }
        runWaveformCase("seeded noise", samples, 4096);
    }

    /* 7. Very short buffer: single sample */
    {
        short samples[1] = { -12345 };
        runWaveformCase("single sample", samples, 1);
    }

    /* 8. Full-amplitude sine: known RMS = peak / sqrt(2) */
    {
        int n = 1024;
        short* samples = (short*)malloc(sizeof(short) * (size_t)n);
        for (int i = 0; i < n; i++) {
            double v = 32767.0 * sin(2.0 * M_PI * 32.0 * i / n);
            samples[i] = (short)lround(v);
        }
        printf("\n[waveform] full-amplitude sine (n=%d) - RMS should be close to peak/sqrt(2)\n", n);
        MbIppWaveStats stats;
        mbippsAnalyzeWaveform_16s(samples, n, 0.001f, &stats);
        checkFloat("rms ~= peak/sqrt(2)", stats.rms, stats.peak / sqrtf(2.0f), 0.01f);
        free(samples);
    }

    /* 9. FFT: invalid lengths must fail cleanly, not crash */
    {
        printf("\n[fft] invalid length handling\n");
        float src[16] = {0};
        float dst[64] = {0};
        checkStatus("len=100 (not power of two)", mbippsFFTFwd_R_32f(src, 100, dst), mbIppStsSizeErr);
        checkStatus("len=0", mbippsFFTFwd_R_32f(src, 0, dst), mbIppStsSizeErr);
        checkStatus("len=-4", mbippsFFTFwd_R_32f(src, -4, dst), mbIppStsSizeErr);
        checkStatus("null src", mbippsFFTFwd_R_32f(NULL, 16, dst), mbIppStsNullPtrErr);
    }

    /* 10. FFT + spectral centroid: bin-aligned 1000 Hz tone at 8000 Hz sample rate, N=1024 */
    {
        printf("\n[fft] known-tone spectral centroid\n");
        int n = 1024;
        float sampleRate = 8000.0f;
        float targetHz = 1000.0f; /* bin 128 of 1024 at 8000 Hz: exactly bin-aligned, no leakage */

        float* src = (float*)malloc(sizeof(float) * (size_t)n);
        float* complexOut = (float*)malloc(sizeof(float) * (size_t)n * 2);
        float* magnitude = (float*)malloc(sizeof(float) * (size_t)(n / 2 + 1));

        for (int i = 0; i < n; i++) {
            src[i] = (float)sin(2.0 * M_PI * targetHz * i / sampleRate);
        }

        MbIppStatus s1 = mbippsFFTFwd_R_32f(src, n, complexOut);
        checkStatus("fft status", s1, mbIppStsNoErr);
        MbIppStatus s2 = mbippsMagnitude_32fc(complexOut, n, magnitude);
        checkStatus("magnitude status", s2, mbIppStsNoErr);

        float centroid = 0.0f;
        MbIppStatus s3 = mbippsSpectralCentroid_32f(magnitude, n / 2 + 1, sampleRate, &centroid);
        checkStatus("centroid status", s3, mbIppStsNoErr);
        checkFloat("centroid ~= 1000 Hz (bin-aligned tone)", centroid, targetHz, 2.0f);

        /* Scale invariance: same tone at 1/10 amplitude should give (almost) the same centroid. */
        float* srcQuiet = (float*)malloc(sizeof(float) * (size_t)n);
        for (int i = 0; i < n; i++) srcQuiet[i] = src[i] * 0.1f;
        mbippsFFTFwd_R_32f(srcQuiet, n, complexOut);
        mbippsMagnitude_32fc(complexOut, n, magnitude);
        float centroidQuiet = 0.0f;
        mbippsSpectralCentroid_32f(magnitude, n / 2 + 1, sampleRate, &centroidQuiet);
        checkFloat("centroid scale-invariant (0.1x amplitude)", centroidQuiet, centroid, 2.0f);

        /* Silence: magnitude all zero -> centroid must be 0 Hz, not NaN/inf/error. */
        float* silent = (float*)calloc((size_t)n, sizeof(float));
        mbippsFFTFwd_R_32f(silent, n, complexOut);
        mbippsMagnitude_32fc(complexOut, n, magnitude);
        float centroidSilent = -1.0f;
        MbIppStatus s4 = mbippsSpectralCentroid_32f(magnitude, n / 2 + 1, sampleRate, &centroidSilent);
        checkStatus("silent centroid status", s4, mbIppStsNoErr);
        checkFloat("silent centroid == 0 Hz", centroidSilent, 0.0f, 1e-6f);

        /* Pure DC (constant nonzero signal): all energy in bin 0 -> centroid must be 0 Hz. */
        float* dc = (float*)malloc(sizeof(float) * (size_t)n);
        for (int i = 0; i < n; i++) dc[i] = 0.5f;
        mbippsFFTFwd_R_32f(dc, n, complexOut);
        mbippsMagnitude_32fc(complexOut, n, magnitude);
        float centroidDc = -1.0f;
        mbippsSpectralCentroid_32f(magnitude, n / 2 + 1, sampleRate, &centroidDc);
        checkFloat("pure DC centroid == 0 Hz", centroidDc, 0.0f, 1e-3f);

        free(src);
        free(srcQuiet);
        free(silent);
        free(dc);
        free(complexOut);
        free(magnitude);
    }

    /* 11. Entropy known-answer cases */
    {
        printf("\n[entropy] known-answer cases\n");

        unsigned char allSame[4096];
        memset(allSame, 0x42, sizeof(allSame));
        double e1;
        mbippsEntropy_8u(allSame, sizeof(allSame), &e1);
        checkDouble("all-identical-bytes entropy == 0", e1, 0.0, 1e-9);

        unsigned char uniform[256];
        for (int i = 0; i < 256; i++) uniform[i] = (unsigned char)i;
        double e2;
        mbippsEntropy_8u(uniform, sizeof(uniform), &e2);
        checkDouble("one-of-each-byte-value entropy == 8.0", e2, 8.0, 1e-9);

        unsigned char twoValue[1000];
        for (int i = 0; i < 1000; i++) twoValue[i] = (i % 2 == 0) ? 0 : 1;
        double e3;
        mbippsEntropy_8u(twoValue, sizeof(twoValue), &e3);
        checkDouble("50/50 two-value entropy == 1.0", e3, 1.0, 1e-9);

        /* repeat the uniform buffer 100x to get a much larger high-entropy region,
         * approximating the kind of "opaque/packed payload" region the Reason
         * interrogator looks for. */
        unsigned char big[25600];
        for (int i = 0; i < 100; i++) memcpy(big + i * 256, uniform, 256);
        double e4;
        mbippsEntropy_8u(big, sizeof(big), &e4);
        checkDouble("repeated-uniform-256 entropy == 8.0", e4, 8.0, 1e-9);
    }

    printf("\n%d checks, %d failures\n", g_checks, g_failures);
    return g_failures == 0 ? 0 : 1;
}
