# 소프트웨어 설계

## 구성 요소

| 구성 요소 | 하는 일 | 입력 | 출력 | 요구사항 |
| --- | --- | --- | --- | --- |
| `ScanClient` | 장비 접속과 수신 | 주소, 포트 | `ScanFrame` 또는 오류 | |
| `ScanProtocol` | 형식·CRC 검사 | 바이트 | `ScanFrame` | REQ-02 |
| `bmd_core` (C++) | BMD 계산 | 광자 수, 계수 | BMD, 면적, BMC | REQ-01 |
| `ResultStore` | 결과 저장 | `BmdResult` | SQLite 행 | |
| `MainWindow` | 조작과 표시 | 버튼, 결과 | 화면 | REQ-03 |

## 직접 채울 것

1. 스캔 한 번의 순서도 (정상, 연결 끊김, 데이터 손상)
2. 계산을 C#이 아니라 C++ DLL에 둔 이유
3. 버튼을 누르는 동안 화면이 멈추지 않게 한 방법
