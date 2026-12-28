#pragma once
// C#에서 부를 수 있도록 C 방식으로 내보냅니다. 이 파일은 고치지 않아도 됩니다.
#if defined(_WIN32)
  #if defined(BMD_EXPORTS)
    #define BMD_API extern "C" __declspec(dllexport)
  #else
    #define BMD_API extern "C" __declspec(dllimport)
  #endif
#else
  #define BMD_API extern "C"
#endif

enum BmdStatus {
    BMD_OK = 0,
    BMD_BAD_ARGUMENT = -1,   // 널 포인터, n <= 0, i0 <= 0, pixel_area <= 0
    BMD_SINGULAR = -2,       // 분모가 0에 가까움
    BMD_EMPTY_ROI = -3,      // 마스크에 선택된 픽셀이 없음
    BMD_NOT_IMPLEMENTED = -99
};

// J = ln(i0 / counts). counts가 1보다 작으면 1로 바꿉니다.
BMD_API int bmd_log_attenuation(const float* counts, double i0, int n, double* out_j);

// BMD = (JL - r*JH) / (mu_bl - r*mu_bh). |분모| < 1e-9 이면 BMD_SINGULAR
BMD_API int bmd_decompose(const double* jl, const double* jh, int n,
                          double r, double mu_bl, double mu_bh, double* out_bmd);

// mask가 0이 아닌 픽셀만 사용합니다. pixel_area 단위는 cm^2
BMD_API int bmd_roi_stats(const double* bmd, const unsigned char* mask, int n, double pixel_area,
                          double* out_mean, double* out_area, double* out_bmc);
