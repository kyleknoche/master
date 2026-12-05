cmake_minimum_required(VERSION 3.20)
project(mbdsp C)

set(CMAKE_C_STANDARD 11)
set(CMAKE_C_STANDARD_REQUIRED ON)

# ---------------------------------------------------------------- library --

add_library(mbdsp STATIC
    src/mbdsp_fft.c
    src/mbdsp_pipeline.c
)
target_include_directories(mbdsp PUBLIC include PRIVATE src)

if (MSVC)
    target_compile_options(mbdsp PRIVATE /W4 /O2 /fp:precise)
else()
    # -O3 for the butterfly and FIR loops; -ffast-math is deliberately NOT set,
    # because it would let the compiler reassociate float arithmetic and the
    # golden-vector tolerances here are tight enough to notice.
    target_compile_options(mbdsp PRIVATE -Wall -Wextra -O3)
endif()

# Land the shared build at a fixed, generator-agnostic path if one is asked for.
option(MBDSP_BUILD_SHARED_LIB "Also build mbdsp as a shared library" OFF)
if (MBDSP_BUILD_SHARED_LIB)
    add_library(mbdsp_shared SHARED src/mbdsp_fft.c src/mbdsp_pipeline.c)
    target_include_directories(mbdsp_shared PUBLIC include PRIVATE src)
    target_compile_definitions(mbdsp_shared PRIVATE MBDSP_BUILD_SHARED)
    set_target_properties(mbdsp_shared PROPERTIES
        OUTPUT_NAME mbdsp
        RUNTIME_OUTPUT_DIRECTORY "${CMAKE_SOURCE_DIR}/dist"
        LIBRARY_OUTPUT_DIRECTORY "${CMAKE_SOURCE_DIR}/dist")
    if (MSVC AND NOT CMAKE_GENERATOR_PLATFORM)
        set(CMAKE_GENERATOR_PLATFORM x64 CACHE STRING "" FORCE)
    endif()
endif()

# ------------------------------------------------------------------ tests --

option(MBDSP_BUILD_TESTS "Build the golden-vector verification harness" ON)
if (MBDSP_BUILD_TESTS)
    add_executable(test_mbdsp test/test_mbdsp.c)
    target_link_libraries(test_mbdsp PRIVATE mbdsp)
    if (NOT MSVC)
        target_link_libraries(test_mbdsp PRIVATE m)
    endif()

    enable_testing()
    # Run from the source dir so the committed golden vectors resolve.
    add_test(NAME golden_vectors
             COMMAND test_mbdsp "${CMAKE_SOURCE_DIR}/test/golden")
endif()

# ------------------------------------------------------------------ tools --

option(MBDSP_BUILD_TOOLS "Build the real-file dump driver" ON)
if (MBDSP_BUILD_TOOLS)
    add_executable(mbdsp_dump tools/mbdsp_dump.c)
    target_link_libraries(mbdsp_dump PRIVATE mbdsp)
    if (NOT MSVC)
        target_link_libraries(mbdsp_dump PRIVATE m)
    endif()
endif()
