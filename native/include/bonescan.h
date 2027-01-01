#pragma once
// C#에서 부를 수 있도록 C 방식으로 내보냅니다. 실수는 모두 double, 영상은 행 우선(row-major)입니다.
#if defined(_WIN32)
  #if defined(BONESCAN_EXPORTS)
    #define BS_API extern "C" __declspec(dllexport)
  #else
    #define BS_API extern "C" __declspec(dllimport)
  #endif
#else
  #define BS_API extern "C"
#endif

enum BsStatus {
    BS_OK = 0,
    BS_BAD_ARGUMENT = -1,   // 널 포인터, 너무 작은 영상, 숫자가 아닌 값
    BS_NO_TISSUE = -2,      // 조직 영역이 1000픽셀 미만
    BS_SINGULAR = -3,       // 방정식을 풀 수 없음
    BS_NOT_IMPLEMENTED = -99
};

struct BsResult {
    double peak;        // 가장 높은 z 점수
    double max_shift;   // 추정한 움직임의 최댓값(픽셀)
    int row, col;       // 가장 높은 점수의 위치
};

// 조직만 있을 때의 관계 low = c0 + c1*high + c2*high^2 를 최소제곱으로 맞춥니다.
BS_API int bs_fit_tissue(const double* low, const double* high, const unsigned char* mask, int n, double coef[3]);

// out = low - (c0 + c1*high + c2*high^2)
BS_API int bs_bone_signal(const double* low, const double* high, const double coef[3], int n, double* out);

// 1.4826 * median(|x - median(x)|)
BS_API int bs_robust_sigma(const double* values, int n, double* out_sigma);

// [gxx gxy; gxy gyy][u; v] = [gxr; gyr]
BS_API int bs_solve_shift(double gxx, double gxy, double gyy, double gxr, double gyr, double* u, double* v);

// 전체 처리. out_score와 out_bone의 길이는 rows*cols. bonescan/core.py의 analyze(mode="dual")와 같은 계산입니다.
BS_API int bs_analyze(const double* low, const double* high, int rows, int cols, double* out_score, double* out_bone, BsResult* out);
