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

using Jube.Data.Repository.Models;
using System;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Engine.AdvancedAnalytics.Classification;
using Jube.Engine.AdvancedAnalytics.Evidence;
using Jube.Engine.AdvancedAnalytics.Regression;
using Jube.Engine.AdvancedAnalytics.Training;
using Jube.Service.Agent.AdvancedAnalyticsTools;
using Jube.Service.Reactivity;
using Jube.Service.Repository.AdvancedAnalyticsTrainingRun;
using Jube.Test.AdvancedAnalytics.Slice;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB.Async;
using log4net;
using Xunit;
using Jube.Engine.AdvancedAnalytics.Classification.Models;

namespace Jube.Test.AdvancedAnalytics.Service
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class AdvancedAnalyticsTreeAugmentedNaiveBayesClassifierTrainingServiceTests(DatabaseFixture fx)
        : AdvancedAnalyticsServiceTestBase(fx)
    {
        private static readonly string[] variableNames = ["Payload.CurrencyAmount", "Payload.SettlementAmount"];
        private static readonly int[] processingTypeIds = [1, 1];

        private static (double[][] Inputs, int[] Labels) SeparatedGaussianBlobs(int perClass, int seed)
        {
            var random = new Random(seed);
            var inputs = new double[perClass * 2][];
            var labels = new int[perClass * 2];
            var index = 0;

            for (var c = 0; c < 2; c++)
            {
                var centre = c == 1 ? 8d : -8d;

                for (var i = 0; i < perClass; i++)
                {
                    inputs[index] =
                    [
                        centre + SliceData.Gaussian(random), centre * 0.5 + SliceData.Gaussian(random)
                    ];

                    labels[index] = c;
                    index++;
                }
            }

            return (inputs, labels);
        }

        [Fact]
        [Trait("Covers",
            "TreeAugmentedNaiveBayesClassifierTrainingRunTools.SubmitTreeAugmentedNaiveBayesClassifierTrainingAsync")]
        [Trait("Covers", "AdvancedAnalyticsTrainingRunTools.GetAdvancedAnalyticsTrainingRunStatusAsync")]
        [Trait("Covers", "AdvancedAnalyticsTrainingRunTools.GetAdvancedAnalyticsTrainingRunResultAsync")]
        public async Task SubmitTrainsAndRecallsATreeAugmentedNaiveBayesClassifierThroughTheSharedToolsAsync()
        {
            var instance = await NewInstanceAsync(TenantA);
            var (inputs, labels) = SeparatedGaussianBlobs(300, 2024);

            var service = await AdvancedAnalyticsTreeAugmentedNaiveBayesClassifierTrainingService.CreateAsync(Db,
                Permitted, TestLog.NoOp, Localizers, new NullServiceChangeBus(), TestLog.NoOp);

            var tools = new TreeAugmentedNaiveBayesClassifierTrainingRunTools(service);

            var submission = await tools.SubmitTreeAugmentedNaiveBayesClassifierTrainingAsync(instance.Id,
                UniqueName("TreeAugmentedNaiveBayesModel"), variableNames, processingTypeIds, inputs, labels,
                7);

            submission.Status.Should().Be(AdvancedAnalyticsStatus.Pending);

            var pendingRun = await Db.AdvancedAnalyticsTrainingRun.FirstAsync(w => w.Id == submission.RunId);
            pendingRun.StatusId.Should().Be(AdvancedAnalyticsStatus.Pending);
            pendingRun.KindId.Should().Be(AdvancedAnalyticsKind.Classifier);
            pendingRun.JobMode.Should().Be(AdvancedAnalyticsJobMode.Batch);
            pendingRun.ModelKindId.Should().Be(AdvancedAnalyticsModelKind.TreeAugmentedNaiveBayesClassifierPipeline);

            var arguments = TreeAugmentedNaiveBayesClassifierTrainingArguments.FromJson(pendingRun.Arguments);
            arguments.Inputs.Should().NotBeNull();
            arguments.Inputs!.Length.Should().Be(inputs.Length);
            arguments.Labels.Should().NotBeNull();

            var executor = new AdvancedAnalyticsTreeAugmentedNaiveBayesClassifierTrainingExecutor(Db, TenantA,
                Permitted, LogManager.GetLogger("Test"));

            var executed = await executor.ExecuteAsync(pendingRun, arguments, arguments.Inputs!, arguments.Labels!,
                CancellationToken.None);

            executed.Status.Should().Be(AdvancedAnalyticsStatus.Succeeded, executed.Error);
            executed.Version.Should().NotBeNull();
            executed.Version!.ModelJson.Should().Contain(TreeAugmentedNaiveBayesClassifierRecall.ModelKind);
            executed.Version.MetricsJson.Should().NotBeNullOrWhiteSpace();

            var sharedService = await AdvancedAnalyticsSharedTrainingRunService.CreateAsync(Db, Permitted,
                TestLog.NoOp, Localizers, new NullServiceChangeBus(), TestLog.NoOp);

            var sharedTools = new AdvancedAnalyticsTrainingRunTools(sharedService);

            var status = await sharedTools.GetAdvancedAnalyticsTrainingRunStatusAsync(submission.RunId);
            status.Status.Should().Be(AdvancedAnalyticsStatus.Succeeded);
            status.Finished.Should().BeTrue();
            status.TrainedModelVersionId.Should().Be(executed.Version.Id);

            var result = await sharedTools.GetAdvancedAnalyticsTrainingRunResultAsync(submission.RunId);
            result.Activated.Should().BeFalse();
            result.TrainedModelId.Should().Be(executed.Model!.Id);
            result.TrainedModelVersionId.Should().Be(executed.Version.Id);

            var evidence =
                AdvancedAnalyticsEvidenceJson
                    .Deserialise<AdvancedAnalyticsEvidence<TreeAugmentedNaiveBayesEvidenceDetails>>(
                        executed.Version.MetricsJson);
            evidence.Should().NotBeNull();
            evidence!.Kind.Should().Be(TreeAugmentedNaiveBayesClassifierRecall.ModelKind);
            evidence.Variables.Should().Equal(variableNames);
            evidence.Details.TestMetrics.Should().NotBeNull();
            evidence.Details.TestMetrics!.RocAuc.Should().NotBeNull();
            evidence.Details.TestMetrics.RocAuc!.Value.Should().BeGreaterThan(0.9);
            evidence.Details.Structure.Should().NotBeNull();
            evidence.Details.Structure.Rules.Should().HaveCount(2);

            var recall = TreeAugmentedNaiveBayesClassifierRecall.FromSnapshot(executed.Version.ModelJson);
            var positiveProbability = recall.Predict([8d, 4d])[0];
            var negativeProbability = recall.Predict([-8d, -4d])[0];

            positiveProbability.Should().BeGreaterThan(0.5);
            negativeProbability.Should().BeLessThan(0.5);
        }

        [Fact]
        [Trait("Covers", "AdvancedAnalyticsTrainingRunTools.CancelAdvancedAnalyticsTrainingRunAsync")]
        public async Task CancelViaTheSharedToolCancelsAPendingTreeAugmentedNaiveBayesClassifierRunAsync()
        {
            var instance = await NewInstanceAsync(TenantA);
            var (inputs, labels) = SeparatedGaussianBlobs(50, 555);

            var service = await AdvancedAnalyticsTreeAugmentedNaiveBayesClassifierTrainingService.CreateAsync(Db,
                Permitted, TestLog.NoOp, Localizers, new NullServiceChangeBus(), TestLog.NoOp);

            var tools = new TreeAugmentedNaiveBayesClassifierTrainingRunTools(service);

            var submission = await tools.SubmitTreeAugmentedNaiveBayesClassifierTrainingAsync(instance.Id,
                UniqueName("TreeAugmentedNaiveBayesCancel"), variableNames, processingTypeIds, inputs, labels);

            var sharedService = await AdvancedAnalyticsSharedTrainingRunService.CreateAsync(Db, Permitted,
                TestLog.NoOp, Localizers, new NullServiceChangeBus(), TestLog.NoOp);

            var sharedTools = new AdvancedAnalyticsTrainingRunTools(sharedService);

            var cancelled = await sharedTools.CancelAdvancedAnalyticsTrainingRunAsync(submission.RunId);

            cancelled.Status.Should().Be(AdvancedAnalyticsStatus.Cancelled);
            cancelled.Finished.Should().BeTrue();

            var cancelledResult = await sharedTools.GetAdvancedAnalyticsTrainingRunResultAsync(submission.RunId);
            cancelledResult.TrainedModelVersionId.Should().BeNull();
            cancelledResult.Evidence.Should().BeNull();
        }
    }
}