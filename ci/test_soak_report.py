import json
import os
import tempfile
import unittest

import soak_fixtures as fx
import soak_report as report


def build(**options):
    directory = tempfile.mkdtemp()
    fx.write_soak_dir(directory, **options)
    return directory


def stats_of(directory):
    report.write_report(directory)
    with open(os.path.join(directory, "stats.json")) as handle:
        return json.load(handle)


class Stats(unittest.TestCase):
    def test_a_full_run_has_every_section_and_nothing_omitted(self):
        stats = stats_of(build())
        self.assertEqual((stats["schema"], stats["version"]), ("jube-soak-stats", 1))
        for section in ("run", "phase_bounds", "phases", "memory", "database_sessions", "reconciliation", "judges"):
            self.assertTrue(stats[section], section)
        self.assertEqual(stats["omitted"], [])
        self.assertEqual(list(stats["phases"]), ["peak", "recovery", "steady", "warmup"])

    def test_run_shape_names_the_runner(self):
        run = stats_of(build())["run"]
        self.assertEqual(run["runner_shape"], "8 vCPU, 32 GB")
        self.assertEqual((run["rate"], run["peak_rate"], run["commit"]), (5, 15, "abc123"))

    def test_phase_counts_rates_and_percentiles(self):
        steady = stats_of(build())["phases"]["steady"]
        self.assertEqual(steady["completed"], 4500)
        self.assertEqual(steady["outcomes"], {"ok": 4500})
        self.assertAlmostEqual(steady["achieved_per_second"], 5.0, places=2)
        latency = steady["latency_ms"]
        self.assertLessEqual(latency["min"], latency["p50"])
        self.assertLessEqual(latency["p50"], latency["p90"])
        self.assertLessEqual(latency["p99"], latency["p999"])
        self.assertLessEqual(latency["p999"], latency["max"])

    def test_peak_is_slower_than_steady(self):
        phases = stats_of(build())["phases"]
        self.assertGreater(phases["peak"]["latency_ms"]["p50"], phases["steady"]["latency_ms"]["p50"])

    def test_histogram_shares_fixed_edges_and_counts_every_request(self):
        stats = stats_of(build())
        edges = stats["latency_histogram"]["edges_ms"]
        self.assertEqual(edges, report.EDGES_MS)
        self.assertEqual(edges, sorted(edges))
        for phase in stats["phases"].values():
            histogram = phase["latency_histogram_counts"]
            self.assertEqual(len(histogram["counts"]), len(edges) - 1)
            self.assertEqual(sum(histogram["counts"]) + histogram["below_first_edge"] + histogram["at_or_above_last_edge"],
                             phase["completed"])

    def test_histogram_bin_edges_are_half_open(self):
        counts = report.histogram([report.EDGES_MS[3], report.EDGES_MS[3] - 0.0001, 0.01, 1e9])
        self.assertEqual(counts["counts"][3], 1)
        self.assertEqual(counts["counts"][2], 1)
        self.assertEqual((counts["below_first_edge"], counts["at_or_above_last_edge"]), (1, 1))

    def test_latency_series_is_parallel_arrays_in_ten_second_buckets(self):
        series = stats_of(build())["phases"]["steady"]["latency_series"]
        self.assertEqual(series["bucket_seconds"], 10)
        length = len(series["t"])
        for key in ("count", "p50_ms", "p95_ms", "p99_ms"):
            self.assertEqual(len(series[key]), length)
        self.assertEqual(sum(series["count"]), 4500)
        self.assertEqual(series["t"], sorted(series["t"]))

    def test_throughput_is_per_second_and_sums_to_completed(self):
        phase = stats_of(build())["phases"]["steady"]
        self.assertEqual(sum(phase["throughput_series"]["completed"]), phase["completed"])
        self.assertEqual(phase["throughput_series"]["bucket_seconds"], 1)

    def test_phase_bounds_are_offsets_from_the_run_start(self):
        bounds = stats_of(build())["phase_bounds"]
        self.assertAlmostEqual(bounds["warmup"]["start_s"], 0, delta=1)
        self.assertAlmostEqual(bounds["steady"]["start_s"], 240, delta=1)
        self.assertAlmostEqual(bounds["peak"]["start_s"], 1140, delta=1)
        self.assertAlmostEqual(bounds["recovery"]["end_s"], 1440, delta=1)
        self.assertGreater(bounds["drain"]["end_s"], bounds["recovery"]["end_s"])

    def test_memory_is_one_process_of_parallel_arrays(self):
        memory = stats_of(build())["memory"]
        self.assertEqual(len(memory["processes"]), 1)
        process = memory["processes"][0]
        self.assertEqual(process["labels"][0], "Z")
        self.assertEqual(len(process["live_bytes"]), len(process["t"]))
        self.assertEqual(len(process["working_set_bytes"]), len(process["t"]))
        self.assertEqual(process["t"], sorted(process["t"]))
        self.assertLess(process["t"][0], 0)

    def test_sessions_by_state_exclude_the_sampler_and_the_checkpoint_rows(self):
        sessions = stats_of(build())["database_sessions"]
        self.assertEqual(sorted(sessions["by_state"]), ["active", "idle"])
        self.assertEqual(list(sessions["by_application_and_state"]), ["jube-app-soak"])
        self.assertEqual(len(sessions["total"]), len(sessions["t"]))
        self.assertEqual(sessions["checkpoints"]["Z"]["jube-app-soak"], 6 + 1)
        self.assertEqual(sessions["pool_gauges"]["pool_busy"][0], ["2026-12-20T22:11", 3.0])

    def test_reconciliation_sent_accepted_processed_archived(self):
        reconciliation = stats_of(build())["reconciliation"]
        self.assertEqual(reconciliation["sent"], 5 * 1440)
        self.assertEqual({reconciliation[k] for k in ("accepted", "processed", "archived")}, {7200})

    def test_judges_are_copied_with_their_limits(self):
        judges = stats_of(build())["judges"]
        self.assertTrue(judges["passed"])
        self.assertEqual(judges["families"]["latency"]["checks"][0]["limit"], 7.0)
        self.assertEqual(judges["families"]["latency"]["statistics"]["limits"]["p99_ms"], 7.0)

    def test_outcomes_other_than_ok_are_counted_and_not_in_latency(self):
        stats = stats_of(build(outcomes={"steady": ("timeout", 0.1)}))
        steady = stats["phases"]["steady"]
        self.assertGreater(steady["outcomes"]["timeout"], 0)
        self.assertEqual(steady["completed"], steady["outcomes"]["ok"])


