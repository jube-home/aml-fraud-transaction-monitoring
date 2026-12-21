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
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Poco;
using Jube.Dto.Options;
using Jube.Dto.Repository.Preservation;
using Jube.Dto.Repository.PreservationSnapshot;
using Jube.Preservation.Models;
using Jube.Service.Charts;
using Jube.Service.Exceptions.Repository.Preservation;
using Jube.Service.Repository.Preservation;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using MessagePack;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Jube.Test.Preservation
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed partial class PreservationExportOptionsTests(DatabaseFixture fx)
    {
        private static readonly Type[] trainingDetailTypes =
        [
            typeof(ExhaustiveSearchInstanceData), typeof(ExhaustiveSearchInstancePromotedTrialInstancePredictedActual),
            typeof(ExhaustiveSearchInstancePromotedTrialInstancePredictedActualVariableValue)
        ];

        private readonly PreservationHarness harness = new(fx);

        private async Task<(PreservationTenant Tenant, int ModelId, Dictionary<Type, List<object>> Seeded)> SeedAsync(
            string label)
        {
            var tenant = await harness.CreateTenantAsync(label);
            var modelId = await harness.CreateModelAsync(tenant, label);
            await using var db = fx.GetDbContext();

            return (tenant, modelId, await ExhaustivePreservationTests.SeedTreeAsync(db, modelId, 0));
        }

        private static async Task<PreservationService> LimitedServiceAsync(Data.Context.DbContext db,
            PreservationTenant tenant, PreservationLimits limits)
        {
            return (await PreservationHarness.BuildServiceAsync(db, tenant.UserName)).WithLimits(limits);
        }

        private static string PageSource(string fileName)
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);

            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "Jube.App", "Vue", "src",
                       "preservation", fileName)))
            {
                directory = directory.Parent;
            }

            return File.ReadAllText(Path.Combine(directory!.FullName, "Jube.App", "Vue", "src", "preservation",
                    fileName))
                .Replace("\r\n", "\n");
        }

        [Fact]
        public void EveryOptionIsOnInEveryDefault()
        {
            foreach (var options in new object[]
                     {
                         new PreservationImportExportOptionsDto(), new ExportOptions(),
                         new PreservationSnapshotRequestDto()
                     })
            {
                options.GetType().GetProperties().Where(w => w.PropertyType == typeof(bool))
                    .Should().OnlyContain(o => (bool)o.GetValue(options)!);
            }

            PreservationLimits.Default.MaximumExportBytes.Should().Be(PreservationLimits.Default.MaximumPackageBytes);
        }

        [Fact]
        public async Task ASnapshotAndTheLivePayloadCarryTheLargeOptionsByDefaultAsync()
        {
            var (tenant, _, seeded) = await SeedAsync("OpSn");

            var body = JObject.Parse(await harness.SnapshotBodyAsync(tenant, new PreservationSnapshotRequestDto()));

            ((bool?)body["Options"]?["ExhaustiveTrainingDetail"]).Should().BeTrue();
            ((bool?)body["Options"]?["DatasetUploadContent"]).Should().BeTrue();
            ((bool?)body["Options"]?["Exhaustive"]).Should().BeTrue();

            var instance = body["Payload"]!["EntityAnalysisModel"]!.Single()["ExhaustiveSearchInstance"]!.Single();
            instance["ExhaustiveSearchInstanceData"]!.Should().NotBeEmpty();
            instance["ExhaustiveSearchInstanceTrialInstance"]!.Should().NotBeEmpty();

            instance["ExhaustiveSearchInstanceTrialInstance"]!
                .SelectMany(s => s["ExhaustiveSearchInstancePromotedTrialInstancePredictedActual"]!).Should()
                .NotBeEmpty();

            seeded[typeof(ExhaustiveSearchInstanceData)].Should().NotBeEmpty();

            await using var db = fx.GetDbContext();

            var live = JObject.Parse(await PreservationHarness.LiveJsonAsync(db, tenant.UserName));
            live.ToString().Should().Contain("\"Independent\"");
        }

        [Fact]
        public async Task AMinimalExportCarriesTrialsAndPromotionsButNoneOfTheThreeTrainingTablesAsync()
        {
            var (tenant, _, seeded) = await SeedAsync("OpMn");

            var wrapper = PreservationHarness.Decrypt(await harness.ExportAsync(tenant,
                PreservationHarness.ExportOptionsFor(true, false)));

            wrapper.Options.Should().NotBeNull();
            wrapper.Options!.Exhaustive.Should().BeTrue();
            wrapper.Options.ExhaustiveTrainingDetail.Should().BeFalse();
            wrapper.Options.DatasetUploadContent.Should().BeFalse();
            wrapper.Options.Keys().Should().Equal("exhaustive");

            var instance = wrapper.Payload!.EntityAnalysisModel!.Single().ExhaustiveSearchInstance.Single();

            instance.ExhaustiveSearchInstanceData.Should().BeEmpty();

            var trials = instance.ExhaustiveSearchInstanceTrialInstance.ToList();
            trials.Should().HaveCount(seeded[typeof(ExhaustiveSearchInstanceTrialInstance)].Count);
            trials.SelectMany(s => s.ExhaustiveSearchInstancePromotedTrialInstancePredictedActual).Should().BeEmpty();

            trials.SelectMany(s => s.ExhaustiveSearchInstancePromotedTrialInstance).Should()
                .HaveCount(seeded[typeof(ExhaustiveSearchInstancePromotedTrialInstance)].Count);

            trials.SelectMany(s => s.ExhaustiveSearchInstancePromotedTrialInstanceRoc).Should()
                .HaveCount(seeded[typeof(ExhaustiveSearchInstancePromotedTrialInstanceRoc)].Count);

            trials.SelectMany(s => s.ExhaustiveSearchInstanceTrialInstanceSensitivity).Should().NotBeEmpty();
            trials.SelectMany(s => s.ExhaustiveSearchInstanceTrialInstanceTopologyTrial).Should().NotBeEmpty();
        }

        [Fact]
        public async Task TheTrainingDetailOptionAddsExactlyThoseThreeTablesAndIsRecordedAsync()
        {
            var (tenant, _, seeded) = await SeedAsync("OpDt");

            var wrapper = PreservationHarness.Decrypt(await harness.ExportAsync(tenant,
                PreservationHarness.ExportOptionsFor(true, false, trainingDetail: true)));

            wrapper.Options!.ExhaustiveTrainingDetail.Should().BeTrue();

            var instance = wrapper.Payload!.EntityAnalysisModel!.Single().ExhaustiveSearchInstance.Single();

            instance.ExhaustiveSearchInstanceData.Should()
                .HaveCount(seeded[typeof(ExhaustiveSearchInstanceData)].Count);

            var predicted = instance.ExhaustiveSearchInstanceTrialInstance
                .SelectMany(s => s.ExhaustiveSearchInstancePromotedTrialInstancePredictedActual).ToList();

            predicted.Should().HaveCount(
                seeded[typeof(ExhaustiveSearchInstancePromotedTrialInstancePredictedActual)].Count);

            predicted.SelectMany(s => s.ExhaustiveSearchInstancePromotedTrialInstancePredictedActualVariableValue)
                .Should().HaveCount(
                    seeded[typeof(ExhaustiveSearchInstancePromotedTrialInstancePredictedActualVariableValue)].Count);
        }

        [Fact]
        public async Task TheTrainingDetailOptionWithoutExhaustiveCarriesNothingAndIsRecordedOffAsync()
        {
            var (tenant, _, _) = await SeedAsync("OpNx");

            var wrapper = PreservationHarness.Decrypt(await harness.ExportAsync(tenant,
                PreservationHarness.ExportOptionsFor(false, false, trainingDetail: true, uploadContent: true)));

            wrapper.Options!.Exhaustive.Should().BeFalse();
            wrapper.Options.ExhaustiveTrainingDetail.Should().BeFalse();
            wrapper.Options.DatasetUploadContent.Should().BeFalse();
            wrapper.Payload!.EntityAnalysisModel!.Single().ExhaustiveSearchInstance.Should().BeNullOrEmpty();
        }

        [Fact]
        public async Task AMinimalPackageRestoresEverythingButTheThreeTrainingTablesIntoAFreshTenantAsync()
        {
            var (source, sourceModel, _) = await SeedAsync("OpRm");
            var target = await harness.CreateTenantAsync("OpRmT");
            await using var db = fx.GetDbContext();
            var before = await ExhaustivePreservationTests.CollectAsync(db, sourceModel);

            await harness.ImportAsync(target, await harness.ExportAsync(source,
                PreservationHarness.ExportOptionsFor(true, false)));

            var importedModel = await db.EntityAnalysisModel.SingleAsync(w => w.TenantRegistryId == target.Id
                                                                              && (w.Deleted == 0 || w.Deleted == null));

            var after = await ExhaustivePreservationTests.CollectAsync(db, importedModel.Id);

            foreach (var type in ExhaustiveTreeSpec.Types)
            {
                if (trainingDetailTypes.Contains(type))
                {
                    after[type].Should().BeEmpty(type.Name);
                    before[type].Should().NotBeEmpty(type.Name);

                    continue;
                }

                ExhaustivePreservationTests.Signatures(after, type).Should()
                    .Equal(ExhaustivePreservationTests.Signatures(before, type), type.Name);
            }
        }

        [Fact]
        public async Task APackageWithTheDetailRestoresItAndImportingTwiceLeavesExactlyOneLiveCopyAsync()
        {
            var (source, sourceModel, _) = await SeedAsync("OpRf");
            var target = await harness.CreateTenantAsync("OpRfT");
            await using var db = fx.GetDbContext();
            var before = await ExhaustivePreservationTests.CollectAsync(db, sourceModel);

            var bytes = await harness.ExportAsync(source,
                PreservationHarness.ExportOptionsFor(true, false, trainingDetail: true));

            await harness.ImportAsync(target, bytes);
            await harness.ImportAsync(target, bytes);

            var importedModels = await db.EntityAnalysisModel.Where(w => w.TenantRegistryId == target.Id
                                                                         && (w.Deleted == 0 || w.Deleted == null))
                .ToListAsync();

            importedModels.Should().ContainSingle();

            var after = await ExhaustivePreservationTests.CollectAsync(db, importedModels[0].Id);

            foreach (var type in ExhaustiveTreeSpec.Types)
            {
                ExhaustivePreservationTests.Signatures(after, type).Should()
                    .Equal(ExhaustivePreservationTests.Signatures(before, type), type.Name);
            }
        }

        [Fact]
        public async Task ThePromotedTrialsObjectBytesAndCreatedDateRoundTripAsync()
        {
            var (source, sourceModel, seeded) = await SeedAsync("OpOb");
            var target = await harness.CreateTenantAsync("OpObT");
            await using var db = fx.GetDbContext();

            var promoted = (ExhaustiveSearchInstancePromotedTrialInstance)seeded[
                typeof(ExhaustiveSearchInstancePromotedTrialInstance)][0];

            var created = new DateTime(2025, 3, 4, 5, 6, 7, DateTimeKind.Utc);

            await db.ExhaustiveSearchInstancePromotedTrialInstance.Where(w => w.Id == promoted.Id)
                .Set(s => s.Object, [1, 2, 3, 250])
                .Set(s => s.CreatedDate, created)
                .UpdateAsync();

            await harness.ImportAsync(target, await harness.ExportAsync(source,
                PreservationHarness.ExportOptionsFor(true, false)));

            var importedModel = await db.EntityAnalysisModel.SingleAsync(w => w.TenantRegistryId == target.Id
                                                                              && (w.Deleted == 0 || w.Deleted == null));

            var restored = await db.ExhaustiveSearchInstancePromotedTrialInstance
                .Where(w => w.ExhaustiveSearchInstanceTrialInstance.ExhaustiveSearchInstance.EntityAnalysisModelId ==
                    importedModel.Id && w.Object != null).ToListAsync();

            restored.Should().ContainSingle();
            restored[0].Object.Should().Equal(1, 2, 3, 250);
            restored[0].CreatedDate.Should().Be(created);
            sourceModel.Should().BeGreaterThan(0);
        }

        [Fact]
        public async Task TheSummaryListsBothLargeSectionsWithTheirSizesAndTheGuardSettingsAsync()
        {
            var (tenant, _, seeded) = await SeedAsync("OpSm");
            await using var db = fx.GetApplicationDbContext();

            var service = await LimitedServiceAsync(db, tenant, PreservationLimits.Default with
            {
                MaximumExportBytes = 12345
            });

            var summary = await service.SummaryAsync();

            summary.MaximumExportBytes.Should().Be(12345);

            var detail = summary.Sections.Single(s => s.Key == "exhaustiveTrainingDetail");
            detail.Bytes.Should().BeGreaterThan(0);

            detail.Count.Should().Be(seeded[typeof(ExhaustiveSearchInstanceData)].Count +
                                     seeded[typeof(ExhaustiveSearchInstancePromotedTrialInstancePredictedActual)]
                                         .Count);

            detail.Rows.Should().Be(
                seeded[typeof(ExhaustiveSearchInstancePromotedTrialInstancePredictedActualVariableValue)].Count);

            summary.Sections.Single(s => s.Key == "datasetUploadContent").Bytes.Should().Be(0);
            summary.Sections.Should().Contain(c => c.Key == "exhaustive");

            JObject.Parse(await PreservationHarness.LiveJsonAsync(db, tenant.UserName)).ToString().Should()
                .Contain("\"Independent\"");
        }

        [Fact]
        public async Task AnExportThatWouldBeOverTheLimitIsRefusedBeforeBuildingAndNamesTheOptionToSwitchOffAsync()
        {
            var (tenant, _, _) = await SeedAsync("OpG2");
            await using var db = fx.GetApplicationDbContext();

            var service = await LimitedServiceAsync(db, tenant, PreservationLimits.Default with
            {
                MaximumExportBytes = 100
            });

            await using var before = fx.GetDbContext();
            var count = await before.Export.CountAsync(w => w.TenantRegistryId == tenant.Id);

            var exception = await Assert.ThrowsAsync<ExportRefusedPreservationException>(() =>
                PreservationHarness.ExportStoredAsync(service,
                    PreservationHarness.ExportOptionsFor(true, false, trainingDetail: true)));

            exception.Reason.Should().Be(PreservationExportRefusal.PackageTooLarge);
            exception.OptionKey.Should().Be("exhaustiveTrainingDetail");
            exception.Message.Should().Contain("Exhaustive training detail").And.Contain("PreservationExportMaxBytes");

            (await before.Export.CountAsync(w => w.TenantRegistryId == tenant.Id)).Should().Be(count);
        }

        [Fact]
        public async Task
            APackageOverTheLimitAfterBuildingIsRefusedWithoutStoringItAndTheSameExportUnderTheLimitSucceedsAsync()
        {
            var (tenant, _, _) = await SeedAsync("OpG3");
            await using var db = fx.GetApplicationDbContext();

            var tight = await LimitedServiceAsync(db, tenant, PreservationLimits.Default with
            {
                MaximumExportBytes = 200
            });

            var exception = await Assert.ThrowsAsync<ExportRefusedPreservationException>(() =>
                PreservationHarness.ExportStoredAsync(tight, PreservationHarness.ExportOptionsFor(true, false)));

            exception.Reason.Should().Be(PreservationExportRefusal.PackageTooLarge);
            exception.OptionKey.Should().Be("exhaustive");
            exception.Message.Should().Contain("Exhaustive");

            await using var check = fx.GetDbContext();

            (await check.Export.CountAsync(w => w.TenantRegistryId == tenant.Id && w.EncryptedBytes != null))
                .Should().Be(0);

            var roomy = await LimitedServiceAsync(db, tenant, PreservationLimits.Default);
            (await PreservationHarness.ExportStoredAsync(roomy, PreservationHarness.ExportOptionsFor(true, false))).EncryptedBytes.Should()
                .NotBeEmpty();
        }

        [Fact]
        public async Task AFailureLateInTheImportLeavesTheTenantsExhaustiveInstanceExactlyAsItWasAsync()
        {
            var (source, _, _) = await SeedAsync("OpFl");
            var targetModelSource = await harness.CreateTenantAsync("OpFlT");
            var targetModel = await harness.CreateModelAsync(targetModelSource, "OpFlT");
            await using var db = fx.GetDbContext();
            var targetSeed = await ExhaustivePreservationTests.SeedTreeAsync(db, targetModel, 20000);
            var targetBefore = await ExhaustivePreservationTests.CollectAsync(db, targetModel);
            var sourceModel = await db.EntityAnalysisModel.Where(w => w.TenantRegistryId == source.Id)
                .Select(s => s.Id).FirstAsync();

            await AdvancedAnalyticsSeed.SeedAsync(db, source.Id, sourceModel, "OpFl");

            var wrapper = PreservationHarness.Decrypt(await harness.ExportAsync(source,
                PreservationHarness.ExportOptionsFor(true, trainingDetail: true)));

            wrapper.Payload!.AdvancedAnalytics!.Instances!.First().Name = new string('n', 5000);

            await Assert.ThrowsAsync<InvalidPreservationFileException>(() =>
                harness.ImportAsync(targetModelSource, PreservationHarness.Encrypt(wrapper)));

            var targetAfter = await ExhaustivePreservationTests.CollectAsync(db, targetModel);

            foreach (var type in ExhaustiveTreeSpec.Types)
            {
                ExhaustivePreservationTests.Signatures(targetAfter, type).Should()
                    .Equal(ExhaustivePreservationTests.Signatures(targetBefore, type), type.Name);
            }

            targetSeed[typeof(ExhaustiveSearchInstance)].Should().NotBeEmpty();
        }

        [Fact]
        public async Task ThePreviewOfAPackageSaysWhatItWasMadeWithAndAnOlderPackageSaysItDoesNotKnowAsync()
        {
            var (tenant, _, _) = await SeedAsync("OpPv");
            var target = await harness.CreateTenantAsync("OpPvT");

            var minimal = await harness.PreviewAsync(target, await harness.ExportAsync(tenant,
                PreservationHarness.ExportOptionsFor(true, false)));

            minimal.OptionsRecorded.Should().BeTrue();
            minimal.Options.Should().Contain("exhaustive").And.NotContain("exhaustiveTrainingDetail")
                .And.NotContain("datasetUploadContent");

            var full = await harness.PreviewAsync(target, await harness.ExportAsync(tenant,
                PreservationHarness.ExportOptionsFor(true, false, trainingDetail: true, uploadContent: true)));

            full.Options.Should().Contain(["exhaustive", "exhaustiveTrainingDetail", "datasetUploadContent"]);

            var wrapper = PreservationHarness.Decrypt(await harness.ExportAsync(tenant,
                PreservationHarness.ExportOptionsFor(true, false)));

            var legacy = new LegacyWrapper
                { Version = wrapper.Version, Guid = wrapper.Guid, Payload = wrapper.Payload };

            var older = await harness.PreviewAsync(target, new Jube.Cryptography.JempAesEncryption(
                PreservationHarness.Password).Encrypt(MessagePackSerializer.Serialize(legacy,
                PreservationHarness.Lz4)));

            older.OptionsRecorded.Should().BeFalse();
            older.Options.Should().BeEmpty();
        }

        [Fact]
        public async Task APackageMadeBeforeTheOptionsWereRecordedStillImportsAsync()
        {
            var (source, _, _) = await SeedAsync("OpLg");
            var target = await harness.CreateTenantAsync("OpLgT");

            var wrapper = PreservationHarness.Decrypt(await harness.ExportAsync(source,
                PreservationHarness.ExportOptionsFor(true, false)));

            var legacy = new LegacyWrapper
                { Version = wrapper.Version, Guid = wrapper.Guid, Payload = wrapper.Payload };

            await harness.ImportAsync(target, new Jube.Cryptography.JempAesEncryption(PreservationHarness.Password)
                .Encrypt(MessagePackSerializer.Serialize(legacy, PreservationHarness.Lz4)));

            await using var db = fx.GetDbContext();

            (await db.ExhaustiveSearchInstance.CountAsync(w =>
                    w.EntityAnalysisModel.TenantRegistryId == target.Id && (w.Deleted == 0 || w.Deleted == null)))
                .Should().Be(1);
        }

        [Fact]
        public void TheExhaustiveChartsSayTheDetailMayNotHaveBeenCarriedWhenTheyHaveNothingToDraw()
        {
            ExhaustiveChartRenderer.DetailNotCarriedMessage.Should().StartWith(ExhaustiveChartRenderer.EmptyMessage)
                .And.Contain("may not be carried");

            ExhaustiveChartRenderer.Empty("Calibration", "x", "y").Should().Contain("may not be carried");
        }

        private async Task<(PreservationTenant Tenant, int DatasetId)> SeedDatasetAsync(string label)
        {
            var tenant = await harness.CreateTenantAsync(label);
            await using var db = fx.GetDbContext();

            var dataset = await new Jube.Data.Repository.ExhaustiveInstanceDatasetRepository(db, tenant.Id).InsertAsync(
                new ExhaustiveInstanceCsv
                {
                    Name = $"{DatabaseFixture.Prefix}Dr{Guid.NewGuid():N}"[..40], ColumnsJson = "[]", StatusId = 1,
                    RowCount = 3, SizeBytes = 99
                });

            await db.ExhaustiveInstanceCsvRow.Value(v => v.DatasetId, dataset.Id)
                .Value(v => v.EntityAnalysisModelInstanceEntryGuid, Guid.NewGuid()).Value(v => v.Json, "{}")
                .InsertAsync();

            return (tenant, dataset.Id);
        }

        [Fact]
        public async Task TheDatasetRowsSwitchedOffTheRecordTravelsAndTheReplacedDatasetHasNoRowsAsync()
        {
            var (source, _) = await SeedDatasetAsync("OpDr");
            var target = await harness.CreateTenantAsync("OpDrT");
            await using var db = fx.GetDbContext();

            var oldDataset = await new Jube.Data.Repository.ExhaustiveInstanceDatasetRepository(db, target.Id)
                .InsertAsync(new ExhaustiveInstanceCsv
                {
                    Name = $"{DatabaseFixture.Prefix}DrOld{Guid.NewGuid():N}"[..40], ColumnsJson = "[]", StatusId = 1,
                    RowCount = 1
                });

            await db.ExhaustiveInstanceCsvRow.Value(v => v.DatasetId, oldDataset.Id)
                .Value(v => v.EntityAnalysisModelInstanceEntryGuid, Guid.NewGuid()).Value(v => v.Json, "{}")
                .InsertAsync();

            var minimal = PreservationHarness.Decrypt(await harness.ExportAsync(source,
                PreservationHarness.ExportOptionsFor(true, false)));

            minimal.Options!.ExhaustiveDatasetRows.Should().BeFalse();
            minimal.Payload!.ExhaustiveInstanceCsv!.Should().ContainSingle();
            minimal.Payload.ExhaustiveInstanceCsv!.Single().Dataset!.RowCount.Should().Be(3);
            minimal.Payload.ExhaustiveInstanceCsv!.Single().Rows.Should().BeNullOrEmpty();

            var full = PreservationHarness.Decrypt(await harness.ExportAsync(source,
                PreservationHarness.ExportOptionsFor(true, false, datasetRows: true)));

            full.Options!.ExhaustiveDatasetRows.Should().BeTrue();
            full.Payload!.ExhaustiveInstanceCsv!.Single().Rows.Should().HaveCount(1);

            await harness.ImportAsync(target, await harness.ExportAsync(source,
                PreservationHarness.ExportOptionsFor(true, false)));

            var live = await db.ExhaustiveInstanceCsv
                .Where(w => w.TenantRegistryId == target.Id && (w.Deleted == 0 || w.Deleted == null)).ToListAsync();

            live.Should().ContainSingle();
            live[0].RowCount.Should().Be(3);
            (await db.ExhaustiveInstanceCsvRow.CountAsync(w => w.DatasetId == live[0].Id)).Should().Be(0);

            (await db.ExhaustiveInstanceCsv.SingleAsync(w => w.Id == oldDataset.Id)).Deleted.Should().Be(1);
        }

        [Fact]
        public async Task TheDatasetRowsOptionRestoresTheRowsAndTheSummaryListsItAsync()
        {
            var (source, _) = await SeedDatasetAsync("OpDq");
            var target = await harness.CreateTenantAsync("OpDqT");

            await harness.ImportAsync(target, await harness.ExportAsync(source,
                PreservationHarness.ExportOptionsFor(true, false, datasetRows: true)));

            await using var db = fx.GetDbContext();

            var live = await db.ExhaustiveInstanceCsv
                .SingleAsync(w => w.TenantRegistryId == target.Id && (w.Deleted == 0 || w.Deleted == null));

            (await db.ExhaustiveInstanceCsvRow.CountAsync(w => w.DatasetId == live.Id)).Should().Be(1);

            await using var app = fx.GetApplicationDbContext();
            var summary = await (await PreservationHarness.BuildServiceAsync(app, source.UserName)).SummaryAsync();
            var section = summary.Sections.Single(s => s.Key == "exhaustiveDatasetRows");
            section.Count.Should().Be(1);
            section.Rows.Should().Be(3);
            section.Bytes.Should().Be(99);
        }

        [Fact]
        public async Task ARestoredDatasetWithoutRowsSaysSoAndTrainingIsToldToUploadAgainAsync()
        {
            var (source, _) = await SeedDatasetAsync("OpDs");
            var target = await harness.CreateTenantAsync("OpDsT");

            await harness.ImportAsync(target, await harness.ExportAsync(source,
                PreservationHarness.ExportOptionsFor(true, false)));

            await using var db = fx.GetDbContext();

            var live = await db.ExhaustiveInstanceCsv
                .SingleAsync(w => w.TenantRegistryId == target.Id && (w.Deleted == 0 || w.Deleted == null));

            (await Jube.Engine.Exhaustive.Storage.DatasetTrainingPlan.RowsNotCarriedAsync(db, target.Id, live.Id, null))
                .Should().BeTrue();

            var strings = new Microsoft.Extensions.Localization.ResourceManagerStringLocalizerFactory(
                    Microsoft.Extensions.Options.Options.Create(
                        new Microsoft.Extensions.Localization.LocalizationOptions()),
                    Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance)
                .Create(typeof(Resources.ExhaustiveInstanceDatasetResources));

            strings[Resources.ExhaustiveInstanceDatasetResources.RowsNotCarried].Value.Should()
                .Contain("rows of this dataset were not carried");
        }

        [Fact]
        public void EveryExportDefaultOnTheServerEqualsWhatThePagePreSelects()
        {
            var state = PageSource("state.ts");

            var body = state[state.IndexOf("export function defaultOptions()", StringComparison.Ordinal)..];
            body = body[..body.IndexOf("\n}\n", StringComparison.Ordinal)];

            var page = OptionFlagPattern().Matches(body)
                .ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value == "true");

            var dto = new PreservationImportExportOptionsDto();
            var snapshot = new PreservationSnapshotRequestDto();
            var library = new ExportOptions();

            foreach (var (name, value) in page)
            {
                var property = char.ToUpperInvariant(name[0]) + name[1..];

                typeof(PreservationImportExportOptionsDto).GetProperty(property)!.GetValue(dto).Should()
                    .Be(value, property);
                typeof(ExportOptions).GetProperty(property)!.GetValue(library).Should().Be(value, property);

                if (typeof(PreservationSnapshotRequestDto).GetProperty(property) is { } onSnapshot)
                {
                    onSnapshot.GetValue(snapshot).Should().Be(value, property);
                }
            }

            page.Values.Should().OnlyContain(o => o);

            page.Keys.Should().Contain([
                "lists", "dictionaries", "visualisations", "roles", "advancedAnalytics",
                "exhaustive", "exhaustiveTrainingDetail", "exhaustiveDatasetRows", "datasetUploadContent"
            ]);
        }

        [Fact]
        public void TheSnapshotThePageAsksForEqualsTheServersOwnDefaults()
        {
            var state = PageSource("state.ts");
            var start = state.IndexOf("export function defaultSnapshotRequest(", StringComparison.Ordinal);
            start.Should().BeGreaterThan(-1, "the page must build the whole snapshot request itself");
            var body = state[start..];
            body = body[..body.IndexOf("\n}\n", StringComparison.Ordinal)];

            var page = OptionFlagPattern().Matches(body)
                .ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value == "true");

            var server = new PreservationSnapshotRequestDto();

            var switches = typeof(PreservationSnapshotRequestDto).GetProperties()
                .Where(w => w.PropertyType == typeof(bool)).ToList();

            page.Keys.Select(s => char.ToUpperInvariant(s[0]) + s[1..]).Should()
                .BeEquivalentTo(switches.Select(s => s.Name));

            foreach (var property in switches)
            {
                page[char.ToLowerInvariant(property.Name[0]) + property.Name[1..]].Should()
                    .Be((bool)property.GetValue(server)!, property.Name);
            }

            var source = SnapshotSourcePattern().Match(body);
            source.Success.Should().BeTrue();

            Regex
                .Match(PageSource("types.ts"), $@"\b{source.Groups[1].Value}: (\d+)")
                .Groups[1].Value.Should().Be(((byte)server.SnapshotSourceId).ToString());

            server.SnapshotSourceId.Should().Be(PreservationSnapshotSource.PreservationPage);
        }

        [Theory]
        [InlineData("advancedAnalytics")]
        [InlineData("exhaustive")]
        public async Task ImportingAPackageThatCarriesNoAnalyticsOrExhaustiveRemovesTheTenantsAsync(string family)
        {
            var (tenant, modelId, _) = await SeedAsync("OpNoF");
            await using var db = fx.GetDbContext();
            await AdvancedAnalyticsSeed.SeedAsync(db, tenant.Id, modelId, "OpNoF");

            await harness.ImportAsync(tenant, await harness.ExportAsync(tenant,
                PreservationHarness.ExportOptionsFor(family != "exhaustive", family != "advancedAnalytics",
                    roles: true)));

            var analytics = await db.AskJoobyAnalyticsInstance.CountAsync(w =>
                w.TenantRegistryId == tenant.Id && w.Deleted == 0);

            var modelIds = await db.EntityAnalysisModel
                .Where(w => w.TenantRegistryId == tenant.Id && (w.Deleted ?? 0) == 0)
                .Select(s => (int?)s.Id).ToListAsync();

            var exhaustive = await db.ExhaustiveSearchInstance.CountAsync(w =>
                modelIds.Contains(w.EntityAnalysisModelId) && (w.Deleted ?? 0) == 0);

            var oldExhaustive = await db.ExhaustiveSearchInstance.CountAsync(w =>
                w.EntityAnalysisModelId == modelId && (w.Deleted ?? 0) == 0);

            oldExhaustive.Should().Be(0);

            if (family == "advancedAnalytics")
            {
                analytics.Should().Be(0);
                exhaustive.Should().BeGreaterThan(0);
            }
            else
            {
                analytics.Should().BeGreaterThan(0);
                exhaustive.Should().Be(0);
            }
        }

        [Fact]
        public async Task
            InstancesQueuedOrStillTrainingAreWarnedOfOnExportSummaryPreviewAndImportAndTheStatesAreRecordedAsync()
        {
            var (source, sourceModel, seeded) = await SeedAsync("OpIf");
            var target = await harness.CreateTenantAsync("OpIfT");
            await using var db = fx.GetDbContext();

            var instance = (ExhaustiveSearchInstance)seeded[typeof(ExhaustiveSearchInstance)][0];

            await db.ExhaustiveSearchInstance.Where(w => w.Id == instance.Id).Set(s => s.StatusId, (byte)7)
                .Set(s => s.Name, "TrainingNow").UpdateAsync();

            await using var app = fx.GetApplicationDbContext();
            var service = await PreservationHarness.BuildServiceAsync(app, source.UserName);

            (await service.SummaryAsync()).Warnings.Should().ContainSingle(c => c.Code == "InstancesNotFinished"
                && c.Message.Contains("TrainingNow"));

            var export = await PreservationHarness.ExportStoredAsync(service, PreservationHarness.ExportOptionsFor(true, false));

            export.Warnings.Should().ContainSingle(c => c.Message.Contains("TrainingNow"));

            var wrapper = PreservationHarness.Decrypt(export.EncryptedBytes);
            wrapper.TrainingInstances.Should().ContainSingle(c => c.Name == "TrainingNow" && c.StatusId == 7);

            var preview = await harness.PreviewAsync(target, export.EncryptedBytes);

            preview.Warnings.Should().ContainSingle(c => c.Code == "InstancesInterrupted"
                                                         && c.Message.Contains("will not continue by themselves"));

            var result = await harness.ImportAsync(target, export.EncryptedBytes);

            result.Warnings.Should().ContainSingle(c => c.Code == "InstancesInterrupted");

            var restored = await db.ExhaustiveSearchInstance.SingleAsync(w =>
                w.EntityAnalysisModel.TenantRegistryId == target.Id && (w.Deleted == 0 || w.Deleted == null));

            restored.StatusId.Should().Be(7);

            await db.ExhaustiveSearchInstance.Where(w => w.Id == instance.Id).Set(s => s.StatusId, (byte)0)
                .UpdateAsync();

            var queued = await harness.PreviewAsync(target, await harness.ExportAsync(source,
                PreservationHarness.ExportOptionsFor(true, false)));

            queued.Warnings.Should().ContainSingle(c => c.Code == "InstancesQueued"
                                                        && c.Message.Contains("will start training"));

            await db.ExhaustiveSearchInstance.Where(w => w.Id == instance.Id).Set(s => s.StatusId, (byte)16)
                .UpdateAsync();

            (await service.SummaryAsync()).Warnings.Should().BeEmpty();
            sourceModel.Should().BeGreaterThan(0);
        }

        [Fact]
        public async Task TheBeforeImportSafetySnapshotCoversEveryOptionWhateverThePackageCarriesAsync()
        {
            var (source, _, _) = await SeedAsync("OpBs");
            var target = await harness.CreateTenantAsync("OpBsT");

            await harness.ImportAsync(target, await harness.ExportAsync(source,
                PreservationHarness.ExportOptionsFor(false, false)));

            await using var db = fx.GetDbContext();

            var body = JObject.Parse((await db.PreservationSnapshot
                .Where(w => w.TenantRegistryId == target.Id &&
                            w.SnapshotSourceId == Jube.Preservation.Preservation.BeforeImportSource)
                .OrderByDescending(o => o.Id).FirstAsync()).Json);

            foreach (var flag in new[]
                     {
                         "Exhaustive", "Lists", "Dictionaries", "Visualisations", "Roles", "AdvancedAnalytics",
                         "ExhaustiveTrainingDetail", "ExhaustiveDatasetRows", "DatasetUploadContent"
                     })
            {
                ((bool?)body["Options"]![flag]).Should().BeTrue(flag);
            }
        }

        [Fact]
        public async Task
            ImportBehaviourForANotCarriedFamilyIsPinnedAsItIsToday_DatasetsCarriedEmptyNotCarriedAndOldPackageAreAllReplacedAsync()
        {
            var source = await harness.CreateTenantAsync("OpFmS");
            var carriedEmpty = await harness.CreateTenantAsync("OpFmE");
            var notCarried = await harness.CreateTenantAsync("OpFmN");
            var old = await harness.CreateTenantAsync("OpFmO");
            await using var db = fx.GetDbContext();

            var heldEmpty = await HoldDatasetAsync(carriedEmpty);
            var heldNot = await HoldDatasetAsync(notCarried);
            var heldOld = await HoldDatasetAsync(old);

            await harness.ImportAsync(carriedEmpty, await harness.ExportAsync(source,
                PreservationHarness.ExportOptionsFor(true, false)));

            var minimal = await harness.ExportAsync(source, PreservationHarness.ExportOptionsFor(false, false));

            await harness.ImportAsync(notCarried, minimal);

            var wrapper = PreservationHarness.Decrypt(await harness.ExportAsync(source,
                PreservationHarness.ExportOptionsFor(false, false)));

            await harness.ImportAsync(old, new Jube.Cryptography.JempAesEncryption(PreservationHarness.Password)
                .Encrypt(MessagePackSerializer.Serialize(
                    new LegacyWrapper { Version = wrapper.Version, Guid = wrapper.Guid, Payload = wrapper.Payload },
                    PreservationHarness.Lz4)));

            (await db.ExhaustiveInstanceCsv.SingleAsync(w => w.Id == heldEmpty)).Deleted.Should().Be(1);
            (await db.ExhaustiveInstanceCsv.SingleAsync(w => w.Id == heldNot)).Deleted.Should().Be(1);
            (await db.ExhaustiveInstanceCsv.SingleAsync(w => w.Id == heldOld)).Deleted.Should().Be(1);

            return;

            async Task<int> HoldDatasetAsync(PreservationTenant tenant)
            {
                // ReSharper disable once AccessToDisposedClosure
                return (await new Jube.Data.Repository.ExhaustiveInstanceDatasetRepository(db, tenant.Id).InsertAsync(
                    new ExhaustiveInstanceCsv
                    {
                        Name = $"{DatabaseFixture.Prefix}Fm{Guid.NewGuid():N}"[..40], ColumnsJson = "[]",
                        StatusId = 1, RowCount = 1
                    })).Id;
            }
        }

        [GeneratedRegex(@"(\w+): (true|false)")]
        private static partial Regex OptionFlagPattern();

        [GeneratedRegex(@"snapshotSourceId: snapshotSource\.(\w+)")]
        private static partial Regex SnapshotSourcePattern();

        [MessagePackObject]
        public sealed class LegacyWrapper
        {
            [Key(0)] public int Version { get; set; }
            [Key(2)] public Guid Guid { get; set; }
            [Key(3)] public Payload? Payload { get; set; }
        }
    }
}