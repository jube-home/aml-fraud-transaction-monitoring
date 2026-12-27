import unittest

import soak_fixtures as fx
import soak_leak

COMPLETED = 90000


def judge(rows, series=None, limits=None, calibration=fx.CALIBRATION, run=fx.RUN):
    data = {"memory": rows, "series": series if series is not None else fx.series_rows(), "completed": COMPLETED}
    stats = soak_leak.statistics_for(data, run, fx.WINDOW)
    return soak_leak.judge(stats, fx.thresholds(leak=limits or fx.LEAK_LIMITS), run, calibration)


def failed(checks):
    return {c["check"] for c in checks if c["judged"] and not c["passed"]}


def by_name(checks, name):
    return next(c for c in checks if c["check"] == name)


class LeakJudgeTests(unittest.TestCase):
    def test_flat_passes_every_check(self):
        checks = judge(fx.memory_rows(0, noise=0))
        self.assertEqual(failed(checks), set())
        self.assertTrue(all(c["judged"] for c in checks))

    def test_noisy_flat_never_fails_over_200_seeds(self):
        failures = [seed for seed in range(200) if failed(judge(fx.memory_rows(seed), fx.series_rows(seed=seed)))]
        self.assertEqual(failures, [])

    def test_slow_leak_fails_the_three_live_checks_over_200_seeds(self):
        wanted = {"leak_live_quiesced", "leak_live_drained", "leak_live_slope"}
        misses = [seed for seed in range(200) if not wanted <= failed(judge(fx.memory_rows(seed, per_request=256)))]
        self.assertEqual(misses, [])

    def test_failure_names_process_series_and_samples(self):
        check = by_name(judge(fx.memory_rows(1, per_request=256)), "leak_live_slope")
        self.assertEqual(check["subject"], "fedora")
        self.assertIn("bytes per completed request", check["detail"])
        self.assertIn("Mann-Kendall", check["detail"])
        self.assertIn("S10", check["samples"])

    def test_leak_below_the_floor_passes(self):
        self.assertEqual(failed(judge(fx.memory_rows(2, per_request=16))), set())

    def test_step_then_plateau_passes_slope_and_is_seen_by_the_quiesced_check(self):
        checks = judge(fx.memory_rows(3, step=(3, 40e6), noise=0.1e6))
        self.assertNotIn("leak_live_slope", failed(checks))
        self.assertIn("leak_live_quiesced", failed(checks))

    def test_step_at_the_peak_that_never_returns_fails_drained_only(self):
        self.assertEqual(failed(judge(fx.memory_rows(4, peak_step=40e6))), {"leak_live_drained"})

    def test_spike_that_returns_passes(self):
        self.assertEqual(failed(judge(fx.memory_rows(5, spike=("S09", 100e6)))), set())

    def test_restart_fails_identity_and_leaves_the_rest_not_judged(self):
        checks = judge(fx.memory_rows(6, restart_at="S07"))
        self.assertEqual(failed(checks), {"process_identity"})
        self.assertFalse(by_name(checks, "leak_live_slope")["judged"])
        self.assertIn("restarted at S07", by_name(checks, "leak_live_slope")["detail"])

    def test_too_few_samples_is_not_judged(self):
        checks = judge(fx.memory_rows(7, answered=9))
        check = by_name(checks, "leak_live_slope")
        self.assertFalse(check["judged"])
        self.assertFalse(check["passed"])
        self.assertIn("9 of 15 steady probes answered", check["detail"])

    def test_thread_growth_fails(self):
        self.assertIn("leak_threads", failed(judge(fx.memory_rows(8, threads_c=30))))

    def test_resp_clients_growth_fails(self):
        series = fx.series_rows() + [{"bucket": "2026-12-20T22:20", "source": "RespMetric", "instance": "fedora",
                                      "subject": "", "metric": "connected_clients", "kind": "level", "value": 6.0}]
        self.assertIn("leak_resp_clients", failed(judge(fx.memory_rows(9), series)))

    def test_gross_working_set_slope_trips_the_wire(self):
        series = fx.series_rows(working_set_slope=40e6)
        self.assertIn("leak_working_set_tripwire", failed(judge(fx.memory_rows(10), series)))

    def test_no_memory_file_is_not_judged(self):
        data = {"memory": None, "series": [], "completed": COMPLETED}
        checks = soak_leak.judge(soak_leak.statistics_for(data, fx.RUN, fx.WINDOW), fx.thresholds(leak=fx.LEAK_LIMITS),
                                 fx.RUN, fx.CALIBRATION)
        self.assertFalse(checks[0]["judged"])
        self.assertIn("soak probe was not called", checks[0]["detail"])

    def test_two_machines_are_judged_separately(self):
        rows = fx.memory_rows(11, machine="a") + fx.memory_rows(12, machine="b", per_request=256)
        checks = judge(rows)
        self.assertEqual({c["subject"] for c in checks if c["judged"] and not c["passed"]}, {"b"})


class LeakCalibrationGuardTests(unittest.TestCase):
    def test_no_calibration(self):
        checks = judge(fx.memory_rows(0), calibration=None)
        self.assertTrue(all(not c["judged"] for c in checks))
        self.assertIn("not calibrated under the pinned runner", checks[0]["detail"])

    def test_null_limits_is_not_judged_even_with_a_calibration(self):
        limits = {k: None for k in fx.LEAK_LIMITS}
        checks = judge(fx.memory_rows(0), limits=limits)
        self.assertTrue(all(not c["judged"] for c in checks))

    def test_each_shape_field_mismatch_is_named(self):
        for key, value in (("nproc", 8), ("rate", 150), ("steady_seconds", 600), ("pool_max", 50),
                           ("recovery_seconds", 60), ("heap_limit", "0x1")):
            checks = judge(fx.memory_rows(0), run={**fx.RUN, key: value})
            self.assertTrue(all(not c["judged"] for c in checks), key)
            self.assertIn("calibrated for", checks[0]["detail"], key)

    def test_unpinned_run_is_not_judged(self):
        checks = judge(fx.memory_rows(0), run={**fx.RUN, "pin": "unpinned"})
        self.assertIn("not pinned", checks[0]["detail"])


if __name__ == "__main__":
    unittest.main()
