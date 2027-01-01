# 데이터

Andriiashen, V. (2024). *Dual-energy X-ray inspection of chicken fillets containing rib bone fragments*. Zenodo. <https://doi.org/10.5281/zenodo.10579608> (CC BY 4.0)

- 네덜란드 CWI의 FleX-ray 연구실에서 40 kV와 90 kV로 촬영했습니다. 암전류·밝기 보정과 로그 변환까지 된 영상입니다.
- 뼈 위치는 데이터 제작자가 손으로 표시했습니다.
- **바꾼 점:** 2x2 픽셀을 평균 내고 0.0001 단위 정수로 저장했습니다. `samples/`의 6장도 같은 방법으로 만든 것입니다.

| 묶음 | 스캔 수 | 쓰는 곳 |
| --- | --- | --- |
| train | 124 (뼈 71) | 개발과 임계값 결정 |
| val | 30 (뼈 17) | 개발과 임계값 결정 |
| test | 100 (뼈 75) | 마지막 평가 한 번 |
| exposure | 촬영 시간 4가지 x 84 (뼈 82) | 촬영 시간 실험 |

원본의 train과 val에는 같은 닭고기와 뼈가 함께 들어 있습니다. 그래서 val을 독립된 시험 데이터로 쓰지 않고 train과 합쳐 개발용으로만 씁니다. test의 닭고기와 뼈는 개발용과 겹치지 않습니다.
