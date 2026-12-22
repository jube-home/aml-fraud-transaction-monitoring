/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.
 *
 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System.ComponentModel;
using Jube.Service.Agent.AdvancedAnalyticsTools.HypothesisTests.Models;

namespace Jube.Service.Agent.AdvancedAnalyticsTools.HypothesisTests
{
    [AdvancedAnalyticsToolGroup("HypothesisTests")]
    [AdvancedAnalyticsRequiresPermission(AdvancedAnalyticsPermissions.Analytics)]
    public class HypothesisTestSelectionTools
    {
        [AdvancedAnalyticsTool("RecommendHypothesisTest")]
        [Description(
            "Chooses which hypothesis test tool to call from simple facts about the question and the data, so no statistical reasoning is needed. " +
            "State the design (one sample against a value, two independent groups, paired data, three or more groups, factorial, association of two categorical variables, rater agreement, comparing variances, normality, distribution fit or outliers) and the data kind (Continuous, Ordinal, Binary or Categorical). " +
            "Optionally add whether the data look normal, the size of the smallest group and whether the group variances are equal. PrimaryTool is the tool name to call next, AlternativeTools are sensible substitutes, Reason explains the choice in plain language, Assumptions lists what must hold, and CompanionTools are checks or effect size tools worth running alongside.")]
        public HypothesisTestRecommendation RecommendHypothesisTest(
            [Description("What is being asked, for example TwoIndependentGroups or TwoPairedOrMatchedGroups.")]
            HypothesisDesign design,
            [Description(
                "What the measured variable is: Continuous (amounts, durations), Ordinal (ranks or ordered scores), Binary (yes/no) or Categorical (unordered labels).")]
            HypothesisDataKind dataKind = HypothesisDataKind.Continuous,
            [Description(
                "Whether the data (or the differences for paired data) look roughly normal, for example from ShapiroWilkNormalityTest. Leave empty when unknown.")]
            bool? dataLookNormal = null,
            [Description(
                "Number of observations in the smallest group (or the sample size for one sample). Leave empty when unknown.")]
            int? smallestGroupSize = null,
            [Description(
                "Whether the group variances look equal, for example from LeveneTest. Leave empty when unknown.")]
            bool? variancesEqual = null,
            [Description(
                "Number of groups being compared, at least 2. Used for comparing variances and for group comparisons.")]
            int groups = 2)
        {
            if (groups < 2)
            {
                throw new ArgumentException("At least 2 groups are needed to compare.", nameof(groups));
            }

            if (smallestGroupSize is < 1)
            {
                throw new ArgumentException("The group size must be at least 1 when given.", nameof(smallestGroupSize));
            }

            var large = smallestGroupSize is >= 30;
            var small = smallestGroupSize is < 30;
            var parametricOk = dataLookNormal == true || (dataLookNormal == null && large);

            return design switch
            {
                HypothesisDesign.OneSampleAgainstValue => OneSample(dataKind, parametricOk, large),
                HypothesisDesign.TwoIndependentGroups => TwoIndependent(dataKind, parametricOk, small, variancesEqual),
                HypothesisDesign.TwoPairedOrMatchedGroups => Paired(dataKind, parametricOk),
                HypothesisDesign.ThreeOrMoreIndependentGroups => Multiple(dataKind, parametricOk, variancesEqual,
                    groups),
                HypothesisDesign.TwoWayFactorial => Recommend("TwoWayAnova",
                    ["KruskalWallisTest", "OneWayAnovaFromLabels"],
                    "Two crossed factors on a continuous outcome call for two-way ANOVA, which tests each factor and their interaction. There is no rank-based two-way test in this tool set; if the data are far from normal, transform them or run KruskalWallisTest on each factor separately.",
                    [
                        "Balanced design: every combination of levels has the same number of replicates.",
                        "Residuals roughly normal with similar variance across cells."
                    ],
                    ["LeveneTest", "ShapiroWilkNormalityTest"]),
                HypothesisDesign.AssociationBetweenTwoCategoricalVariables => Association(smallestGroupSize),
                HypothesisDesign.AgreementBetweenTwoRaters => dataKind == HypothesisDataKind.Ordinal
                    ? Recommend("WeightedKappaTest", ["CohensKappaTest", "BowkerSymmetryTest"],
                        "Ordered ratings deserve weighted kappa, which gives partial credit to near misses.",
                        ["Both raters rated the same cases on the same ordered scale."],
                        ["BowkerSymmetryTest"])
                    : Recommend("CohensKappaTest",
                        ["WeightedKappaTest", "McNemarTest", "BowkerSymmetryTest"],
                        "Agreement of two raters on unordered categories is measured by Cohen's kappa, which corrects for chance agreement.",
                        ["Both raters rated the same cases using the same categories."],
                        ["McNemarTest"]),
                HypothesisDesign.ComparingVariances => Variances(parametricOk, groups),
                HypothesisDesign.NormalityOfOneSample => Recommend("ShapiroWilkNormalityTest",
                    ["AndersonDarlingNormalityTest", "LillieforsNormalityTest", "JarqueBeraNormalityTest"],
                    "Shapiro-Wilk is the most powerful general normality test for samples up to a few thousand; Anderson-Darling emphasises the tails and Jarque-Bera suits large samples.",
                    ["Independent observations."], ["GrubbsOutlierTest"]),
                HypothesisDesign.DistributionFitOfOneSample => Recommend("KolmogorovSmirnovOneSampleTest",
                    ["ChiSquareDistributionFitTest", "AndersonDarlingNormalityTest", "LillieforsNormalityTest"],
                    "Kolmogorov-Smirnov compares the sample with a fully specified reference distribution. If the parameters were estimated from the same sample, use LillieforsNormalityTest for normality instead.",
                    ["Reference distribution parameters fixed in advance, continuous data."],
                    []),
                _ => Recommend("GrubbsOutlierTest", ["ShapiroWilkNormalityTest"],
                    "Grubbs tests whether the most extreme value in a roughly normal sample is an outlier.",
                    ["The bulk of the data is normal.", "Only one outlier at a time is tested."],
                    ["ShapiroWilkNormalityTest"])
            };
        }

