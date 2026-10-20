"""Restore verified 512px CC0 ambientCG Snake Hill PBR textures from 4 binary parts.
No dependency other than Python stdlib. Run from repository root:
python3 Docs/ArtDirection/WuhanSouthGate/Materials/SnakeHill/unpack_snakehill_materials.py
"""
from pathlib import Path
import hashlib
import zipfile

BASE = Path(__file__).resolve().parent
NAME = 'SnakeHill_CC0_3Materials_PBR512_v1.zip'
EXPECTED = 'b9bbd71c65fbb77ae1fdd4cb89ce4e416489f440b82a660f6d60b02ed60ca266'
parts = [BASE / (NAME + f'.part{i:02d}') for i in range(1, 5)]
assert [p.stat().st_size for p in parts] == [138000, 138000, 138000, 108734]
data = b''.join(p.read_bytes() for p in parts)
assert len(data) == 522734
assert hashlib.sha256(data).hexdigest() == EXPECTED, 'Failed content validation: stop'
dst = BASE / NAME
dst.write_bytes(data)
with zipfile.ZipFile(dst) as z:
    assert z.testzip() is None, 'CRC integrity check failed'
    names = z.namelist()
    assert len(names) == 10 and all('/' not in n and '..' not in n for n in names)
    z.extractall(BASE / 'Extracted')
print('SUCCESS:', dst, len(names), 'verified files in Extracted/')
