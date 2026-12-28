# project-xray

두 에너지 X선과 초음파로 골밀도를 계산하는 과정을 **모의 데이터**로 익히는 4주 실습입니다. 알고리즘은 Python으로 만들고, C++ DLL로 옮긴 뒤, C# Windows 프로그램에서 가상 장비와 연결합니다.

> 교육용입니다. 모든 영상과 신호는 계산으로 만든 것이며 실제 환자나 장비의 데이터가 아닙니다. 진단에 쓸 수 없습니다.

```mermaid
flowchart LR
    S[가상 장비<br/>Python] -->|TCP| C[C# 수신·검사]
    C --> D[C++ DLL<br/>BMD 계산]
    D --> W[WPF 화면]
    D --> Q[(SQLite)]
```

## 바로 시작하기

1. [PLAN.md](PLAN.md)에서 오늘 할 일을 봅니다.
2. 실습 파일에서 `NotImplementedError`나 `TODO`가 있는 곳을 채웁니다.
3. 채점 셀이나 시험을 실행합니다. 30분 넘게 막히면 `solutions/`를 봅니다.
4. [LOG.md](LOG.md)에 배운 것을 적고 커밋합니다.

```powershell
git clone https://github.com/Jaesoon546/project-xray C:\study\project-xray
cd C:\study\project-xray
python -m venv .venv
.venv\Scripts\activate
pip install -r requirements.txt
jupyter lab
```

경로에 한글이 있으면 C++ 시험이 파일을 못 찾을 수 있으니 `C:\study`처럼 영문 폴더에 두세요.

## 구성

| 주차 | 폴더 | 만드는 것 |
| --- | --- | --- |
| 1주 | `notebooks/01`, `02` | 두 에너지로 뼈 분리, 재현성·직선성·체지방 영향 평가 |
| 2주 | `notebooks/03`, `04` | 팬텀 보정, 초음파 BUA·SOS |
| 3주 | `week3_cpp/` | 같은 계산을 하는 C++ DLL과 시험 |
| 4주 | `week4_app/`, `docs/` | 장비 통신, WPF 화면, 결과 저장, 개발 문서 |

`solutions/`에는 같은 경로로 정답이 있습니다.

## 3주차 빌드 (Windows)

Visual Studio 2026 Community에 **C++를 사용한 데스크톱 개발**과 **.NET 데스크톱 개발**을 설치합니다. `net10.0`은 [Visual Studio 18.0(2026) 이상에서 공식 지원](https://learn.microsoft.com/en-us/dotnet/core/porting/versioning-sdk-msbuild-vs)합니다. 아래 명령은 **Developer PowerShell**에서 실행하세요.

```powershell
cd week3_cpp
cmake -S . -B build -A x64
cmake --build build --config Release
ctest --test-dir build -C Release --output-on-failure
```

## 4주차 실행

3주차 DLL을 Release로 먼저 빌드해야 합니다.

```powershell
cd week4_app
dotnet test BmdCore.Tests
python simulator\scan_simulator.py      # 창 1: 가상 장비
dotnet run --project BmdViewer          # 창 2: 화면 프로그램
```

고장 상황은 `--fault disconnect`, `--fault corrupt`로 만듭니다.

## 모델의 한계

- 산란선, 검출기 응답, 환자 움직임, 뼈 가장자리의 부분 체적 효과가 없습니다.
- CV에는 광자 잡음만 들어 있어 실제 장비의 재현성과 비교할 수 없습니다.
- 초음파 신호는 두께를 정확히 알고 감쇠가 주파수에 비례한다고 가정합니다.
- 감쇠계수는 [xraylib](https://github.com/tschoonj/xraylib), 스펙트럼은 [SpekPy](https://bitbucket.org/spekpy/spekpy_release)로 계산했습니다. 만든 코드는 `tools/`에 있습니다.
