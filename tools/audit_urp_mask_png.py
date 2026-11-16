#!/usr/bin/env python3
"""Offline PNG RGBA8 and CRC gate for experimental Unity URP metallic/smoothness masks.
Not a Unity Editor import or rendered-image validation.
"""
import argparse
import pathlib
import struct
import zlib

SIGNATURE = b'\x89PNG\r\n\x1a\n'

def inspect(data, max_size=4096):
    if not data.startswith(SIGNATURE):
        raise ValueError("invalid PNG signature")
    pos = len(SIGNATURE)
    if len(data) < pos + 25:
        raise ValueError("truncated PNG IHDR")
    length = struct.unpack_from(">I", data, pos)[0]
    if length != 13 or data[pos+4:pos+8] != b"IHDR":
        raise ValueError("invalid PNG IHDR")
    kind_and_data = data[pos+4:pos+8+length]
    crc = struct.unpack_from(">I", data, pos+8+length)[0]
    if zlib.crc32(kind_and_data) & 0xffffffff != crc:
        raise ValueError("IHDR CRC mismatch")
    width, height, depth, color, compression, filtering, interlace = struct.unpack(
        ">IIBBBBB", data[pos+8:pos+21])
    if not (1 <= width <= max_size and 1 <= height <= max_size):
        raise ValueError("invalid or oversized texture dimensions")
    if (depth, color, compression, filtering, interlace) != (8, 6, 0, 0, 0):
        raise ValueError("URP mask requires noninterlaced 8-bit RGBA PNG")
    pos += 12 + length
    saw_idat = False
    while pos + 12 <= len(data):
        n = struct.unpack_from(">I", data, pos)[0]
        if n > len(data) - pos - 12:
            raise ValueError("truncated PNG chunk")
        kind = data[pos+4:pos+8]
        payload = data[pos+8:pos+8+n]
        expected = struct.unpack_from(">I", data, pos+8+n)[0]
        if zlib.crc32(kind + payload) & 0xffffffff != expected:
            raise ValueError("PNG chunk CRC mismatch")
        pos += 12 + n
        saw_idat |= kind == b"IDAT"
        if kind == b"IEND":
            if n != 0 or not saw_idat or pos != len(data):
                raise ValueError("invalid PNG ending")
            return width, height
    raise ValueError("missing PNG IEND")

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("png", type=pathlib.Path)
    parser.add_argument("--max-size", type=int, default=4096)
    args = parser.parse_args()
    width, height = inspect(args.png.read_bytes(), args.max_size)
    print(f"PASS: {args.png}: {width}x{height}, RGBA8, chunk CRCs valid")

if __name__ == "__main__":
    main()
