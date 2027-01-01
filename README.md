# 이중에너지 X선 뼈 검출

에너지가 다른 X선 영상 두 장으로 살코기 속 작은 뼈를 찾습니다. **공개된 실제 촬영 데이터**로 성능을 평가하고, 같은 알고리즘을 C++ DLL로 옮겨 C# Windows 프로그램에서 실행합니다.

[![Windows build and test](https://github.com/Jaesoon546/project-xray/actions/workflows/windows.yml/badge.svg)](https://github.com/Jaesoon546/project-xray/actions/workflows/windows.yml)

> 연구용입니다. 닭고기 시료 데이터이며 환자 데이터가 아닙니다. 진단에 쓸 수 없습니다.

## 결과

<!-- TODO(1/3): results/test.png와 직접 실행한 숫자를 넣습니다. 본인 결과가 나오기 전에는 비워 둡니다. -->
작성 중입니다.

## 문제와 해결

<!-- TODO(1/3): 아래 세 줄을 본인 말로 고칩니다. -->
1. 한 에너지 영상에서는 살코기 두께 차이와 뼈를 구분하기 어렵습니다.
2. 두 에너지를 쓰면 살코기를 빼낼 수 있지만, 두 번 촬영하는 사이에 시료가 움직이면 가장자리에 가짜 신호가 생깁니다.
3. 움직인 양을 최소제곱으로 추정해 보정한 뒤 다시 뺍니다.

## 구성

```mermaid
flowchart LR
    D[실제 촬영 데이터] --> P[Python<br/>알고리즘과 평가]
    P -->|기준값| T[C++ 일치 시험]
    S[가상 장비] -->|TCP + CRC| C[C# 수신]
    C --> N[C++ DLL]
    N --> W[WPF 화면]
    W --> Q[(SQLite)]
    W --> M[DICOM 파일]
```

| 폴더 | 내용 |
| --- | --- |
| `bonescan/`, `scripts/` | Python 알고리즘, 성능 평가, 촬영 시간 실험 |
| `native/` | C++17 DLL, Python 결과와 비교하는 시험 |
| `app/` | C# WPF 프로그램, TCP 가상 장비, 저장, DICOM |
| `docs/` | 요구사항, 설계, 위험 분석, 시험 추적표, AI 사용 기록 |
| `study/` | 기초 학습 노트북 (모의 데이터로 골밀도 계산) |

## 실행 (Windows)

Python 3.12 이상, Visual Studio 2026(C++ 데스크톱, .NET 데스크톱)이 필요합니다. cmake는 **Developer PowerShell**에서 실행하세요.

```powershell
pip install -r requirements.txt
pytest -v                                 # Python 시험
python scripts/prepare_data.py            # 데이터 내려받기 (2.7 GB)
python scripts/run_evaluation.py --dev    # 임계값 결정
python scripts/run_evaluation.py --test   # 최종 평가
python scripts/run_exposure.py            # 촬영 시간 실험

python scripts/make_samples.py            # C++ 시험용 기준값
cmake -S native -B native/build -A x64
cmake --build native/build --config Release
ctest --test-dir native/build -C Release --output-on-failure

dotnet test app/BoneScan.Tests
python app/simulator.py                   # 창 1: 가상 장비
dotnet run --project app/BoneScan.Viewer  # 창 2: 화면 프로그램
```

## 한계

- 밀도를 아는 팬텀이 없어 결과는 골밀도(g/cm²)가 아니라 잡음 대비 점수입니다.
- 시험 데이터는 닭고기 5개, 뼈 조각 25개입니다. 다른 대상이나 장비에서도 같은 성능이 나온다고 말할 수 없습니다.
- 두 에너지를 따로 촬영한 데이터라 움직임 오차가 큽니다. 동시에 측정하는 장비에서는 다를 수 있습니다.
- 가상 장비는 저장된 영상을 보내는 프로그램이며 실제 장비 통신 규격이 아닙니다.

## 만든 방법

AI 코딩 도구(Claude)로 전체 뼈대를 만들고, 핵심 계산 함수를 직접 구현하고 시험했습니다. 범위와 확인한 방법은 [docs/05_ai_review.md](docs/05_ai_review.md)에 있습니다. 데이터 출처는 [DATA.md](DATA.md)에 있습니다.
