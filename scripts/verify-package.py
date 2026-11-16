#!/usr/bin/env python3
"""Verify a portable archive, its checksum, executable and documentation links."""
import argparse
import hashlib
from pathlib import Path, PurePosixPath
import re
import struct
import sys
import zipfile


REQUIRED = {
    'FocusVeil.exe', 'FocusVeil.exe.config', 'README.md', 'README.zh-CN.md',
    'LICENSE', 'CHANGELOG.md', 'CONTRIBUTING.md',
    'docs/ARCHITECTURE.md', 'docs/ACCEPTANCE.md', 'docs/REVIEW.md',
}


def verify(archive):
    checksum_file = archive.with_suffix(archive.suffix + '.sha256')
    checksum = checksum_file.read_text(encoding='ascii').strip().split()
    if len(checksum) != 2 or checksum[1] != archive.name:
        raise ValueError('The checksum must name this archive.')
    digest = hashlib.sha256()
    with archive.open('rb') as stream:
        for chunk in iter(lambda: stream.read(1024 * 1024), b''):
            digest.update(chunk)
    if checksum[0].lower() != digest.hexdigest():
        raise ValueError('The SHA-256 checksum does not match.')

    with zipfile.ZipFile(archive) as package:
        entries = package.namelist()
        names = set(entries)
        if len(entries) != len(names):
            raise ValueError('The archive contains duplicate paths.')
        casefolded = set()
        for name in names:
            path = PurePosixPath(name)
            key = name.casefold()
            if key in casefolded:
                raise ValueError('Duplicate package path on Windows: ' + name)
            casefolded.add(key)
            if path.is_absolute() or '..' in path.parts or '\\' in name or ':' in name:
                raise ValueError('Unsafe archive path: ' + name)
        missing = REQUIRED - names
        if missing:
            raise ValueError('Missing package files: ' + ', '.join(sorted(missing)))
        if package.testzip() is not None:
            raise ValueError('The archive contains corrupt data.')
        executable = package.read('FocusVeil.exe')
        if len(executable) < 64 or executable[:2] != b'MZ':
            raise ValueError('The application is not a Windows executable.')
        offset = struct.unpack_from('<I', executable, 0x3c)[0]
        if executable[offset:offset + 4] != b'PE\0\0':
            raise ValueError('The application has an invalid PE header.')
        for name in sorted(n for n in names if n.endswith('.md')):
            for link in re.findall(r'\]\(([^()\s]+)\)', package.read(name).decode('utf-8')):
                if re.match(r'[a-z]+://|#', link):
                    continue
                target = PurePosixPath(name).parent / link.split('#', 1)[0]
                parts = []
                for part in target.parts:
                    if part == '..':
                        if not parts:
                            raise ValueError('Documentation link leaves the package: ' + link)
                        parts.pop()
                    elif part != '.':
                        parts.append(part)
                if '/'.join(parts) not in names:
                    raise ValueError('Broken documentation link in ' + name + ': ' + link)
    return digest.hexdigest()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('archive', type=Path)
    args = parser.parse_args()
    try:
        checksum = verify(args.archive)
    except (OSError, ValueError, UnicodeError, zipfile.BadZipFile) as error:
        print('ERROR ' + str(error), file=sys.stderr)
        return 1
    print('Verified ' + args.archive.name + '\nSHA-256 ' + checksum)
    return 0


if __name__ == '__main__':
    sys.exit(main())
