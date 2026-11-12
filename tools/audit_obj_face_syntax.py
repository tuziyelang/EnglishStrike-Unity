#!/usr/bin/env python3
"""Detect malformed OBJ face corners before Unity import (syntax only)."""
import argparse
import json
from pathlib import Path


def logical_lines(text):
    """Join OBJ backslash-continuation records, retaining their starting line."""
    pending = ''
    start = 1
    for number, raw in enumerate(text.splitlines(), 1):
        content = raw.partition('#')[0].rstrip()
        if not pending:
            start = number
        continued = content.endswith('\\')
        pending += content[:-1].rstrip() + ' ' if continued else content
        if not continued:
            yield start, pending
            pending = ''
    if pending:
        yield start, pending + ' \\'


def audit(text):
    errors = []
    for line_no, line in logical_lines(text):
        parts = line.split()
        if not parts or parts[0] != 'f':
            continue
        if len(parts) < 4:
            errors.append({'line': line_no, 'reason': 'face_has_fewer_than_three_corners'})
        for corner in parts[1:]:
            fields = corner.split('/')
            if len(fields) > 3 or not fields[0] or (len(fields) == 2 and not fields[1]) or (len(fields) == 3 and not fields[2]):
                errors.append({'line': line_no, 'reason': 'invalid_face_corner', 'corner': corner})
                continue
            for field in fields:
                if field and (not field.lstrip('-').isascii() or not field.lstrip('-').isdigit() or not field.lstrip('-').strip('0')):
                    errors.append({'line': line_no, 'reason': 'invalid_face_index', 'corner': corner})
                    break
    return errors


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('objects', nargs='+', type=Path)
    parser.add_argument('--strict', action='store_true')
    args = parser.parse_args()
    result = {str(p): audit(p.read_text(encoding='utf-8-sig', errors='replace')) for p in args.objects}
    print(json.dumps(result, indent=2))
    if args.strict and any(result.values()):
        raise SystemExit(1)


if __name__ == '__main__':
    main()
