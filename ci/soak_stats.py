#!/usr/bin/env python3
"""Statistics shared by the soak's verdict and its judges. Standard library only, no file access.

  theil_sen          median of pairwise slopes of (x, y) points
  mann_kendall_z     Mann-Kendall trend statistic as a z score, with the tie correction
  percentile         nearest-rank percentile of a list, fraction 0..1
  minute_buckets     group (timestamp, value) pairs by the minute of the timestamp, in order
  derive_limit       calibration rule: M + max(3 * (M - m), floor), two significant figures, rounded up
"""

import math
import statistics


def theil_sen(points):
    slopes = [(y2 - y1) / (x2 - x1) for i, (x1, y1) in enumerate(points) for x2, y2 in points[i + 1:] if x2 != x1]
    return statistics.median(slopes) if slopes else None


def mann_kendall_z(values):
    n = len(values)
    if n < 3:
        return None
    s = sum((values[j] > values[i]) - (values[j] < values[i]) for i in range(n) for j in range(i + 1, n))
    ties = {}
    for value in values:
        ties[value] = ties.get(value, 0) + 1
    variance = (n * (n - 1) * (2 * n + 5) - sum(t * (t - 1) * (2 * t + 5) for t in ties.values())) / 18
    if variance <= 0:
        return 0.0
    if s > 0:
        return (s - 1) / math.sqrt(variance)
    if s < 0:
        return (s + 1) / math.sqrt(variance)
    return 0.0


def percentile(values, fraction):
    if not values:
        return None
    ordered = sorted(values)
    return ordered[min(len(ordered) - 1, int(round(fraction * (len(ordered) - 1))))]


def median(values):
    return statistics.median(values) if values else None


def minute_buckets(pairs):
    buckets = {}
    for timestamp, value in pairs:
        buckets.setdefault(timestamp[:16], []).append(value)
    return [(key, buckets[key]) for key in sorted(buckets)]


def round_up_significant(value, figures=2):
    if value == 0:
        return 0.0
    exponent = math.floor(math.log10(abs(value))) - figures + 1
    scale = 10 ** exponent
    return math.ceil(round(value / scale, 9)) * scale


def derive_limit(values, floor):
    maximum = max(values)
    return round_up_significant(maximum + max(3 * (maximum - statistics.median(values)), floor))
