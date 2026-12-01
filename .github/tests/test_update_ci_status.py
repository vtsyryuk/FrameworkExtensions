import os
import runpy
import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch

SCRIPT = Path(__file__).resolve().parents[1] / "scripts" / "update-ci-status.py"
STATUS_BLOCK = "<!-- ci-status:start -->\nPrevious status\n<!-- ci-status:end -->\n"
COVERAGE_XML = """<results><modules><module>
<source_files><source_file id="1" path="Library.cs" /></source_files>
<functions><function><ranges>
<range source_id="1" start_line="10" end_line="11" covered="yes" />
<range source_id="1" start_line="11" end_line="12" covered="no" />
</ranges></function></functions>
</module></modules></results>"""


class UpdateCiStatusTests(unittest.TestCase):
    def test_refreshes_status_from_test_report(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            readme = root / "README.md"
            readme.write_text("# Title\n" + STATUS_BLOCK, encoding="utf-8")
            report = root / "build" / "coverage.xml"
            report.parent.mkdir()
            report.write_text(COVERAGE_XML, encoding="utf-8")

            with patch.dict(os.environ, {
                "BUILD_RESULT": "success",
                "GITHUB_SERVER_URL": "https://github.com",
                "GITHUB_REPOSITORY": "owner/project",
                "GITHUB_RUN_ID": "123",
                "GITHUB_RUN_NUMBER": "4",
                "GITHUB_REF_NAME": "master",
                "GITHUB_SHA": "abcdef123",
            }):
                previous = Path.cwd()
                try:
                    os.chdir(root)
                    runpy.run_path(str(SCRIPT), run_name="__main__")
                finally:
                    os.chdir(previous)

            updated = readme.read_text(encoding="utf-8")
            self.assertTrue(updated.startswith("# Title\n"))
            self.assertNotIn("Previous status", updated)
            self.assertIn("| ✅ Passing | 66.67% | N/A | N/A |", updated)
            self.assertIn("[#4](https://github.com/owner/project/actions/runs/123)", updated)
            self.assertIn("commit `abcdef1`.", updated)

    def test_missing_report_has_no_coverage(self):
        with tempfile.TemporaryDirectory() as directory:
            coverage = runpy.run_path(str(SCRIPT))["coverage"]
            self.assertEqual(("N/A", "N/A"), coverage(Path(directory) / "missing.xml"))
