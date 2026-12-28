#include "bmd_core.h"
#include <cmath>

int bmd_log_attenuation(const float* counts, double i0, int n, double* out_j) {
    // 1) 잘못된 입력이면 BMD_BAD_ARGUMENT 반환  2) 반복문으로 계산  3) BMD_OK 반환
    (void)counts; (void)i0; (void)n; (void)out_j;  // 구현한 뒤 이 줄을 지우세요
    return BMD_NOT_IMPLEMENTED;
}

int bmd_decompose(const double* jl, const double* jh, int n,
                  double r, double mu_bl, double mu_bh, double* out_bmd) {
    // 분모를 반복문 밖에서 한 번만 계산하고, 0에 가까운지 먼저 확인하세요
    (void)jl; (void)jh; (void)n; (void)r; (void)mu_bl; (void)mu_bh; (void)out_bmd;
    return BMD_NOT_IMPLEMENTED;
}

int bmd_roi_stats(const double* bmd, const unsigned char* mask, int n, double pixel_area,
                  double* out_mean, double* out_area, double* out_bmc) {
    // 선택된 픽셀이 없으면 0으로 나누기 전에 BMD_EMPTY_ROI를 반환하세요
    (void)bmd; (void)mask; (void)n; (void)pixel_area; (void)out_mean; (void)out_area; (void)out_bmc;
    return BMD_NOT_IMPLEMENTED;
}
