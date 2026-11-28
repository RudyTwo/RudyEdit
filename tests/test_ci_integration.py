"""Source-only tests of the GitHub integration and report generator."""
import importlib.util
import json
from pathlib import Path
import tempfile
import unittest
from xml.etree import ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]
spec = importlib.util.spec_from_file_location('report_runner', ROOT/'scripts/run_core_tests.py')
runner = importlib.util.module_from_spec(spec)
spec.loader.exec_module(runner)

class GitHubIntegrationTests(unittest.TestCase):
    def test_ci_jobs_present(self):
        workflow = (ROOT/'.github/workflows/ci.yml').read_text()
        for term in ('core-tests:', 'package-windows:', 'package-linux:', 'windows-latest',
                     'ubuntu-latest', 'archlinux:base-devel', 'xvfb-run', 'upload-artifact@v4',
                     'contents: read', 'pull_request:', 'workflow_dispatch:'):
            self.assertIn(term,workflow)

    def test_nightly_workflow_present(self):
        workflow = (ROOT/'.github/workflows/nightly.yml').read_text()
        self.assertIn('schedule:', workflow)
        self.assertIn('workflow_dispatch:', workflow)

    def test_docs_and_license(self):
        for name in ('README.md', 'docs/LICENSING.md','CONTRIBUTING.md','SECURITY.md',
                     'docs/GITHUB_SETUP.md','docs/TESTING.md','docs/RELEASE_PROCESS.md','docs/PROJECT_STATUS.md'):
            self.assertTrue((ROOT/name).is_file(), name)

    def test_pass_parser(self):
        output = 'PASS one\nPASS two\n\nSUMMARY tests=2 passed=2 failed=0\n'
        result=runner.parse_results(output,0)
        self.assertTrue(result['success'])
        self.assertEqual(2,result['passed'])
        self.assertEqual(0,result['failed'])

    def test_fail_parser(self):
        output='PASS one\nFAIL two: Expected x but got y\n\nSUMMARY tests=2 passed=1 failed=1\n'
        result=runner.parse_results(output,1)
        self.assertFalse(result['success'])
        self.assertEqual(1,result['failed'])

    def test_no_false_positive_if_dotnet_missing(self):
        result=runner.parse_results('dotnet: command not found\n',127)
        self.assertFalse(result['success'])
        self.assertGreaterEqual(result['failed'],1)

    def test_unexpected_exit_not_marked_green(self):
        result=runner.parse_results('PASS test\nSUMMARY tests=1 passed=1 failed=0\n',2)
        self.assertFalse(result['success'])
        self.assertGreater(result['failed'],0)

    def test_inconsistent_summary_fails(self):
        result=runner.parse_results('PASS one\nSUMMARY tests=10 passed=10 failed=0\n',0)
        self.assertFalse(result['success'])

    def test_writes_valid_junit_and_json(self):
        result=runner.parse_results('PASS one\nFAIL two: bad\nSUMMARY tests=2 passed=1 failed=1\n',1)
        with tempfile.TemporaryDirectory() as folder:
            path=Path(folder)
            runner.write_results(result,'sample',path)
            root=ET.parse(path/'junit.xml').getroot()
            self.assertEqual('2',root.attrib['tests'])
            self.assertEqual('1',root.attrib['failures'])
            data=json.loads((path/'results.json').read_text())
            self.assertEqual(1,data['failed'])
            self.assertIn('Failures:',(path/'report.txt').read_text())

    def test_gitignore_excludes_secrets_and_outputs(self):
        content=(ROOT/'.gitignore').read_text()
        for pattern in ('dist/', 'test-results/', '.env', '*.pfx', '**/bin/', '**/obj/'):
            self.assertIn(pattern, content)

if __name__=='__main__':
    unittest.main(verbosity=2)
