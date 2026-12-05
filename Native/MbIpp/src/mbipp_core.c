#include "mbipp.h"

#include <math.h>
#include <stddef.h>

static int abs16AsInt(short v) {
    return v < 0 ? -(int)v : (int)v;
}

const char* mbippGetLibVersion(void) {
    return "MBIPP 0.2.0 (portable fallback; no Intel IPP backend linked; audited but not yet built/tested on a real Windows/.NET target)";
}

MbIppStatus mbippsMax_16s(const short* src, int len, float* pPeak) {
    if (src == NULL || pPeak == NULL) return mbIppStsNullPtrErr;
    if (len <= 0) return mbIppStsSizeErr;

    int maxAbs = 0;
    for (int i = 0; i < len; i++) {
        int a = abs16AsInt(src[i]);
        if (a > maxAbs) maxAbs = a;
    }
    /* Full-scale -32768 must report exactly 1.0, matching AudioPatternAnalyzer's
     * `Math.Abs(sample / 32768.0)`. maxAbs can be 32768 here (int, no overflow risk),
     * unlike the v0.1 short-typed output this replaces. */
    *pPeak = (float)(maxAbs / 32768.0);
    return mbIppStsNoErr;
}

MbIppStatus mbippsRMS_16s(const short* src, int len, float* pRms) {
    if (src == NULL || pRms == NULL) return mbIppStsNullPtrErr;
    if (len <= 0) return mbIppStsSizeErr;

    double sumSquares = 0.0;
    for (int i = 0; i < len; i++) {
        double n = src[i] / 32768.0;
        sumSquares += n * n;
    }
    *pRms = (float)sqrt(sumSquares / (double)len);
    return mbIppStsNoErr;
}

MbIppStatus mbippsSilenceFraction_16s(const short* src, int len, float threshold, float* pFraction) {
    if (src == NULL || pFraction == NULL) return mbIppStsNullPtrErr;
    if (len <= 0) return mbIppStsSizeErr;
    if (threshold < 0.0f) return mbIppStsBadArgErr;

    long long silent = 0;
    for (int i = 0; i < len; i++) {
        double n = fabs(src[i] / 32768.0);
        /* Strict less-than, matching AudioPatternAnalyzer's `absolute < 0.001`.
         * v0.1 used <= here, which is a real parity bug even though no 16-bit
         * sample can land on the default 0.001 threshold exactly - a caller
         * passing a different threshold could hit it. */
        if (n < (double)threshold) silent++;
    }
    *pFraction = (float)((double)silent / (double)len);
    return mbIppStsNoErr;
}

MbIppStatus mbippsZeroCrossingRate_16s(const short* src, int len, float* pRate) {
    if (src == NULL || pRate == NULL) return mbIppStsNullPtrErr;
    if (len <= 0) return mbIppStsSizeErr;

    long long crossings = 0;
    int previousSign = 0;
    for (int i = 0; i < len; i++) {
        int sign = src[i] > 0 ? 1 : (src[i] < 0 ? -1 : 0);
        if (previousSign != 0 && sign != 0 && sign != previousSign) crossings++;
        if (sign != 0) previousSign = sign;
    }
    *pRate = (float)((double)crossings / (double)len);
    return mbIppStsNoErr;
}

MbIppStatus mbippsCrestFactor_16s(float peak, float rms, float* pCrest) {
    if (pCrest == NULL) return mbIppStsNullPtrErr;
    if (rms <= 0.0f) return mbIppStsBadArgErr;
    if (peak < 0.0f) return mbIppStsBadArgErr;

    *pCrest = peak / rms;
    return mbIppStsNoErr;
}

MbIppStatus mbippsAnalyzeWaveform_16s(const short* src, int len, float silenceThreshold, MbIppWaveStats* pStats) {
    if (src == NULL || pStats == NULL) return mbIppStsNullPtrErr;
    if (len <= 0) return mbIppStsSizeErr;

    int maxAbs = 0;
    double sumSquares = 0.0;
    long long silent = 0;
    long long crossings = 0;
    int previousSign = 0;

    for (int i = 0; i < len; i++) {
        short raw = src[i];
        int a = abs16AsInt(raw);
        if (a > maxAbs) maxAbs = a;

        double n = raw / 32768.0;
        sumSquares += n * n;

        if (fabs(n) < (double)silenceThreshold) silent++;

        int sign = raw > 0 ? 1 : (raw < 0 ? -1 : 0);
        if (previousSign != 0 && sign != 0 && sign != previousSign) crossings++;
        if (sign != 0) previousSign = sign;
    }

    double rms = sqrt(sumSquares / (double)len);

    pStats->peak = (float)(maxAbs / 32768.0);
    pStats->rms = (float)rms;
    pStats->rmsDb = rms > 0.0 ? (float)(20.0 * log10(rms)) : (float)(-INFINITY);
    pStats->silenceFraction = (float)((double)silent / (double)len);
    pStats->zeroCrossingRate = (float)((double)crossings / (double)len);

    return mbIppStsNoErr;
}

MbIppStatus mbippsEntropy_8u(const unsigned char* src, int len, double* pEntropyBits) {
    if (src == NULL || pEntropyBits == NULL) return mbIppStsNullPtrErr;
    if (len <= 0) return mbIppStsSizeErr;

    long long counts[256];
    for (int b = 0; b < 256; b++) counts[b] = 0;

    for (int i = 0; i < len; i++) {
        counts[src[i]]++;
    }

    double entropy = 0.0;
    for (int b = 0; b < 256; b++) {
        if (counts[b] == 0) continue;
        double p = (double)counts[b] / (double)len;
        entropy -= p * log2(p);
    }

    *pEntropyBits = entropy;
    return mbIppStsNoErr;
}
