# 시험과 추적표

결과와 커밋은 직접 실행한 뒤 적습니다. 실패한 기록도 지우지 않고 고친 뒤 결과를 추가합니다.

## 자동 시험

| 시험 | 요구사항 | 방법 | 합격 기준 | 결과 | 날짜·커밋 |
| --- | --- | --- | --- | --- | --- |
| TEST-01 | REQ-01 | `ctest`, 실제 스캔 6장 | 최대 차이 1e-6 미만 | | |
| TEST-02 | REQ-02 | `Changed_byte_is_rejected` 6가지 | 예외 발생 | | |
| TEST-03 | REQ-02 | `Short_payload_is_rejected`, `Disconnect_becomes_a_readable_error` | 예외와 오류 문구 | | |
| TEST-04 | REQ-04 | `Silent_device_times_out` | 시간 초과 오류 | | |
| TEST-05 | REQ-05 | `Empty_scan_is_an_error`, C++ `NaN rejected` | 오류 | | |
| TEST-06 | REQ-06 | `Saved_result_can_be_read_back` | 저장한 값과 같음 | | |
| TEST-07 | REQ-07 | `Dicom_keeps_size_and_pixels` | 픽셀 값 같음 | | |

## 수동 시험

| 시험 | 요구사항 | 방법 | 합격 기준 | 결과·캡처 | 날짜·커밋 |
| --- | --- | --- | --- | --- | --- |
| TEST-08 | | 정상 스캔 6번 | 6번 모두 완료 | | |
| TEST-09 | REQ-03 | 정상 스캔 뒤 `--fault corrupt`로 다시 스캔 | 영상과 수치가 사라지고 오류 표시 | | |
| TEST-10 | REQ-04 | `--fault silent`, `--fault disconnect`, 장비 끄기 | 3가지 모두 오류 표시, 다시 스캔 가능 | | |
| TEST-11 | REQ-07 | 저장한 `.dcm`을 `pydicom`으로 열기 | 크기와 픽셀 값이 `samples/`와 같음 | | |
| TEST-12 | REQ-08 | | | | |
