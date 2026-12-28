"""가상 골밀도 장비. 프로그램이 접속해 SCAN을 보내면 모의 스캔 한 장을 보냅니다.

실행:  python scan_simulator.py
고장:  python scan_simulator.py --fault disconnect   (보내다가 연결 끊기)
       python scan_simulator.py --fault corrupt      (데이터 한 바이트 바꾸기)

보내는 형식(리틀 엔디언): 머리말 28바이트 + 데이터
  magic "OSTL"(4) | version u16 | rows u16 | cols u16 | reserved u16
  | i0_low f32 | i0_high f32 | payload_bytes u32 | crc32 u32
  데이터: 저에너지 광자 수 f32 x (rows*cols), 이어서 고에너지 f32 x (rows*cols)
"""
import argparse
import socket
import struct
import sys
import zlib
from pathlib import Path

import numpy as np

ROOT = next(p for p in Path(__file__).resolve().parents if (p / "notebooks" / "osteolab.py").exists())
sys.path.insert(0, str(ROOT / "notebooks"))
from osteolab import make_phantom, mu  # noqa: E402

HEADER = struct.Struct("<4sHHHHffII")


def make_frame(rng, i0=2e5):
    bone, soft, _ = make_phantom()
    images = [rng.poisson(i0 * np.exp(-(mu("soft", e) * soft + mu("bone", e) * bone))) for e in (40, 70)]
    payload = b"".join(im.astype("<f4").tobytes() for im in images)
    rows, cols = bone.shape
    return HEADER.pack(b"OSTL", 1, rows, cols, 0, i0, i0, len(payload), zlib.crc32(payload)) + payload


def serve(port, fault, seed):
    rng = np.random.default_rng(seed)
    with socket.create_server(("127.0.0.1", port)) as server:
        print(f"waiting on 127.0.0.1:{port} (fault={fault})", flush=True)
        while True:
            conn, _ = server.accept()
            with conn:
                conn.settimeout(5)
                try:
                    if conn.makefile("rb").readline().strip() != b"SCAN":
                        continue
                    frame = make_frame(rng)
                    if fault == "corrupt":
                        b = bytearray(frame)
                        b[HEADER.size + 100] ^= 0xFF
                        frame = bytes(b)
                    if fault == "disconnect":
                        frame = frame[: len(frame) // 2]
                    conn.sendall(frame)
                    print(f"sent {len(frame)} bytes", flush=True)
                except OSError as e:
                    print("connection error:", e, flush=True)


if __name__ == "__main__":
    p = argparse.ArgumentParser()
    p.add_argument("--port", type=int, default=5005)
    p.add_argument("--fault", choices=["none", "disconnect", "corrupt"], default="none")
    p.add_argument("--seed", type=int)
    a = p.parse_args()
    try:
        serve(a.port, a.fault, a.seed)
    except KeyboardInterrupt:
        pass
