"""Decides which findings of a scanner block the merge (06-seguridad.md, section 13).

Usage: gate.py osv|sarif|zap <report.json | folder of SARIF files>
Exit code 1 when something blocks, 2 when the report cannot be read.
"""

import json
import sys
from pathlib import Path

HIGH_SCORE = 7.0
ZAP_HIGH = 3


def read(path):
    return json.loads(Path(path).read_text(encoding='utf-8'))


def score_of(value):
    try:
        return float(value)
    except (TypeError, ValueError):
        return 0.0


def has_fix(vulnerability):
    return any(
        'fixed' in event
        for affected in vulnerability.get('affected', [])
        for span in affected.get('ranges', [])
        for event in span.get('events', [])
    )


def osv(report):
    """Blocks critical and high vulnerabilities that have a fix; lists the rest."""
    blocking = []
    for result in read(report).get('results') or []:
        for entry in result.get('packages', []):
            package = entry['package']
            by_id = {item['id']: item for item in entry.get('vulnerabilities', [])}
            for group in entry.get('groups', []):
                score = score_of(group.get('max_severity'))
                fixable = any(has_fix(by_id[name]) for name in group['ids'] if name in by_id)
                line = (
                    f"{package['name']}@{package['version']} {', '.join(group['ids'])} "
                    f"score {score or 'unknown'}, {'with' if fixable else 'without'} a fix"
                )
                print(line)
                if score >= HIGH_SCORE and fixable:
                    blocking.append(line)
    return blocking


def sarif(folder):
    """Blocks the results of CodeQL with a high or critical security severity."""
    files = list(Path(folder).glob('*.sarif'))
    if not files:
        raise FileNotFoundError(f'No SARIF file in {folder}')
    blocking = []
    for file in files:
        for run in read(file)['runs']:
            tools = [run['tool']['driver'], *run['tool'].get('extensions', [])]
            severity = {
                rule['id']: score_of(rule.get('properties', {}).get('security-severity'))
                for tool in tools
                for rule in tool.get('rules', [])
            }
            for result in run.get('results', []):
                rule = result.get('ruleId') or result.get('rule', {}).get('id')
                location = result['locations'][0]['physicalLocation']['artifactLocation']['uri']
                line = f'{rule} score {severity.get(rule, 0.0)} in {location}'
                print(line)
                if severity.get(rule, 0.0) >= HIGH_SCORE and not result.get('suppressions'):
                    blocking.append(line)
    return blocking


def zap(report):
    """Blocks the high alerts of ZAP; the medium ones and below are only listed."""
    blocking = []
    for site in read(report)['site']:
        for alert in site.get('alerts', []):
            line = f"{alert['riskdesc']}: {alert['alert']} ({alert['count']})"
            print(line)
            if int(alert['riskcode']) >= ZAP_HIGH:
                blocking.append(line)
    return blocking


def main(arguments):
    gates = {'osv': osv, 'sarif': sarif, 'zap': zap}
    if len(arguments) != 2 or arguments[0] not in gates:
        print(__doc__)
        return 2
    try:
        blocking = gates[arguments[0]](arguments[1])
    except (OSError, ValueError, KeyError) as error:
        print(f'The report cannot be read: {error}')
        return 2
    print(f'{len(blocking)} blocking finding(s)')
    for line in blocking:
        print(f'  BLOCKS {line}')
    return 1 if blocking else 0


if __name__ == '__main__':
    sys.exit(main(sys.argv[1:]))
