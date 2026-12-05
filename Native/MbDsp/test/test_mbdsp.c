/*
 * MBDSP verification against committed golden vectors.
 *
 * Every comparison below states, in its own output:
 *   - the reference operation the oracle performed;
 *   - the normalization / FFT / window convention it assumes;
 *   - the numerical tolerance and WHY that value;
 *   - the measured maximum absolute and relative error.
 *
 * A tolerance breach fails loudly - the worst offending index is printed with
 * both values, and the process exits non-zero.
 *
 * Usage: test_mbdsp [path/to/test/golden]
 */

#include "mbdsp.h"

#include <math.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

#define MAX_VEC 262144

static int g_pass = 0;
static int g_fail = 0;
static const char* g_dir = "test/golden";

/* ------------------------------------------------------- vector loading */

typedef struct {
    double* v;
    int     n;
    char    op[512];
    char    conv[512];
} Vec;

static void chomp(char* s) {
    size_t n = strlen(s);
    while (n > 0 && (s[n - 1] == '\n' || s[n - 1] == '\r')) s[--n] = '\0';
}

static Vec loadVec(const char* name) {
    char path[1024];
    snprintf(path, sizeof(path), "%s/%s.txt", g_dir, name);
    FILE* f = fopen(path, "r");
    if (f == NULL) {
        fprintf(stderr, "FATAL: cannot open golden vector %s\n", path);
        exit(2);
    }

    Vec vec;
    vec.v = (double*)malloc(sizeof(double) * MAX_VEC);
    vec.n = 0;
    vec.op[0] = '\0';
    vec.conv[0] = '\0';
    if (vec.v == NULL) { fprintf(stderr, "FATAL: out of memory\n"); exit(2); }

    char line[4096];
    while (fgets(line, sizeof(line), f) != NULL) {
        if (line[0] == '#') {
            chomp(line);
            if (strncmp(line, "# op: ", 6) == 0) {
                strncpy(vec.op, line + 6, sizeof(vec.op) - 1);
                vec.op[sizeof(vec.op) - 1] = '\0';
            } else if (strncmp(line, "# convention: ", 14) == 0) {
                strncpy(vec.conv, line + 14, sizeof(vec.conv) - 1);
                vec.conv[sizeof(vec.conv) - 1] = '\0';
            }
            continue;
        }
        if (line[0] == '\n' || line[0] == '\r') continue;
        if (vec.n >= MAX_VEC) {
            fprintf(stderr, "FATAL: %s exceeds MAX_VEC (%d)\n", path, MAX_VEC);
            exit(2);
        }
        vec.v[vec.n++] = strtod(line, NULL);
    }
    fclose(f);
    return vec;
}

static void freeVec(Vec* v) { free(v->v); v->v = NULL; v->n = 0; }

/* ------------------------------------------------------------ comparison */

/*
 * Compares got[0..n) against want[0..n).
 *
 * Two tolerance modes, because the right one depends on the quantity:
 *   tolAbs      - for bounded quantities (window/FIR coefficients), where a
 *                 single float32 rounding is the entire expected error.
 *   tolRelPeak  - for spectra, where error scales with the magnitude of the
 *                 LARGEST bin, not with each bin individually. Per-bin relative
 *                 error is meaningless for a near-null bin whose true value is
 *                 1e-14 of the peak; relative-to-peak is the honest measure.
 * Pass 0 for whichever does not apply.
 */
