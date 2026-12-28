import contextlib
import io
import json
import os
import tempfile
import unittest

import soak
import soak_check
import soak_fixtures as fx

RUN = {**fx.RUN, "steady_started": "2026-12-20T22:11:57", "steady_ended": "2026-12-20T22:26:57",
       "peak_ended": "2026-12-20T22:29:57", "drained": "2026-12-20T22:39:57", "sessions_at_steady_end": 15,
       "sessions_at_peak_end": 17, "idle_in_transaction_over_60s": 0, "max_connections": 300}
THRESHOLDS = {"min_completed_fraction": 0.995, "max_implicit_timeout_fraction": 0.001, "max_connection_fraction": 0.8,
              "drain_slack": 10, "queue_metrics": [], "calibration": None,
              "leak": {"limits": {"max_thread_growth": None}, "github_confirmed": []},
              "latency": {"limits": {"p95_ms": None}, "github_confirmed": []},
              "drops": {"limits": {"reconcile_tolerance": None}, "github_confirmed": []},
              "connections": {"limits": {"budget_reserve": None}, "github_confirmed": []}}


def write(path, text):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "w") as handle:
        handle.write(text)


def soak_dir(directory, steady_rows=None):
    write(os.path.join(directory, "run.json"), json.dumps(RUN))
    write(os.path.join(directory, "series.tsv"), "")
    for phase, seconds in (("warmup", 240), ("steady", 900), ("peak", 180), ("recovery", 120)):
        n = 100 * seconds
        write(os.path.join(directory, phase, "load.log"),
              f"Dispatched: {n}\nSucceeded: {n}\nErrors: 0\nImplicit timeouts: 0\n")
        write(os.path.join(directory, phase, "WriteLinesTpsSnapshot.txt"), "ThrottledTicks\n0\n")
    rows = steady_rows or ["2026-12-20T22:12:00.1+00:00,1,1,2.0,False,ok,200,0,invoke,steady"]
    write(os.path.join(directory, "steady", "ResponseTimeSample.csv"),
          "Timestamp,TxnId,AccountId,ResponseMs,ImplicitAsyncTimedOut,Outcome,StatusCode,ScheduleLagMs,Endpoint,Phase\n"
          + "\n".join(rows) + "\n")
    return directory


def run_main(directory, environment):
    thresholds = os.path.join(directory, "thresholds.json")
    write(thresholds, json.dumps(THRESHOLDS))
    out = io.StringIO()
    with contextlib.redirect_stdout(out):
        code = soak.main(["soak.py", directory, thresholds], environment)
    return code, out.getvalue()


