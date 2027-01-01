"""시험과 시연에 쓰는 스캔 몇 장을 samples/에 만들고, Python 결과를 C++ 시험용 기준값으로 저장합니다.

    python scripts/make_samples.py --pick   원본에서 스캔을 다시 고름 (data/ 필요)
    python scripts/make_samples.py          samples/*.npz로 기준값만 만듦

.ref 형식(리틀 엔디언): rows i32 | cols i32 | row i32 | col i32 | peak f64 | max_shift f64 | low | high | score (각 rows*cols개 f64)
"""
import shutil
import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))
from bonescan.core import analyze  # noqa: E402
from bonescan.data import CACHE, SAMPLES, read_scan  # noqa: E402

PICKS = ["181", "201", "221", "248", "214", "194"]  # 뼈 11, 4, 4.5, 6 mm와 뼈 없는 스캔 2장

if __name__ == "__main__":
    SAMPLES.mkdir(exist_ok=True)
    if "--pick" in sys.argv:
        for n in PICKS:
            shutil.copy(CACHE / "test" / f"{n}.npz", SAMPLES)
    for path in sorted(SAMPLES.glob("*.npz")):
        s = read_scan(path)
        r = analyze(s.low, s.high)
        with open(path.with_suffix(".ref"), "wb") as f:
            f.write(struct.pack("<4i2d", *s.low.shape, r.row, r.col, r.peak, r.max_shift))
            for a in (s.low, s.high, r.score):
                f.write(a.astype("<f8").tobytes())
        print(f"{s.name}: 뼈 {s.size_mm} mm, 점수 {r.peak:.2f}, 위치 ({r.row}, {r.col}), 뼈 위={bool(s.truth[r.row, r.col])}")