static void compare(const char* label, const Vec* ref,
                    const float* got, int n,
                    double tolAbs, double tolRelPeak, const char* tolWhy) {
    if (ref->n != n) {
        printf("[ FAIL ] %s\n         vector length %d != expected %d\n",
               label, ref->n, n);
        g_fail++;
        return;
    }

    double peak = 0.0;
    for (int i = 0; i < n; i++) {
        const double a = fabs(ref->v[i]);
        if (a > peak) peak = a;
    }

    double maxAbs = 0.0, maxRel = 0.0;
    int worst = 0;
    for (int i = 0; i < n; i++) {
        const double e = fabs((double)got[i] - ref->v[i]);
        if (e > maxAbs) { maxAbs = e; worst = i; }
        const double d = fabs(ref->v[i]);
        if (d > 1e-12) {
            const double r = e / d;
            if (r > maxRel) maxRel = r;
        }
    }
    const double relPeak = peak > 0.0 ? maxAbs / peak : 0.0;

    int ok = 1;
    if (tolAbs     > 0.0 && maxAbs  > tolAbs)     ok = 0;
    if (tolRelPeak > 0.0 && relPeak > tolRelPeak) ok = 0;

    printf("%s %s\n", ok ? "[ PASS ]" : "[ FAIL ]", label);
    if (ref->op[0])   printf("         op        : %s\n", ref->op);
    if (ref->conv[0]) printf("         convention: %s\n", ref->conv);
    printf("         tolerance : ");
    if (tolAbs > 0.0)     printf("%.2e absolute", tolAbs);
    if (tolAbs > 0.0 && tolRelPeak > 0.0) printf(" / ");
    if (tolRelPeak > 0.0) printf("%.2e relative-to-peak", tolRelPeak);
    printf("  (%s)\n", tolWhy);
    printf("         measured  : max abs %.3e", maxAbs);
    if (peak > 0.0) printf(" | rel-to-peak %.3e (peak %.4g)", relPeak, peak);
    if (maxRel > 0.0) printf(" | max per-elem rel %.3e", maxRel);
    printf("\n");

    if (!ok) {
        printf("         WORST idx %d: got %.10g  want %.10g  delta %.3e\n",
               worst, (double)got[worst], ref->v[worst], maxAbs);
        g_fail++;
    } else {
        g_pass++;
    }
}

/* Asserts every value is bit-exactly zero. Some cases must be, not approximately. */
static void expectExactZero(const char* label, const float* got, int n,
                            const char* why) {
    int bad = -1;
    for (int i = 0; i < n; i++) {
        if (got[i] != 0.0f) { bad = i; break; }
    }
    if (bad < 0) {
        printf("[ PASS ] %s\n         tolerance : exact zero (%s)\n", label, why);
        g_pass++;
    } else {
        printf("[ FAIL ] %s\n         tolerance : exact zero (%s)\n", label, why);
        printf("         WORST idx %d: got %.10g  want 0\n", bad, (double)got[bad]);
        g_fail++;
    }
}

static void expectTrue(const char* label, int cond, const char* why) {
    printf("%s %s\n         check     : %s\n", cond ? "[ PASS ]" : "[ FAIL ]", label, why);
    if (cond) g_pass++; else g_fail++;
}

/* ------------------------------------------------------------------ main */

static void section(const char* s) {
    printf("\n== %s ==\n\n", s);
}

