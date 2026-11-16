#!/usr/bin/env python3
"""Regression tests for the portable ZIP verifier."""
import hashlib
import importlib.util
from pathlib import Path
import struct
import tempfile
import unittest
import zipfile


ROOT = Path(__file__).resolve().parents[1]
SPEC = importlib.util.spec_from_file_location("verify_package", ROOT / "scripts/verify-package.py")
VERIFY_PACKAGE = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(VERIFY_PACKAGE)


class PackageVerificationTests(unittest.TestCase):
    def setUp(self):
        self.temporary = tempfile.TemporaryDirectory()
        self.archive = Path(self.temporary.name) / "FocusVeil-1.3.0-portable.zip"

    def tearDown(self):
        self.temporary.cleanup()

    def write_package(self, replacements=None, additions=None):
        files = {
            "FocusVeil.exe": self.executable(),
            "FocusVeil.exe.config": b"config",
            "README.md": b"[license](LICENSE)",
            "README.zh-CN.md": b"[license](LICENSE)",
            "LICENSE": b"license",
            "CHANGELOG.md": b"changelog",
            "CONTRIBUTING.md": b"[architecture](docs/ARCHITECTURE.md)",
            "docs/ARCHITECTURE.md": b"[review](REVIEW.md)",
            "docs/ACCEPTANCE.md": b"acceptance",
            "docs/REVIEW.md": b"review",
        }
        for name, data in (replacements or {}).items():
            files.pop(name.replace('\\', '/'), None)
            files[name] = data
        with zipfile.ZipFile(self.archive, "w", zipfile.ZIP_DEFLATED) as package:
            for name, data in files.items():
                package.writestr(name, data)
            for name, data in (additions or {}).items():
                package.writestr(name, data)
        checksum = hashlib.sha256(self.archive.read_bytes()).hexdigest()
        self.archive.with_suffix(".zip.sha256").write_text(checksum + "  " + self.archive.name + "\n", encoding="ascii")

    @staticmethod
    def executable():
        result = bytearray(68)
        result[:2] = b"MZ"
        struct.pack_into("<I", result, 0x3C, 64)
        result[64:68] = b"PE\0\0"
        return bytes(result)

    def test_valid_portable_archive(self):
        self.write_package()
        self.assertEqual(VERIFY_PACKAGE.verify(self.archive), hashlib.sha256(self.archive.read_bytes()).hexdigest())

    def test_windows_path_separators_are_rejected(self):
        self.write_package({"docs\\REVIEW.md": b"review"})
        with self.assertRaisesRegex(ValueError, "Unsafe archive path"):
            VERIFY_PACKAGE.verify(self.archive)

    def test_parent_paths_are_rejected(self):
        self.write_package(additions={"../outside.txt": b"outside"})
        with self.assertRaisesRegex(ValueError, "Unsafe archive path"):
            VERIFY_PACKAGE.verify(self.archive)

    def test_case_collisions_are_rejected_on_windows(self):
        self.write_package(additions={"readme.md": b"duplicate"})
        with self.assertRaisesRegex(ValueError, "Duplicate package path on Windows"):
            VERIFY_PACKAGE.verify(self.archive)

    def test_checksum_mismatch_is_rejected(self):
        self.write_package()
        self.archive.with_suffix(".zip.sha256").write_text("0" * 64 + "  " + self.archive.name + "\n", encoding="ascii")
        with self.assertRaisesRegex(ValueError, "checksum does not match"):
            VERIFY_PACKAGE.verify(self.archive)

    def test_broken_relative_links_are_rejected(self):
        self.write_package({"README.md": b"[missing](missing.md)"})
        with self.assertRaisesRegex(ValueError, "Broken documentation link"):
            VERIFY_PACKAGE.verify(self.archive)


if __name__ == "__main__":
    unittest.main(verbosity=2)
