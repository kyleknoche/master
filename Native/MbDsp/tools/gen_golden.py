#!/usr/bin/env python3
"""
MBDSP golden-vector generator - the independent numerical oracle.

The governing rule for this module: DSP correctness requires an independent
oracle. So every reference value here comes out of NumPy/SciPy's own
primitives, NOT out of a Python transcription of the C.

    window  -> scipy.signal.get_window('hann', N, fftbins=True)
    FIR     -> scipy.signal.firwin(taps, cutoff, window='hamming')
    FFT     -> numpy.fft.rfft
    decimate-> numpy.convolve  + striding
    downmix -> numpy mean over the channel axis

If the C agrees with these to the stated tolerances, two independently written
implementations agree, which is evidence. If the C agreed only with a Python
copy of its own logic, that would be evidence of nothing, which is exactly how
the previous window defect survived 97 passing tests.

Conventions are specified in include/mbdsp.h and restated in each vector's
header so a vector file is self-describing when read on its own.

Usage:
    python3 gen_golden.py --out ../test/golden [--wav path/to/real.wav]
"""

import argparse
import os
import sys
import wave

import numpy as np
from scipy import signal

N = 2048          # MBDSP_FFT_SIZE
HOP = 1024        # MBDSP_HOP
BINS = N // 2 + 1 # MBDSP_BINS
TARGET_RATE = 11025
DECIM = 4         # 44100 -> 11025

# Real-file slice: 5 whole STFT frames after 4x decimation.
SLICE_DECIM_LEN = N + 4 * HOP          # 6144
SLICE_SRC_FRAMES = SLICE_DECIM_LEN * DECIM  # 24576 source frames
SLICE_START_SEC = 40.0


# --------------------------------------------------------------------------
# vector writing
# --------------------------------------------------------------------------

def write_vector(path, name, op, convention, values, layout="one value per line"):
    """Writes a self-describing golden vector as float64 text."""
    v = np.asarray(values, dtype=np.float64).ravel()
    with open(path, "w", encoding="utf-8") as f:
        f.write("# mbdsp golden vector\n")
        f.write(f"# name: {name}\n")
        f.write(f"# op: {op}\n")
        f.write(f"# convention: {convention}\n")
        f.write(f"# layout: {layout}\n")
        f.write(f"# count: {v.size}\n")
        f.write("# dtype: float64\n")
        for x in v:
            # repr(float) is the shortest string that round-trips exactly.
            # NOTE: repr() on a numpy scalar yields 'np.float64(0.0)' under
            # numpy 2.x, which no parser accepts - hence the explicit float().
            f.write(f"{float(x)!r}\n")
    return v.size


def write_int16_vector(path, name, op, values):
    v = np.asarray(values, dtype=np.int16).ravel()
    with open(path, "w", encoding="utf-8") as f:
        f.write("# mbdsp golden vector\n")
        f.write(f"# name: {name}\n")
        f.write(f"# op: {op}\n")
        f.write("# convention: raw interleaved int16 PCM, channel-major within a frame\n")
        f.write("# layout: one sample per line\n")
        f.write(f"# count: {v.size}\n")
        f.write("# dtype: int16\n")
        for x in v:
            f.write(f"{int(x)}\n")
    return v.size


# --------------------------------------------------------------------------
# reference operations (SciPy / NumPy only)
# --------------------------------------------------------------------------

def ref_window():
    """Periodic Hann. scipy's own, not a formula retyped from the C."""
    return signal.get_window("hann", N, fftbins=True).astype(np.float64)


def ref_fir(factor):
    """
    Hamming-windowed sinc lowpass, unity DC gain, via scipy.signal.firwin.

    firwin takes cutoff in units of Nyquist. The C designs at fc = 0.45/factor
    cycles/sample, so cutoff_nyquist = 2 * 0.45/factor = 0.9/factor.
    taps = 32*factor + 1, odd, Type I linear phase.
    """
    taps = 32 * factor + 1
    return signal.firwin(taps, 0.9 / factor, window="hamming").astype(np.float64)


def ref_decimate(x, h, factor):
    """
    Zero-padded 'same'-mode convolution, then stride by factor.
        full = np.convolve(x, h)
        same = full[c : c+len(x)]
        out  = same[::factor]
    """
    c = (len(h) - 1) // 2
    full = np.convolve(np.asarray(x, dtype=np.float64), np.asarray(h, dtype=np.float64))
    same = full[c:c + len(x)]
    return same[::factor]