int main(int argc, char** argv) {
    if (argc > 1) g_dir = argv[1];
    printf("MBDSP verification\n%s\ngolden vectors: %s\n", mbdspVersion(), g_dir);

    MbDspContext* ctx = NULL;
    if (mbdspCreate(4, &ctx) != mbDspOk) {
        fprintf(stderr, "FATAL: mbdspCreate failed\n");
        return 2;
    }

    /* ---------------------------------------------------------- kernels */
    section("kernel: window");
    {
        Vec ref = loadVec("window_hann_2048");
        compare("periodic Hann coefficients, N=2048",
                &ref, mbdspWindowCoeffs(ctx), MBDSP_FFT_SIZE,
                1e-7, 0.0,
                "one float32 rounding of a value <= 1; float eps = 1.19e-7");
        /* Structural facts that distinguish periodic from symmetric Hann. */
        const float* w = mbdspWindowCoeffs(ctx);
        expectTrue("w[0] is exactly 0 (periodic, not symmetric)",
                   w[0] == 0.0f,
                   "symmetric Hann also has w[0]==0, but see the next two");
        expectTrue("w[N/2] is exactly 1",
                   w[MBDSP_FFT_SIZE / 2] == 1.0f,
                   "periodic Hann peaks exactly at N/2; symmetric peaks between samples");
        expectTrue("w[N-1] != 0 (symmetric Hann would be 0 here)",
                   w[MBDSP_FFT_SIZE - 1] != 0.0f,
                   "this is the check that actually separates the two conventions");
        freeVec(&ref);
    }

    section("kernel: anti-alias FIR");
    {
        Vec ref = loadVec("fir_decim4");
        int taps = 0;
        const float* h = mbdspFirCoeffs(ctx, &taps);
        compare("Hamming-windowed sinc lowpass, M=4", &ref, h, taps,
                1e-7, 0.0,
                "one float32 rounding; coefficients are bounded by ~0.23");
        double sum = 0.0;
        for (int i = 0; i < taps; i++) sum += (double)h[i];
        expectTrue("FIR has unity DC gain",
                   fabs(sum - 1.0) < 1e-6,
                   "sum(h) must be 1 or decimation changes the signal level");
        int sym = 1;
        for (int i = 0; i < taps; i++) {
            if (fabs((double)h[i] - (double)h[taps - 1 - i]) > 1e-9) { sym = 0; break; }
        }
        expectTrue("FIR is symmetric (Type I, exactly linear phase)", sym,
                   "asymmetry would mean a frequency-dependent delay");
        freeVec(&ref);
    }

    /* ------------------------------------------------- FFT, per signal */
    static const char* names[] = {
        "silence", "impulse", "dc", "exactbin", "offbin", "multitone", "noise"
    };

    section("kernel: unwindowed real FFT vs numpy.fft.rfft");
    for (size_t s = 0; s < sizeof(names) / sizeof(names[0]); s++) {
        char key[128], label[256];
        snprintf(key, sizeof(key), "sig_%s", names[s]);
        Vec sig = loadVec(key);

        float in[MBDSP_FFT_SIZE];
        for (int i = 0; i < MBDSP_FFT_SIZE; i++) in[i] = (float)sig.v[i];

        float re[MBDSP_BINS], im[MBDSP_BINS];
        if (mbdspRealFFT(ctx, in, re, im) != mbDspOk) {
            printf("[ FAIL ] %s: mbdspRealFFT returned an error\n", key);
            g_fail++;
            freeVec(&sig);
            continue;
        }

        float inter[2 * MBDSP_BINS];
        for (int k = 0; k < MBDSP_BINS; k++) {
            inter[2 * k]     = re[k];
            inter[2 * k + 1] = im[k];
        }

        snprintf(key, sizeof(key), "fft_%s", names[s]);
        snprintf(label, sizeof(label), "rfft(%s)", names[s]);
        Vec ref = loadVec(key);

        if (strcmp(names[s], "silence") == 0) {
            expectExactZero(label, inter, 2 * MBDSP_BINS,
                            "every butterfly on all-zero input must yield zero");
        } else {
            compare(label, &ref, inter, 2 * MBDSP_BINS,
                    0.0, 2e-6,
                    "float32 through 10 butterfly stages + untangle; "
                    "error scales with peak bin, not per-bin");
        }
        /* Structural: bins 0 and N/2 of a real transform have no imaginary part. */
        if (strcmp(names[s], "silence") != 0) {
            char lbl2[256];
            snprintf(lbl2, sizeof(lbl2), "rfft(%s): DC and Nyquist are purely real", names[s]);
            expectTrue(lbl2, im[0] == 0.0f && im[MBDSP_BINS - 1] == 0.0f,
                       "guaranteed by conjugate symmetry of a real input");
        }
        freeVec(&ref);
        freeVec(&sig);
    }

    section("composed: window -> FFT vs numpy.fft.rfft(x * hann)");
    for (size_t s = 0; s < sizeof(names) / sizeof(names[0]); s++) {
        char key[128], label[256];
        snprintf(key, sizeof(key), "sig_%s", names[s]);
        Vec sig = loadVec(key);

        float in[MBDSP_FFT_SIZE];
        for (int i = 0; i < MBDSP_FFT_SIZE; i++) in[i] = (float)sig.v[i];

        float re[MBDSP_BINS], im[MBDSP_BINS];
        if (mbdspWindowedFFT(ctx, in, re, im) != mbDspOk) {
            printf("[ FAIL ] %s: mbdspWindowedFFT returned an error\n", key);
            g_fail++;
            freeVec(&sig);
            continue;
        }
        float inter[2 * MBDSP_BINS];
        for (int k = 0; k < MBDSP_BINS; k++) {
            inter[2 * k]     = re[k];
            inter[2 * k + 1] = im[k];
        }

        snprintf(key, sizeof(key), "wfft_%s", names[s]);
        snprintf(label, sizeof(label), "hann -> rfft(%s)", names[s]);
        Vec ref = loadVec(key);

        if (strcmp(names[s], "silence") == 0) {
            expectExactZero(label, inter, 2 * MBDSP_BINS,
                            "windowing zeros gives zeros");
        } else if (strcmp(names[s], "impulse") == 0) {
            /* The impulse sits at n=0 and the periodic Hann is exactly 0 there,
             * so the entire windowed frame is zero. A symmetric window, or an
             * off-by-one in the window index, would NOT produce zero here -
             * which makes this the sharpest convention check in the suite. */
            expectExactZero(label, inter, 2 * MBDSP_BINS,
                            "w[0]==0 annihilates an impulse at n=0; catches "
                            "symmetric-window and off-by-one errors");
        } else {
            compare(label, &ref, inter, 2 * MBDSP_BINS,
                    0.0, 2e-6,
                    "float32 window multiply then 10 butterfly stages");
        }
        freeVec(&ref);
        freeVec(&sig);
    }

    /* ------------------------------------------------------- downmix */
    section("stage: downmix");
    {
        Vec pcm = loadVec("real_pcm_i16");
        Vec ref = loadVec("real_mono");
        const int frames = pcm.n / 2;

        short* inter = (short*)malloc(sizeof(short) * (size_t)pcm.n);
        float* mono  = (float*)malloc(sizeof(float) * (size_t)frames);
        for (int i = 0; i < pcm.n; i++) inter[i] = (short)pcm.v[i];

        if (mbdspDownmix16(inter, frames, 2, mono) != mbDspOk) {
            printf("[ FAIL ] downmix returned an error\n"); g_fail++;
        } else {
            compare("stereo int16 -> normalized mono float", &ref, mono, frames,
                    1e-7, 0.0,
                    "exact int16 sum, one rounding at the 0.5/32768 scale");
        }
        free(inter); free(mono);
        freeVec(&ref); freeVec(&pcm);
    }

    /* ---------------------------------------------------- decimation */
    section("stage: decimation 44100 -> 11025");
    {
        Vec in  = loadVec("sig_decim_in");
        Vec ref = loadVec("decim_out");
        const int outLen = mbdspDecimatedLength(in.n, 4);

        float* x = (float*)malloc(sizeof(float) * (size_t)in.n);
        float* y = (float*)malloc(sizeof(float) * (size_t)outLen);
        for (int i = 0; i < in.n; i++) x[i] = (float)in.v[i];

        if (mbdspDecimate(ctx, x, in.n, y) != mbDspOk) {
            printf("[ FAIL ] decimate returned an error\n"); g_fail++;
        } else {
            compare("300 Hz + 9000 Hz -> anti-aliased, strided", &ref, y, outLen,
                    0.0, 1e-6,
                    "float32 accumulation over 129 taps");
            /* The 9 kHz component is above the post-decimation Nyquist. If the
             * filter were missing it would alias to 11025-9000 = 2025 Hz at
             * full amplitude instead of being attenuated ~62 dB. */
            double energy = 0.0;
            for (int i = 0; i < outLen; i++) energy += (double)y[i] * (double)y[i];
            const double rms = sqrt(energy / (double)outLen);
            expectTrue("decimated RMS is consistent with only the 300 Hz tone surviving",
                       rms > 0.30 && rms < 0.40,
                       "0.5 amplitude sine alone -> RMS ~0.354; aliased 9 kHz "
                       "would push this toward 0.5");
            printf("         measured  : RMS %.4f\n", rms);
        }
        free(x); free(y);
        freeVec(&ref); freeVec(&in);
    }

    /* ---------------------------------------------- composed pipeline */
    section("composed pipeline: PCM -> mono -> 11 kHz -> window -> FFT -> frames");
    {
        Vec pcm  = loadVec("real_pcm_i16");
        Vec rdec = loadVec("real_decim");
        Vec rmag = loadVec("real_stft_mag");
        const int frames = pcm.n / 2;

        short* inter = (short*)malloc(sizeof(short) * (size_t)pcm.n);
        float* mono  = (float*)malloc(sizeof(float) * (size_t)frames);
        for (int i = 0; i < pcm.n; i++) inter[i] = (short)pcm.v[i];
        mbdspDownmix16(inter, frames, 2, mono);

        const int decLen = mbdspDecimatedLength(frames, 4);
        float* dec = (float*)malloc(sizeof(float) * (size_t)decLen);
        mbdspDecimate(ctx, mono, frames, dec);
        compare("real audio: decimated signal", &rdec, dec, decLen,
                0.0, 1e-6, "float32 FIR accumulation on real program material");

        int nFrames = 0;
        const int expectFrames = mbdspFrameCount(decLen);
        float* mags = (float*)malloc(sizeof(float) * (size_t)expectFrames * MBDSP_BINS);
        if (mbdspSTFT(ctx, dec, decLen, mags, &nFrames) != mbDspOk) {
            printf("[ FAIL ] mbdspSTFT returned an error\n"); g_fail++;
        } else {
            char lbl[128];
            snprintf(lbl, sizeof(lbl), "real audio: %d STFT frames x %d bins",
                     nFrames, MBDSP_BINS);
            compare(lbl, &rmag, mags, nFrames * MBDSP_BINS,
                    0.0, 2e-6,
                    "full chain in float32: downmix, 129-tap FIR, window, FFT, magnitude");
        }

        free(inter); free(mono); free(dec); free(mags);
        freeVec(&rmag); freeVec(&rdec); freeVec(&pcm);
    }

    /* ------------------------------------------------- argument checks */
    section("contract: invalid arguments");
    {
        float dummy[MBDSP_FFT_SIZE] = {0};
        float re[MBDSP_BINS], im[MBDSP_BINS];
        MbDspContext* bad = NULL;
        expectTrue("mbdspCreate rejects factor < 1",
                   mbdspCreate(0, &bad) == mbDspBadArg, "decimFactor must be >= 1");
        expectTrue("mbdspRealFFT rejects NULL input",
                   mbdspRealFFT(ctx, NULL, re, im) == mbDspNullPtr, "null guard");
        expectTrue("mbdspDownmix16 rejects channels < 1",
                   mbdspDownmix16((const short*)dummy, 4, 0, re) == mbDspBadArg,
                   "channel count must be positive");
        expectTrue("mbdspFrameCount is 0 for a short signal",
                   mbdspFrameCount(MBDSP_FFT_SIZE - 1) == 0,
                   "no partial frames, no zero padding");
        expectTrue("mbdspFrameCount is 1 at exactly N samples",
                   mbdspFrameCount(MBDSP_FFT_SIZE) == 1, "boundary case");
        expectTrue("mbdspFrameCount is 2 at N+HOP samples",
                   mbdspFrameCount(MBDSP_FFT_SIZE + MBDSP_HOP) == 2, "hop arithmetic");
    }

    mbdspDestroy(ctx);

    printf("\n----------------------------------------------------------\n");
    printf("%d passed, %d FAILED\n", g_pass, g_fail);
    return g_fail == 0 ? 0 : 1;
}
