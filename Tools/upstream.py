"""Review source changes from a local MetaMystia checkout without changing either tree."""
import argparse
import difflib
from pathlib import Path
import subprocess
import sys

BASE = '37a7d2835a3408d0976f7365caaf3c4245faf2fe'
root = Path(__file__).resolve().parents[1]
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--repo', type=Path, default=root.parent / 'MetaMystia')
parser.add_argument('--base', default=BASE)
parser.add_argument('--head', default='HEAD')
parser.add_argument('--patch', action='store_true', help='emit only applicable changes to stdout')
args = parser.parse_args()


def git(*cmd):
    return subprocess.check_output(['git', '-C', args.repo, *cmd])


def revision(ref):
    return git('rev-parse', '--verify', '--end-of-options', ref + '^{commit}').decode().strip()


def normalize(text):
    return text.replace('MetaMystia', 'SgrMystia').replace('metamystia', 'sgrmystia').replace('\r\n', '\n')


base, head = map(revision, (args.base, args.head))
print(f'{base} -> {head}', file=sys.stderr)
changes = git('diff', '--name-status', '--no-renames', '-z', base, head, '--', 'src', 'tests').decode().split('\0')
for status, path in zip(changes[::2], changes[1::2]):
    target = normalize(path)
    file = root / target
    if (status != 'M' or not file.is_file() or not file.resolve().is_relative_to(root)
            or file.suffix not in ('.cs', '.json') or 'ResourceEx' in path
            or any(c.isspace() for c in path)):
        print('review', status, path, file=sys.stderr)
        continue
    try:
        before, after = [normalize(git('show', f'{ref}:{path}').decode()) for ref in (base, head)]
        local = file.read_text(encoding='utf-8')
    except UnicodeDecodeError:
        print('review binary', path, file=sys.stderr)
        continue
    if local == after:
        print('present', target, file=sys.stderr)
        continue
    if local != before or 'ResourceEx' in after or not all(t.endswith('\n') for t in (before, after)):
        print('review', target, file=sys.stderr)
        continue
    diff = ''.join(difflib.unified_diff(before.splitlines(True), after.splitlines(True),
                                        'a/' + target, 'b/' + target)).encode()
    check = subprocess.run(['git', 'apply', '--check', '-'], cwd=root, input=diff, capture_output=True)
    print('review' if check.returncode else 'ready', target, file=sys.stderr)
    if args.patch and not check.returncode:
        sys.stdout.buffer.write(diff)
