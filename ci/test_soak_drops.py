import unittest

import soak_drops
import soak_fixtures as fx

RUN = {**fx.RUN, "key_probes": {"accepted": 1, "refused": 7}}
OFFERED = {"warmup": 24000, "steady": 90000, "peak": 54000, "recovery": 12000}


def clean(extra=None, ledger=None, archived=True, dispatched=None):
    phases = {}
    for phase, n in OFFERED.items():
        counts = {"ok": n}
        first = {}
        phases[phase] = {"counts": counts, "first": first, "ok_ids": {str(1000 * list(OFFERED).index(phase) + i) for i in range(3)},
                         "dispatched": (dispatched or {}).get(phase, n)}
    for (phase, outcome), (count, ids) in (extra or {}).items():
        phases[phase]["counts"]["ok"] -= count
        phases[phase]["counts"][outcome] = phases[phase]["counts"].get(outcome, 0) + count
        phases[phase]["first"][outcome] = ids
    sent = sum(OFFERED.values())
    base = {"seen_by_status": {"200": sent + 1, "403": 7}, "counted": sent + 8, "processed": sent + 1, "archived": sent + 1,
            "queue_dropped": {"BackgroundQueuePerformanceCounter": 0, "CaptureQueueHealth": 0}, "archive_wal_pending_end": 0}
    ids = {i for p in phases.values() for i in p["ok_ids"]} if archived else None
    return {"phases": phases, "ledger": {**base, **(ledger or {})}, "archived_ids": ids}


def judge(data, limits=None, calibration=fx.CALIBRATION, run=RUN):
    stats = soak_drops.statistics_for(data, run)
    return soak_drops.judge(stats, fx.thresholds(drops=limits or fx.DROPS_LIMITS), run, calibration)


def failed(checks):
    return {c["check"] for c in checks if c["judged"] and not c["passed"]}


def named(checks, name):
    return next(c for c in checks if c["check"] == name)


class DropsJudgeTests(unittest.TestCase):
    def test_clean_ledger_passes_every_check(self):
        checks = judge(clean())
        self.assertEqual(failed(checks), set())
        self.assertTrue(all(c["judged"] for c in checks))

    def test_one_timeout_in_steady_fails_client_and_names_it(self):
        data = clean({("steady", "timeout"): (1, ["4711"])}, ledger={"processed": 188000, "archived": 188000})
        checks = judge(data)
        self.assertIn("drops_client", failed(checks))
        self.assertIn("steady timeout 4711", named(checks, "drops_client")["detail"])
        self.assertIn("timeout 1", named(checks, "drops_client")["detail"])

    def test_500_at_the_peak_fails_and_a_timeout_at_the_peak_does_not(self):
        broken = judge(clean({("peak", "http_500"): (2, ["9", "10"])}))
        self.assertIn("drops_peak", failed(broken))
        slow = judge(clean({("peak", "timeout"): (5, ["9"])}))
        self.assertNotIn("drops_peak", failed(slow))
        self.assertIn("time-outs reported: 5", named(slow, "drops_peak")["detail"])

    def test_refused_and_reset_at_the_peak_fail(self):
        for outcome in ("refused", "reset"):
            self.assertIn("drops_peak", failed(judge(clean({("peak", outcome): (1, ["1"])}))))

    def test_processed_one_short_fails_reconcile_with_both_figures(self):
        sent = sum(OFFERED.values())
        checks = judge(clean(ledger={"processed": sent, "archived": sent}))
        detail = named(checks, "drops_reconcile")["detail"]
        self.assertIn("drops_reconcile", failed(checks))
        self.assertIn(f"seen as 2xx {sent + 1} against processed {sent}", detail)

    def test_archived_short_fails_reconcile(self):
        sent = sum(OFFERED.values())
        self.assertIn("drops_reconcile", failed(judge(clean(ledger={"archived": sent - 4}))))

    def test_one_identity_missing_from_the_archive_is_listed(self):
        data = clean()
        data["archived_ids"] = data["archived_ids"] - {"1001"}
        check = named(judge(data), "drops_missing")
        self.assertFalse(check["passed"])
        self.assertIn("1001", check["detail"])

    def test_timeouts_turn_the_ledger_into_inequalities(self):
        sent = sum(OFFERED.values())
        data = clean({("steady", "timeout"): (3, ["1", "2", "3"])},
                     ledger={"seen_by_status": {"200": sent - 2, "403": 7}, "processed": sent - 2, "archived": sent - 2})
        check = named(judge(data), "drops_reconcile")
        self.assertIn("inequalities", check["detail"])
        self.assertTrue(check["passed"], check["detail"])

    def test_queue_drop_and_backlog_fail(self):
        self.assertIn("drops_queues", failed(judge(clean(ledger={"queue_dropped": {"CaptureQueueHealth": 2}}))))
        self.assertIn("drops_queues", failed(judge(clean(ledger={"archive_wal_pending_end": 5}))))

    def test_generator_that_sent_too_little_fails_drops_sent(self):
        data = clean(dispatched={"steady": 80000})
        self.assertIn("drops_sent", failed(judge(data)))

    def test_regression_fixture_of_2026_12_20_fails_at_processed_by_153(self):
        phases = {"warmup": {"counts": {"ok": 24000}, "first": {}, "ok_ids": set(), "dispatched": 24000},
                  "steady": {"counts": {"ok": 89998}, "first": {}, "ok_ids": set(), "dispatched": 89998},
                  "peak": {"counts": {"ok": 59980}, "first": {}, "ok_ids": set(), "dispatched": 59980}}
        ledger = {"seen_by_status": {"200": 173979, "403": 7}, "counted": 173985, "processed": 173826, "archived": 173826,
                  "queue_dropped": {}, "archive_wal_pending_end": 0}
        data = {"phases": phases, "ledger": ledger, "archived_ids": None}
        checks = judge(data)
        detail = named(checks, "drops_reconcile")["detail"]
        self.assertIn("seen as 2xx 173979 against processed 173826 (difference +153)", detail)
        self.assertEqual(failed(checks), {"drops_reconcile"})
        self.assertFalse(named(checks, "drops_missing")["judged"])

    def test_no_ledger_is_not_judged(self):
        data = clean()
        data["ledger"] = None
        checks = judge(data)
        self.assertFalse(named(checks, "drops_reconcile")["judged"])
        self.assertFalse(named(checks, "drops_queues")["judged"])

    def test_no_samples_is_not_judged(self):
        checks = judge({"phases": {}, "ledger": None, "archived_ids": None})
        self.assertFalse(checks[0]["judged"])

    def test_reconcile_tolerance_must_be_calibrated(self):
        checks = judge(clean(), limits={"reconcile_tolerance": None, "min_sent_fraction": 0.995})
        self.assertFalse(named(checks, "drops_reconcile")["judged"])


class DropsCalibrationTests(unittest.TestCase):
    def test_no_calibration_reports_the_reason_and_the_measurement(self):
        checks = judge(clean({("steady", "timeout"): (1, ["4711"])}), calibration=None)
        self.assertTrue(all(not c["judged"] for c in checks))
        self.assertIn("not calibrated under the pinned runner", checks[0]["detail"])
        self.assertIn("4711", checks[0]["detail"])

    def test_shape_mismatch(self):
        checks = judge(clean(), run={**RUN, "rate": 150})
        self.assertIn("rate 100, this run has 150", checks[0]["detail"])


if __name__ == "__main__":
    unittest.main()
