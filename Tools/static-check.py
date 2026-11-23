#!/usr/bin/env python3
"""Run with pip-installed tree-sitter and tree-sitter-c-sharp. No Unity runtime claims."""
import json
import pathlib
from tree_sitter import Language, Parser
import tree_sitter_c_sharp

root = pathlib.Path(__file__).resolve().parents[1]
parser = Parser(Language(tree_sitter_c_sharp.language()))
results = []
for path in sorted((root / 'Assets').rglob('*.cs')):
    tree = parser.parse(path.read_bytes())
    errors = []
    def visit(node):
        if node.type == 'ERROR' or node.is_missing:
            errors.append({'type': node.type, 'line': node.start_point.row + 1, 'column': node.start_point.column + 1})
        for child in node.children:
            visit(child)
    visit(tree.root_node)
    results.append({'file': str(path.relative_to(root)), 'errors': errors})
for path in [*root.rglob('*.asmdef'), root / 'Packages/manifest.json', *root.joinpath('Assets/EnglishStrike/Content').glob('*.json')]:
    json.loads(path.read_text())
report = {'check': 'C# syntax parsing only; not Unity compilation or play testing', 'files': len(results),
          'passed': all(not row['errors'] for row in results), 'results': results}
(root / 'Logs').mkdir(exist_ok=True)
(root / 'Logs/static-syntax-check.json').write_text(json.dumps(report, indent=2))
print(json.dumps({key: value for key, value in report.items() if key != 'results'}))
if not report['passed']:
    print([row for row in results if row['errors']])
    raise SystemExit(1)
