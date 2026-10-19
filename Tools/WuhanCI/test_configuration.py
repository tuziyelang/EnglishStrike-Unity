"""Local configuration/evidence-collector tests. Synthetic XML is NOT a Unity result."""
import json
import os
from pathlib import Path
import re
import tempfile
import unittest
from unittest.mock import patch
import xml.etree.ElementTree as ET
import yaml

import collect as evidence

ROOT = Path(__file__).resolve().parents[2]
WORKFLOW = ROOT/'.github/workflows/wuhan-validation.yml'


class ConfigurationChecks(unittest.TestCase):
    def test_manual_only_and_job_approval_guards(self):
        workflow = yaml.load(WORKFLOW.read_text(), Loader=yaml.BaseLoader)
        self.assertEqual(set(workflow['on']), {'workflow_dispatch'})
        self.assertEqual(workflow['permissions'], {'contents': 'read'})
        for job in workflow['jobs'].values():
            for phrase in ('inputs.approved', 'inputs.license_confirmed', 'inputs.budget_reviewed',
                           "github.run_attempt == '1'", "vars.ES_WUHAN_CI_ENABLED == 'true'", 'vars.ES_WUHAN_APPROVED_SHA'):
                self.assertIn(phrase, job['if'])
            self.assertEqual(job['timeout-minutes'], '30')
        inputs = workflow['on']['workflow_dispatch']['inputs']
        for key in ('approved', 'license_confirmed', 'budget_reviewed'):
            self.assertEqual(inputs[key]['default'], 'false')

    def test_actions_pinned_and_no_builder(self):
        source = WORKFLOW.read_text()
        for uses in re.findall(r'uses: ([^\s#]+)', source):
            self.assertRegex(uses, r'^[\w/-]+@[0-9a-f]{40}$')
        self.assertNotIn('unity-builder@', source)
        self.assertNotIn('UNITY_LICENSE:', source)
        self.assertIn('testMode: EditMode', source)
        self.assertIn('-assemblyNames EnglishStrike.Wuhan.EditTests -esWuhanSceneValidation', source)
        self.assertIn('retention-days: 3', source)
        self.assertIn('coverageEnabled: false', source)
        self.assertIn('githubToken: \'\'', source)

    def test_test_fixture_preserves_24_cases(self):
        source = (ROOT/'Assets/EnglishStrike/WuhanMap/Tests/Editor/WuhanGeometryTests.cs').read_text()
        count = len(re.findall(r'\[Test\]', source)) + len(re.findall(r'\[TestCase\(', source))
        self.assertEqual(count, 24)
        hook = (ROOT/'Assets/EnglishStrike/WuhanMap/Tests/Editor/WuhanCiLifecycle.cs').read_text()
        self.assertNotIn('[Test]', hook)
        self.assertIn('if (Requested) WuhanValidation.RunBatch();', hook)

    def fixture(self, root, count=24, overall='Passed'):
        root = Path(root)
        raw = root/'raw-artifacts'
        raw.mkdir()
        (raw/'.es-wuhan-run.json').write_text(json.dumps({
            'run_id': os.environ.get('GITHUB_RUN_ID', 'manual'), 'attempt': os.environ.get('GITHUB_RUN_ATTEMPT', '1'),
            'source_sha': os.environ.get('ES_TARGET_SHA', '')}))
        doc = ET.Element('test-run', result=overall)
        for i in range(count):
            ET.SubElement(doc, 'test-case', result='Passed', classname='EnglishStrike.WuhanMap.Tests.WuhanGeometryTests', fullname=f'synthetic-case-{i}')
        ET.ElementTree(doc).write(raw/'editmode-results.xml')
        (raw/'editor.log').write_text('SYNTHETIC fixture only, not a Unity run\npassword fake-sensitive-value\nhello fake-sensitive-value\n')
        logs = root/'Logs'
        logs.mkdir()
        (logs/'WuhanCompileGate.txt').write_text('SYNTHETIC fixture after script compilation: 6000.3.22f1')
        (logs/'WuhanValidation.json').write_text(json.dumps({'status': 'passed', 'unityVersion': '6000.3.22f1', 'buildings': 67,
            'inputBuildings': 67, 'roads': 100, 'meshTriangles': 2000, 'errors': 0, 'missingScripts': 0, 'warnings': 0, 'console': []}))
        m = root/'Assets/EnglishStrike/WuhanMap'
        (m/'Generated').mkdir(parents=True)
        for name in ('WuhanSample.unity', 'WuhanSample.unity.meta', 'Generated.meta', 'Generated/mesh.asset', 'Generated/wall.mat'):
            (m/name).write_text('SYNTHETIC fixture only')
        return root

    def test_missing_evidence_fails_closed(self):
        with tempfile.TemporaryDirectory() as tmp:
            report = evidence.collect(Path(tmp), Path(tmp)/'evidence')
            self.assertEqual(report['status'], 'failed')
            self.assertEqual(report['actual_cases'], 0)

    def test_synthetic_collector_fixture_preserves_structure_and_redacts(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = self.fixture(tmp)
            (root/'Unity_lic.ulf').write_text('DO NOT UPLOAD THIS')
            (root/'raw-artifacts/activation.log').write_text('opaque-activation-material')
            with patch.dict(os.environ, {'UNITY_PASSWORD': 'fake-sensitive-value'}):
                report = evidence.collect(root, root/'evidence')
            self.assertEqual(report['status'], 'passed')
            self.assertNotIn('fake-sensitive-value', (root/'evidence/logs/editor-0-editor.log').read_text())
            self.assertFalse(any(p.suffix == '.ulf' for p in (root/'evidence').rglob('*')))
            self.assertFalse(any('activation' in p.name for p in (root/'evidence').rglob('*')))
            self.assertEqual(len(ET.parse(root/'evidence/logs/editmode-results.xml').getroot().findall('.//test-case')), 24)
            self.assertTrue((root/'evidence/sha256.json').is_file())

    def test_wrong_case_count_rejects_scene_publication(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = self.fixture(tmp, count=23)
            report = evidence.collect(root, root/'evidence')
            self.assertEqual(report['status'], 'failed')
            self.assertFalse((root/'evidence/scene-assets').exists())

    def test_failed_lifecycle_is_not_hidden_by_24_passed_cases(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = self.fixture(tmp, overall='Failed')
            self.assertEqual(evidence.collect(root, root/'evidence')['status'], 'failed')

    def test_unexpected_generated_file_rejected(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = self.fixture(tmp)
            (root/'Assets/EnglishStrike/WuhanMap/Generated/private.ulf').write_text('DO NOT PUBLISH')
            self.assertEqual(evidence.collect(root, root/'evidence')['status'], 'failed')
            self.assertFalse((root/'evidence/scene-assets').exists())

    def test_missing_scene_statistics_fails(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = self.fixture(tmp)
            (root/'Logs/WuhanValidation.json').unlink()
            (root/'raw-artifacts/.es-wuhan-run.json').write_text(json.dumps({'run_id': 'stale-run'}))
            self.assertEqual(evidence.collect(root, root/'evidence')['status'], 'failed')

    def test_existing_output_cannot_leak_previous_artifacts(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = self.fixture(tmp)
            (root/'evidence').mkdir()
            (root/'evidence/old-private.ulf').write_text('old-output-must-not-upload')
            with self.assertRaises(ValueError):
                evidence.collect(root, root/'evidence')

    def test_stale_run_results_never_publish_as_current_success(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = self.fixture(tmp)
            (root/'raw-artifacts/.es-wuhan-run.json').write_text(json.dumps({'run_id': 'stale-run'}))
            report = evidence.collect(root, root/'evidence')
            self.assertEqual(report['status'], 'failed')
            self.assertFalse((root/'evidence/scene-assets').exists())

    def test_symlink_cannot_escape_artifact_allowlist(self):
        with tempfile.TemporaryDirectory() as tmp, tempfile.TemporaryDirectory() as outside:
            root = self.fixture(tmp)
            secret = Path(outside)/'not-a-resource'
            secret.write_text('DO NOT READ OR PUBLISH')
            (root/'Assets/EnglishStrike/WuhanMap/Generated/link.asset').symlink_to(secret)
            with self.assertRaises(ValueError):
                evidence.collect(root, root/'evidence')


if __name__ == '__main__':
    unittest.main(verbosity=2)
