#!/usr/bin/env python3
"""Verify real Unity evidence before publishing a tightly allowlisted artifact.
This does not run Unity, repair results, infer success from exit code, or commit assets.
"""
import copy
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys
import urllib.parse
import xml.etree.ElementTree as ET

EXPECTED_CASES = 24
MAX_BYTES = 100 * 1024**2


def sanitize(text):
    for key in ('UNITY_EMAIL', 'UNITY_PASSWORD', 'UNITY_SERIAL', 'UNITY_LICENSE', 'GITHUB_TOKEN'):
        value = os.environ.get(key)
        if value:
            for variant in {value, urllib.parse.quote(value, safe='')}:
                text = text.replace(variant, '[REDACTED]')
    # Unity may produce session credentials not known to GitHub's secret masker.
    text = re.sub(r'(?im)^.*(?:licens(?:e|ing)|password|access[_ -]?token|refresh[_ -]?token|authorization|bearer|entitlement|\bserial\b).*$',
                  '[sensitive authentication/licensing detail omitted]', text)
    return re.sub(r'[\w.+-]+@[\w.-]+\.[A-Za-z]{2,}', '[email omitted]', text)


def collect(root, out):
    root, raw_out = Path(root).resolve(), Path(out)
    out = raw_out.resolve()
    if raw_out.is_symlink() or not out.is_relative_to(root):
        raise ValueError("Evidence output must stay inside the checkout")
    if out.exists() and any(out.iterdir()):
        raise ValueError("Refuse to reuse an existing evidence directory; use a clean checkout")
    out.mkdir(parents=True, exist_ok=True)
    problems, stats, count = [], None, 0
    summary = {'status': 'failed', 'expected_cases': EXPECTED_CASES, 'source_sha': os.environ.get('ES_TARGET_SHA', ''),
               'run_id': os.environ.get('GITHUB_RUN_ID'), 'unity_version_required': '6000.3.22f1',
               'scope': 'Editor C# compilation, Wuhan EditMode and generated scene structure; no APK/device/render proof'}
    def safe_file(path):
        p = path.resolve()
        if path.is_symlink() or not p.is_relative_to(root):
            raise ValueError('Artifact path escapes checkout')
        if path.stat().st_size > 20 * 1024**2:
            raise ValueError('Evidence file exceeds 20 MiB cap')
        return p
    def text_copy(source, relative):
        safe_file(source)
        target = out/relative
        target.parent.mkdir(parents=True, exist_ok=True)
        target.write_text(sanitize(source.read_text(errors='replace')))
    raw = root/'raw-artifacts'
    try:
        marker_path = raw/'.es-wuhan-run.json'
        safe_file(marker_path)
        run_marker = json.loads(marker_path.read_text())
        if (run_marker.get('run_id') != os.environ.get('GITHUB_RUN_ID', 'manual') or
            run_marker.get('attempt') != os.environ.get('GITHUB_RUN_ATTEMPT', '1') or
            run_marker.get('source_sha') != os.environ.get('ES_TARGET_SHA', '')):
            problems.append('Evidence belongs to another run/attempt/source SHA')
    except (OSError, ValueError):
        problems.append('No matching fresh preflight marker for this run')
    candidates = []
    for path in sorted(raw.rglob('*.xml')) if raw.exists() else []:
        try:
            safe_file(path)
            doc = ET.parse(path).getroot()
            cases = doc.findall('.//test-case')
            if any(c.get('classname', '').startswith('EnglishStrike.WuhanMap.Tests.') for c in cases):
                candidates.append((path, doc, cases))
        except (ET.ParseError, ValueError):
            problems.append('Invalid/oversized XML evidence')
    if len(candidates) != 1:
        problems.append('Expected exactly one real Wuhan NUnit XML result')
    else:
        path, doc, cases = candidates[0]
        count = len(cases)
        if (count != EXPECTED_CASES or any(c.get('result') != 'Passed' or
            c.get('classname') != 'EnglishStrike.WuhanMap.Tests.WuhanGeometryTests' for c in cases) or
            len({c.get('fullname') for c in cases}) != EXPECTED_CASES or doc.get('result') != 'Passed'):
            problems.append('NUnit run must contain exactly 24 passed cases and a passed overall result (including lifecycle hooks)')
        public_xml = copy.deepcopy(doc)
        for element in public_xml.iter():
            element.attrib.update({k: sanitize(v) for k, v in element.attrib.items()})
            if element.text: element.text = sanitize(element.text)
            if element.tail: element.tail = sanitize(element.tail)
        target_xml = out/'logs/editmode-results.xml'
        target_xml.parent.mkdir(parents=True, exist_ok=True)
        ET.ElementTree(public_xml).write(target_xml, encoding='utf-8', xml_declaration=True)
    marker = root/'Logs/WuhanCompileGate.txt'
    if marker.is_file(): safe_file(marker)
    if not marker.is_file() or 'after script compilation: 6000.3.22f1' not in marker.read_text():
        problems.append('Missing real Unity compilation entry marker')
    else:
        text_copy(marker, Path('logs/WuhanCompileGate.txt'))
    report = root/'Logs/WuhanValidation.json'
    if report.is_file():
        try:
            safe_file(report)
            stats = json.loads(report.read_text())
            if not (stats.get('status') == 'passed' and stats.get('unityVersion') == '6000.3.22f1' and
                    stats.get('buildings') == stats.get('inputBuildings') == 67 and stats.get('roads', 0) > 0 and
                    stats.get('meshTriangles', 0) > 0 and stats.get('errors') == 0 and stats.get('missingScripts') == 0):
                problems.append('Scene validation did not pass with complete building data and real metrics')
            # Preserve structured counters while sanitizing only message strings.
            public_stats = dict(stats)
            public_stats['console'] = [sanitize(str(s)) for s in stats.get('console', [])]
            if public_stats.get('error'):
                public_stats['error'] = sanitize(public_stats['error'])
            target = out/'logs/WuhanValidation.json'
            target.parent.mkdir(parents=True, exist_ok=True)
            target.write_text(json.dumps(public_stats, indent=2)+'\n')
        except (ValueError, TypeError):
            problems.append('Invalid scene validation JSON')
    else:
        problems.append('Missing real generated-scene validation JSON')
    logs = [p for p in sorted(raw.rglob('*.log'))
            if p.name.lower() in ('editmode.log', 'editor.log', 'unity-editor.log')
            and not re.search(r'activation|licens|credential', str(p.relative_to(raw)), re.I)] if raw.exists() else []
    if not logs:
        problems.append('No Editor log captured')
    for i, log in enumerate(logs):
        text_copy(log, Path('logs')/f'editor-{i}-{log.name}')
    map_root = root/'Assets/EnglishStrike/WuhanMap'
    required = [map_root/'WuhanSample.unity', map_root/'WuhanSample.unity.meta', map_root/'Generated.meta']
    generated = map_root/'Generated'
    if not all(p.is_file() for p in required) or not generated.is_dir():
        problems.append('Saved scene, metadata or Generated resources missing')
    else:
        assets = required + sorted(p for p in generated.rglob('*') if p.is_file())
        if not any(p.suffix == '.asset' for p in assets) or not any(p.suffix == '.mat' for p in assets):
            problems.append('Missing persistent Mesh/Material assets')
        if any(p.suffix not in ('.unity', '.meta', '.asset', '.mat') for p in assets):
            problems.append('Unexpected generated artifact type')
        if sum(p.stat().st_size for p in assets) > MAX_BYTES // 2:
            problems.append('Scene resources exceed 50 MiB cap; stop for review')
        if not problems:
            for path in assets:
                safe_file(path)
                relative = path.relative_to(root)
                target = out/'scene-assets'/relative
                target.parent.mkdir(parents=True, exist_ok=True)
                shutil.copyfile(path, target)
            # Graphics settings assignment may be needed by an entirely fresh clone.
            # Never include credentials, UserSettings, Library, or CombatLab assets.
            for name in ('GraphicsSettings.asset', 'QualitySettings.asset'):
                path = root/'ProjectSettings'/name
                if path.is_file():
                    text_copy(path, Path('scene-assets/ProjectSettings')/name)
    summary.update({'status': 'failed' if problems else 'passed', 'actual_cases': count,
                    'scene_counts': {k: stats.get(k) for k in ('buildings', 'roads', 'meshTriangles', 'warnings', 'errors')} if stats else None,
                    'problems': problems})
    (out/'summary.json').write_text(json.dumps(summary, indent=2)+'\n')
    payloads = sorted(p for p in out.rglob('*') if p.is_file())
    if sum(p.stat().st_size for p in payloads) > MAX_BYTES:
        raise ValueError('Total artifact exceeds 100 MiB; stop for review')
    hashes = {str(p.relative_to(out)): hashlib.sha256(p.read_bytes()).hexdigest() for p in payloads}
    (out/'sha256.json').write_text(json.dumps(hashes, indent=2)+'\n')
    return summary


def main():
    root = Path(__file__).resolve().parents[2]
    os.chdir(root)
    expected = os.environ.get('ES_TARGET_SHA', '')
    actual = subprocess.check_output(['git', 'rev-parse', 'HEAD'], text=True).strip()
    if not expected or actual != expected:
        sys.exit('Refuse to package evidence for an unapproved checkout')
    summary = collect(root, root/'ci-evidence')
    print(json.dumps(summary, indent=2))
    if os.environ.get('GITHUB_OUTPUT'):
        with open(os.environ['GITHUB_OUTPUT'], 'a') as output:
            output.write('package_ready=true\n')
    sys.exit(0 if summary['status'] == 'passed' else 1)


if __name__ == '__main__':
    main()