class SoakMainTests(unittest.TestCase):
    def test_report_mode_prints_every_gate_with_its_reason_and_passes(self):
        with tempfile.TemporaryDirectory() as directory:
            code, text = run_main(soak_dir(directory), {})
            self.assertEqual(code, 0)
            self.assertIn("Gates: soak report; leak report (not calibrated under the pinned runner)", text)
            self.assertIn("Reported (not judged)", text)
            self.assertTrue(os.path.exists(os.path.join(directory, "summary.md")))
            with open(os.path.join(directory, "summary.json")) as handle:
                summary = json.load(handle)
            self.assertEqual(set(summary["families"]), {"leak", "latency", "drops", "connections"})

    def test_enforce_makes_an_unjudged_family_fail(self):
        for variable in ("SOAK_LEAK_GATE", "SOAK_LATENCY_GATE", "SOAK_DROPS_GATE", "SOAK_CONNECTIONS_GATE"):
            with tempfile.TemporaryDirectory() as directory:
                with self.assertRaises(SystemExit) as raised:
                    run_main(soak_dir(directory), {variable: "enforce"})
                self.assertIn("The soak failed", str(raised.exception))

    def test_other_families_in_report_do_not_fail_when_one_passes_through(self):
        with tempfile.TemporaryDirectory() as directory:
            code, _ = run_main(soak_dir(directory), {"SOAK_GATE": "enforce"})
            self.assertEqual(code, 0)

    def test_pool_depth_is_not_a_queue_backlog(self):
        window = {"steady_from": "a", "drained": "b"}
        rows = [{"kind": "level", "metric": "depth", "source": "s", "subject": "ConnectionPool:Idle", "bucket": b, "value": v}
                for b, v in (("a", 12), ("b", 37))]
        limits = {"queue_metrics": ["depth"], "drain_slack": 10, "queue_ignore_subjects": ["ConnectionPool:Idle"]}
        self.assertTrue(soak.queues_check(rows, limits, window)["passed"])
        limits["queue_ignore_subjects"] = []
        self.assertFalse(soak.queues_check(rows, limits, window)["passed"])

    def test_non_ok_rows_never_count_as_latency(self):
        rows = ["2026-12-20T22:12:00.1+00:00,1,1,2.0,False,ok,200,0,invoke,steady",
                "2026-12-20T22:12:00.2+00:00,2,1,500.0,False,timeout,0,0,invoke,steady",
                "2026-12-20T22:12:00.3+00:00,3,1,3.0,False,duplicate,409,0,invoke,steady"]
        with tempfile.TemporaryDirectory() as directory:
            summary = soak.client(soak_dir(directory, rows), "steady")
        self.assertEqual(summary["response_ms"], [2.0, 3.0])

    def test_old_sample_files_without_outcome_count_as_ok(self):
        self.assertTrue(soak.judged_outcome({"ResponseMs": "3"}))
        self.assertFalse(soak.judged_outcome({"Outcome": "http_500"}))


class CheckHelperTests(unittest.TestCase):
    def test_unjudged_check_is_never_passed(self):
        c = soak_check.unjudged("leak", "x", "because")
        self.assertFalse(c["passed"])
        self.assertFalse(c["judged"])

    def test_mode_reason_counts_confirmed_runs(self):
        section = {"limits": {"a": 1}, "github_confirmed": [1, 2]}
        self.assertEqual(soak_check.mode_reason(section, fx.CALIBRATION, 3), "2 of 3 GitHub runs confirmed")
        self.assertEqual(soak_check.mode_reason(section, None, 3), soak_check.NOT_CALIBRATED)
        self.assertEqual(soak_check.mode_reason({**section, "github_confirmed": [1, 2, 3]}, fx.CALIBRATION, 3),
                         "the repository variable says so")

    def test_parse_utc_accepts_seven_fraction_digits_and_offsets(self):
        a = soak_check.parse_utc("2026-12-21T00:11:57.3459042+02:00")
        b = soak_check.parse_utc("2026-12-20T22:11:57.3459042Z")
        self.assertAlmostEqual(a, b, places=3)



class KneeTests(unittest.TestCase):
    @staticmethod
    def step(rate, p95, succeeded=None, errors=0, throttled=0):
        offered = rate * 180
        return {"rate": rate, "offered": offered, "succeeded": offered if succeeded is None else succeeded,
                "errors": errors, "throttled": throttled, "p95": p95}

    def test_a_slower_p95_alone_does_not_end_the_knee(self):
        steps = [self.step(25, 4.8), self.step(100, 8.6), self.step(200, 14.6)]
        text = "\n".join(soak.knee_lines(steps))
        self.assertTrue(all(s["keeps_up"] for s in steps))
        self.assertIn("Knee: 200 requests a second; recommended SOAK_RATE 100", text)

    def test_lost_requests_end_the_knee(self):
        steps = [self.step(100, 5.0), self.step(300, 6.0, succeeded=300 * 180 - 2000)]
        soak.knee_lines(steps)
        self.assertEqual([True, False], [s["keeps_up"] for s in steps])

    def test_errors_and_throttled_ticks_end_the_knee(self):
        steps = [self.step(100, 5.0), self.step(200, 6.0, errors=1), self.step(300, 7.0, throttled=4)]
        soak.knee_lines(steps)
        self.assertEqual([True, False, False], [s["keeps_up"] for s in steps])


if __name__ == "__main__":
    unittest.main()
