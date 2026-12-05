/*
 * MBDSP - Mouthbreather matching kernel, stage 1.
 *
 * Scope, deliberately narrow:
 *     PCM -> mono -> ~11 kHz -> window -> fixed-N real FFT -> STFT frames
 *
 * This is NOT a general DSP library. There is no planner, no runtime FFT-size
 * dispatch, and no abstraction over transform types. The FFT size is a compile
 * time constant, the window and twiddle tables are built once in mbdspCreate,
 * and the per-frame path performs no allocation at all.
 *
 * Everything below that could plausibly be defined two ways is defined ONE way,
 * here, in writing, because the previous defect in this codebase was a
 * convention that nobody had written down (no window function at all) surviving
 * 97 passing tests. tools/gen_golden.py implements these same conventions in
 * Python/SciPy as an independent oracle, and test/test_mbdsp.c checks this
 * implementation against the committed vectors it produces.
 *
 * ---------------------------------------------------------------------------
 * CONVENTIONS
 * ---------------------------------------------------------------------------
 *
 * Sample normalization
 *     int16 -> float by dividing by 32768.0f. Range [-1.0, +0.99997].
 *     A full-scale negative sample (-32768) maps to exactly -1.0.
 *
 * Downmix
 *     mono[i] = (1/channels) * sum over channels of the normalized samples of
 *     frame i. For stereo this is (L+R)/2. Averaged, not summed: a correlated
 *     stereo mix keeps its level instead of gaining 6 dB.
 *
 * Decimation
 *     Integer factor M only. Anti-alias FIR first, then keep every Mth sample.
 *     The FIR is a Hamming-windowed sinc lowpass:
 *         taps    = 32*M + 1        (odd, so it is Type I / exactly linear phase)
 *         c       = (taps-1)/2      (group delay, an integer number of samples)
 *         fc      = 0.45 / M        (cycles per input sample; 90% of the new Nyquist)
 *         h[n]    = 2*fc * sinc(2*fc*(n-c)) * (0.54 - 0.46*cos(2*pi*n/(taps-1)))
 *         h      /= sum(h)          (exactly unity gain at DC)
 *     where sinc(x) = sin(pi*x)/(pi*x), sinc(0) = 1.
 *
 *     The convolution is defined as zero-padded 'same' mode, then strided:
 *         full[k]  = sum_j h[j] * x[k-j]          (x = 0 outside [0, inLen))
 *         same[i]  = full[i + c]
 *         out[t]   = same[t*M]                    t = 0 .. ceil(inLen/M)-1
 *     Equivalent numpy: np.convolve(x, h)[c : c+inLen][::M]
 *     The group delay c is removed, so out[t] is time-aligned to input t*M.
 *
 *     Measured response for M=4 (129 taps, 44100 -> 11025 Hz), via freqz:
 *         4000.0 Hz  +0.01 dB     passband, flat
 *         4410.0 Hz  -0.04 dB     0.4*fs_out, still flat
 *         5512.5 Hz -46.86 dB     the fold frequency
 *         6000.0 Hz -58.44 dB
 *         9000.0 Hz -62.41 dB
 *     Worst-case fold-back of anything above 5512.5 Hz is -47.2 dB. An earlier
 *     draft used 16*M+1 taps and reached only -17.6 dB there, which would have
 *     aliased real content into the top of the retained band; the tap count was
 *     doubled on that measurement, not on taste.
 *
 * Window
 *     PERIODIC Hann, which is the correct choice for STFT analysis:
 *         w[n] = 0.5 - 0.5*cos(2*pi*n / N)        n = 0 .. N-1
 *     Note w[0] = 0 exactly and w[N/2] = 1 exactly, and w[N-1] != 0.
 *     This matches scipy.signal.get_window('hann', N, fftbins=True).
 *     It is NOT numpy.hanning(N), which is the SYMMETRIC variant with
 *     denominator (N-1) and is wrong for overlap-add analysis.
 *
 * FFT
 *     Unnormalized forward DFT, engineering sign convention:
 *         X[k] = sum_{n=0}^{N-1} x[n] * exp(-2*pi*i*k*n/N)
 *     No 1/N scaling on the forward transform. Matches numpy.fft.rfft exactly.
 *     Real input, so only bins 0 .. N/2 inclusive are produced (MBDSP_BINS of
 *     them); the rest are the conjugate mirror and are never computed.
 *     Bins 0 and N/2 have zero imaginary part by construction.
 *
 * Magnitude
 *     mag[k] = sqrt(re[k]^2 + im[k]^2). No scaling, no dB, no normalization.
 *
 * STFT framing
 *     Frame t covers input samples [t*HOP, t*HOP + N). No centering, no padding,
 *     no partial final frame:
 *         frameCount = len < N ? 0 : 1 + (len - N) / HOP
 *     This is NOT scipy.signal.stft's default, which centers frames and pads
 *     the edges. The oracle frames explicitly to match this.
 *
 * ---------------------------------------------------------------------------
 * SIZING
 * ---------------------------------------------------------------------------
 *
 * MBDSP_FFT_SIZE = 2048 at a target rate of 11025 Hz gives:
 *     bin width       11025 / 2048            = 5.384 Hz
 *     frame duration  2048 / 11025            = 185.8 ms
 *     hop duration    1024 / 11025            = 92.9 ms  (50% overlap)
 *     frame rate                              = 10.77 frames/sec
 *     Nyquist         11025 / 2               = 5512.5 Hz
 *
 * Why these numbers: 5512 Hz of bandwidth covers the fundamentals and lower
 * harmonics that content matching relies on, and throws away the top octave
 * where codec and re-render differences are worst. A 5.384 Hz bin resolves
 * semitone spacing (~6.5 Hz at A2 = 110 Hz) down to roughly A2, which is about
 * where the useful bass content of a mix sits.
 *
 * These are chosen, not derived, and they are revisable. The next phase
 * inspects real Reason bounces, BandLab renders and reworks and decides what
 * the descriptor should be; if that work wants different resolution, these
 * constants move and the golden vectors are regenerated.
 */

