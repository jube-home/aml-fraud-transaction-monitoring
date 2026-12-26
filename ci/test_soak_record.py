import json
import os
import tempfile
import unittest

import soak_connections
import soak_drops
import soak_leak
import soak_record as rec

BODY = {"utc": "2026-12-24T10:00:00Z", "machine": "m", "pid": 42, "processStartedUtc": "2026-12-24T09:00:00Z",
        "liveBytes": 1000, "gen2Bytes": 1, "lohBytes": 2, "pohBytes": 3, "fragmentedBytes": 4, "committedBytes": 5,
        "workingSetBytes": 6, "privateBytes": 7, "threadCount": 8, "timerCount": 9, "openHandles": 10,
        "finalizationPending": 11, "pinnedObjects": 12, "gen2Collections": 13, "retainedBytes": 0}


def write(path, text):
    with open(path, "w") as handle:
        handle.write(text)


class ProbeRows(unittest.TestCase):
    def test_a_good_probe_has_every_column_and_no_error(self):
        row = rec.probe_row("S03", "200", json.dumps(BODY)).split("\t")
        self.assertEqual(len(row), len(rec.MEMORY_COLUMNS))
        self.assertEqual(row[0], "S03")
        self.assertEqual(row[5], "1000")
        self.assertEqual(row[-1], "")

    def test_the_judge_reads_the_row_back(self):
        with tempfile.TemporaryDirectory() as directory:
            path = os.path.join(directory, "memory.tsv")
            write(path, rec.header("memory") + "\n" + rec.probe_row("A", "200", json.dumps(BODY)) + "\n"
                  + rec.probe_row("S01", "500", "") + "\n")
            rows = soak_leak.read_memory(path)
        self.assertEqual([r["label"] for r in rows], ["A", "S01"])
        self.assertEqual(rows[0]["live_bytes"], 1000.0)
        self.assertEqual(rows[0]["pid"], 42.0)
        self.assertEqual(rows[1]["error"], "http status 500")
        self.assertIsNone(rows[1]["live_bytes"])

    def test_failures_keep_their_label_with_an_error(self):
        for status, body, text in (("000", "", "no answer"), ("sign-in failed", "", "sign-in failed"), ("200", "<html>", "not JSON"),
                                   ("200", "[]", "not a JSON object"), ("200", json.dumps({"utc": "x"}), "has no")):
            row = rec.probe_row("R", status, body).split("\t")
            self.assertEqual(row[0], "R")
            self.assertIn(text, row[-1])
            self.assertEqual(len(row), len(rec.MEMORY_COLUMNS))

    def test_keys_are_matched_without_regard_to_case(self):
        row = rec.probe_row("A", "200", json.dumps({k[0].upper() + k[1:]: v for k, v in BODY.items()}))
        self.assertEqual(row.split("\t")[-1], "")


class SessionRows(unittest.TestCase):
    TEXT = ("2026-12-24T10:00:10Z\tjube-app-soak\tidle\t8\t3.5\t0.0\t0\n"
            "2026-12-24T10:00:10Z\t\tactive\t2\t0.1\t0.1\t1\n\nWatch every\nnot a row\n")

    def test_rows_get_label_and_phase_and_junk_is_dropped(self):
        rows = rec.session_rows(self.TEXT, "steady", "Z")
        self.assertEqual(len(rows), 2)
        self.assertEqual(rows[0].split("\t")[:5], ["Z", "steady", "2026-12-24T10:00:10Z", "jube-app-soak", "idle"])

    def test_the_connections_judge_reads_them_back(self):
        with tempfile.TemporaryDirectory() as directory:
            path = os.path.join(directory, "connections.tsv")
            body = rec.session_rows(self.TEXT, "steady") + rec.session_rows(self.TEXT.replace("jube-app-soak", "jube-soak-sampler"), "steady")
            write(path, rec.header("connections") + "\n" + "\n".join(body) + "\n")
            rows = soak_connections.read_connections(path)
        self.assertEqual({r["app"] for r in rows}, {"jube-app-soak", ""})
        self.assertEqual(rows[0]["sessions"], 8.0)
        self.assertEqual(rows[1]["waiters"], 1.0)
        self.assertEqual(rows[0]["label"], "")


class Ledger(unittest.TestCase):
    RAW = ("pool\t2026-12-24T10:01\tbusy_connections\t3.00\npool\t2026-12-24T10:01\tidle_connections\t9.00\n"
           "seen\t200\t1000\t\nseen\t403\t2\t\nseen\t200\t5\t\nfigure\tcounted\t1007\t\nfigure\tprocessed\t998\t\n"
           "figure\tarchived\t998\t\nfigure\tarchive_wal_pending_end\t0\t\nqueue\tqueue Archive\t4\t\nid\t5\t\t\nid\t6\t\t\n")

    def test_files_are_what_the_judges_read(self):
        with tempfile.TemporaryDirectory() as directory:
            raw = os.path.join(directory, "extra.raw")
            write(raw, self.RAW)
            ledger = rec.write_ledger(raw, directory)
            extra = soak_connections.read_extra(os.path.join(directory, "extra.tsv"))
            ids = soak_drops.read_ids(os.path.join(directory, "archived_ids.txt"))
            with open(os.path.join(directory, "ledger.json")) as handle:
                stored = json.load(handle)
        self.assertEqual(ledger, stored)
        self.assertEqual(stored["seen_by_status"], {"200": 1005, "403": 2})
        self.assertEqual((stored["counted"], stored["processed"], stored["archived"]), (1007, 998, 998))
        self.assertEqual(stored["queue_dropped"], {"queue Archive": 4})
        self.assertEqual(stored["archive_wal_pending_end"], 0)
        self.assertEqual(ids, {"5", "6"})
        self.assertEqual([(r["metric"], r["value"]) for r in extra], [("busy_connections", 3.0), ("idle_connections", 9.0)])

    def test_a_ledger_missing_a_figure_is_refused(self):
        with tempfile.TemporaryDirectory() as directory:
            raw = os.path.join(directory, "extra.raw")
            write(raw, "seen\t200\t1\t\nfigure\tcounted\t1\t\n")
            with self.assertRaises(ValueError):
                rec.write_ledger(raw, directory)


if __name__ == "__main__":
    unittest.main()
