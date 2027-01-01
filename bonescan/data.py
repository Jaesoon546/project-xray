"""공개 데이터를 내려받고 읽습니다. 출처와 라이선스는 DATA.md에 있습니다."""
import csv
from dataclasses import dataclass
from pathlib import Path

import numpy as np

ROOT = Path(__file__).resolve().parent.parent
CACHE = ROOT / "data"
SAMPLES = ROOT / "samples"
PIXEL_MM = 0.28  # 검출기 0.15 mm / 확대율 1.07 * 2x2 묶음
SCALE = 1e-4     # int16으로 저장할 때의 단위


@dataclass(frozen=True)
class Scan:
    name: str
    low: np.ndarray    # 40 kV 로그 감쇠
    high: np.ndarray   # 90 kV 로그 감쇠
    truth: np.ndarray  # 사람이 표시한 뼈 영역
    fillet: int        # 닭고기 번호
    bone: int          # 뼈 번호. 0이면 뼈 없음
    size_mm: float


def read_scan(path):
    with np.load(path) as d:
        fillet, bone = (int(v) for v in d["ids"])
        return Scan(Path(path).stem, d["low"] * SCALE, d["high"] * SCALE, d["truth"], fillet, bone, float(d["size_mm"]))


def scan_paths(subset):
    """subset: train, val, test 또는 exposure_20ms, exposure_50ms, exposure_100ms, exposure_1000ms"""
    paths = sorted((CACHE / subset).glob("*.npz"))
    if not paths:
        raise FileNotFoundError(f"{CACHE / subset}가 비어 있습니다. python scripts/prepare_data.py를 먼저 실행하세요.")
    return paths


def read_csv(text):
    return list(csv.DictReader(text.splitlines()))
