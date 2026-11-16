#!/usr/bin/env python3
"""Read-only OBJ/MTL texture dependency audit. No Unity Editor required."""
import argparse
from pathlib import Path
import shlex
import sys

TEXTURE_KEYS = {'map_Ka', 'map_Kd', 'map_Ks', 'map_Ke', 'map_Bump', 'map_bump', 'bump', 'norm', 'disp', 'decal', 'refl', 'map_d', 'map_Pr', 'map_Pm'}
OPTION_ARITY = {'-blendu': 1, '-blendv': 1, '-boost': 1, '-mm': 2, '-o': 3, '-s': 3, '-t': 3, '-texres': 1, '-clamp': 1, '-bm': 1, '-imfchan': 1, '-type': 1}

def dependency(line):
    try:
        tokens = shlex.split(line, comments=True)
    except ValueError:
        return None, 'invalid quoting'
    if not tokens or tokens[0] not in TEXTURE_KEYS:
        return None, None
    args = tokens[1:]
    i = 0
    while i < len(args) and args[i].startswith('-'):
        opt = args[i]
        if opt not in OPTION_ARITY:
            return None, 'unknown option ' + opt
        i += 1
        if opt in ('-o', '-s', '-t'):
            count = 0
            while i < len(args) and count < 3:
                try:
                    float(args[i])
                except ValueError:
                    break
                i += 1
                count += 1
            if count == 0:
                return None, 'missing numeric option value for ' + opt
        else:
            arity = OPTION_ARITY[opt]
            if len(args) - i < arity:
                return None, 'missing option value for ' + opt
            i += arity
    if i >= len(args):
        return None, 'missing texture path'
    return ' '.join(args[i:]), None

def audit(root):
    failures = []
    for mtl in sorted(root.rglob('*.mtl')):
        for line_no, line in enumerate(mtl.read_text(encoding='utf-8-sig', errors='replace').splitlines(), 1):
            texture, error = dependency(line)
            if error:
                failures.append(f'{mtl}:{line_no}: {error}')
            elif texture:
                path = Path(texture.replace('\\', '/'))
                if path.is_absolute() or '..' in path.parts:
                    failures.append(f'{mtl}:{line_no}: unsafe texture path {texture}')
                elif not (mtl.parent / path).is_file():
                    failures.append(f'{mtl}:{line_no}: missing texture {texture}')
    return failures

def selftest():
    import tempfile
    with tempfile.TemporaryDirectory() as d:
        root = Path(d)
        (root / 'good.png').write_bytes(b'png')
        (root / 'sample.mtl').write_text('newmtl a\nmap_Kd -s 1 1 1 good.png\n')
        assert audit(root) == []
        (root / 'sample.mtl').write_text('map_Kd missing.png\n')
        assert len(audit(root)) == 1
        (root / 'sample.mtl').write_text('map_Kd ../outside.png\n')
        assert 'unsafe' in audit(root)[0]
        assert dependency('map_Bump -bm 0.4 "normal map.png"')[0] == 'normal map.png'
        assert dependency('map_Kd -s 1 tex.png')[0] == 'tex.png'
        assert dependency('map_Kd -o 0 0 tex.png')[0] == 'tex.png'
        assert dependency('map_Kd -s 1 2 3 tex.png')[0] == 'tex.png'
        assert dependency('map_Kd -s tex.png')[1] == 'missing numeric option value for -s'
    print('selftest: PASS')

if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('root', nargs='?', type=Path)
    parser.add_argument('--selftest', action='store_true')
    args = parser.parse_args()
    if args.selftest:
        selftest()
    if args.root:
        errors = audit(args.root)
        for error in errors:
            print(error)
        print(f'MTL texture audit: {len(errors)} issue(s)')
        sys.exit(bool(errors))
