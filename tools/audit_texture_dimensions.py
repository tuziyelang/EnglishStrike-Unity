"""Read-only PNG header validation for offline Unity art-source QA."""
import argparse
import struct
from pathlib import Path

PNG_SIGNATURE = b'\x89PNG\r\n\x1a\n'


def inspect_png(path: Path, max_edge: int = 4096):
    """Return (width, height); reject truncated, invalid or oversized PNG headers."""
    if max_edge < 1:
        raise ValueError('max_edge must be positive')
    with path.open('rb') as f:
        header = f.read(33)
    if len(header) < 33 or header[:8] != PNG_SIGNATURE:
        raise ValueError('invalid or truncated PNG header')
    length = struct.unpack('>I', header[8:12])[0]
    if length != 13 or header[12:16] != b'IHDR':
        raise ValueError('PNG first chunk must be 13-byte IHDR')
    width, height = struct.unpack('>II', header[16:24])
    bit_depth, color_type, compression, filtering, interlace = header[24:29]
    if not width or not height or width > max_edge or height > max_edge:
        raise ValueError(f'PNG dimensions {width}x{height} outside 1..{max_edge}')
    if (bit_depth, color_type) not in {(1, 0), (2, 0), (4, 0), (8, 0), (16, 0), (8, 2), (16, 2), (1, 3), (2, 3), (4, 3), (8, 3), (8, 4), (16, 4), (8, 6), (16, 6)}:
        raise ValueError('invalid PNG bit depth/color type combination')
    if compression != 0 or filtering != 0 or interlace not in (0, 1):
        raise ValueError('unsupported PNG header method')
    import zlib
    if struct.unpack('>I', header[29:33])[0] != zlib.crc32(header[12:29]):
        raise ValueError('PNG IHDR CRC mismatch')
    return width, height


def main():
    parser = argparse.ArgumentParser(description='Check PNG dimensions and IHDR integrity without decoding images')
    parser.add_argument('paths', nargs='+', type=Path)
    parser.add_argument('--max-edge', type=int, default=4096)
    args = parser.parse_args()
    failed = False
    for path in args.paths:
        try:
            w, h = inspect_png(path, args.max_edge)
            print(f'OK {path}: {w}x{h}')
        except (OSError, ValueError) as exc:
            failed = True
            print(f'ERROR {path}: {exc}')
    return int(failed)


if __name__ == '__main__':
    raise SystemExit(main())
