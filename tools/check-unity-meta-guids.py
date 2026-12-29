#!/usr/bin/env python3
"""Reject duplicate or malformed Unity .meta GUIDs in the source overlay.

Unity requires every .meta GUID to be unique across a project. The iOS build
assembles the checkout overlay (unity/OpenBonk) on top of an AssetRipper
export with tools/assemble-unity-workspace.py, which already refuses duplicate
overlay GUIDs. This checker runs in the fast static workflow so a duplicate is
caught in seconds instead of after a full macOS Unity import.
"""
import argparse
from pathlib import Path
import re
import sys

ROOT = Path(__file__).resolve().parent.parent
OVERLAY = ROOT / 'unity/OpenBonk'
GUID = re.compile(rb'^guid:\s*([0-9a-fA-F]{32})\s*$', re.MULTILINE)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--root', type=Path, default=OVERLAY,
                        help='overlay root to scan (default: unity/OpenBonk)')
    args = parser.parse_args()
    root = args.root.expanduser().resolve()
    if not root.is_dir():
        print(f'ERROR: overlay root not found: {root}', file=sys.stderr)
        return 1

    owners = {}
    errors = []
    for meta in sorted(root.rglob('*.meta')):
        relative = meta.relative_to(root)
        match = GUID.search(meta.read_bytes())
        if not match:
            errors.append(f'missing or malformed guid: {relative}')
            continue
        guid = match.group(1).lower().decode()
        if guid in owners:
            errors.append(f'duplicate guid {guid}: {owners[guid]} and {relative}')
        else:
            owners[guid] = relative

    if errors:
        for error in errors:
            print(f'ERROR: {error}', file=sys.stderr)
        print(f'Found {len(errors)} Unity metadata GUID problem(s) under {root}.',
              file=sys.stderr)
        return 1
    print(f'OK: {len(owners)} unique Unity metadata GUIDs under {root}.')
    return 0


if __name__ == '__main__':
    sys.exit(main())
