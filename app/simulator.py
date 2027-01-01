"""가상 X선 장비. 접속한 프로그램이 SCAN을 보내면 samples/의 실제 촬영 영상을 한 장씩 차례로 보냅니다.

    python app/simulator.py
    python app/simulator.py --fault disconnect   보내다가 연결을 끊음
    python app/simulator.py --fault corrupt      데이터 한 바이트를 바꿈
    python app/simulator.py --fault silent       대답하지 않음

형식(리틀 엔디언): 머리말 40바이트 + 데이터
  magic "DXR1"(4) | rows u16 | cols u16 | pixel_mm f32 | name 16바이트(ASCII, 남는 곳은 0)
  | payload_bytes u32 | crc32 u32 | reserved u32
  데이터: 저에너지 로그 감쇠 i16 x (rows*cols), 이어서 고에너지. 실제 값 = 정수 * 0.0001
"""
import argparse
import itertools
import socket
import struct
import time
import zlib
from pathlib import Path

import numpy as np

SAMPLES = Path(__file__).resolve().parent.parent / "samples"
HEADER = struct.Struct("<4sHHf16sIII")


def make_frame(path):
    with np.load(path) as d:
        low, high = d["low"], d["high"]
    payload = low.astype("<i2").tobytes() + high.astype("<i2").tobytes()
    return HEADER.pack(b"DXR1", *low.shape, 0.28, path.stem.encode(), len(payload), zlib.crc32(payload), 0) + payload


def serve(port, fault):
    files = sorted(SAMPLES.glob("*.npz"))
    if not files:
        raise SystemExit("samples/에 스캔이 없습니다.")
    with socket.create_server(("127.0.0.1", port)) as server:
        print(f"waiting on 127.0.0.1:{port} (fault={fault})", flush=True)
        for path in itertools.cycle(files):
            conn, _ = server.accept()
            with conn:
                conn.settimeout(5)
                try:
                    if conn.makefile("rb").readline().strip() != b"SCAN":
                        continue
                    if fault == "silent":
                        time.sleep(8)
                        continue
                    frame = bytearray(make_frame(path))
                    if fault == "corrupt":
                        frame[HEADER.size + 100] ^= 0xFF
                    if fault == "disconnect":
                        frame = frame[: len(frame) // 2]
                    conn.sendall(frame)
                    print(f"sent {path.stem}: {len(frame)} bytes", flush=True)
                except OSError as e:
                    print("connection error:", e, flush=True)


if __name__ == "__main__":
    p = argparse.ArgumentParser()
    p.add_argument("--port", type=int, default=5005)
    p.add_argument("--fault", choices=["none", "disconnect", "corrupt", "silent"], default="none")
    a = p.parse_args()
    try:
        serve(a.port, a.fault)
    except KeyboardInterrupt:
        pass
