#!/usr/bin/env python3
"""
End-to-end verification of the C pipeline against a live SciPy oracle, over a
WHOLE real audio file rather than the committed slice.

mbdsp_dump writes mono.f32 / decim.f32 / stft.f32 / meta.txt for a WAV; this
recomputes each stage from the original WAV using NumPy/SciPy and reports the
error of every stage against its own tolerance.

Usage:
    python3 verify_real.py --wav path/to/file.wav --dump path/to/dump-dir
"""

import argparse
import os
import sys
import wave

import numpy as np
from scipy import signal

N = 2048
HOP = 1024
BINS = N // 2 + 1

# Tolerances, matched to test_mbdsp.c and justified there.
TOL_MONO_ABS      = 1e-7    # exact int16 sum, one rounding at the 0.5/32768 scale
TOL_DECIM_RELPEAK = 1e-6    # float32 accumulation over 129 taps
TOL_STFT_RELPEAK  = 2e-6    # full chain in float32


def read_meta(path):
    meta = {}
    with open(path, encoding="utf-8") as f:
        for line in f:
            parts = line.split()
            if len(parts) >= 2:
                try:
                    meta[parts[0]] = int(parts[1])
                except ValueError:
                    meta[parts[0]] = parts[1]
    return meta


def report(label, op, got, want, tol_abs=0.0, tol_relpeak=0.0):
    got = np.asarray(got, dtype=np.float64).ravel()
    want = np.asarray(want, dtype=np.float64).ravel()
    if got.size != want.size:
        print(f"[ FAIL ] {label}\n         size {got.size} != oracle {want.size}")
        return False

    err = np.abs(got - want)
    peak = np.abs(want).max()
    max_abs = float(err.max())
    rel_peak = float(max_abs / peak) if peak > 0 else 0.0
    idx = int(err.argmax())

    ok = True
    if tol_abs > 0 and max_abs > tol_abs:
        ok = False
    if tol_relpeak > 0 and rel_peak > tol_relpeak:
        ok = False

    tol_txt = []
    if tol_abs > 0:
        tol_txt.append(f"{tol_abs:.2e} absolute")
    if tol_relpeak > 0:
        tol_txt.append(f"{tol_relpeak:.2e} relative-to-peak")

    print(f"{'[ PASS ]' if ok else '[ FAIL ]'} {label}")
    print(f"         op        : {op}")
    print(f"         tolerance : {' / '.join(tol_txt)}")
    print(f"         measured  : max abs {max_abs:.3e} | rel-to-peak {rel_peak:.3e} "
          f"(peak {peak:.4g}) | n={got.size}")
    if not ok:
        print(f"         WORST idx {idx}: got {got[idx]!r}  want {want[idx]!r}")
    return ok


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--wav", required=True)
    ap.add_argument("--dump", required=True)
    args = ap.parse_args()

    meta = read_meta(os.path.join(args.dump, "meta.txt"))
    factor = meta["decimFactor"]
    channels = meta["channels"]

    with wave.open(args.wav, "rb") as w:
        sr = w.getframerate()
        nframes = w.getnframes()
        raw = w.readframes(nframes)
    pcm = np.frombuffer(raw, dtype="<i2")

    print(f"oracle: {args.wav}")
    print(f"  {channels} ch @ {sr} Hz, {nframes} frames, decimation {factor}")
    print()

    ok = True

    # --- stage 1: downmix -------------------------------------------------
    mono_ref = (pcm.reshape(-1, channels).astype(np.float64) / 32768.0).mean(axis=1)
    mono_got = np.fromfile(os.path.join(args.dump, "mono.f32"), dtype="<f4")
    ok &= report("downmix over the whole file",
                 "(pcm.reshape(-1,ch)/32768.0).mean(axis=1)",
                 mono_got, mono_ref, tol_abs=TOL_MONO_ABS)

    # --- stage 2: decimation ---------------------------------------------
    taps = 32 * factor + 1
    fir = signal.firwin(taps, 0.9 / factor, window="hamming")
    c = (taps - 1) // 2
    full = np.convolve(mono_ref, fir)
    dec_ref = full[c:c + mono_ref.size][::factor]
    dec_got = np.fromfile(os.path.join(args.dump, "decim.f32"), dtype="<f4")
    ok &= report(f"decimation {sr} -> {sr/factor:.0f} Hz over the whole file",
                 f"np.convolve(mono, firwin({taps}, 0.9/{factor}, 'hamming'))"
                 f"[{c}:{c}+len][::{factor}]",
                 dec_got, dec_ref, tol_relpeak=TOL_DECIM_RELPEAK)

    # --- stage 3: STFT ----------------------------------------------------
    win = signal.get_window("hann", N, fftbins=True)
    n_frames = 0 if dec_ref.size < N else 1 + (dec_ref.size - N) // HOP
    stft_got = np.fromfile(os.path.join(args.dump, "stft.f32"), dtype="<f4")
    if stft_got.size != n_frames * BINS:
        print(f"[ FAIL ] STFT size {stft_got.size} != expected {n_frames*BINS}")
        return 1

    # Computed against the ORACLE's own decimated signal, so this measures the
    # whole chain's accumulated error, not just the FFT stage in isolation.
    stft_ref = np.empty((n_frames, BINS), dtype=np.float64)
    for t in range(n_frames):
        seg = dec_ref[t * HOP: t * HOP + N] * win
        stft_ref[t] = np.abs(np.fft.rfft(seg))

    ok &= report(f"STFT, {n_frames} frames x {BINS} bins (full chain)",
                 "|rfft(frame * hann)| at hop 1024, no centering",
                 stft_got, stft_ref, tol_relpeak=TOL_STFT_RELPEAK)

    print()
    print(f"frames: {n_frames}  ({n_frames * HOP / (sr/factor):.1f} s of audio at "
          f"{(sr/factor)/HOP:.2f} frames/sec)")
    print("ALL STAGES PASS" if ok else "FAILURES PRESENT")
    return 0 if ok else 1


if __name__ == "__main__":
    sys.exit(main())