def ref_downmix(interleaved_i16, channels):
    a = np.asarray(interleaved_i16, dtype=np.float64).reshape(-1, channels)
    return (a / 32768.0).mean(axis=1)


def ref_rfft(x):
    return np.fft.rfft(np.asarray(x, dtype=np.float64))


def ref_stft_mag(x, window):
    """Explicit framing - NOT scipy.signal.stft, which centers and pads."""
    x = np.asarray(x, dtype=np.float64)
    if len(x) < N:
        return np.zeros((0, BINS))
    frames = 1 + (len(x) - N) // HOP
    out = np.empty((frames, BINS), dtype=np.float64)
    for t in range(frames):
        seg = x[t * HOP: t * HOP + N] * window
        out[t] = np.abs(np.fft.rfft(seg))
    return out


# --------------------------------------------------------------------------
# synthetic test signals - deterministic, no RNG state dependence
# --------------------------------------------------------------------------

def lcg_noise(n, seed=12345):
    """
    Numerical Recipes LCG, reproduced identically in the C test so both sides
    analyze bit-identical input. The SIGNAL is shared; the ANALYSIS is not.
    """
    out = np.empty(n, dtype=np.float64)
    s = int(seed)
    for i in range(n):
        # Explicit 32-bit wrap in Python ints: unambiguous, and exactly what
        # `unsigned int` does in the C. No numpy overflow semantics involved.
        s = (s * 1664525 + 1013904223) & 0xFFFFFFFF
        out[i] = (float(s >> 8) / float(1 << 24)) * 2.0 - 1.0
    return out


def build_signals():
    n = np.arange(N, dtype=np.float64)
    sr = float(TARGET_RATE)

    # An exact-bin tone: k cycles in exactly N samples, so it lands dead on
    # bin k and leaks nothing. bin 64 -> 64 * 11025/2048 = 344.53 Hz.
    exact_k = 64
    exact = np.sin(2.0 * np.pi * exact_k * n / N)

    # An off-bin tone: deliberately between bins, maximum leakage. This is the
    # case the previous test suite never exercised.
    offbin_hz = 220.0
    offbin = np.sin(2.0 * np.pi * offbin_hz * n / sr)

    return {
        "silence":   np.zeros(N),
        "impulse":   np.concatenate(([1.0], np.zeros(N - 1))),
        "dc":        np.ones(N),
        "exactbin":  exact,
        "offbin":    offbin,
        "multitone": (0.6 * np.sin(2.0 * np.pi * 110.0 * n / sr)
                      + 0.3 * np.sin(2.0 * np.pi * 440.0 * n / sr)
                      + 0.1 * np.sin(2.0 * np.pi * 1975.5 * n / sr)),
        "noise":     lcg_noise(N, 12345),
    }


# --------------------------------------------------------------------------
# real audio slice
# --------------------------------------------------------------------------

def load_real_slice(path):
    with wave.open(path, "rb") as w:
        ch, width, sr = w.getnchannels(), w.getsampwidth(), w.getframerate()
        if width != 2:
            raise SystemExit(f"{path}: expected 16-bit PCM, got {width*8}-bit")
        if sr != TARGET_RATE * DECIM:
            raise SystemExit(f"{path}: expected {TARGET_RATE*DECIM} Hz, got {sr}")
        w.setpos(int(SLICE_START_SEC * sr))
        raw = w.readframes(SLICE_SRC_FRAMES)
    pcm = np.frombuffer(raw, dtype="<i2").copy()
    if pcm.size != SLICE_SRC_FRAMES * ch:
        raise SystemExit(f"{path}: short read ({pcm.size} samples)")
    return pcm, ch, sr


