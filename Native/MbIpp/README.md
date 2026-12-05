# MBIPP (Mouthbreather Integrated Performance Primitives)

A small native C library for the audio/binary math `Workbench.Bounce` used to do
entirely in managed, scalar, one-pass-per-metric C# (`AudioPatternAnalyzer.cs`,
`ReasonProjectInterrogator.cs`). Function names and status-code style mirror
Intel IPP's `ipps*` naming on purpose, so a real IPP backend could sit behind
the same calls later without touching callers.

**Status: v0.2, audited and wired in.** See `AUDIT.md` in this folder for the
full audit report - what was checked, what was wrong in v0.1, what was fixed,
and exactly what remains unverified. Read that before trusting this line by
itself.

## What's actually here right now

- `mbippsMax_16s`, `mbippsRMS_16s`, `mbippsSilenceFraction_16s`,
  `mbippsZeroCrossingRate_16s`, `mbippsCrestFactor_16s` - the same stats
  `AudioPatternAnalyzer.Analyze` computes, as separate native primitives.
- `mbippsAnalyzeWaveform_16s` - all of the above in one pass over the buffer.
  This is what `AudioAnalysisBackend.AnalyzeWaveform` calls.
- `mbippsEntropy_8u` - the byte-histogram Shannon entropy
  `ReasonProjectInterrogator.MeasureRegion` uses for opaque-region
  classification. Now called from both `AudioAnalysisBackend.EntropyBits`
  (native path) and its managed fallback (same histogram/log2 formula).
- `mbippsFFTFwd_R_32f` / `mbippsMagnitude_32fc` / `mbippsSpectralCentroid_32f` -
  a real radix-2 FFT and spectral centroid. `AudioPatternAnalyzer` now uses
  this (via `AudioAnalysisBackend.SpectralCentroidHz`) as the actual
  "brightness" measurement, replacing the old zero-crossing-rate proxy.

## Wired in (as of v0.2)

- `Workbench.Bounce/Native/MbIppInterop.cs` - the raw P/Invoke bindings.
- `Workbench.Bounce/Native/AudioAnalysisBackend.cs` - the backend seam.
  `AudioPatternAnalyzer` and `ReasonProjectInterrogator` call into this class,
  not into `MbIpp`/native code directly. It probes native availability once
  (a real call to `MbIpp.GetLibVersion()`, wrapped in try/catch for
  `DllNotFoundException`, `EntryPointNotFoundException`, and
  `BadImageFormatException`) and silently uses an independent managed
  implementation - not "call native twice" - whenever native isn't available
  or a specific native call throws at runtime. Callers never need to know or
  branch on which backend actually ran.
- `Workbench.Bounce.csproj` copies `dist/mbipp.dll` (or `libmbipp.so` /
  `libmbipp.dylib`) into the build output automatically, guarded by
  `Exists()` so a machine that hasn't built this library yet still builds and
  runs fine on the managed fallback alone.

## What is NOT here

- No real Intel IPP backend. `MBIPP_USE_INTEL_IPP` exists as a documented
  on/off switch in `CMakeLists.txt` and every function has a slot for a
  `#ifdef MBIPP_USE_INTEL_IPP` branch, but nobody has written those branches
  against an actual IPP SDK yet, and the `find_package(IPP)` call has never
  been tested against a real install. `MBIPP_USE_INTEL_IPP=ON` only affects
  linking today, not behavior.
- **No verified Windows/.NET build or run.** The native C code has been
  compiled and unit-tested for real (gcc/clang, Linux, 97/0 checks passing -
  see `AUDIT.md`), but nobody has run `cmake --build` with MSVC on Windows,
  and nobody has run the .NET side (P/Invoke calls into the resulting DLL)
  at all - there was no `dotnet` SDK available in the environment this audit
  was done in. Until that happens, treat the C# integration as carefully
  reasoned, not proven. `AUDIT.md` is explicit about this.
- Calibrated brightness thresholds. `AudioPatternAnalyzer.ClassifyBrightness`
  now buckets by spectral-centroid Hz (1500 / 4000 Hz edges) instead of
  zero-crossing rate, but those two numbers are placeholders, not derived
  from any labeled corpus of real bounces.

## Building the native library

```powershell
cd Native\MbIpp
cmake -B build -S .
cmake --build build --config Release
```

This lands the built shared library at a fixed path regardless of generator:
`Native\MbIpp\dist\mbipp.dll` (or `.so`/`.dylib`). `Workbench.Bounce.csproj`
copies it from exactly that path into the build output - no manual copy step
needed once it's built there.

## Running the native test suite

```powershell
cd Native\MbIpp
cmake -B build -S . -DMBIPP_BUILD_TESTS=ON
cmake --build build --config Release
.\build\Release\test_mbipp.exe
```

(`MBIPP_BUILD_TESTS` defaults to `ON`.) On Linux/macOS this is
`cmake -B build -S . && cmake --build build && ./build/test_mbipp`. See
`AUDIT.md` for what this suite actually checks and its last known result.

## Suggested next real step

Get an actual Windows build (MSVC via the CMake commands above) and an
actual `dotnet build`/`dotnet run` of `Workbench.Bounce` on a real WAV file,
then compare `AudioAnalysisBackend.IsNativeAvailable` (should be `true`) and
the resulting `AudioPatternAnalysis` values against a run with `dist/`
temporarily renamed away (forcing the managed fallback). They should match
to the tolerances documented in `AUDIT.md`. That's the one verification step
this audit could not perform itself.
