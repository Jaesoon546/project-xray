// 손으로 확인할 수 있는 작은 값과, Python이 만든 기준값(samples/*.ref)으로 C++ 결과를 시험합니다.
#include "bonescan.h"
#include <algorithm>
#include <chrono>
#include <cmath>
#include <cstdint>
#include <filesystem>
#include <fstream>
#include <iostream>
#include <limits>
#include <string>
#include <vector>

static int failed = 0;
static void check(const std::string& name, bool ok) {
    std::cout << (ok ? "[PASS] " : "[FAIL] ") << name << "\n";
    if (!ok) ++failed;
}
static bool near(double a, double b, double tol = 1e-9) { return std::fabs(a - b) <= tol; }

static void small_cases() {
    const double high[4] = {0, 1, 2, 3}, low[4] = {1, 3.5, 7, 11.5};  // low = 1 + 2*high + 0.5*high^2
    const unsigned char all[4] = {1, 1, 1, 1};
    double c[3] = {};
    check("fit: known curve", bs_fit_tissue(low, high, all, 4, c) == BS_OK && near(c[0], 1) && near(c[1], 2) && near(c[2], 0.5));
    const double flat[4] = {1, 1, 1, 1};
    check("fit: constant thickness is singular", bs_fit_tissue(low, flat, all, 4, c) == BS_SINGULAR);

    const double coef[3] = {1, 2, 0.5};
    double one_low = 8.5, one_high = 2, out = 0;  // 8.5 - (1 + 4 + 2) = 1.5
    check("bone signal: 1.5", bs_bone_signal(&one_low, &one_high, coef, 1, &out) == BS_OK && near(out, 1.5));
    check("bone signal: null rejected", bs_bone_signal(nullptr, &one_high, coef, 1, &out) == BS_BAD_ARGUMENT);

    const double odd[5] = {1, 2, 3, 4, 100}, even[4] = {1, 2, 3, 10};
    double s = 0;
    check("robust sigma: outlier ignored", bs_robust_sigma(odd, 5, &s) == BS_OK && near(s, 1.4826));
    check("robust sigma: even count", bs_robust_sigma(even, 4, &s) == BS_OK && near(s, 1.4826));
    check("robust sigma: empty rejected", bs_robust_sigma(odd, 0, &s) == BS_BAD_ARGUMENT);

    double u = 0, v = 0;  // 2u + v = 4, u + 3v = 7 -> u = 1, v = 2
    check("solve shift: u=1 v=2", bs_solve_shift(2, 1, 3, 4, 7, &u, &v) == BS_OK && near(u, 1) && near(v, 2));
    check("solve shift: singular", bs_solve_shift(1, 1, 1, 1, 1, &u, &v) == BS_SINGULAR);

    std::vector<double> air(64 * 64, 0.0), a(64 * 64), b(64 * 64);
    BsResult r{};
    check("analyze: no tissue", bs_analyze(air.data(), air.data(), 64, 64, a.data(), b.data(), &r) == BS_NO_TISSUE);
    air[5] = std::numeric_limits<double>::quiet_NaN();
    check("analyze: NaN rejected", bs_analyze(air.data(), air.data(), 64, 64, a.data(), b.data(), &r) == BS_BAD_ARGUMENT);
}

static void compare_with_python(const std::filesystem::path& path) {
    std::ifstream in(path, std::ios::binary);
    int32_t h[4];
    double d[2];
    in.read(reinterpret_cast<char*>(h), sizeof h);
    in.read(reinterpret_cast<char*>(d), sizeof d);
    const size_t n = static_cast<size_t>(h[0]) * h[1];
    std::vector<double> low(n), high(n), expected(n), score(n), bone(n);
    for (auto* v : {&low, &high, &expected}) in.read(reinterpret_cast<char*>(v->data()), static_cast<std::streamsize>(n * 8));
    const std::string name = path.stem().string();
    if (!in) { check(name + ": reference file", false); return; }
    BsResult r{};
    const auto t0 = std::chrono::steady_clock::now();
    const int status = bs_analyze(low.data(), high.data(), h[0], h[1], score.data(), bone.data(), &r);
    const double ms = std::chrono::duration<double, std::milli>(std::chrono::steady_clock::now() - t0).count();
    double worst = 0;
    for (size_t i = 0; i < n; ++i) worst = std::max(worst, std::fabs(score[i] - expected[i]));
    std::cout << "       " << name << ": max |C++ - Python| = " << worst << ", " << ms << " ms\n";
    check(name + ": score map within 1e-6", status == BS_OK && worst < 1e-6);
    check(name + ": same peak", r.row == h[2] && r.col == h[3] && near(r.peak, d[0], 1e-6) && near(r.max_shift, d[1], 1e-6));
}

int main(int argc, char** argv) {
    small_cases();
    int files = 0;
    if (argc > 1)
        for (const auto& e : std::filesystem::directory_iterator(argv[1]))
            if (e.path().extension() == ".ref") { compare_with_python(e.path()); ++files; }
    check("reference files found (run scripts/make_samples.py)", files > 0);
    std::cout << (failed ? "FAILED: " : "ALL PASSED: ") << failed << " failure(s)\n";
    return failed ? 1 : 0;
}