        private static HypothesisTestRecommendation Recommend(string primary, string[] alternatives, string reason,
            string[] assumptions, string[] companions)
        {
            return new HypothesisTestRecommendation
            {
                PrimaryTool = primary,
                AlternativeTools = alternatives,
                Reason = reason,
                Assumptions = assumptions,
                CompanionTools = companions
            };
        }

        private static HypothesisTestRecommendation OneSample(HypothesisDataKind kind, bool parametricOk, bool large)
        {
            return kind switch
            {
                HypothesisDataKind.Binary => large
                    ? Recommend("OneProportionZTest", ["BinomialExactTest"],
                        "A yes/no outcome in a large sample tests a proportion; the normal approximation is adequate.",
                        ["Independent trials.", "At least 5 expected successes and failures under the null."],
                        ["ProportionConfidenceInterval"])
                    : Recommend("BinomialExactTest", ["OneProportionZTest"],
                        "A yes/no outcome in a small or unknown-size sample is best tested exactly with the binomial distribution.",
                        ["Independent trials."], ["ProportionConfidenceInterval"]),
                HypothesisDataKind.Categorical => Recommend("ChiSquareGoodnessOfFitTest", ["BinomialExactTest"],
                    "Category counts are compared with expected proportions by a chi-square goodness-of-fit test.",
                    ["Independent observations.", "Expected counts of about 5 or more per category."],
                    []),
                HypothesisDataKind.Ordinal => Recommend("WilcoxonSignedRankTest", ["SignTestOneSample"],
                    "Ordinal data support ranking but not averaging, so a rank test of the median is appropriate; the sign test is the most assumption-free fallback.",
                    ["A roughly symmetric distribution of differences for the Wilcoxon test."],
                    ["MedianConfidenceInterval"]),
                _ => parametricOk
                    ? Recommend("OneSampleTTest", ["OneSampleZTest", "WilcoxonSignedRankTest"],
                        "A continuous, roughly normal (or large) sample is compared with a value using the one-sample t test.",
                        ["Independent observations.", "Approximately normal data unless the sample is large."],
                        ["ShapiroWilkNormalityTest", "MeanConfidenceInterval"])
                    : Recommend("WilcoxonSignedRankTest", ["SignTestOneSample", "OneSampleTTest"],
                        "Small or non-normal continuous data are safer with a rank test of the median than with the t test.",
                        ["A roughly symmetric distribution."],
                        ["MedianConfidenceInterval", "ShapiroWilkNormalityTest"])
            };
        }

