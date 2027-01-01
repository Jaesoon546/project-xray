"""공개 데이터를 내려받아 실험용으로 줄입니다: python scripts/prepare_data.py

내려받기 2.7 GB, 결과 약 수백 MB. 중간에 끊기면 같은 명령으로 이어받습니다.
"""
import argparse
import io
import sys
import urllib.request
import zipfile
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

import numpy as np
import tifffile

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))
from bonescan.data import CACHE, SCALE, read_csv  # noqa: E402

URL = "https://zenodo.org/api/records/10579608/files/Submission.zip/content"
SIZE = 2748539581
SETS = {"train": ("1", "100ms_10avg", "train"), "val": ("1", "100ms_10avg", "val"), "test": ("1", "100ms_10avg", "test"),
        **{f"exposure_{n}": ("2", f, "test") for n, f in
           {"20ms": "20ms_1avg", "50ms": "50ms_1avg", "100ms": "100ms_1avg", "1000ms": "100ms_10avg"}.items()}}


def download(path):
    have = path.stat().st_size if path.exists() else 0
    while have < SIZE:
        req = urllib.request.Request(URL, headers={"Range": f"bytes={have}-"} if have else {})
        with urllib.request.urlopen(req, timeout=60) as r, open(path, "ab" if r.status == 206 else "wb") as f:
            have = f.tell()
            while chunk := r.read(1 << 20):
                f.write(chunk)
                have += len(chunk)
                print(f"\r내려받는 중 {have / 1e6:.0f} / {SIZE / 1e6:.0f} MB", end="", flush=True)
    print()


def bin2(x):
    """2x2 픽셀을 평균 내어 잡음과 계산량을 줄입니다."""
    return x.reshape(x.shape[0] // 2, 2, x.shape[1] // 2, 2).mean((1, 3))


def convert(job):
    archive, subset = job
    number, exposure, split = SETS[subset]
    out = CACHE / subset
    out.mkdir(parents=True, exist_ok=True)
    with zipfile.ZipFile(archive) as z:
        def image(kv, kind, i):
            return np.squeeze(tifffile.imread(io.BytesIO(z.read(f"Submission/Dataset #{number}/{kv}_{exposure}/{split}/{kind}/{i:03d}.tiff")))).astype(float)

        for kind in ("NoBone", "RibBone"):
            rows = read_csv(z.read(f"Submission/Dataset #{number}/40kV_40W_{exposure}/{split}/{kind}.csv").decode())
            for r in rows:
                i = int(r["ID"])
                low, high = (np.round(bin2(image(kv, kind, i)) / SCALE).astype(np.int16) for kv in ("40kV_40W", "90kV_45W"))
                truth = bin2(image("40kV_40W", f"{kind}_segm", i)[1]) >= 0.5
                np.savez_compressed(out / f"{r['Original_ID']}.npz", low=low, high=high, truth=truth,
                                    ids=[int(r["Chicken_ID"]), int(r["Bone_ID"])], size_mm=float(r["FO_size"]))
    return subset, len(list(out.glob("*.npz")))


if __name__ == "__main__":
    p = argparse.ArgumentParser()
    p.add_argument("--archive", type=Path, default=CACHE / "Submission.zip", help="이미 받은 압축 파일이 있으면 그 경로")
    a = p.parse_args()
    CACHE.mkdir(exist_ok=True)
    download(a.archive)
    with ProcessPoolExecutor(4) as pool:
        for name, n in pool.map(convert, [(a.archive, s) for s in SETS]):
            print(f"{name}: {n}장")
    print("끝났습니다. Submission.zip은 지워도 됩니다.")
