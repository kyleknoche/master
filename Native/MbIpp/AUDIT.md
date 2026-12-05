# MBIPP v0.1 -> v0.2 audit

Scope: audit, correct, and integrate the native MBIPP library and its C#
interop against the managed reference implementations it's meant to
(eventually) replace. This is the internal companion to the report delivered
in chat; that report is the authoritative summary if the two ever disagree,
but this file has more room for the actual numbers and reasoning.

## Environment constraint, stated up front

This audit was performed in a cloud container with a real C toolchain
(gcc/clang/cmake) but **no .NET SDK and no network path to install one**
(`dot.net` is blocked by this environment's egress policy). The bridge to
Kyle's actual Windows machine (`device_bash`) was down for the whole audit,
same pre-existing issue from a September 8 Windows update, still unresolved
as of this pass - confirmed again at the start of this task via
`device_get_device_info` (folders visible, mount unavailable).

Consequence: **the native C library was actually compiled and tested. The
C# side was not.** Every claim below about the C code is backed by a real
build and a real test run. Every claim about the C# code is backed by careful
manual reading against the now-verified C ABI, not by execution. That gap is
the single largest source of remaining risk and is called out again in the
"Unresolved risk" section.

## 1. Defects found in v0.1

1. **Missing Windows DLL export macros (most severe).** `mbipp.h` declared
   functions with no `__declspec(dllexport)`, and `CMakeLists.txt` never
   defined a build-shared macro to turn one on. A Windows DLL exports
   nothing by default. This would have built "successfully" and then failed
   every single P/Invoke call with `EntryPointNotFoundException` - the DLL
   would load, but nothing in it would be callable. This is exactly the kind
   of failure that looks fine until the first real run.

2. **Peak precision/clamping bug.** `mbippsMax_16s` returned `short* pMax`
   (the raw sample value), but the managed reference
   (`AudioPatternAnalyzer`) computes peak as `Math.Abs(sample / 32768.0)` -
   a normalized double. A true full-scale sample (`-32768`) has
   `abs16 = 32768`, which does not fit in a `short` (max `32767`) - v0.1
   would have silently wrapped or clamped that exact case, corrupting the
   "is this clipped" signal for the loudest, most important samples in a
   bounce.

3. **Struct layout risk.** `MbIppWaveStats` mixed a `short` field with
   `float` fields, which is a real but subtler P/Invoke risk (compiler
   padding assumptions on both sides of the boundary have to agree exactly).
   Fixed as a side effect of fix #2 by making every field `float`.

4. **Silence-threshold off-by-one.** `mbippsSilenceFraction_16s` and the
   combined `mbippsAnalyzeWaveform_16s` used `<=` against the threshold; the
   managed reference uses strict `<` (`absolute < 0.001`). Not reachable at
   the current hardcoded 0.001 threshold with 16-bit samples, but a real
   parity bug for any caller using a different threshold, and exactly the
   kind of thing that "looks equivalent" without being equivalent.

5. **`long` vs `long long` counters.** Internal histogram/counting variables
   used `long`, which is only 32 bits on common Windows C ABIs (LLP64). Not
   a live bug at current buffer sizes (1 MB samples, 256-bucket histogram),
   but a portability landmine for larger buffers. Hardened to `long long`.

No bugs were found in the FFT / spectral-centroid math or in the entropy
formula themselves - both were audited line by line against the managed
algorithms they mirror and passed every targeted test below without changes
beyond the counter-width hardening.

## 2. Verification methodology

An **independent** reference re-implementation was used for every check -
never "call the same code path twice." Two independent references exist:

- `Native/MbIpp/test/test_mbipp.c` - a from-scratch `referenceAnalyze()` in
  C, re-deriving peak/rms/rmsDb/silence/zero-crossing from raw samples,
  used to cross-check the native `mbipps*` functions.
- `Workbench.Bounce/Native/AudioAnalysisBackend.cs` - a from-scratch managed
  C# implementation (including its own independent FFT port) used as the
  runtime fallback, which is itself a second, live parity check every time
  native is unavailable.

Test signals per the spec: silence, a full-scale impulse (both polarities,
to catch the peak clamping bug), constant amplitude, alternating polarity,
a bin-aligned known-frequency sine wave (for zero-leakage spectral centroid
verification), scale-invariance of centroid under amplitude changes, clipped
audio, seeded LCG noise, very short buffers (including length 1), and
invalid arguments (zero/negative length, null pointer, implicitly
non-power-of-two FFT length via the `n < 64` window floor in
`AudioAnalysisBackend`).

## 3. Build and test commands actually executed (native side)

```
cd Native/MbIpp
gcc -std=c11 -Wall -Wextra -O2 -Iinclude src/mbipp_core.c src/mbipp_fft.c test/test_mbipp.c -lm -o test_mbipp
./test_mbipp
```
and, separately, via the real build system:
```
cmake -B build -S . -DCMAKE_BUILD_TYPE=Release
cmake --build build
./build/test_mbipp
nm -D build/libmbipp.so   # confirmed all 11 mbipp* symbols exported
```

Two real compile errors were caught only by actually compiling (not by
review): a missing `#include <stddef.h>` in `mbipp_core.c` (relied on
`<math.h>` transitively defining `NULL`, which isn't portable) and a missing
`#ifndef M_PI` guard in `test_mbipp.c` (not guaranteed by strict C11). Both
fixed; both files now compile clean with `-Wall -Wextra`, zero warnings.

**Result: 97 checks, 0 failures.** Selected results:

- Full-scale negative impulse: peak = 1.000000 exactly (this is the case
  that would have broken under the v0.1 clamping bug).
- Bin-aligned 1000 Hz tone in a 4096-sample window at 44100 Hz: measured
  centroid 1000.01 Hz against an expected 1000 Hz - this is a
  zero-spectral-leakage construction (the tone's period divides the window
  exactly), so a match this tight is a real confirmation the FFT and
  centroid weighting are correct, not a coincidence of a lossy estimate.
- Same tone at 0.1x amplitude: centroid unchanged (1000.01 Hz) - confirms
  centroid is correctly amplitude-invariant (an amplitude-weighted average
  frequency should not depend on overall loudness).
- Silence and pure DC: centroid = 0 Hz in both cases, as expected (no
  magnitude anywhere, or all magnitude in the DC bin which centroid math
  correctly assigns frequency 0 to).
- Entropy known-answer cases: all-identical-bytes -> 0.0 bits exactly;
  one-of-each-of-256-values -> 8.0 bits exactly; 50/50 two-value split ->
  1.0 bit exactly. These are analytically exact expected values, not
  approximations, and matched exactly.

**Not run:** an MSVC build on actual Windows (the target platform this
library will actually run on in production). Linux `gcc`/`clang` confirm the
algorithm and ABI logic are correct; they cannot confirm MSVC accepts the
same C11 constructs identically or that the Windows-specific
`__declspec(dllexport)` path actually produces a loadable, correctly-exported
DLL. That is real residual risk, not a formality - it is the single most
important untested step.

## 4. C# integration (unexecuted - reasoned, not proven)

Files changed:

- `Workbench.Bounce/Native/MbIppInterop.cs` - rewritten to match the
  corrected native ABI: `MbIppWaveStats` is now all-`float`;
  `mbippsMax_16s`/`mbippsCrestFactor_16s` signatures updated to `float`
  peak instead of `short`. Added a `NativeLibrary.SetDllImportResolver`
  registered in a static constructor, with an explicit `ResolveMbIpp`
  fallback that also tries `AppContext.BaseDirectory` directly and a
  repo-relative `Native/MbIpp/dist/<platform library>` path, so loading does
  not depend on a manual copy step having already happened.
- `Workbench.Bounce/Native/AudioAnalysisBackend.cs` (new) - the backend seam.
  Probes native availability once via an actual call to
  `MbIpp.GetLibVersion()` (not just "does the DLL file exist" - a real call,
  so a bad build fails the probe instead of a later real analysis call).
  Exposes `AnalyzeWaveform`, `SpectralCentroidHz`, and `EntropyBits`, each
  native-try/managed-fallback, where a native throw
  (`DllNotFoundException` / `EntryPointNotFoundException` /
  `BadImageFormatException` / `AccessViolationException`) or a non-success
  status code falls through to the managed implementation rather than
  propagating - correctness over "always prefer native."
- `Workbench.Bounce/AudioPatternAnalyzer.cs` - the existing streaming read
  (unchanged: 1 MB chunks, incremental SHA-256 over the raw bytes) now also
  fills a pre-sized `short[]` array as it goes, so the seam gets fed without
  a second file read. After the stream completes, `Analyze` calls
  `AudioAnalysisBackend.AnalyzeWaveform` and `SpectralCentroidHz` once each
  on the full sample array, then classifies loudness/dynamics from those
  results exactly as before. `ClassifyBrightness` now takes the spectral
  centroid in Hz instead of zero-crossing rate (task requirement); the
  1500 Hz / 4000 Hz band edges are explicitly uncalibrated placeholders
  (see README.md).
- `Workbench.Bounce/AudioPatternAnalysis.cs` - added a `SpectralCentroidHz`
  field. All existing fields, names, and units are unchanged;
  `SilencePercent` stays a 0-100 percentage (the seam's `SilenceFraction`
  is 0-1 and is multiplied by 100 at the one call site to preserve that
  contract).
- `Workbench.Bounce/ReasonProjectInterrogator.cs` - `MeasureRegion`'s
  printable-byte-ratio loop is unchanged; its entropy computation is now
  `AudioAnalysisBackend.EntropyBits(bytes, (int)start, sampleLength)` over
  the identical `[start, start + sampleLength)` window the old inline
  histogram loop used, instead of a second histogram built inline.
- `Workbench.Bounce/Workbench.Bounce.csproj` - added a guarded `<None>`
  item group that copies `Native/MbIpp/dist/{mbipp.dll,libmbipp.so,
  libmbipp.dylib}` into the build output when present, so the interop
  resolver finds it next to the running assembly without a manual step.

Everything above was checked by hand against the corrected native ABI
(argument order, types, calling convention, marshaling of `out` parameters
and arrays) and against the exact managed formulas it replaces. It compiles
in the sense that a careful human reading finds no type mismatches, missing
usings, or signature mismatches - but **no `dotnet build` has actually been
run against these files**, and no P/Invoke call has actually crossed the
managed/native boundary on a real CLR. That is the residual risk stated
plainly in the required report.

## 5. Unresolved risk preventing MBIPP from being the authoritative backend

1. **No real Windows/.NET execution.** Neither an MSVC build of the native
   library nor a `dotnet build`/`dotnet run` of `Workbench.Bounce` against
   it has happened. `AudioAnalysisBackend.IsNativeAvailable` has never
   actually been observed to be `true` on a real run - only argued to be
   correct by inspection. This is the blocking item; everything else is
   secondary until this happens once.
2. **Uncalibrated brightness thresholds.** 1500 Hz / 4000 Hz are placeholders
   chosen by ear/convention, not derived from any of Kyle's actual bounces.
   They will very likely need adjusting once real files run through this.
3. **Single-window spectral centroid.** `SpectralCentroidHz` measures one
   representative window from the middle of the track, not a framed/averaged
   analysis across the whole file. Fine as a first cut; a track whose
   brightness changes significantly over its length (e.g., a quiet intro
   into a loud chorus) will get a centroid representative of its middle
   section only, not the whole thing.
4. **No real Intel IPP linkage.** `MBIPP_USE_INTEL_IPP` remains a documented,
   untested switch. Nothing here has been checked against an actual IPP SDK.
