#include "mbipp.h"

#include <math.h>
#include <stdlib.h>

#ifndef M_PI
#define M_PI 3.14159265358979323846
#endif

static int isPowerOfTwo(int n) {
    return n > 0 && (n & (n - 1)) == 0;
}

/* In-place iterative Cooley-Tukey FFT over separate re/im arrays, length n (power of two). */
static void fftInPlace(float* re, float* im, int n) {
    for (int i = 1, j = 0; i < n; i++) {
        int bit = n >> 1;
        for (; j & bit; bit >>= 1) {
            j ^= bit;
        }
        j ^= bit;
        if (i < j) {
            float tr = re[i]; re[i] = re[j]; re[j] = tr;
            float ti = im[i]; im[i] = im[j]; im[j] = ti;
        }
    }

    for (int len = 2; len <= n; len <<= 1) {
        double ang = -2.0 * M_PI / (double)len;
        float wRe = (float)cos(ang);
        float wIm = (float)sin(ang);
        int half = len / 2;

        for (int i = 0; i < n; i += len) {
            float curRe = 1.0f;
            float curIm = 0.0f;

            for (int k = 0; k < half; k++) {
                float uRe = re[i + k];
                float uIm = im[i + k];
                float vRe = re[i + k + half] * curRe - im[i + k + half] * curIm;
                float vIm = re[i + k + half] * curIm + im[i + k + half] * curRe;

                re[i + k] = uRe + vRe;
                im[i + k] = uIm + vIm;
                re[i + k + half] = uRe - vRe;
                im[i + k + half] = uIm - vIm;

                float nextRe = curRe * wRe - curIm * wIm;
                float nextIm = curRe * wIm + curIm * wRe;
                curRe = nextRe;
                curIm = nextIm;
            }
        }
    }
}

MbIppStatus mbippsFFTFwd_R_32f(const float* src, int len, float* dstComplexInterleaved) {
    if (src == NULL || dstComplexInterleaved == NULL) return mbIppStsNullPtrErr;
    if (len <= 0 || !isPowerOfTwo(len)) return mbIppStsSizeErr;

    float* re = (float*)malloc(sizeof(float) * (size_t)len);
    float* im = (float*)malloc(sizeof(float) * (size_t)len);
    if (re == NULL || im == NULL) {
        free(re);
        free(im);
        return mbIppStsBadArgErr;
    }

    for (int i = 0; i < len; i++) {
        re[i] = src[i];
        im[i] = 0.0f;
    }

    fftInPlace(re, im, len);

    for (int i = 0; i < len; i++) {
        dstComplexInterleaved[2 * i] = re[i];
        dstComplexInterleaved[2 * i + 1] = im[i];
    }

    free(re);
    free(im);
    return mbIppStsNoErr;
}

MbIppStatus mbippsMagnitude_32fc(const float* complexInterleaved, int len, float* pMagnitudeOut) {
    if (complexInterleaved == NULL || pMagnitudeOut == NULL) return mbIppStsNullPtrErr;
    if (len <= 0 || !isPowerOfTwo(len)) return mbIppStsSizeErr;

    int bins = len / 2 + 1;
    for (int i = 0; i < bins; i++) {
        float re = complexInterleaved[2 * i];
        float im = complexInterleaved[2 * i + 1];
        pMagnitudeOut[i] = sqrtf(re * re + im * im);
    }
    return mbIppStsNoErr;
}

MbIppStatus mbippsSpectralCentroid_32f(const float* magnitude, int binCount, float sampleRate, float* pCentroidHz) {
    if (magnitude == NULL || pCentroidHz == NULL) return mbIppStsNullPtrErr;
    if (binCount <= 1 || sampleRate <= 0.0f) return mbIppStsBadArgErr;

    int fftLen = 2 * (binCount - 1);
    double weightedSum = 0.0;
    double magSum = 0.0;

    for (int i = 0; i < binCount; i++) {
        double freq = (double)i * (double)sampleRate / (double)fftLen;
        double m = (double)magnitude[i];
        weightedSum += freq * m;
        magSum += m;
    }

    *pCentroidHz = magSum > 0.0 ? (float)(weightedSum / magSum) : 0.0f;
    return mbIppStsNoErr;
}
