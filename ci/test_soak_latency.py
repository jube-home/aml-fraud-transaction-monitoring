import unittest

import soak_fixtures as fx
import soak_latency


def judge(data, limits=None, calibration=fx.CALIBRATION, run=fx.RUN):
    stats = soak_latency.statistics_for(data, run)
    return soak_latency.judge(stats, fx.thresholds(latency=limits or fx.LATENCY_LIMITS), run, calibration)


def failed(checks, subject=None):
    return {c["check"] for c in checks if c["judged"] and not c["passed"] and subject in (None, c["subject"])}


class LatencyJudgeTests(unittest.TestCase):
    def test_flat_noisy_never_fails_over_200_seeds(self):
        failures = {seed: failed(judge(fx.latency_data(seed))) for seed in range(200)}
        self.assertEqual({s: f for s, f in failures.items() if f}, {})

    def test_every_check_is_judged_when_calibrated(self):
        checks = judge(fx.latency_data(0))
        self.assertTrue(all(c["judged"] for c in checks), [c for c in checks if not c["judged"]])

    def test_doubled_tail_fails_the_absolute_checks_and_not_drift_or_recovery(self):
        result = failed(judge(fx.latency_data(1, tail_factor=2.0)))
        self.assertIn("latency_steady_p95", result)
        self.assertIn("latency_steady_p99", result)
        self.assertNotIn("latency_degradation", result)
        self.assertNotIn("latency_recovery", result)

    def test_drift_of_three_percent_a_minute_fails_degradation(self):
        misses = [s for s in range(20) if "latency_degradation" not in failed(judge(fx.latency_data(s, rate=20, drift_pct=3.0)))]
        self.assertEqual(misses, [])

    def test_one_slow_minute_passes_degradation(self):
        self.assertNotIn("latency_degradation", failed(judge(fx.latency_data(2, slow_minute=9))))

    def test_step_up_that_stays_fails_degradation_or_the_absolute_checks(self):
        result = failed(judge(fx.latency_data(3, step=8)))
        self.assertTrue(result & {"latency_degradation", "latency_steady_p95", "latency_steady_p99"})

    def test_recovery_at_one_and_a_half_times_fails(self):
        self.assertIn("latency_recovery", failed(judge(fx.latency_data(4, recovery_factor=1.6))))

    def test_recovery_at_steady_passes(self):
        self.assertNotIn("latency_recovery", failed(judge(fx.latency_data(4, recovery_factor=1.1))))

    def test_peak_is_reported_never_judged(self):
        stats = soak_latency.statistics_for(fx.latency_data(5), fx.RUN)
        self.assertGreater(stats["endpoints"]["invoke"]["peak"]["p95"], 2 * stats["endpoints"]["invoke"]["steady"]["p95"])
        checks = judge(fx.latency_data(5))
        self.assertEqual(failed(checks), set())
        rows = soak_latency.reported(stats)
        self.assertTrue(any("peak" in name and "never the nominal" in why for name, _, why in rows))

    def test_throttled_generator_makes_every_latency_check_not_judged(self):
        checks = judge(fx.latency_data(6, throttled=3))
        self.assertEqual(failed(checks), {"generator_healthy"})
        others = [c for c in checks if c["check"] != "generator_healthy"]
        self.assertTrue(others and all(not c["judged"] and "generator fell behind" in c["detail"] for c in others))

    def test_schedule_lag_over_the_limit_makes_every_check_not_judged(self):
        checks = judge(fx.latency_data(7, lag_ms=50.0))
        self.assertEqual(failed(checks), {"generator_healthy"})

    def test_probe_windows_change_p999_and_not_p99(self):
        data = fx.latency_data(8, rate=20, probe_slow=2)
        s = soak_latency.statistics_for(data, fx.RUN)["endpoints"]["invoke"]
        self.assertGreater(s["steady"]["p999"], 3 * s["steady_without_probes"]["p999"])
        self.assertLess(abs(s["steady"]["p99"] - s["steady_without_probes"]["p99"]), 0.3)

    def test_two_endpoints_are_judged_separately(self):
        data = fx.latency_data(9, endpoints=("invoke", "tag"))
        for r in data["samples"]["steady"]:
            if r["endpoint"] == "tag":
                r["ms"] *= 3
        checks = judge(data)
        self.assertEqual(failed(checks, "invoke"), set())
        self.assertIn("latency_steady_p50", failed(checks, "tag"))

    def test_non_ok_rows_are_not_latency(self):
        data = fx.latency_data(10, outcomes={"steady": ("timeout", 0.02)})
        stats = soak_latency.statistics_for(data, fx.RUN)
        self.assertLess(stats["endpoints"]["invoke"]["steady"]["count"], len(data["samples"]["steady"]))
        self.assertEqual(failed(judge(data)), set())

    def test_empty_samples_is_not_judged(self):
        data = {"samples": {p: [] for p, _ in fx.PHASE_SECONDS}, "throttled": {}, "probe_times": [], "found": False}
        checks = judge(data)
        self.assertFalse(checks[0]["judged"])
        self.assertIn("no ResponseTimeSample.csv", checks[0]["detail"])


class LatencyCalibrationTests(unittest.TestCase):
    def test_no_calibration_reports_with_the_reason(self):
        checks = judge(fx.latency_data(0), calibration=None)
        self.assertTrue(all(not c["judged"] for c in checks))
        self.assertTrue(all("not calibrated under the pinned runner" in c["detail"] for c in checks))
        self.assertIn("p95", " ".join(c["detail"] for c in checks))

    def test_shape_mismatch_names_the_field(self):
        checks = judge(fx.latency_data(0), run={**fx.RUN, "nproc": 8})
        self.assertIn("vcpu 16, this run has 8", checks[0]["detail"])


if __name__ == "__main__":
    unittest.main()
