#!/usr/bin/env python3
"""Bounded native process startup smoke test. Requires a graphical display (Xvfb on Linux)."""
import argparse
import subprocess
import sys
import time
from pathlib import Path


def main():
    p = argparse.ArgumentParser()
    p.add_argument('executable', type=Path)
    p.add_argument('--seconds', type=float, default=5)
    args = p.parse_args()
    if not args.executable.is_file():
        print('Executable missing', file=sys.stderr)
        return 2
    process = subprocess.Popen([str(args.executable.resolve())], stdout=subprocess.PIPE, stderr=subprocess.PIPE)
    try:
        try:
            out, err = process.communicate(timeout=args.seconds)
            print('GUI exited unexpectedly during smoke window', file=sys.stderr)
            print((out + err).decode(errors='replace')[-5000:], file=sys.stderr)
            return 1
        except subprocess.TimeoutExpired:
            print(f'GUI process survived {args.seconds}s without early exit (not a functional GUI test).')
            return 0
    finally:
        if process.poll() is None:
            process.terminate()
            try:
                process.communicate(timeout=3)
            except subprocess.TimeoutExpired:
                process.kill()
                process.communicate()


if __name__ == '__main__':
    sys.exit(main())