        private static HypothesisTestRecommendation TwoIndependent(HypothesisDataKind kind, bool parametricOk,
            bool small, bool? variancesEqual)
        {
            return kind switch
            {
                HypothesisDataKind.Binary => small
                    ? Recommend("FisherExactTest", ["TwoProportionZTest", "ChiSquareIndependenceTest"],
                        "Two small groups with a yes/no outcome are tested exactly on the 2x2 table.",
                        ["Independent groups."], [])
                    : Recommend("TwoProportionZTest", ["ChiSquareIndependenceTest", "FisherExactTest"],
                        "Comparing the rate of a yes/no outcome in two independent groups uses the two-proportion z test.",
                        ["Independent groups.", "At least 5 expected successes and failures in each group."],
                        ["ProportionConfidenceInterval"]),
                HypothesisDataKind.Categorical => Recommend("ChiSquareIndependenceTest", ["FisherExactTest"],
                    "Comparing category distributions between two groups is a test of independence on the group by category table.",
                    ["Independent groups.", "Expected counts of about 5 or more per cell."],
                    []),
                HypothesisDataKind.Ordinal => Recommend("MannWhitneyUTest", ["KolmogorovSmirnovTwoSampleTest"],
                    "Ordinal data are compared between two independent groups with the rank-based Mann-Whitney test.",
                    ["Independent groups."], []),
                _ => parametricOk
                    ? Recommend("TwoSampleTTest",
                        ["MannWhitneyUTest", "TwoSampleZTest", "KolmogorovSmirnovTwoSampleTest"],
                        variancesEqual == true
                            ? "Continuous, roughly normal groups with similar variances are compared with the two-sample t test; Welch's version (the default) is still safe."
                            : "Continuous, roughly normal groups are compared with Welch's two-sample t test, which does not need equal variances.",
                        ["Independent groups.", "Approximately normal data unless the groups are large."],
                        ["LeveneTest", "EffectSizeTwoSamples", "ShapiroWilkNormalityTest"])
                    : Recommend("MannWhitneyUTest", ["TwoSampleTTest", "KolmogorovSmirnovTwoSampleTest"],
                        "Small or non-normal continuous groups are safer with the rank-based Mann-Whitney test than with the t test.",
                        ["Independent groups."],
                        ["EffectSizeTwoSamples", "ShapiroWilkNormalityTest"])
            };
        }

        private static HypothesisTestRecommendation Paired(HypothesisDataKind kind, bool parametricOk)
        {
            return kind switch
            {
                HypothesisDataKind.Binary => Recommend("McNemarTest", ["BinomialExactTest"],
                    "Paired yes/no outcomes on the same cases are compared with McNemar's test on the discordant pairs.",
                    ["The same cases measured twice."], []),
                HypothesisDataKind.Categorical => Recommend("BowkerSymmetryTest",
                    ["StuartMaxwellHomogeneityTest", "BhapkarHomogeneityTest"],
                    "Paired categorical ratings are checked for a directional shift with Bowker's symmetry test or, for the overall distribution, marginal homogeneity tests.",
                    ["The same cases classified twice into the same categories."],
                    ["CohensKappaTest"]),
                HypothesisDataKind.Ordinal => Recommend("WilcoxonSignedRankPairedTest", ["SignTestPaired"],
                    "Paired ordinal data use the Wilcoxon signed-rank test; the sign test needs even fewer assumptions.",
                    ["The same cases measured twice."], []),
                _ => parametricOk
                    ? Recommend("PairedTTest", ["WilcoxonSignedRankPairedTest", "SignTestPaired"],
                        "Continuous paired measurements whose differences are roughly normal are compared with the paired t test.",
                        [
                            "The same cases measured twice.",
                            "Differences approximately normal unless there are many pairs."
                        ],
                        ["ShapiroWilkNormalityTest", "EffectSizeTwoSamples"])
                    : Recommend("WilcoxonSignedRankPairedTest", ["SignTestPaired", "PairedTTest"],
                        "Paired measurements with non-normal or few differences are safer with the Wilcoxon signed-rank test.",
                        ["The same cases measured twice.", "A roughly symmetric distribution of differences."],
                        ["ShapiroWilkNormalityTest"])
            };
        }

