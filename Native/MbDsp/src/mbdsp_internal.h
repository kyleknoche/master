/* Internal layout shared between MBDSP translation units. Not installed. */
#ifndef MBDSP_INTERNAL_H
#define MBDSP_INTERNAL_H

#include "mbdsp.h"

#define MBDSP_HALF (MBDSP_FFT_SIZE / 2)   /* 1024: size of the packed complex FFT */

struct MbDspContext {
    int    decimFactor;
    int    firTaps;
    int    firCenter;   /* (firTaps-1)/2, the exact integer group delay */

    float* fir;         /* firTaps                        anti-alias lowpass       */
    float* window;      /* MBDSP_FFT_SIZE                 periodic Hann            */
    float* twRe;        /* MBDSP_HALF/2                   cos(-2*pi*k/MBDSP_HALF)  */
    float* twIm;        /* MBDSP_HALF/2                   sin(-2*pi*k/MBDSP_HALF)  */
    float* utwRe;       /* MBDSP_HALF                     cos(-2*pi*k/MBDSP_FFT_SIZE) */
    float* utwIm;       /* MBDSP_HALF                     sin(-2*pi*k/MBDSP_FFT_SIZE) */
    int*   brev;        /* MBDSP_HALF                     bit-reversal permutation */

    float* zRe;         /* MBDSP_HALF                     FFT scratch              */
    float* zIm;         /* MBDSP_HALF                     FFT scratch              */
    float* frame;       /* MBDSP_FFT_SIZE                 windowed-frame scratch   */
    float* binRe;       /* MBDSP_BINS                     spectrum scratch         */
    float* binIm;       /* MBDSP_BINS                     spectrum scratch         */
};

#endif /* MBDSP_INTERNAL_H */
