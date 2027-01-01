#include "bmd_core.h"
#include <algorithm>
#include <cmath>

int bmd_log_attenuation(const float* counts, double i0, int n, double* out_j) {
    if (!counts || !out_j || n <= 0 || !(i0 > 0)) return BMD_BAD_ARGUMENT;
    for (int i = 0; i < n; ++i)
        out_j[i] = std::log(i0 / std::max(static_cast<double>(counts[i]), 1.0));
    return BMD_OK;
}

int bmd_decompose(const double* jl, const double* jh, int n,
                  double r, double mu_bl, double mu_bh, double* out_bmd) {
    if (!jl || !jh || !out_bmd || n <= 0) return BMD_BAD_ARGUMENT;
    const double denom = mu_bl - r * mu_bh;
    if (!(std::fabs(denom) >= 1e-9)) return BMD_SINGULAR;
    for (int i = 0; i < n; ++i)
        out_bmd[i] = (jl[i] - r * jh[i]) / denom;
    return BMD_OK;
}

int bmd_roi_stats(const double* bmd, const unsigned char* mask, int n, double pixel_area,
                  double* out_mean, double* out_area, double* out_bmc) {
    if (!bmd || !mask || !out_mean || !out_area || !out_bmc || n <= 0 || !(pixel_area > 0))
        return BMD_BAD_ARGUMENT;
    double sum = 0.0;
    int count = 0;
    for (int i = 0; i < n; ++i) {
        if (mask[i]) { sum += bmd[i]; ++count; }
    }
    if (count == 0) return BMD_EMPTY_ROI;
    *out_mean = sum / count;
    *out_area = count * pixel_area;
    *out_bmc = *out_mean * *out_area;
    return BMD_OK;
}
