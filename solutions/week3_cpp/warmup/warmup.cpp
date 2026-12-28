// C++ 준비 운동. 함수 세 개를 채우고 실행하면 채점합니다.
#include <cmath>
#include <iostream>
#include <vector>

// 1) 평균. const&는 복사하지 않고 읽기만 한다는 뜻입니다.
double mean(const std::vector<double>& v) {
    double s = 0.0;
    for (double x : v) s += x;
    return s / v.size();
}

// 2) 표본 표준편차 (n - 1로 나누기)
double stddev(const std::vector<double>& v) {
    const double m = mean(v);
    double s = 0.0;
    for (double x : v) s += (x - m) * (x - m);
    return std::sqrt(s / (v.size() - 1));
}

// 3) 모든 값에 k 곱하기. 포인터와 길이를 받는 방식은 DLL 함수에서도 똑같이 씁니다.
void scale(double* data, int n, double k) {
    for (int i = 0; i < n; ++i) data[i] *= k;
}

int main() {
    int failed = 0;
    auto check = [&](const char* name, double got, double want) {
        const bool ok = std::fabs(got - want) < 1e-9;
        std::cout << (ok ? "[PASS] " : "[FAIL] ") << name << ": " << got << " (expected " << want << ")\n";
        if (!ok) ++failed;
    };
    std::vector<double> v{0.9, 1.0, 1.1};
    check("mean", mean(v), 1.0);
    check("stddev", stddev(v), 0.1);
    scale(v.data(), static_cast<int>(v.size()), 10.0);
    check("scale", v[2], 11.0);
    return failed;
}
