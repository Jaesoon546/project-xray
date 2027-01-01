// bonescan/core.py의 analyze를 옮긴 것입니다. 경계 처리와 계산 순서를 scipy에 맞췄습니다.
#include "bonescan.h"
#include <algorithm>
#include <cmath>
#include <utility>
#include <vector>

namespace {
using Image = std::vector<double>;
using Mask = std::vector<unsigned char>;

// core.py의 Params와 같은 값
constexpr double kTissueMin = 0.06, kMotionSigma = 20, kSignalSigma = 2.5, kBackgroundSigma = 12;
constexpr int kErodePx = 4, kMotionIter = 4, kFitRounds = 3, kMinTissue = 1000;

struct Failure { int status; };
void require(int status) { if (status != BS_OK) throw Failure{status}; }

// 경계에서 거울처럼 접는 위치 (scipy의 reflect: d c b a | a b c d | d c b a)
int reflect(int i, int n) {
    const int period = 2 * n;
    i %= period;
    if (i < 0) i += period;
    return i < n ? i : period - 1 - i;
}

Image gaussian(const Image& in, int rows, int cols, double sigma) {
    const int radius = static_cast<int>(4.0 * sigma + 0.5);
    std::vector<double> k(radius + 1);
    double sum = 0;
    for (int i = 0; i <= radius; ++i) { k[i] = std::exp(-0.5 * i * i / (sigma * sigma)); sum += i ? 2 * k[i] : k[i]; }
    for (double& v : k) v /= sum;

    Image tmp(in.size()), out(in.size());
    for (int r = 0; r < rows; ++r) {  // 세로 방향
        double* dst = &tmp[static_cast<size_t>(r) * cols];
        const double* mid = &in[static_cast<size_t>(r) * cols];
        for (int c = 0; c < cols; ++c) dst[c] = k[0] * mid[c];
        for (int i = 1; i <= radius; ++i) {
            const double* a = &in[static_cast<size_t>(reflect(r - i, rows)) * cols];
            const double* b = &in[static_cast<size_t>(reflect(r + i, rows)) * cols];
            for (int c = 0; c < cols; ++c) dst[c] += k[i] * (a[c] + b[c]);
        }
    }
    std::vector<double> line(cols + 2 * static_cast<size_t>(radius));
    for (int r = 0; r < rows; ++r) {  // 가로 방향
        const double* src = &tmp[static_cast<size_t>(r) * cols];
        double* dst = &out[static_cast<size_t>(r) * cols];
        for (int c = -radius; c < cols + radius; ++c) line[c + radius] = src[reflect(c, cols)];
        const double* mid = line.data() + radius;
        for (int c = 0; c < cols; ++c) dst[c] = k[0] * mid[c];
        for (int i = 1; i <= radius; ++i)
            for (int c = 0; c < cols; ++c) dst[c] += k[i] * (mid[c - i] + mid[c + i]);
    }
    return out;
}

Mask tissue_mask(const double* high, int rows, int cols) {
    Mask m(static_cast<size_t>(rows) * cols);
    for (size_t i = 0; i < m.size(); ++i) m[i] = high[i] > kTissueMin;
    for (int t = 0; t < kErodePx; ++t) {  // 상하좌우가 모두 조직인 픽셀만 남김
        Mask e(m.size(), 0);
        for (int r = 1; r < rows - 1; ++r)
            for (int c = 1; c < cols - 1; ++c) {
                const size_t i = static_cast<size_t>(r) * cols + c;
                e[i] = m[i] && m[i - 1] && m[i + 1] && m[i - cols] && m[i + cols];
            }
        m.swap(e);
    }
    return m;
}

Image pick(const Image& x, const Mask& mask) {
    Image v;
    v.reserve(x.size());
    for (size_t i = 0; i < x.size(); ++i) if (mask[i]) v.push_back(x[i]);
    return v;
}

double median(Image v) {
    const size_t k = v.size() / 2;
    std::nth_element(v.begin(), v.begin() + k, v.end());
    const double hi = v[k];
    return v.size() % 2 ? hi : 0.5 * (hi + *std::max_element(v.begin(), v.begin() + k));
}

double sigma_of(const Image& v) {
    double s = 0;
    require(bs_robust_sigma(v.data(), static_cast<int>(v.size()), &s));
    return s;
}

double fit_robust(const double* low, const Image& high, const Mask& mask, double coef[3]) {
    const int n = static_cast<int>(high.size());
    Mask use = mask;
    Image r(high.size());
    double sigma = 0;
    for (int t = 0; t < kFitRounds; ++t) {
        require(bs_fit_tissue(low, high.data(), use.data(), n, coef));
        require(bs_bone_signal(low, high.data(), coef, n, r.data()));
        sigma = sigma_of(pick(r, mask));
        for (int i = 0; i < n; ++i) use[i] = mask[i] && std::fabs(r[i]) < 3 * sigma;
    }
    return sigma;
}

// 이웃한 네 픽셀로 보간. 영상 밖은 가장 가까운 가장자리 값
double sample(const double* im, int rows, int cols, double y, double x) {
    y = std::clamp(y, 0.0, rows - 1.0);
    x = std::clamp(x, 0.0, cols - 1.0);
    const int r = std::min(static_cast<int>(y), rows - 2), c = std::min(static_cast<int>(x), cols - 2);
    const double fy = y - r, fx = x - c;
    const double* p = im + static_cast<size_t>(r) * cols + c;
    return (1 - fy) * ((1 - fx) * p[0] + fx * p[1]) + fy * ((1 - fx) * p[cols] + fx * p[cols + 1]);
}

Image align_high(const double* low, const double* high, const Mask& mask, int rows, int cols, double& max_shift) {
    const size_t n = mask.size();
    Image moved(high, high + n), u(n, 0.0), v(n, 0.0);
    const Image low_smooth = gaussian(Image(low, low + n), rows, cols, 1);
    for (int t = 0; t < kMotionIter; ++t) {
        double c[3];
        const double sigma = fit_robust(low, moved, mask, c);
        Image f(n);
        for (size_t i = 0; i < n; ++i) f[i] = c[0] + c[1] * moved[i] + c[2] * moved[i] * moved[i];
        f = gaussian(f, rows, cols, 1);
        Image xx(n), xy(n), yy(n), xr(n), yr(n);
        for (int r = 0; r < rows; ++r)
            for (int k = 0; k < cols; ++k) {
                const size_t i = static_cast<size_t>(r) * cols + k;
                if (!mask[i]) continue;  // 가중치 0
                // 마스크는 가장자리에서 떨어져 있으므로 항상 양옆 픽셀이 있습니다
                const double gy = 0.5 * (f[i + cols] - f[i - cols]), gx = 0.5 * (f[i + 1] - f[i - 1]);
                const double res = low_smooth[i] - f[i], q = res / (4 * sigma), w = 1 / (1 + q * q);
                xx[i] = w * gx * gx; xy[i] = w * gx * gy; yy[i] = w * gy * gy; xr[i] = w * gx * res; yr[i] = w * gy * res;
            }
        for (Image* p : {&xx, &xy, &yy, &xr, &yr}) *p = gaussian(*p, rows, cols, kMotionSigma);
        Image trace(n);
        for (size_t i = 0; i < n; ++i) trace[i] = xx[i] + yy[i];
        const double ridge = std::max(1e-3 * median(pick(trace, mask)), 1e-7);
        for (int r = 0; r < rows; ++r)
            for (int k = 0; k < cols; ++k) {
                const size_t i = static_cast<size_t>(r) * cols + k;
                double du, dv;
                require(bs_solve_shift(xx[i] + ridge, xy[i], yy[i] + ridge, xr[i], yr[i], &du, &dv));
                u[i] += du; v[i] += dv;
                moved[i] = sample(high, rows, cols, r + v[i], k + u[i]);
            }
    }
    max_shift = 0;
    for (size_t i = 0; i < n; ++i) if (mask[i]) max_shift = std::max(max_shift, std::hypot(u[i], v[i]));
    return moved;
}

Image local_mean(const Image& x, const Mask& mask, int rows, int cols, double sigma) {
    Image a(x.size()), m(mask.begin(), mask.end());
    for (size_t i = 0; i < x.size(); ++i) a[i] = mask[i] ? x[i] : 0.0;
    a = gaussian(a, rows, cols, sigma);
    m = gaussian(m, rows, cols, sigma);
    for (size_t i = 0; i < a.size(); ++i) a[i] /= std::max(m[i], 1e-6);
    return a;
}
}  // namespace

