import contextlib
import importlib.util
import io
from pathlib import Path
import sys
import tempfile
import unittest
from unittest.mock import patch


SCRIPT = Path(__file__).resolve().parents[1] / 'check-unity-meta-guids.py'
SPEC = importlib.util.spec_from_file_location('check_unity_meta_guids', SCRIPT)
MODULE = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(MODULE)


class CheckUnityMetaGuidsTest(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory(prefix='openbonk-meta-guid-test-')
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)

    def run_tool(self):
        argv = ['check-unity-meta-guids.py', '--root', str(self.root)]
        with patch.object(sys, 'argv', argv), \
             contextlib.redirect_stdout(io.StringIO()) as out, \
             contextlib.redirect_stderr(io.StringIO()) as err:
            status = MODULE.main()
        return status, out.getvalue(), err.getvalue()

    def write_meta(self, relative, guid):
        path = self.root / relative
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_text(f'fileFormatVersion: 2\nguid: {guid}\n')

    def test_unique_guids_pass(self):
        self.write_meta('Assets/A.cs.meta', 'a' * 32)
        self.write_meta('Assets/B.cs.meta', 'b' * 32)
        status, out, _ = self.run_tool()
        self.assertEqual(status, 0)
        self.assertIn('2 unique', out)

    def test_duplicate_guid_fails(self):
        self.write_meta('Assets/A.cs.meta', 'a' * 32)
        self.write_meta('Assets/B.cs.meta', 'a' * 32)
        status, _, err = self.run_tool()
        self.assertEqual(status, 1)
        self.assertIn('duplicate guid', err)

    def test_malformed_guid_fails(self):
        self.write_meta('Assets/A.cs.meta', 'not-a-guid')
        status, _, err = self.run_tool()
        self.assertEqual(status, 1)
        self.assertIn('malformed guid', err)


if __name__ == '__main__':
    unittest.main()
