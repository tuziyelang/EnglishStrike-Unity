#!/usr/bin/env python3
"""Fail before heavyweight downloads/activation; no secret values are printed."""
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys

root = Path(__file__).resolve().parents[2]
os.chdir(root)
mode = sys.argv[1]
expected = os.environ.get('ES_TARGET_SHA', '')
if not re.fullmatch(r'[0-9a-f]{40}', expected):
    sys.exit('Expected an approved full commit SHA')
actual = subprocess.check_output(['git', 'rev-parse', 'HEAD'], text=True).strip()
if actual != expected:
    sys.exit('Checkout does not match approved SHA')
if subprocess.check_output(['git', 'status', '--porcelain', '--untracked-files=normal'], text=True).strip():
    sys.exit('Use a clean isolated checkout')
version = (root/'ProjectSettings/ProjectVersion.txt').read_text()
if not re.search(r'^m_EditorVersion: 6000\.3\.22f1$', version, re.M):
    sys.exit('Project must use exactly Unity 6000.3.22f1')
if mode == 'hosted':
    if not all(os.environ.get(k) for k in ('UNITY_EMAIL', 'UNITY_PASSWORD', 'UNITY_SERIAL')):
        sys.exit('Missing existing-Pro Secrets; stop without pulling image or activating')
    if os.environ.get('UNITY_LICENSE'):
        sys.exit('License-file/Personal import is not an approved activation route in this configuration')
    # Conservative disk reserve for the published 8.04 GB compressed image,
    # extracted Docker layers, package import, Library and generated resources.
    free = shutil.disk_usage('/var/lib/docker').free
    if free < 20 * 1024**3:
        sys.exit('Less than 20 GiB free for Docker/import. Stop; do not upgrade runners or retry automatically')
elif mode == 'native':
    editor = Path(os.environ.get('ES_UNITY_EDITOR', ''))
    if not editor.is_file() or not os.access(editor, os.X_OK):
        sys.exit('Configure the existing Hub-activated native Editor path; no install/activation is attempted')
    if shutil.disk_usage(root).free < 5 * 1024**3:
        sys.exit('Insufficient free disk space for an isolated native import')
else:
    sys.exit('Unknown execution mode')
(root/'raw-artifacts').mkdir(exist_ok=True)
(root/'raw-artifacts/.es-wuhan-run.json').write_text(json.dumps({
    'run_id': os.environ.get('GITHUB_RUN_ID', 'manual'),
    'attempt': os.environ.get('GITHUB_RUN_ATTEMPT', '1'),
    'source_sha': actual
}))
print('Preflight passed; entitlement and billing approval remain owner prerequisites, not inferred from secret presence')
