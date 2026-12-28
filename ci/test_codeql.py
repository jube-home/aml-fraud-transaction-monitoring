import contextlib
import datetime
import importlib.util
import io
import json
import pathlib
import tempfile
import unittest

ROOT = pathlib.Path(__file__).resolve().parent.parent


def load(name, path):
    spec = importlib.util.spec_from_file_location(name, path)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


codeql_filter = load("codeql_filter", ROOT / "ci" / "codeql-filter.py")
gate = load("codeql_gate", ROOT / ".github" / "codeql" / "gate.py")

FUTURE = (datetime.date.today() + datetime.timedelta(days=30)).isoformat()


def result(rule, path, line=1, suppressions=()):
    value = {"ruleId": rule, "message": {"text": "m"},
             "locations": [{"physicalLocation": {"artifactLocation": {"uri": path}, "region": {"startLine": line}}}]}
    if suppressions is not None:
        value["suppressions"] = list(suppressions)
    return value


def sarif(*results, security=("cs/security",), quality=("cs/quality", "cs/useless-upcast")):
    rules = [{"id": rule, "properties": {"security-severity": "7.5"}} for rule in security]
    rules += [{"id": rule, "properties": {}} for rule in quality]
    return {"runs": [{"tool": {"driver": {"rules": rules}}, "results": list(results)}]}


class Directory:
    def __init__(self, test):
        self.root = pathlib.Path(tempfile.mkdtemp())
        test.addCleanup(lambda: __import__("shutil").rmtree(self.root, ignore_errors=True))

    def write(self, name, value):
        (self.root / name).write_text(json.dumps(value), encoding="utf-8")
        return self.root / name

    def read(self, name):
        return json.loads((self.root / name).read_text(encoding="utf-8"))


def run_filter(directory):
    out = io.StringIO()
    with contextlib.redirect_stdout(out), contextlib.redirect_stderr(io.StringIO()):
        try:
            code = codeql_filter.main([str(directory.root)])
        except SystemExit as stop:
            code = stop.code
    return code, out.getvalue()


def run_gate(directory, entries):
    register = directory.write("accepted.json", entries)
    out = io.StringIO()
    with contextlib.redirect_stdout(out):
        code = gate.main(str(register), str(directory.root))
    return code, out.getvalue()


class FilterTests(unittest.TestCase):
    def test_a_result_with_no_suppressions_key_stops_the_run(self):
        directory = Directory(self)
        directory.write("csharp.sarif", sarif(result("cs/security", "Jube.App/A.cs", suppressions=None)))
        code, _ = run_filter(directory)
        self.assertEqual(1, code)

    def test_a_suppressed_result_is_dropped_and_recorded(self):
        directory = Directory(self)
        directory.write("csharp.sarif", sarif(result("cs/security", "Jube.App/A.cs", 7, [{"kind": "inSource"}]),
                                              result("cs/security", "Jube.App/B.cs", 9)))
        code, _ = run_filter(directory)
        self.assertEqual(0, code)
        self.assertEqual(["Jube.App/B.cs"], [r["locations"][0]["physicalLocation"]["artifactLocation"]["uri"]
                                              for r in directory.read("csharp.sarif")["runs"][0]["results"]])
        self.assertEqual([{"rule": "cs/security", "path": "Jube.App/A.cs", "line": 7}], directory.read("suppressed.json"))

    def test_results_under_the_tests_are_kept_like_any_other(self):
        directory = Directory(self)
        directory.write("csharp.sarif", sarif(result("cs/quality", "Jube.Tests/A.cs"), result("cs/security", "Jube.Tests/B.cs")))
        run_filter(directory)
        kept = [r["locations"][0]["physicalLocation"]["artifactLocation"]["uri"]
                for r in directory.read("csharp.sarif")["runs"][0]["results"]]
        self.assertEqual(["Jube.Tests/A.cs", "Jube.Tests/B.cs"], kept)

    def test_vendored_paths_and_excluded_rules_are_dropped(self):
        directory = Directory(self)
        directory.write("csharp.sarif", sarif(result("cs/security", "Accord.Math/A.cs"), result("cs/useless-upcast", "Jube.App/B.cs"),
                                              result("cs/security", "Jube.App/obj/Debug/G.cs"), result("cs/security", "Jube.App/D.cs")))
        run_filter(directory)
        kept = [r["locations"][0]["physicalLocation"]["artifactLocation"]["uri"]
                for r in directory.read("csharp.sarif")["runs"][0]["results"]]
        self.assertEqual(["Jube.App/D.cs"], kept)


class GateTests(unittest.TestCase):
    def test_a_clean_directory_with_a_registered_suppression_passes(self):
        directory = Directory(self)
        directory.write("csharp.sarif", sarif())
        directory.write("suppressed.json", [{"rule": "cs/security", "path": "Jube.App/A.cs", "line": 3}])
        code, _ = run_gate(directory, [{"rule": "cs/security", "path": "^Jube\\.App/", "reason": "r", "review_by": FUTURE}])
        self.assertEqual(0, code)

    def test_any_result_left_fails_at_every_level(self):
        directory = Directory(self)
        directory.write("csharp.sarif", sarif(result("cs/quality", "Jube.App/A.cs")))
        code, text = run_gate(directory, [])
        self.assertEqual(1, code)
        self.assertIn("1 result(s) left", text)

    def test_a_suppression_with_no_register_entry_fails(self):
        directory = Directory(self)
        directory.write("csharp.sarif", sarif())
        directory.write("suppressed.json", [{"rule": "cs/security", "path": "Jube.App/A.cs", "line": 3}])
        code, text = run_gate(directory, [])
        self.assertEqual(1, code)
        self.assertIn("1 suppression(s) with no register entry", text)

    def test_an_expired_entry_does_not_account_for_a_suppression(self):
        directory = Directory(self)
        directory.write("csharp.sarif", sarif())
        directory.write("suppressed.json", [{"rule": "cs/security", "path": "Jube.App/A.cs", "line": 3}])
        past = (datetime.date.today() - datetime.timedelta(days=1)).isoformat()
        code, _ = run_gate(directory, [{"rule": "cs/security", "path": "A\\.cs", "reason": "r", "review_by": past}])
        self.assertEqual(1, code)

    def test_a_stale_entry_fails_only_for_a_language_the_reports_cover(self):
        directory = Directory(self)
        directory.write("csharp.sarif", sarif())
        entries = [{"rule": "cs/security", "path": "A\\.cs", "reason": "r", "review_by": FUTURE},
                   {"rule": "js/other", "path": "b\\.ts", "reason": "r", "review_by": FUTURE}]
        code, text = run_gate(directory, entries)
        self.assertEqual(1, code)
        self.assertIn("1 stale register entry", text)

    def test_a_directory_with_no_report_fails(self):
        directory = Directory(self)
        code, _ = run_gate(directory, [])
        self.assertEqual(1, code)


if __name__ == "__main__":
    unittest.main()
