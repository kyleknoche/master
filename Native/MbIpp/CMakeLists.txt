cmake_minimum_required(VERSION 3.20)
project(mbipp C)

set(CMAKE_C_STANDARD 11)
set(CMAKE_C_STANDARD_REQUIRED ON)

# When ON, this is meant to link a real Intel IPP install instead of the portable
# fallback below. NOTE: the find_package/link wiring here is a placeholder - nobody
# has verified it against a real IPP SDK yet. Leave this OFF (the default) until
# that's actually been done; every mbipps* function only has a fallback body today.
option(MBIPP_USE_INTEL_IPP "Link against a real Intel IPP install instead of the portable fallback" OFF)

add_library(mbipp SHARED
    src/mbipp_core.c
    src/mbipp_fft.c
)

target_include_directories(mbipp PUBLIC include)

# Land the built shared library at a fixed, generator-agnostic path regardless of
# whether this is a single-config (Makefiles/Ninja) or multi-config (Visual Studio)
# generator, so Workbench.Bounce.csproj can copy from one known relative location
# instead of a developer-machine-specific build\Debug\... path.
set(MBIPP_DIST_DIR "${CMAKE_SOURCE_DIR}/dist")
set_target_properties(mbipp PROPERTIES
    RUNTIME_OUTPUT_DIRECTORY "${MBIPP_DIST_DIR}"
    RUNTIME_OUTPUT_DIRECTORY_DEBUG "${MBIPP_DIST_DIR}"
    RUNTIME_OUTPUT_DIRECTORY_RELEASE "${MBIPP_DIST_DIR}"
    LIBRARY_OUTPUT_DIRECTORY "${MBIPP_DIST_DIR}"
    LIBRARY_OUTPUT_DIRECTORY_DEBUG "${MBIPP_DIST_DIR}"
    LIBRARY_OUTPUT_DIRECTORY_RELEASE "${MBIPP_DIST_DIR}"
)

# Required for symbols to actually be exported on Windows (a DLL exports nothing
# by default without __declspec(dllexport)) - see the MBIPP_API macro in mbipp.h.
# v0.1 of this file never defined this, so v0.1's DLL would have built "successfully"
# while exposing zero callable entry points to P/Invoke.
target_compile_definitions(mbipp PRIVATE MBIPP_BUILD_SHARED)

# .NET on Windows for this repo (net10.0) runs as x64 by default; the native DLL's
# architecture must match the hosting process or P/Invoke fails with
# BadImageFormatException. Force x64 on the Visual Studio generator so a default
# `cmake -B build -S .` doesn't silently produce a Win32 build.
if (MSVC)
    if (NOT CMAKE_GENERATOR_PLATFORM)
        set(CMAKE_GENERATOR_PLATFORM x64 CACHE STRING "" FORCE)
    endif()
endif()

if (MBIPP_USE_INTEL_IPP)
    find_package(IPP REQUIRED)
    target_link_libraries(mbipp PRIVATE IPP::ipps IPP::ippcore)
    target_compile_definitions(mbipp PRIVATE MBIPP_USE_INTEL_IPP=1)
    message(STATUS "mbipp: MBIPP_USE_INTEL_IPP is ON, but no function bodies delegate to IPP yet - this only affects linking.")
else()
    message(STATUS "mbipp: building portable fallback (no Intel IPP)")
endif()

if (MSVC)
    target_compile_options(mbipp PRIVATE /W4)
else()
    target_compile_options(mbipp PRIVATE -Wall -Wextra -O2)
endif()

# Optional: build the parity/correctness test harness alongside the library.
option(MBIPP_BUILD_TESTS "Build the test_mbipp correctness harness" ON)
if (MBIPP_BUILD_TESTS)
    add_executable(test_mbipp test/test_mbipp.c src/mbipp_core.c src/mbipp_fft.c)
    target_include_directories(test_mbipp PRIVATE include)
    target_link_libraries(test_mbipp PRIVATE m)
endif()
