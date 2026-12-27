import unittest

import soak_stats


class TheilSenTests(unittest.TestCase):
    def test_exact_line(self):
        self.assertEqual(soak_stats.theil_sen([(0, 1), (1, 3), (2, 5), (3, 7)]), 2)

    def test_outlier_does_not_move_the_median_slope(self):
        points = [(i, float(i)) for i in range(11)]
        points[5] = (5, 500.0)
        self.assertEqual(soak_stats.theil_sen(points), 1.0)

    def test_too_few_points(self):
        self.assertIsNone(soak_stats.theil_sen([(1, 1)]))

    def test_equal_x_ignored(self):
        self.assertIsNone(soak_stats.theil_sen([(1, 1), (1, 5)]))


class MannKendallTests(unittest.TestCase):
    def test_monotone_rise_known_value(self):
        z = soak_stats.mann_kendall_z([1, 2, 3, 4, 5, 6, 7, 8, 9, 10])
        self.assertAlmostEqual(z, 44 / (10 * 9 * 25 / 18) ** 0.5, places=9)
        self.assertGreater(z, 3.09)

    def test_monotone_fall_is_negative(self):
        self.assertLess(soak_stats.mann_kendall_z([5, 4, 3, 2, 1]), 0)

    def test_flat_is_zero(self):
        self.assertEqual(soak_stats.mann_kendall_z([3, 3, 3, 3]), 0.0)

    def test_alternating_is_small(self):
        self.assertLess(abs(soak_stats.mann_kendall_z([1, 2, 1, 2, 1, 2, 1, 2])), 1.5)

    def test_too_few(self):
        self.assertIsNone(soak_stats.mann_kendall_z([1, 2]))


class PercentileTests(unittest.TestCase):
    def test_nearest_rank(self):
        values = list(range(1, 101))
        self.assertEqual(soak_stats.percentile(values, 0.5), 51)
        self.assertEqual(soak_stats.percentile(values, 0.95), 95)
        self.assertEqual(soak_stats.percentile(values, 1.0), 100)

    def test_empty(self):
        self.assertIsNone(soak_stats.percentile([], 0.5))


class MinuteBucketTests(unittest.TestCase):
    def test_groups_in_order(self):
        pairs = [("2026-01-01T10:01:30", 2), ("2026-01-01T10:00:10", 1), ("2026-01-01T10:01:05", 3)]
        self.assertEqual(soak_stats.minute_buckets(pairs),
                         [("2026-01-01T10:00", [1]), ("2026-01-01T10:01", [2, 3])])


class DeriveLimitTests(unittest.TestCase):
    def test_rule_to_the_digit(self):
        values = [10.0, 11.0, 12.0, 10.0, 13.0, 11.0, 12.0, 10.0]
        self.assertEqual(soak_stats.derive_limit(values, 1.0), 19.0)

    def test_floor_applies(self):
        self.assertEqual(soak_stats.derive_limit([5.0] * 8, 64.0), 69.0)

    def test_rounds_up_to_two_figures(self):
        self.assertEqual(soak_stats.derive_limit([123.0] * 8, 1.0), 130.0)

    def test_zero(self):
        self.assertEqual(soak_stats.round_up_significant(0), 0.0)


if __name__ == "__main__":
    unittest.main()
