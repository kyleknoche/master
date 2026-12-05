#ifndef MBIPP_H
#define MBIPP_H

/* Mouthbreather Integrated Performance Primitives (MBIPP)
 *
 * A small, IPP-shaped signal primitives library. Function names, argument
 * order, and status-code style deliberately mirror Intel Integrated
 * Performance Primitives (ipps* naming) so this can later be backed by real
 * IPP without changing callers (see MBIPP_USE_INTEL_IPP in CMakeLists.txt).
 * That backend hook exists in the build file but is NOT implemented yet -
 * every function below runs the portable fallback only.
 *
 * v0.2 audit notes (see AUDIT.md next to this file for the full report):
 *   - v0.1 never exported its symbols on Windows (no __declspec(dllexport)),
 *     which would have made every P/Invoke call fail with an entry-point
 *     error. Fixed via the MBIPP_API macro below.
 *   - v0.1's peak was a clamped 16-bit magnitude, which silently lost
 *     information at true full-scale (-32768) and didn't match managed
 *     code's normalized-double peak semantics, and produced a struct with
 *     mixed short/float fields (a real risk for P/Invoke layout mismatches).
 *     Fixed by returning peak pre-normalized as a float, same as rms.
 *   - v0.1's silence threshold used <= where the managed code uses strict <.
 *     Fixed for exact parity.
 * All three are described in detail, with before/after values, in AUDIT.md.
 */

#if defined(_WIN32) || defined(_WIN64)
  #if defined(MBIPP_BUILD_SHARED)
    #define MBIPP_API __declspec(dllexport)
  #elif defined(MBIPP_USE_SHARED)
    #define MBIPP_API __declspec(dllimport)
  #else
    #define MBIPP_API
  #endif
#else
  #if defined(MBIPP_BUILD_SHARED)
    #define MBIPP_API __attribute__((visibility("default")))
  #else
    #define MBIPP_API
  #endif
#endif

#ifdef __cplusplus
extern "C" {
#endif

typedef enum MbIppStatus {
    mbIppStsNoErr       = 0,
    mbIppStsNullPtrErr  = -1,
    mbIppStsSizeErr     = -2,
    mbIppStsBadArgErr   = -3,
} MbIppStatus;

/* Returns a static, non-owned, ASCII, NUL-terminated version/build string,
 * mirroring ippGetLibVersion(). Caller must not free the returned pointer. */
MBIPP_API const char* mbippGetLibVersion(void);

/* Peak amplitude over a 16-bit PCM buffer, normalized to [0,1] against
 * full-scale 16-bit (32768) - matches AudioPatternAnalyzer's Peak exactly,
 * including that a true full-scale sample (-32768) reports 1.0, not a
 * clamped-below value. */
MBIPP_API MbIppStatus mbippsMax_16s(const short* src, int len, float* pPeak);

/* Root-mean-square level, normalized to [0,1] against full-scale 16-bit (32768). */
MBIPP_API MbIppStatus mbippsRMS_16s(const short* src, int len, float* pRms);

/* Fraction of samples (0..1) whose absolute normalized amplitude is STRICTLY
 * LESS THAN threshold (e.g. 0.001 for "silence") - matches AudioPatternAnalyzer's
 * `absolute < 0.001` exactly; this is not <=. */
MBIPP_API MbIppStatus mbippsSilenceFraction_16s(const short* src, int len, float threshold, float* pFraction);

/* Sign-change rate (0..1) across consecutive non-zero samples. Cheap brightness proxy -
 * see mbippsSpectralCentroid_32f for a real one based on an actual FFT. */
MBIPP_API MbIppStatus mbippsZeroCrossingRate_16s(const short* src, int len, float* pRate);

/* Peak-to-RMS ratio (crest factor), both already normalized to [0,1]. Requires rms > 0. */
MBIPP_API MbIppStatus mbippsCrestFactor_16s(float peak, float rms, float* pCrest);

/* One-pass computation of peak/rms/rmsDb/silence/zero-crossing over a 16-bit buffer,
 * instead of four separate scans over the same data. All fields are float so the
 * struct has uniform 4-byte fields and no compiler-dependent padding to worry about
 * across the P/Invoke boundary. */
typedef struct MbIppWaveStats {
    float peak;              /* normalized [0,1] */
    float rms;                /* normalized [0,1] */
    float rmsDb;               /* -INFINITY when rms is 0 */
    float silenceFraction;      /* 0..1 */
    float zeroCrossingRate;      /* 0..1 */
} MbIppWaveStats;

/* len == 0 returns mbIppStsSizeErr rather than a zeroed result - callers that want
 * managed's "empty buffer means silence" behavior should treat that specific error
 * as silence themselves (Workbench.Bounce's seam does this; see AUDIT.md). */
MBIPP_API MbIppStatus mbippsAnalyzeWaveform_16s(const short* src, int len, float silenceThreshold, MbIppWaveStats* pStats);

/* Shannon entropy (bits/byte, range 0..8, log base 2) over a byte buffer's value
 * histogram. Same math ReasonProjectInterrogator.MeasureRegion does today for
 * opaque-region classification - this primitive takes exactly the bytes it's given,
 * so the caller (not this function) is responsible for the existing 1MB sampling
 * window business rule. */
MBIPP_API MbIppStatus mbippsEntropy_8u(const unsigned char* src, int len, double* pEntropyBits);

/* Forward FFT of len real samples (len must be a power of two >= 2). Writes len complex
 * bins as interleaved (re,im) pairs into dstComplexInterleaved, which must have room for
 * 2*len floats. Portable fallback: iterative radix-2 Cooley-Tukey over a zero-imaginary
 * input (not the optimized real-input trick) - correct, not the fastest possible.
 * Returns mbIppStsSizeErr for non-power-of-two or non-positive len. */
MBIPP_API MbIppStatus mbippsFFTFwd_R_32f(const float* src, int len, float* dstComplexInterleaved);

/* Magnitude of the first len/2+1 bins of a len-complex-bin interleaved spectrum
 * (as produced by mbippsFFTFwd_R_32f with the same len). Writes len/2+1 values. */
MBIPP_API MbIppStatus mbippsMagnitude_32fc(const float* complexInterleaved, int len, float* pMagnitudeOut);

/* Spectral centroid (Hz) of a magnitude spectrum with binCount bins (binCount = fftLen/2+1),
 * covering 0..sampleRate/2. This is what "brightness" should be measured from, instead of
 * zero-crossing rate. Magnitude-weighted average frequency; scale-invariant with respect to
 * input amplitude (loudness and brightness stay independent measurements). DC (bin 0) is
 * included in the weighting - for a true silent or pure-DC signal this correctly yields a
 * centroid of 0 Hz rather than being excluded and left undefined. Returns 0 Hz (not an
 * error) when total magnitude is zero. */
MBIPP_API MbIppStatus mbippsSpectralCentroid_32f(const float* magnitude, int binCount, float sampleRate, float* pCentroidHz);

#ifdef __cplusplus
}
#endif

#endif /* MBIPP_H */
