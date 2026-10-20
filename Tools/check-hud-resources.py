#!/usr/bin/env python3
"""Dependency/reference checks only. This does NOT compile C# or run Unity tests."""
import argparse
from collections import Counter
import json
from pathlib import Path
import re
import sys

ROOT = Path(__file__).resolve().parents[1]
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--asset-inventory', type=Path, help='Use a pinned Git tree for binary paths absent from a text-only checkout')
parser.add_argument('--baseline', type=Path, help='Optional pristine source snapshot for protected-file comparison')
parser.add_argument('--output', type=Path)
args = parser.parse_args()
results = []


def check(name, condition, detail):
    results.append({'name': name, 'passed': bool(condition), 'detail': detail})


assets = ROOT / 'Assets'
metas = list(assets.rglob('*.meta'))
guids = []
invalid = []
for meta in metas:
    match = re.search(r'^guid: ([0-9a-f]{32})$', meta.read_text(), re.M)
    if not match:
        invalid.append(str(meta.relative_to(ROOT)))
    else:
        guids.append(match.group(1))
duplicates = [guid for guid, count in Counter(guids).items() if count > 1]
check('meta-guid-format', not invalid, invalid or f'{len(metas)} valid meta files')
check('meta-guid-uniqueness', not duplicates, duplicates or f'{len(guids)} distinct GUIDs')
ui = assets / 'EnglishStrike/Runtime/UI'
expected = {
    'CombatHud': '7e5530e93920407dafb8612b6bbcf990',
    'ListeningCardUI': 'eb69b744f01d43c28a8a5173e1cc201c',
    'TouchControls': '3abfd828be5443af9d98c50b2c3e4336',
    'WeaponMountPoint': '33c88d301e904c59a21b38a0b3f14bbb',
    'EnemyMountPoint': '40c74c334d414998a7670df0c2a64974',
}
for name, guid in expected.items():
    source = ui / (name + '.cs')
    meta = ui / (name + '.cs.meta')
    check('script-and-guid:' + name,
          source.exists() and meta.exists() and ('guid: ' + guid) in meta.read_text(), str(source.relative_to(ROOT)))
mismatches = []
for source in (assets / 'EnglishStrike/Runtime').rglob('*.cs'):
    for name in re.findall(r'public\s+(?:sealed\s+)?class\s+(\w+)\s*:\s*MonoBehaviour', source.read_text()):
        if name != source.stem:
            mismatches.append(str(source.relative_to(ROOT)) + ':' + name)
check('monobehaviour-filenames', not mismatches, mismatches or 'All runtime MonoBehaviour names match files')
missing = [str(p.relative_to(ROOT)) for p in ui.rglob('*') if p.is_file() and not p.name.endswith('.meta') and not Path(str(p) + '.meta').exists()]
check('new-assets-have-metas', not missing and Path(str(ui) + '.meta').exists(), missing or 'UI folder and all scripts have meta files')
runtime_asm = json.loads((ui.parent / 'EnglishStrike.Runtime.asmdef').read_text())
check('ui-in-runtime-assembly', 'UnityEngine.UI' in runtime_asm['references'] and not list(ui.rglob('*.asmdef')), runtime_asm['name'])
check('no-unreviewed-default-assembly-copies', not (assets / 'EnglishStrike/UI/Runtime').exists(), 'Muse scripts live only inside EnglishStrike.Runtime')

inventory = None
if args.asset_inventory:
    inventory = json.loads(args.asset_inventory.read_text())
paths = {item['path'] for item in inventory['files']} if inventory else {str(p.relative_to(ROOT)) for p in assets.rglob('*') if p.is_file()}
content = json.loads((assets / 'EnglishStrike/Resources/welcome-unit1.json').read_text())
phrases = {p['id']: p for p in content['phrases']}
deck = json.loads((assets / 'EnglishStrike/Resources/listening-rounds.json').read_text())
missing_voices = []
for question in deck['rounds']:
    for phrase_id in {question['voicePhraseId'], *question['answerIds']}:
        phrase = phrases.get(phrase_id)
        path = 'Assets/EnglishStrike/Resources/' + (phrase or {}).get('audioPath', '__missing__')
        if not phrase or path not in paths or path + '.meta' not in paths:
            missing_voices.append({'phrase': phrase_id, 'path': path})
check('listening-audio-references', not missing_voices, missing_voices or {'questions': len(deck['rounds']), 'source': 'pinned Git inventory' if inventory else 'local filesystem', 'audio_import_or_playback_tested': False})

if args.baseline:
    protected = ['Assets/EnglishStrike/Runtime/FpsMotor.cs', 'Assets/EnglishStrike/Runtime/ListeningCombatModel.cs',
                 'Assets/EnglishStrike/Runtime/ListeningCombatDirector.cs', 'Assets/EnglishStrike/Runtime/EnglishTarget.cs',
                 'Assets/EnglishStrike/Runtime/GameSession.cs', 'Assets/EnglishStrike/Runtime/SaveData.cs',
                 'Assets/EnglishStrike/Runtime/SaveRepository.cs', 'Assets/EnglishStrike/Runtime/VoicePlayer.cs',
                 'Assets/EnglishStrike/Resources/welcome-unit1.json', 'Assets/EnglishStrike/Resources/listening-rounds.json',
                 'ProjectSettings/ProjectVersion.txt', 'Packages/manifest.json']
    changes = [path for path in protected if (ROOT / path).read_bytes() != (args.baseline / path).read_bytes()]
    check('protected-gameplay-and-data-unchanged', not changes, changes or f'{len(protected)} files byte-identical to baseline')
    audio_changes = [str(p.relative_to(args.baseline)) for p in (args.baseline / 'Assets/EnglishStrike').rglob('*') if p.is_file() and ('/Audio/' in str(p) or '/Resources/Voice/' in str(p)) and (not (ROOT / p.relative_to(args.baseline)).exists() or (ROOT / p.relative_to(args.baseline)).read_bytes() != p.read_bytes())]
    check('existing-audio-metadata-unchanged', not audio_changes, audio_changes or 'Downloaded audio metadata unchanged; binary objects inherited from base tree')

report = {'scope': 'Source/resource references only; NOT Unity compilation, rendering, physics, input playback or device testing',
          'unity_executed': False, 'inventory_commit': inventory['commit'] if inventory else None,
          'passed': sum(r['passed'] for r in results), 'failed': sum(not r['passed'] for r in results), 'checks': results}
rendered = json.dumps(report, indent=2, ensure_ascii=False) + '\n'
if args.output:
    args.output.parent.mkdir(parents=True, exist_ok=True)
    args.output.write_text(rendered)
print(rendered, end='')
sys.exit(bool(report['failed']))
