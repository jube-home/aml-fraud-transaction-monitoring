import os
import tempfile
import unittest

import soak_connections
import soak_fixtures as fx

ORIGIN = 1.7e9
APP = "jube-app-soak"
RUN = {**fx.RUN, "pools": [{"application_name": APP, "processes": 1, "max_pool_size": 100}]}


def row(label, phase, t, app, state, sessions, state_age=0.0, xact_age=0.0, waiters=0.0):
    return {"label": label, "phase": phase, "t": t, "app": app, "state": state, "sessions": float(sessions),
            "state_age": state_age, "xact_age": xact_age, "waiters": waiters}


def app_rows(app=APP, seed=0, base=12, growth_per_minute=0.0, z=5, c=5, peak_extra=0, idle_xact=None, oldest_idle_c=0.0,
              waiters_from=None, gap_after=None, stop_at=None):
    random_source = fx.rng(seed)
    rows = [row("Z", "warmup", ORIGIN - 1, app, "idle", z)]
    for i in range(90):
        t = ORIGIN + 10 * i
        if gap_after is not None and i > gap_after:
            t += 120
        if stop_at is not None and i >= stop_at:
            break
        sessions = base + growth_per_minute * (10 * i / 60) + random_source.randint(-1, 1)
        rows.append(row("", "steady", t, app, "active", 2))
        rows.append(row("", "steady", t, app, "idle", sessions - 2, waiters=3 if waiters_from is not None and i >= waiters_from else 0))
    rows.append(row("", "peak", ORIGIN + 950, app, "idle", base + peak_extra))
    if idle_xact:
        rows.append(row("", "recovery", ORIGIN + 1100, app, "idle in transaction", 1, xact_age=idle_xact))
    rows.append(row("C", "drain", ORIGIN + 1500, app, "idle", c, state_age=oldest_idle_c))
    return rows


def extra_rows(busy=0.0):
    return [{"bucket": f"2026-12-20T22:{m}", "metric": "busy_connections", "value": busy} for m in range(30, 39)]


def judge(rows, extra=None, limits=None, calibration=fx.CALIBRATION, run=RUN):
    data = {"rows": rows, "extra": extra if extra is not None else extra_rows(), "completed": 90000}
    stats = soak_connections.statistics_for(data, run)
    return soak_connections.judge(stats, fx.thresholds(connections=limits or fx.CONNECTION_LIMITS), run, calibration)


def failed(checks, subject=None):
    return {c["check"] for c in checks if c["judged"] and not c["passed"] and subject in (None, c["subject"])}


def named(checks, name, subject=None):
    return next(c for c in checks if c["check"] == name and subject in (None, c["subject"]))


class ConnectionJudgeTests(unittest.TestCase):
    def test_flat_passes_and_everything_is_judged(self):
        checks = judge(app_rows())
        self.assertEqual(failed(checks), set())
        self.assertTrue(all(c["judged"] for c in checks), [c for c in checks if not c["judged"]])

    def test_noisy_flat_never_fails_over_200_seeds(self):
        failures = [s for s in range(200) if failed(judge(app_rows(seed=s)))]
        self.assertEqual(failures, [])

    def test_one_session_a_minute_fails_slope(self):
        misses = [s for s in range(50) if "conn_slope" not in failed(judge(app_rows(seed=s, growth_per_minute=1.0)))]
        self.assertEqual(misses, [])

    def test_a_leaked_pool_also_fails_return(self):
        self.assertIn("conn_return", failed(judge(app_rows(growth_per_minute=1.0, c=20))))

    def test_higher_at_peak_and_back_by_c_passes(self):
        self.assertEqual(failed(judge(app_rows(peak_extra=30))), set())

    def test_c_above_z_plus_slack_fails_return(self):
        self.assertIn("conn_return", failed(judge(app_rows(z=5, c=11))))
        self.assertNotIn("conn_return", failed(judge(app_rows(z=5, c=10))))

    def test_session_idle_in_a_transaction_for_forty_seconds_fails(self):
        self.assertIn("conn_idle_in_transaction", failed(judge(app_rows(idle_xact=40.0))))

    def test_pool_busy_at_rest_fails_held(self):
        self.assertIn("conn_held_at_rest", failed(judge(app_rows(), extra_rows(busy=3.0))))

    def test_session_idle_longer_than_the_lifetime_fails_held(self):
        self.assertIn("conn_held_at_rest", failed(judge(app_rows(oldest_idle_c=400.0))))

    def test_pools_that_can_ask_for_more_than_the_server_has_fail_budget(self):
        run = {**RUN, "pools": [{"application_name": f"p{i}", "processes": 1, "max_pool_size": 100} for i in range(4)]}
        checks = judge(app_rows(), run=run)
        self.assertIn("conn_budget", failed(checks))
        self.assertIn("400 sessions against 297", named(checks, "conn_budget")["detail"])

    def test_one_pool_of_100_against_300_passes_budget(self):
        self.assertNotIn("conn_budget", failed(judge(app_rows())))

    def test_saturation_fails_when_the_pool_fills(self):
        self.assertIn("conn_saturation", failed(judge(app_rows(base=70))))

    def test_a_sustained_lock_wait_fails_saturation(self):
        self.assertIn("conn_saturation", failed(judge(app_rows(waiters_from=40))))

    def test_sampler_rows_are_never_counted(self):
        header = "label\tphase\tutc\tapplication_name\tstate\tsessions\toldest_state_age_s\toldest_xact_age_s\tlock_waiters\n"
        lines = [f"\tsteady\t2026-12-20T22:12:{i:02d}\t{name}\tactive\t1\t0\t0\t0\n"
                 for i in range(5) for name in (soak_connections.SAMPLER, APP)]
        with tempfile.TemporaryDirectory() as directory:
            path = os.path.join(directory, "connections.tsv")
            with open(path, "w") as handle:
                handle.write(header + "".join(lines))
            rows = soak_connections.read_connections(path)
        self.assertEqual({r["app"] for r in rows}, {APP})
        self.assertEqual(len(rows), 5)

    def test_two_application_names_are_judged_separately(self):
        rows = app_rows() + app_rows(app="other", growth_per_minute=1.0, c=30)
        checks = judge(rows)
        self.assertEqual(failed(checks, APP), set())
        self.assertIn("conn_slope", failed(checks, "other"))

    def test_a_gap_in_the_samples_is_not_judged(self):
        check = named(judge(app_rows(gap_after=40)), "conn_slope")
        self.assertFalse(check["judged"])
        self.assertIn("gap of 130 seconds", check["detail"])

    def test_too_few_samples_is_not_judged(self):
        self.assertFalse(named(judge(app_rows(stop_at=20)), "conn_slope")["judged"])

    def test_no_sampler_file_is_not_judged(self):
        data = {"rows": None, "extra": [], "completed": 1}
        checks = soak_connections.judge(soak_connections.statistics_for(data, RUN), fx.thresholds(connections=fx.CONNECTION_LIMITS),
                                        RUN, fx.CALIBRATION)
        self.assertFalse(checks[0]["judged"])


class ConnectionCalibrationTests(unittest.TestCase):
    def test_no_calibration(self):
        checks = judge(app_rows(), calibration=None)
        self.assertTrue(all(not c["judged"] for c in checks))
        self.assertIn("not calibrated under the pinned runner", checks[0]["detail"])

    def test_pool_size_mismatch_is_named(self):
        checks = judge(app_rows(), run={**RUN, "pool_max": 50})
        self.assertIn("pool_max 100, this run has 50", checks[0]["detail"])


if __name__ == "__main__":
    unittest.main()
