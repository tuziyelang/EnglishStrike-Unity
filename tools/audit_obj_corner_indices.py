#!/usr/bin/env python3
"""Dependency-free OBJ corner-index validation; no rendering or Unity claims."""
import argparse
from pathlib import Path


def audit(text):
    counts = {'v': 0, 'vt': 0, 'vn': 0, 'f': 0}
    problems = []
    for lineno, raw in enumerate(text.splitlines(), 1):
        parts = raw.split('#', 1)[0].split()
        if not parts:
            continue
        tag = parts[0]
        if tag in ('v', 'vt', 'vn'):
            counts[tag] += 1
        elif tag == 'f':
            counts['f'] += 1
            if len(parts) < 4:
                problems.append(f'{lineno}: face has fewer than three corners')
            for corner in parts[1:]:
                refs = corner.split('/')
                if len(refs) > 3 or not refs[0]:
                    problems.append(f'{lineno}: malformed corner {corner}')
                    continue
                for kind, value in zip(('v', 'vt', 'vn'), refs):
                    if not value:
                        continue
                    try:
                        index = int(value)
                    except ValueError:
                        problems.append(f'{lineno}: invalid {kind} index {value}')
                        continue
                    if index == 0 or (index > 0 and index > counts[kind]) or (index < 0 and -index > counts[kind]):
                        problems.append(f'{lineno}: out-of-range {kind} index {index} (seen {counts[kind]})')
    return counts, problems


def selftest():
    good = 'v 0 0 0\nv 1 0 0\nv 0 1 0\nvt 0 0\nvn 0 0 1\nf -3/1/1 -2/1/1 -1/1/1\n'
    assert audit(good)[1] == []
    assert audit(good.replace('-3/1/1', '0/1/1'))[1]
    assert audit(good.replace('-3/1/1', '-4/1/1'))[1]
    assert audit(good.replace('-3/1/1', '-3/2/1'))[1]
    assert audit(good.replace('-3/1/1', '-3/1/2'))[1]
    assert audit('f 1 2')[1]
    assert audit('v 0 0 0\nf x 1 1')[1]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('obj', nargs='*', type=Path)
    parser.add_argument('--selftest', action='store_true')
    args = parser.parse_args()
    if args.selftest:
        selftest()
        print('selftest passed')
    failed = False
    for path in args.obj:
        counts, errors = audit(path.read_text(encoding='utf-8', errors='replace'))
        print(f'{path}: {counts}, invalid corners={len(errors)}')
        for error in errors[:20]:
            print('  ' + error)
        failed |= bool(errors)
    raise SystemExit(1 if failed else 0)


if __name__ == '__main__':
    main()
