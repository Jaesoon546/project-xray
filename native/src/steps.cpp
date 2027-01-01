// 알고리즘의 핵심 계산. 직접 구현하는 파일입니다.
#include "bonescan.h"
#include <algorithm>
#include <cmath>
#include <vector>

// 길이가 n인 배열의 중앙값. 개수가 짝수면 가운데 두 값의 평균 (numpy와 같음)
static double median(std::vector<double> v) {
    const size_t k = v.size() / 2;
    std::nth_element(v.begin(), v.begin() + k, v.end());
    const double hi = v[k];
    return v.size() % 2 ? hi : 0.5 * (hi + *std::max_element(v.begin(), v.begin() + k));
}

int bs_bone_signal(const double* low, const double* high, const double coef[3], int n, double* out) {
    // [직접 구현 7] 널 포인터나 n <= 0이면 BS_BAD_ARGUMENT를 돌려줍니다. 계산은 core.py의 bone_signal과 같습니다.
    (void)low; (void)high; (void)coef; (void)n; (void)out;  // 구현한 뒤 이 줄은 지웁니다
    return BS_NOT_IMPLEMENTED;
}

int bs_robust_sigma(const double* values, int n, double* out_sigma) {
    // [직접 구현 8] std::vector<double> v(values, values + n); 으로 복사한 뒤 위의 median을 두 번 씁니다.
    (void)values; (void)n; (void)out_sigma; (void)median;
    return BS_NOT_IMPLEMENTED;
}

int bs_solve_shift(double gxx, double gxy, double gyy, double gxr, double gyr, double* u, double* v) {
    // [직접 구현 9] 행렬식의 절댓값이 1e-300보다 크지 않으면 BS_SINGULAR를 돌려줍니다.
    (void)gxx; (void)gxy; (void)gyy; (void)gxr; (void)gyr; (void)u; (void)v;
    return BS_NOT_IMPLEMENTED;
}
