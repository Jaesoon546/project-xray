"""실습에서 함께 쓰는 도우미. 이 파일은 고치지 않아도 됩니다."""
from pathlib import Path
import csv
import numpy as np

DATA = Path(__file__).resolve().parent.parent / "data"
PIXEL_CM = 0.1  # 픽셀 한 변의 길이(cm)


def _read_csv(name):
    with open(DATA / name, newline="", encoding="utf-8") as f:
        rows = list(csv.DictReader(f))
    return {k: np.array([float(r[k]) for r in rows]) for k in rows[0]}


def load_attenuation():
    """에너지(keV)별 질량감쇠계수(cm²/g). 열: soft, fat, bone, water"""
    return _read_csv("attenuation.csv")


def load_spectra():
    """저에너지·고에너지 X선 스펙트럼. 각각 합이 1"""
    return _read_csv("spectra.csv")


def mu(material, energy_kev):
    """원하는 에너지의 질량감쇠계수. material: soft, fat, bone, water"""
    t = load_attenuation()
    return float(np.interp(energy_kev, t["energy_keV"], t[f"{material}_cm2_g"]))


def make_phantom(soft_g_cm2=18.0, steps=(0.6, 1.0, 1.4), shape=(64, 96)):
    """연부조직 안에 BMD가 다른 뼈 막대 3개가 있는 모의 팬텀.
    돌려주는 값: 뼈 면적밀도, 연부조직 면적밀도, 뼈 번호(0=뼈 아님, 1~3)"""
    bone = np.zeros(shape)
    label = np.zeros(shape, dtype=int)
    for i, b in enumerate(steps):
        x0 = 12 + i * 28
        bone[12:52, x0:x0 + 16] = b
        label[12:52, x0:x0 + 16] = i + 1
    return bone, np.full(shape, float(soft_g_cm2)), label


def check(name, ok, hint=""):
    """맞으면 통과를 출력하고, 틀리면 힌트와 함께 멈춥니다."""
    if not bool(ok):
        raise AssertionError(f"[다시 확인] {name}. {hint}")
    print(f"[통과] {name}")
