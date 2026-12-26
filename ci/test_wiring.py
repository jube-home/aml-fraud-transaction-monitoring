import os
import sys
import unittest

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import wiring


class SizeOfTests(unittest.TestCase):
    def test_sengi_labels(self):
        self.assertEqual(wiring.size_of("sengi-basic-2-ubuntu-2404"), 2)
        self.assertEqual(wiring.size_of("sengi-basic-4-ubuntu-2404"), 4)
        self.assertEqual(wiring.size_of("sengi-basic-8-ubuntu-2404"), 8)

    def test_vcpu_label_form(self):
        self.assertEqual(wiring.size_of("runner-4vcpu-ubuntu-2404"), 4)

    def test_sixteen_is_not_a_runner_size(self):
        with self.assertRaises(ValueError):
            wiring.size_of("sengi-basic-16-ubuntu-2404")
        with self.assertRaises(ValueError):
            wiring.size_of("runner-16vcpu-ubuntu-2404")

    def test_hosted_label_is_not_a_runner_size(self):
        with self.assertRaises(ValueError):
            wiring.size_of("ubuntu-latest")


class LegTests(unittest.TestCase):
    def setUp(self):
        self.lines = {line.split()[0]: line.split() for line in wiring.pins()}

    def test_pins_end_with_legs_and_overhead(self):
        for fields in self.lines.values():
            self.assertEqual(len(fields), 9)

    def test_zap_legs_are_the_matrix_passes(self):
        passes = wiring.load_workflow("pull-request.yml")["zap"]["strategy"]["matrix"]["pass"]
        self.assertEqual(int(self.lines["zap"][7]), len(passes))

    def test_tests_legs_are_the_machines(self):
        environment = wiring.raw_workflow("pull-request.yml")["env"]
        self.assertEqual(int(self.lines["tests"][7]), int(environment["UNITS_MACHINES"]) + int(environment["PENTEST_MACHINES"]))

    def test_codeql_legs_are_the_languages(self):
        include = wiring.load_workflow("codeql.yml")["codeql"]["strategy"]["matrix"]["include"]
        self.assertEqual(int(self.lines["codeql"][7]), len(include))

    def test_other_jobs_have_one_leg(self):
        self.assertEqual(self.lines["vue"][7], "1")

    def test_wall_limit_is_timeout_times_legs(self):
        self.assertEqual(wiring.wall_minutes(210, 14), 2940)

    def test_refusal_counts_the_overhead(self):
        self.assertIsNone(wiring.refusal_of(100, 15, 210))
        self.assertIsNone(wiring.refusal_of(47, 4, 60))
        self.assertIsNotNone(wiring.refusal_of(48, 4, 60))
        self.assertIsNotNone(wiring.refusal_of(180, 15, 210))

    def test_free_tier_warning_past_one_hundred_minutes(self):
        self.assertIsNone(wiring.free_tier_warning(100))
        self.assertIn("2 hour limit that Sengi applies on the free tier", wiring.free_tier_warning(101))


class SkippedAncestorTests(unittest.TestCase):
    def jobs(self, soak_if):
        return {
            "changes": {},
            "helm": {"needs": ["changes"], "if": "needs.changes.outputs.helm == 'true'"},
            "tests": {"needs": ["helm"], "if": "always() && !contains(needs.*.result, 'failure') && !contains(needs.*.result, 'cancelled')"},
            "soak": {"needs": ["tests"], "if": soak_if},
        }

    def skip_problems(self, jobs):
        return [p for p in wiring.problems_of(jobs) if "path filter can skip" in p]

    def test_job_below_a_skippable_job_without_always_is_a_problem(self):
        self.assertEqual(len(self.skip_problems(self.jobs("needs.changes.outputs.runtime == 'true'"))), 1)

    def test_job_with_always_is_not_a_problem(self):
        condition = "always() && !contains(needs.*.result, 'failure') && !contains(needs.*.result, 'cancelled')"
        self.assertEqual(self.skip_problems(self.jobs(condition)), [])


if __name__ == "__main__":
    unittest.main()