int bs_fit_tissue(const double* low, const double* high, const unsigned char* mask, int n, double coef[3]) {
    if (!low || !high || !mask || !coef || n <= 0) return BS_BAD_ARGUMENT;
    // 정규방정식 (A^T A) c = A^T y 를 만들어 가우스 소거로 풉니다.
    double s[5] = {}, t[3] = {};
    for (int i = 0; i < n; ++i) {
        if (!mask[i]) continue;
        const double x = high[i], x2 = x * x, y = low[i];
        s[0] += 1; s[1] += x; s[2] += x2; s[3] += x2 * x; s[4] += x2 * x2;
        t[0] += y; t[1] += x * y; t[2] += x2 * y;
    }
    double a[3][4] = {{s[0], s[1], s[2], t[0]}, {s[1], s[2], s[3], t[1]}, {s[2], s[3], s[4], t[2]}};
    for (int k = 0; k < 3; ++k) {
        int p = k;
        for (int i = k + 1; i < 3; ++i) if (std::fabs(a[i][k]) > std::fabs(a[p][k])) p = i;
        if (!(std::fabs(a[p][k]) > 1e-12 * s[0])) return BS_SINGULAR;
        std::swap(a[k], a[p]);
        for (int i = k + 1; i < 3; ++i) {
            const double f = a[i][k] / a[k][k];
            for (int j = k; j < 4; ++j) a[i][j] -= f * a[k][j];
        }
    }
    for (int k = 2; k >= 0; --k) {
        double v = a[k][3];
        for (int j = k + 1; j < 3; ++j) v -= a[k][j] * coef[j];
        coef[k] = v / a[k][k];
    }
    return BS_OK;
}

