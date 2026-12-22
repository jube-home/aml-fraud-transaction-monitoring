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

using System;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Analytics.Datasets;
using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Engine.AdvancedAnalytics.Training;
using Jube.Service.Exceptions.AdvancedAnalytics;
using Jube.Service.Reactivity;
using Jube.Service.Repository.AdvancedAnalyticsTrainingData;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Xunit;

namespace Jube.Test.AdvancedAnalytics.Worker
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class AdvancedAnalyticsPreparedDataTests(DatabaseFixture fx) : AdvancedAnalyticsWorkerTestBase(fx)
    {
        private Task<AdvancedAnalyticsTrainingDataService> DataServiceAsync(string user)
        {
            return AdvancedAnalyticsTrainingDataService.CreateAsync(Db, user, TestLog.NoOp, Localizers,
                new NullServiceChangeBus(), null, TestLog.NoOp);
        }

        private async Task<Guid> PutPlainAsync()
        {
            var data = Dataset();
            var values = data.Inputs.SelectMany((row, i) => row.Append(data.Labels[i])).ToArray();
            var entry = await new AdvancedAnalyticsCacheRepository(Db, TenantA, Permitted,
                    new AdvancedAnalyticsCacheLimits())
                .PutAsync(AdvancedAnalyticsPacking.Pack(values), data.Inputs.Length, data.Names.Length + 1);

            return entry.Guid;
        }

        private async Task<AdvancedAnalyticsStatus> TrainFromAsync(Guid pointer)
        {
            var instanceId = (await NewInstanceAsync(TenantA)).Id;
            var request = TrainingRequest(instanceId, UniqueName("Prepared"));
            request.Inputs = null;
            request.Labels = null;
            request.Input = AdvancedAnalyticsTrainingInput.CachePointer(pointer);
            var submission = await (await TrainingServiceAsync(Permitted)).SubmitTrainingAsync(request);
            var worker = NewWorker();
            await worker.RunPassAsync();
            await worker.WaitForIdleAsync();
            var run = await RunAsync(submission.RunId);
            run.Error.Should().BeNull();

            return run.StatusId;
        }

        [Fact]
        public async Task TheArchiveIsDescribedOverAContextThatCarriesNoConnectionStringAsync()
        {
            var modelId = await NewEntityAnalysisModelAsync(TenantA);
            var connectionString = Environment.GetEnvironmentVariable("JubeTestConnectionString")!;
            await using var resilient = DataConnectionDbContext.GetResilientDbContextDataConnection(
                connectionString, TestLog.NoOp);
            var service = await AdvancedAnalyticsTrainingDataService.CreateAsync(resilient, Permitted, TestLog.NoOp,
                Localizers, new NullServiceChangeBus(), null, TestLog.NoOp, connectionString);

            var call = async () => await service.DescribeArchiveAsync(modelId);

            await call.Should().NotThrowAsync();
        }

        [Fact]
        public async Task SplitThenBootstrappedDataTrainsAndCannotBeReadBackAsync()
        {
            await ResetQueueAsync();
            var service = await DataServiceAsync(Permitted);

            var split = await service.SplitAsync(await PutPlainAsync());
            var bootstrapped = await service.BootstrapAsync(split.CachePointer, 1200);
            var screen = await service.ScreenAsync(bootstrapped.CachePointer);

            split.ValidationRows.Should().BeGreaterThan(0);
            bootstrapped.TestRows.Should().Be(split.TestRows);
            bootstrapped.PopulationRate.Should().Be(split.PopulationRate);
            screen.Rows.Should().Be(bootstrapped.Rows);
            (await TrainFromAsync(bootstrapped.CachePointer)).Should().Be(AdvancedAnalyticsStatus.Succeeded);

            var entry = await new AdvancedAnalyticsCacheRepository(Db, TenantA, Permitted,
                new AdvancedAnalyticsCacheLimits()).GetAsync(bootstrapped.CachePointer);
            entry!.PackingVersion.Should().Be(AdvancedAnalyticsPacking.MetadataVersion);
        }

        [Fact]
        public async Task RelabellingByAnomalyStoresTheNewClassAsync()
        {
            await ResetQueueAsync();
            var service = await DataServiceAsync(Permitted);

            var labelled = await service.LabelByAnomalyAsync(await PutPlainAsync(), 0.05);

            labelled.PositiveLabels.Should().BeGreaterThan(0).And.BeLessThan(labelled.Rows / 2);
            labelled.Cautions.Should().ContainSingle();
        }

        [Fact]
        public async Task TheStepsRefuseToRunOutOfOrderAsync()
        {
            await ResetQueueAsync();
            var service = await DataServiceAsync(Permitted);
            var plain = await PutPlainAsync();

            await RefusedAsync(() => service.BalanceAsync(plain), "SplitRequired");
            var split = await service.SplitAsync(plain);
            await RefusedAsync(() => service.SplitAsync(split.CachePointer), "AlreadySplit");
            await RefusedAsync(() => service.LabelByAnomalyAsync(split.CachePointer), "LabelBeforeSplit");
            var balanced = await service.BalanceAsync(split.CachePointer);
            await RefusedAsync(() => service.BootstrapAsync(balanced.CachePointer), "AlreadyBalanced");
            await RefusedAsync(() => service.SplitAsync(Guid.NewGuid()), "PreparedDataNotFound");
            return;

            async Task RefusedAsync(Func<Task> step, string code)
            {
                (await step.Should().ThrowAsync<DtoValidationException>()).Which.Result.Errors
                    .Should().Contain(error => error.ErrorCode == code);
            }
        }

        [Fact]
        public async Task AnotherTenantCannotReadThePreparedDataAsync()
        {
            await ResetQueueAsync();
            var pointer = await PutPlainAsync();
            var service = await DataServiceAsync(OtherTenant);

            (await FluentActions.Awaiting(() => service.ScreenAsync(pointer)).Should()
                    .ThrowAsync<DtoValidationException>()).Which.Result.Errors
                .Should().Contain(error => error.ErrorCode == "PreparedDataNotFound");
        }
    }
}