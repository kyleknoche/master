# MBDSP - Mouthbreather matching kernel, stage 1

    PCM -> mono -> ~11 kHz -> window -> fixed-N real FFT -> STFT frames

That is the entire scope. There is no chroma, no descriptor, no peak picking,
no landmark hashing and no fingerprint matching in here, on purpose: the next
phase decides what the descriptor should be by looking at real material, not by
guessing now.

This is a purpose-built matching kernel, not a general DSP library. Fixed FFT
size, no planner, no runtime size dispatch, tables built once at init, and zero
allocation in the frame loop.

## Status

Verified. 38/38 golden-vector checks pass, and the full pipeline has been run
end to end against two real Silverdale bounces and checked against a live SciPy
oracle over every sample of both.

## The governing rule

**DSP correctness requires an independent numerical oracle.**

The previous defect in this repo - a missing window function - survived 97
passing unit tests, because those tests were built around bin-aligned tones
which by construction cannot expose it. Unit-test success is not evidence of
DSP correctness. So everything here is checked against NumPy/SciPy's own
primitives:

| quantity | oracle |
|---|---|
| window    | `scipy.signal.get_window('hann', 2048, fftbins=True)` |
| FIR       | `scipy.signal.firwin(129, 0.9/4, window='hamming')` |
| FFT       | `numpy.fft.rfft` |
| decimation| `numpy.convolve` + striding |
| downmix   | numpy mean over the channel axis |

Not a Python transcription of the C. A different implementation, written by
other people, of the same mathematical operation.

## Conventions

Every convention that could plausibly be defined two ways is pinned down in
`include/mbdsp.h` and restated in the header of each golden-vector file. The
ones that actually bite:

- **Periodic** Hann (`0.5 - 0.5*cos(2*pi*n/N)`), not the symmetric
  `numpy.hanning` variant. They differ by 1.18e-3, which is 10000x the
  tolerance the tests run at.
- Unnormalized forward DFT. No `1/N`.
- STFT frames are **not** centered and **not** padded, unlike
  `scipy.signal.stft`'s default.
- Downmix is the channel **mean**, not the sum.
- Decimation removes the FIR's group delay, so output sample `t` is time
  aligned with input sample `t*M`.

## Sizing

N = 2048 at 11025 Hz: 5.384 Hz bins, 185.8 ms frames, 92.9 ms hop, 10.77
frames/sec, 5512.5 Hz of retained bandwidth. Chosen, not derived - the
reasoning and its revisability are documented at the top of `mbdsp.h`.

## Build and test

```bash
cmake -B build -S .
cmake --build build
./build/test_mbdsp test/golden          # or: ctest --test-dir build
```

Regenerate the golden vectors (only when a convention deliberately changes):

```bash
python3 tools/gen_golden.py --out test/golden --wav /path/to/a/44k/bounce.wav
```

Run the whole pipeline over a real file and verify every stage against a live
oracle:

```bash
./build/mbdsp_dump /path/to/bounce.wav /tmp/dump
python3 tools/verify_real.py --wav /path/to/bounce.wav --dump /tmp/dump
```

## Measured accuracy

Against the committed vectors (float32 implementation vs float64 oracle):

| stage | tolerance | measured |
|---|---|---|
| Hann coefficients | 1e-7 abs | 2.98e-08 |
| anti-alias FIR | 1e-7 abs | 1.25e-08 |
| real FFT, 7 signals | 2e-6 rel-to-peak | <= 1.24e-07 |
| windowed FFT, 7 signals | 2e-6 rel-to-peak | <= 1.48e-07 |
| downmix | 1e-7 abs | 0.0 (bit exact) |
| decimation | 1e-6 rel-to-peak | 2.82e-07 |
| real audio, 5 frames | 2e-6 rel-to-peak | 1.29e-07 |

Over a whole 133-second bounce (5,868,357 samples, 1431 frames):
downmix bit-exact, decimation 8.01e-07, STFT 1.49e-07 rel-to-peak.

Errors are quoted **relative to the peak of the spectrum**, not per bin. Per-bin
relative error is meaningless for a near-null bin whose true value is 1e-14 of
the peak - it will read 100% and mean nothing.

## Test signals

silence, impulse, DC, exact-bin sine, off-bin sine, three simultaneous tones,
seeded LCG noise, and five frames of a real Reason bounce. Silence and the
windowed impulse are checked for **bit-exact** zero rather than a tolerance.

The windowed impulse is the sharpest check in the suite: the impulse sits at
n=0, periodic Hann is exactly 0 there, so the whole frame must annihilate. A
symmetric window, or an off-by-one in the window index, produces a non-zero
result and fails immediately.

## Defects found in the existing MBIPP FFT

Inspected rather than replaced sight unseen; `mbippsFFTFwd_R_32f` in
`../MbIpp/src/mbipp_fft.c` is structurally correct but carries three problems:

1. **No window function** - the known open defect. MBDSP implements windowing
   properly; MBIPP's spectral path is superseded for analysis work.
2. **Twiddle factors advanced by float recurrence.** Measured against a
   float64 oracle on identical input: MBIPP 1.703e-06 relative-to-peak
   (14.3x float eps); MBDSP with a precomputed table 8.205e-08 (0.7x float
   eps). **20.8x more accurate** for a 4 KB table.
3. **`malloc`/`free` on every call**, plus a full complex FFT for real input.
   Both are disqualifying inside an STFT loop.

None of these are fixed in MBIPP by this work. Changing them shifts every
spectral number that `AudioPatternAnalyzer` has ever produced, and the
brightness bands downstream are uncalibrated already; that is one change to
make deliberately, not as a side effect.

## Why the anti-alias filter is not optional

An early draft used 16*M+1 taps and reached only -17.6 dB at the fold
frequency. It is 32*M+1 now, measured at -46.9 dB.

On a mastered bounce, skipping anti-aliasing entirely changes total decimated
energy by just +0.02 dB - which sounds like it does not matter, and is exactly
the kind of aggregate that hides a real problem. Per bin, on the same material,
naive `[::4]` decimation differs from filtered by a median of 20.8% at
1.5-3 kHz, 43.1% at 3-4.5 kHz, and 3300% above 5 kHz. A descriptor built on
those bins would be built on garbage.

## Next phase

Do not design the descriptor from assumptions. Inspect real MBS++ material -
Reason bounces, BandLab renders, alternate exports, reworks, and the version
chains already visible in the archive (`Bounce nobookneeded`, `-1`, `-2`, `-3`)
- and let what actually distinguishes and relates them determine what the
descriptor should be.