int bs_analyze(const double* low, const double* high, int rows, int cols, double* out_score, double* out_bone, BsResult* out) {
    if (!low || !high || !out_score || !out_bone || !out || rows < 16 || cols < 16 || rows > 4096 || cols > 4096)
        return BS_BAD_ARGUMENT;
    try {
        const int n = rows * cols;
        for (int i = 0; i < n; ++i) if (!std::isfinite(low[i]) || !std::isfinite(high[i])) return BS_BAD_ARGUMENT;
        const Mask mask = tissue_mask(high, rows, cols);
        if (std::count(mask.begin(), mask.end(), 1) < kMinTissue) return BS_NO_TISSUE;
        const Image moved = align_high(low, high, mask, rows, cols, out->max_shift);
        double coef[3];
        fit_robust(low, moved, mask, coef);
        Image bone(n);
        require(bs_bone_signal(low, moved.data(), coef, n, bone.data()));
        Image d = local_mean(bone, mask, rows, cols, kSignalSigma);
        const Image bg = local_mean(bone, mask, rows, cols, kBackgroundSigma);
        for (int i = 0; i < n; ++i) d[i] -= bg[i];
        const Image inside = pick(d, mask);
        const double mid = median(inside), sigma = sigma_of(inside);
        if (!(sigma > 0)) return BS_SINGULAR;
        int best = 0;
        for (int i = 0; i < n; ++i) {
            out_bone[i] = bone[i];
            out_score[i] = mask[i] ? (d[i] - mid) / sigma : 0.0;
            if (out_score[i] > out_score[best]) best = i;
        }
        out->peak = out_score[best];
        out->row = best / cols;
        out->col = best % cols;
        return BS_OK;
    } catch (const Failure& f) {
        return f.status;
    } catch (...) {
        return BS_SINGULAR;
    }
}