#ifndef MBDSP_H
#define MBDSP_H

#if defined(_WIN32) || defined(_WIN64)
  #if defined(MBDSP_BUILD_SHARED)
    #define MBDSP_API __declspec(dllexport)
  #elif defined(MBDSP_USE_SHARED)
    #define MBDSP_API __declspec(dllimport)
  #else
    #define MBDSP_API
  #endif
#else
  #if defined(MBDSP_BUILD_SHARED)
    #define MBDSP_API __attribute__((visibility("default")))
  #else
    #define MBDSP_API
  #endif
#endif

#ifdef __cplusplus
extern "C" {
#endif

/** Fixed FFT length. Compile-time constant on purpose: no planner, no dispatch. */
#define MBDSP_FFT_SIZE    2048

/** Hop between STFT frame starts, in samples (50% overlap). */
#define MBDSP_HOP         1024

/** Number of produced bins: N/2 + 1, DC through Nyquist inclusive. */
#define MBDSP_BINS        (MBDSP_FFT_SIZE / 2 + 1)

/** Target rate the decimator aims for. 44100 / 4 hits it exactly. */
#define MBDSP_TARGET_RATE 11025

/** Status codes. */
typedef enum MbDspStatus {
    mbDspOk        =  0,
    mbDspNullPtr   = -1,
    mbDspSize      = -2,
    mbDspBadArg    = -3,
    mbDspNoMem     = -4
} MbDspStatus;

/** Opaque context. Owns every precomputed table and every scratch buffer. */
typedef struct MbDspContext MbDspContext;

/**
 * Builds the window, twiddle and anti-alias tables for one decimation factor.
 * decimFactor must be >= 1. All allocation for the lifetime of the pipeline
 * happens here.
 */
MBDSP_API MbDspStatus mbdspCreate(int decimFactor, MbDspContext** out);

/** Releases a context created by mbdspCreate. Safe on NULL. */
MBDSP_API void mbdspDestroy(MbDspContext* ctx);

/** Library build string. */
MBDSP_API const char* mbdspVersion(void);

/* ---- kernels, exposed so each can be verified against the oracle alone ---- */

/** Writes n periodic-Hann coefficients. Pure function of n, no context needed. */
MBDSP_API void mbdspHannPeriodic(float* w, int n);

/** The context's window table (MBDSP_FFT_SIZE entries). */
MBDSP_API const float* mbdspWindowCoeffs(const MbDspContext* ctx);

/** The context's anti-alias FIR (writes tap count through taps). */
MBDSP_API const float* mbdspFirCoeffs(const MbDspContext* ctx, int* taps);

/**
 * Forward real FFT of exactly MBDSP_FFT_SIZE samples, NO window applied.
 * outRe/outIm receive MBDSP_BINS values each.
 */
MBDSP_API MbDspStatus mbdspRealFFT(MbDspContext* ctx, const float* in,
                                   float* outRe, float* outIm);

/** Applies the periodic Hann window, then the forward real FFT. */
MBDSP_API MbDspStatus mbdspWindowedFFT(MbDspContext* ctx, const float* in,
                                       float* outRe, float* outIm);

/* ---- pipeline stages ---- */

/**
 * Interleaved int16 -> normalized mono float.
 * mono must hold frameCount floats. channels >= 1.
 */
MBDSP_API MbDspStatus mbdspDownmix16(const short* interleaved, int frameCount,
                                     int channels, float* mono);

/** Output length of mbdspDecimate for a given input length: ceil(inLen/factor). */
MBDSP_API int mbdspDecimatedLength(int inLen, int factor);

/**
 * Anti-aliased decimation by the context's factor.
 * out must hold mbdspDecimatedLength(inLen, factor) floats.
 */
MBDSP_API MbDspStatus mbdspDecimate(const MbDspContext* ctx, const float* in,
                                    int inLen, float* out);

/** Number of whole frames in len samples: 0 if len < N, else 1 + (len-N)/HOP. */
MBDSP_API int mbdspFrameCount(int len);

/**
 * Windowed STFT magnitudes over the whole signal.
 * magOut must hold mbdspFrameCount(len) * MBDSP_BINS floats, row-major by frame.
 * Performs no allocation.
 */
MBDSP_API MbDspStatus mbdspSTFT(MbDspContext* ctx, const float* mono, int len,
                                float* magOut, int* frameCount);

#ifdef __cplusplus
}
#endif

#endif /* MBDSP_H */
