#!/usr/bin/env python3
"""Detect duplicate or malformed Unity asset GUIDs without requiring Unity Editor."""
import argparse
import pathlib
import re
import sys

GUID = re.compile(r'^guid:\s*([0-9a-fA-F]{32})\s*$', re.MULTILINE)

def audit(root):
    seen = {}
    errors = []
    for path in sorted(root.rglob('*.meta')):
        if '.git' in path.parts or 'Library' in path.parts or 'Temp' in path.parts:
            continue
        text = path.read_text(encoding='utf-8-sig', errors='replace')
        matches = GUID.findall(text)
        if len(matches) != 1:
            errors.append(f'{path}: expected exactly one valid GUID, found {len(matches)}')
            continue
        guid = matches[0].lower()
        if guid in seen:
            errors.append(f'{path}: duplicate GUID {guid} (first: {seen[guid]})')
        else:
            seen[guid] = path
    return errors

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('root', type=pathlib.Path, nargs='?', default=pathlib.Path('Assets'))
    args = parser.parse_args()
    if not args.root.is_dir():
        parser.error(f'not a directory: {args.root}')
    errors = audit(args.root)
    for error in errors:
        print(error, file=sys.stderr)
    print(f'Meta GUID audit: {len(errors)} issue(s)')
    return int(bool(errors))

if __name__ == '__main__':
    raise SystemExit(main())
