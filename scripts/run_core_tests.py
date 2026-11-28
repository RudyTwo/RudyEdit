#!/usr/bin/env python3
"""Run prototype C# suite and create machine-readable CI test reports."""
from __future__ import annotations

import argparse
import json
import re
import subprocess
import sys
import time
from datetime import datetime, timezone
from pathlib import Path
from xml.etree import ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]
DEFAULT_PROJECT = ROOT / 'tests/RudyVim.Core.Tests/RudyVim.Core.Tests.csproj'


def parse_results(output: str, exit_code: int) -> dict:
    cases = []
    for raw in output.splitlines():
        if raw.startswith('PASS '):
            cases.append({'name': raw[5:].strip(), 'status': 'passed'})
        elif raw.startswith('FAIL '):
            name, sep, message = raw[5:].partition(': ')
            cases.append({'name': name.strip(), 'status': 'failed', 'message': message if sep else raw})
    match = re.search(r'(?m)^SUMMARY tests=(\d+) passed=(\d+) failed=(\d+)\s*$', output)
    counts_match = (match is not None and
                    len(cases) == int(match.group(1)) and
                    sum(c['status'] == 'passed' for c in cases) == int(match.group(2)) and
                    sum(c['status'] == 'failed' for c in cases) == int(match.group(3)))
    if not counts_match:
        cases.append({'name': 'test-runner-infrastructure', 'status': 'failed',
                      'message': 'Missing/inconsistent C# SUMMARY line; possible build failure. See console.log.'})
    if exit_code != 0 and not any(c['status'] == 'failed' for c in cases):
        cases.append({'name': 'dotnet-process-exit', 'status': 'failed',
                      'message': f'dotnet exited with code {exit_code}'})
    passed = sum(c['status'] == 'passed' for c in cases)
    failed = sum(c['status'] == 'failed' for c in cases)
    return {'success': exit_code == 0 and counts_match and failed == 0,
            'total': len(cases), 'passed': passed, 'failed': failed, 'cases': cases,
            'dotnet_exit_code': exit_code}


def write_results(result: dict, raw: str, output_dir: Path) -> None:
    output_dir.mkdir(parents=True, exist_ok=True)
    result = {**result, 'timestamp_utc': datetime.now(timezone.utc).isoformat()}
    (output_dir/'console.log').write_text(raw, encoding='utf-8')
    (output_dir/'results.json').write_text(json.dumps(result, indent=2) + '\n', encoding='utf-8')
    report = [f"RudyEdit core regression suite | {result['timestamp_utc']}",
              f"Total: {result['total']} | Passed: {result['passed']} | Failed: {result['failed']}",
              f"dotnet exit code: {result['dotnet_exit_code']}", '', 'Failures:']
    report.extend(f"- {c['name']}: {c.get('message', 'Unknown error')}" for c in result['cases'] if c['status'] == 'failed')
    if result['failed'] == 0:
        report.append('None')
    report.extend(['', 'All tests:'])
    report.extend(f"- {c['status'].upper()} {c['name']}" for c in result['cases'])
    (output_dir/'report.txt').write_text('\n'.join(report) + '\n', encoding='utf-8')
    suite = ET.Element('testsuite', {
        'name':'RudyEdit.Core', 'tests':str(result['total']),
        'failures':str(result['failed']), 'errors':'0', 'skipped':'0',
    })
    for c in result['cases']:
        elem = ET.SubElement(suite, 'testcase', {'classname':'RudyEdit.Core', 'name':c['name']})
        if c['status'] == 'failed':
            fail = ET.SubElement(elem, 'failure', {'message':c.get('message','Failure')})
            fail.text = c.get('message','Failure')
    ET.ElementTree(suite).write(output_dir/'junit.xml', encoding='utf-8', xml_declaration=True)


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--results-dir', type=Path, default=ROOT/'test-results')
    parser.add_argument('--project', type=Path, default=DEFAULT_PROJECT)
    args = parser.parse_args()
    started = time.perf_counter()
    cmd = ['dotnet', 'run', '--project', str(args.project), '--configuration', 'Release']
    try:
        process = subprocess.run(cmd, cwd=ROOT, capture_output=True, text=True, errors='replace', timeout=300)
        output = process.stdout + ('\n' if process.stderr else '') + process.stderr
        code = process.returncode
    except (OSError, subprocess.TimeoutExpired) as exc:
        code, output = 1, f'ERROR: {exc}\n'
    result = parse_results(output, code)
    result['duration_seconds'] = round(time.perf_counter() - started, 3)
    write_results(result, output, args.results_dir)
    print(f"RudyEdit core tests: {result['passed']} passed, {result['failed']} failed ({result['duration_seconds']}s)")
    if result['failed']:
        print(f"See {args.results_dir/'report.txt'} and {args.results_dir/'console.log'}", file=sys.stderr)
    return 0 if result['success'] else 1


if __name__ == '__main__':
    sys.exit(main())