        private static HypothesisTestRecommendation Multiple(HypothesisDataKind kind, bool parametricOk,
            bool? variancesEqual, int groups)
        {
            return kind switch
            {
                HypothesisDataKind.Binary or HypothesisDataKind.Categorical => Recommend("ChiSquareIndependenceTest",
                    ["ChiSquareGoodnessOfFitTest"],
                    $"Comparing a categorical or yes/no outcome across {groups} groups is a chi-square test of independence on the group by outcome table.",
                    ["Independent groups.", "Expected counts of about 5 or more per cell."],
                    []),
                HypothesisDataKind.Continuous when parametricOk => Recommend("OneWayAnova",
                    ["KruskalWallisTest", "OneWayAnovaFromLabels"],
                    variancesEqual == false
                        ? $"Continuous roughly normal data in {groups} groups suit one-way ANOVA, but unequal variances were reported, so check LeveneTest and consider KruskalWallisTest."
                        : $"Continuous roughly normal data in {groups} groups are compared with one-way ANOVA.",
                    ["Independent groups.", "Approximately normal groups with similar variances."],
                    ["LeveneTest", "ShapiroWilkNormalityTest", "AdjustPValuesHolm"]),
                _ => Recommend("KruskalWallisTest", ["OneWayAnova"],
                    $"Ordinal, small or non-normal data in {groups} groups are compared with the rank-based Kruskal-Wallis test.",
                    ["Independent groups.", "At least about 5 values per group for the chi-square approximation."],
                    ["AdjustPValuesHolm"])
            };
        }

        private static HypothesisTestRecommendation Association(int? smallestGroupSize)
        {
            var small = smallestGroupSize is < 30;

            return small
                ? Recommend("FisherExactTest", ["ChiSquareIndependenceTest"],
                    "With a small sample and a 2x2 table the exact test is safer; for larger tables use ChiSquareIndependenceTest with merged sparse categories.",
                    ["Independent observations, a 2x2 table for FisherExactTest."],
                    [])
                : Recommend("ChiSquareIndependenceTest", ["FisherExactTest"],
                    "Association between two categorical variables is tested with the chi-square test of independence, which also reports Cramer's V.",
                    ["Independent observations.", "Expected counts of about 5 or more per cell."],
                    []);
        }

        private static HypothesisTestRecommendation Variances(bool normal, int groups)
        {
            if (groups == 2 && normal)
            {
                return Recommend("FTestTwoVariances", ["LeveneTest", "BartlettTest"],
                    "For two roughly normal groups the F test compares variances directly.",
                    ["Independent groups.", "Approximately normal data; the F test is sensitive to non-normality."],
                    ["ShapiroWilkNormalityTest"]);
            }

            return normal
                ? Recommend("BartlettTest", ["LeveneTest"],
                    $"For {groups} roughly normal groups Bartlett's test is the most powerful check of equal variances.",
                    ["Independent groups.", "Approximately normal data."], ["ShapiroWilkNormalityTest"])
                : Recommend("LeveneTest", ["BartlettTest", "FTestTwoVariances"],
                    "Levene's test with the median (Brown-Forsythe) is robust to non-normal data when comparing variances.",
                    ["Independent groups."], []);
        }
    }
}