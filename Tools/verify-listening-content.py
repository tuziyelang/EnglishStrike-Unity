#!/usr/bin/env python3
"""Verify actual question/voice files. Does not run C#, Unity, or device gameplay."""
import hashlib
import json
from pathlib import Path
import sys
import wave

root = Path(sys.argv[1]).resolve() if len(sys.argv) > 1 else Path(__file__).resolve().parents[1]
resources = root / 'Assets/EnglishStrike/Resources'
content = json.loads((resources / 'welcome-unit1.json').read_text())
deck = json.loads((resources / 'listening-rounds.json').read_text())
phrases = {p['id']: p for p in content['phrases']}
assert len(phrases) == len(content['phrases'])
assert deck['schemaVersion'] == 1 and len(deck['rounds']) == 5
assert len({r['questionId'] for r in deck['rounds']}) == 5
voices = set()
for r in deck['rounds']:
    assert len(r['answerIds']) == 3 and len(set(r['answerIds'])) == 3
    assert r['correctAnswerId'] in r['answerIds']
    assert len({phrases[a]['english'].strip().casefold() for a in r['answerIds']}) == 3
    for phrase_id in {r['voicePhraseId'], *r['answerIds']}:
        p = phrases[phrase_id]
        assert p['audioStatus'] == 'RECORDED'
        path = resources / p['audioPath']
        with wave.open(str(path), 'rb') as wav:
            assert wav.getnframes() > 0 and wav.getnchannels() == 1
            assert wav.getsampwidth() == 2 and wav.getframerate() == 24000
            assert len(wav.readframes(wav.getnframes())) > 0
        voices.add(p['audioPath'])
assert deck['rounds'][-1]['voicePhraseId'] == 'name_question'
assert deck['rounds'][-1]['correctAnswerId'] == 'name_tutu'
session = (root / 'Assets/EnglishStrike/Runtime/GameSession.cs').read_text()
hud = (root / 'Assets/EnglishStrike/Runtime/GameHud.cs').read_text()
assert 'onRespond' not in session + hud and 'CompleteObjective()' not in session
report = {
    'check': 'Question data and WAV content only; not C# compilation or Unity gameplay',
    'passed': True, 'rounds': 5, 'uniqueAudioReferences': len(voices),
    'deckSha256': hashlib.sha256((resources / 'listening-rounds.json').read_bytes()).hexdigest(),
    'unityCompilation': 'NOT_RUN', 'unityTests': 'NOT_RUN', 'physicalDevice': 'NOT_TESTED',
}
(root / 'Logs').mkdir(exist_ok=True)
(root / 'Logs/listening-content-check.json').write_text(json.dumps(report, indent=2) + '\n')
print(json.dumps(report, indent=2))
