// 파이썬으로 만든 기준값(data/reference_scan.csv)과 C++ 결과를 비교합니다.
#include "bmd_core.h"
#include <cmath>
#include <fstream>
#include <iostream>
#include <sstream>
#include <string>
#include <vector>

static int failed = 0;
static void check(const std::string& name, bool ok) {
    std::cout << (ok ? "[PASS] " : "[FAIL] ") << name << "\n";
    if (!ok) ++failed;
}

static std::vector<std::vector<double>> read_csv(const std::string& path) {
    std::ifstream in(path);
    if (!in) { std::cerr << "cannot open " << path << "\n"; std::exit(2); }
    std::string line, cell;
    std::getline(in, line);  // 제목 줄
    std::vector<std::vector<double>> rows;
    while (std::getline(in, line)) {
        std::stringstream ss(line);
        std::vector<double> row;
        while (std::getline(ss, cell, ',')) row.push_back(std::stod(cell));
        if (!row.empty()) rows.push_back(row);
    }
    return rows;
}

int main() {
    const std::string dir = DATA_DIR;
    const auto p = read_csv(dir + "/reference_params.csv").at(0);  // i0,r,mu_bl,mu_bh,pixel_area,mean,area,bmc
    const auto rows = read_csv(dir + "/reference_scan.csv");       // low,high,mask,bmd
    const int n = static_cast<int>(rows.size());

    std::vector<float> low(n), high(n);
    std::vector<unsigned char> mask(n);
    std::vector<double> expected(n), jl(n), jh(n), bmd(n);
    for (int i = 0; i < n; ++i) {
        low[i] = static_cast<float>(rows[i][0]);
        high[i] = static_cast<float>(rows[i][1]);
        mask[i] = static_cast<unsigned char>(rows[i][2]);
        expected[i] = rows[i][3];
    }

    check("log attenuation returns OK", bmd_log_attenuation(low.data(), p[0], n, jl.data()) == BMD_OK
                                     && bmd_log_attenuation(high.data(), p[0], n, jh.data()) == BMD_OK);
    check("decompose returns OK", bmd_decompose(jl.data(), jh.data(), n, p[1], p[2], p[3], bmd.data()) == BMD_OK);
    double worst = 0.0;
    for (int i = 0; i < n; ++i) worst = std::fmax(worst, std::fabs(bmd[i] - expected[i]));
    std::cout << "       max |C++ - Python| = " << worst << " g/cm2\n";
    check("matches Python within 1e-6", worst < 1e-6);

    double mean = 0, area = 0, bmc = 0;
    check("roi returns OK", bmd_roi_stats(bmd.data(), mask.data(), n, p[4], &mean, &area, &bmc) == BMD_OK);
    check("roi mean/area/bmc", std::fabs(mean - p[5]) < 1e-6 && std::fabs(area - p[6]) < 1e-6 && std::fabs(bmc - p[7]) < 1e-6);

    // 예외 상황
    const float zero = 0.0f;
    double j = -1;
    check("zero counts stay finite", bmd_log_attenuation(&zero, 1000.0, 1, &j) == BMD_OK && std::fabs(j - std::log(1000.0)) < 1e-12);
    check("null pointer rejected", bmd_log_attenuation(nullptr, 1000.0, 1, &j) == BMD_BAD_ARGUMENT);
    check("i0 = 0 rejected", bmd_log_attenuation(&zero, 0.0, 1, &j) == BMD_BAD_ARGUMENT);
    check("singular denominator rejected", bmd_decompose(jl.data(), jh.data(), n, 2.0, 1.0, 0.5, bmd.data()) == BMD_SINGULAR);
    std::vector<unsigned char> empty(n, 0);
    check("empty roi rejected", bmd_roi_stats(bmd.data(), empty.data(), n, p[4], &mean, &area, &bmc) == BMD_EMPTY_ROI);

    std::cout << (failed ? "FAILED: " : "ALL PASSED: ") << failed << " failure(s)\n";
    return failed;
}