class Missing(unittest.TestCase):
    def test_missing_inputs_are_listed_and_the_rest_is_kept(self):
        stats = stats_of(build(memory=False, connections=False, ledger=False, summary=False, recovery=False))
        items = {o["item"] for o in stats["omitted"]}
        self.assertEqual(items, {"memory", "database sessions", "reconciliation", "judges", "phase recovery"})
        self.assertIsNone(stats["memory"])
        self.assertIsNone(stats["database_sessions"])
        self.assertIsNone(stats["reconciliation"])
        self.assertIsNone(stats["judges"])
        self.assertIn("steady", stats["phases"])
        self.assertNotIn("recovery", stats["phases"])

    def test_an_empty_directory_still_writes_a_file(self):
        stats = stats_of(tempfile.mkdtemp())
        self.assertEqual(stats["phases"], {})
        self.assertIsNone(stats["origin_utc"])
        self.assertTrue(stats["omitted"])

    def test_a_failed_probe_is_listed_not_drawn(self):
        directory = build()
        path = os.path.join(directory, "memory.tsv")
        with open(path) as handle:
            lines = handle.read().splitlines()
        columns = lines[0].split("\t")
        row = lines[3].split("\t")
        row[columns.index("error")] = "timeout"
        row[columns.index("live_bytes")] = ""
        lines[3] = "\t".join(row)
        with open(path, "w") as handle:
            handle.write("\n".join(lines) + "\n")
        memory = stats_of(directory)["memory"]
        self.assertEqual(memory["probe_errors"], [{"label": "S01", "error": "timeout"}])
        self.assertNotIn("S01", memory["processes"][0]["labels"])


class Determinism(unittest.TestCase):
    def test_the_same_inputs_give_byte_identical_files(self):
        directory = build(seed=3)
        report.write_report(directory)
        with open(os.path.join(directory, "stats.json"), "rb") as handle:
            first = handle.read()
        report.write_report(directory)
        with open(os.path.join(directory, "stats.json"), "rb") as handle:
            self.assertEqual(handle.read(), first)

    def test_the_file_is_sorted_and_holds_no_report_time(self):
        directory = build()
        report.write_report(directory)
        with open(os.path.join(directory, "stats.json")) as handle:
            text = handle.read()
        self.assertEqual(json.dumps(json.loads(text), indent=1, sort_keys=True) + "\n", text)
        self.assertEqual(json.loads(text)["origin_utc"], fx.iso(fx.ORIGIN) + "Z")

    def test_a_missing_directory_is_exit_one(self):
        self.assertEqual(report.main(["soak_report.py", "/nonexistent-soak-directory"]), 1)

    def test_main_exits_zero_on_a_run(self):
        self.assertEqual(report.main(["soak_report.py", build()]), 0)


if __name__ == "__main__":
    unittest.main()