# --------------------------------------------------------------------------

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", required=True, help="output directory for vectors")
    ap.add_argument("--wav", help="real 44.1 kHz 16-bit WAV for the pipeline vector")
    args = ap.parse_args()

    os.makedirs(args.out, exist_ok=True)
    out = lambda name: os.path.join(args.out, name + ".txt")
    total = 0

    win = ref_window()
    total += write_vector(
        out("window_hann_2048"), "window_hann_2048",
        "scipy.signal.get_window('hann', 2048, fftbins=True)",
        "periodic Hann, denominator N not N-1; w[0]==0 exactly", win)

    fir = ref_fir(DECIM)
    total += write_vector(
        out("fir_decim4"), "fir_decim4",
        "scipy.signal.firwin(129, 0.9/4, window='hamming')",
        "Hamming-windowed sinc lowpass, unity DC gain, 129 taps, Type I linear phase; "
        "-46.9 dB at the 5512.5 Hz fold frequency",
        fir)

    signals = build_signals()
    for name, x in signals.items():
        total += write_vector(
            out(f"sig_{name}"), f"sig_{name}",
            "deterministic synthetic signal (definition in gen_golden.py)",
            "time domain, float64, N=2048", x)

        spec = ref_rfft(x)
        total += write_vector(
            out(f"fft_{name}"), f"fft_{name}",
            "numpy.fft.rfft(x)",
            "unnormalised forward DFT, no window, bins 0..1024 inclusive",
            np.column_stack([spec.real, spec.imag]),
            layout="interleaved re,im per bin")

        wspec = ref_rfft(x * win)
        total += write_vector(
            out(f"wfft_{name}"), f"wfft_{name}",
            "numpy.fft.rfft(x * scipy.signal.get_window('hann', 2048, fftbins=True))",
            "unnormalised forward DFT of the windowed frame, bins 0..1024 inclusive",
            np.column_stack([wspec.real, wspec.imag]),
            layout="interleaved re,im per bin")

    # Decimation exercised on a signal with content above the new Nyquist, so
    # a missing or wrong anti-alias filter shows up as aliasing rather than as
    # a subtle amplitude error.
    n = np.arange(N * DECIM, dtype=np.float64)
    sweepy = (0.5 * np.sin(2.0 * np.pi * 300.0 * n / 44100.0)
              + 0.5 * np.sin(2.0 * np.pi * 9000.0 * n / 44100.0))
    total += write_vector(
        out("sig_decim_in"), "sig_decim_in",
        "0.5*sin(2pi*300t) + 0.5*sin(2pi*9000t) at 44100 Hz, 8192 samples",
        "300 Hz passes; 9000 Hz is above the 5512.5 Hz post-decimation Nyquist "
        "and must be attenuated, not aliased", sweepy)
    total += write_vector(
        out("decim_out"), "decim_out",
        "np.convolve(x, firwin(129, 0.9/4, 'hamming'))[64:64+len(x)][::4]",
        "zero-padded same-mode convolution, group delay removed, stride 4",
        ref_decimate(sweepy, fir, DECIM))

    if args.wav:
        pcm, ch, sr = load_real_slice(args.wav)
        total += write_int16_vector(
            out("real_pcm_i16"), "real_pcm_i16",
            f"raw slice of {os.path.basename(args.wav)} from t={SLICE_START_SEC}s, "
            f"{SLICE_SRC_FRAMES} frames, {ch}ch @ {sr} Hz", pcm)

        mono = ref_downmix(pcm, ch)
        total += write_vector(
            out("real_mono"), "real_mono",
            "(a/32768.0).mean(axis=1) over the interleaved int16 slice",
            "channel mean of normalized samples, not sum", mono)

        dec = ref_decimate(mono, fir, DECIM)
        total += write_vector(
            out("real_decim"), "real_decim",
            "np.convolve(mono, fir)[64:64+len(mono)][::4]",
            f"decimated 44100 -> {TARGET_RATE} Hz", dec)

        mags = ref_stft_mag(dec, win)
        total += write_vector(
            out("real_stft_mag"), "real_stft_mag",
            "|numpy.fft.rfft(frame * hann)| for frames at hop 1024, no centering",
            f"{mags.shape[0]} frames x {BINS} bins, row-major by frame",
            mags, layout="row-major: frame 0 bins 0..1024, then frame 1, ...")
        print(f"real slice: {ch}ch @ {sr} Hz -> mono {mono.size} -> decim {dec.size} "
              f"-> {mags.shape[0]} STFT frames")
    else:
        print("no --wav given; real-file vectors skipped", file=sys.stderr)

    print(f"wrote golden vectors to {args.out} ({total} values total)")


if __name__ == "__main__":
    main()
