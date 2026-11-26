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
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Engine.Helpers;
using LinqToDB;
using Newtonsoft.Json;

namespace Jube.Test.Infrastructure.ModelScaffolding
{
    public sealed class TrainedExhaustiveInstance : IAsyncDisposable
    {
        private static readonly TimeSpan patience = TimeSpan.FromSeconds(60);
        private static readonly JsonSerializationHelper helper = new();

        private readonly List<int> categoricalFieldIds = [];
        private readonly int instanceId;

        private TrainedExhaustiveInstance(int instanceId, Guid guid)
        {
            this.instanceId = instanceId;
            Guid = guid;
        }

        public Guid Guid { get; }

        public static async Task<TrainedExhaustiveInstance> CreateAsync(ModelScaffoldFixture fixture,
            TrainedExhaustiveOptions options)
        {
            var scaffold = fixture.Shared;

            await using var dbContext =
                DataConnectionDbContext.GetResilientDbContextDataConnection(ModelScaffold.ConnectionString,
                    TestLog.NoOp);

            var instance = await new ExhaustiveSearchInstanceRepository(dbContext, scaffold.UserName).InsertAsync(
                new ExhaustiveSearchInstance
                {
                    Name = options.Name,
                    Guid = Guid.NewGuid(),
                    EntityAnalysisModelId = scaffold.ModelId,
                    Active = 0,
                    Locked = 0,
                    Deleted = 0,
                    StatusId = 0
                });

            var result = new TrainedExhaustiveInstance(instance.Id, instance.Guid);

            var trialId = await dbContext.InsertWithInt32IdentityAsync(new ExhaustiveSearchInstanceTrialInstance
            {
                ExhaustiveSearchInstanceId = instance.Id,
                CreatedDate = DateTime.UtcNow
            });

            var calibration = options.Calibration;

            await dbContext.InsertWithInt32IdentityAsync(new ExhaustiveSearchInstancePromotedTrialInstance
            {
                ExhaustiveSearchInstanceTrialInstanceId = trialId,
                Json = JsonConvert.SerializeObject(options.Network, helper.TopologyNetworkJsonSerializerSettings),
                Active = 1,
                Score = 0.5,
                CreatedDate = DateTime.UtcNow,
                CalibrationMethodId = calibration?.Method,
                CalibrationInputId = calibration?.Input,
                CalibrationSlope = calibration?.Slope,
                CalibrationIntercept = calibration?.Intercept,
                CalibrationEpsilon = calibration?.Epsilon,
                CalibrationPrior = calibration?.Prior,
                BaseRate = calibration?.BaseRate,
                BaseRateSourceId = calibration?.BaseRateSource
            });

            var fieldIds = new Dictionary<object, int>(ReferenceEqualityComparer.Instance);

            for (var sequence = 0; sequence < options.Variables.Count; sequence++)
            {
                var variable = options.Variables[sequence];
                int? fieldId = null;

                if (variable.CategoricalEncoder != null)
                {
                    if (!fieldIds.TryGetValue(variable.CategoricalEncoder, out var existing))
                    {
                        existing = await dbContext.InsertWithInt32IdentityAsync(
                            new ExhaustiveSearchInstanceCategoricalField
                            {
                                ExhaustiveSearchInstanceId = instance.Id,
                                SourceName = variable.Name,
                                ProcessingTypeId = variable.ProcessingTypeId,
                                VocabularyJson = variable.CategoricalEncoder.ToJson(),
                                CreatedDate = DateTime.UtcNow
                            });
                        fieldIds[variable.CategoricalEncoder] = existing;
                        result.categoricalFieldIds.Add(existing);
                    }

                    fieldId = existing;
                }

                var variableId = await dbContext.InsertWithInt32IdentityAsync(new ExhaustiveSearchInstanceVariable
                {
                    ExhaustiveSearchInstanceId = instance.Id,
                    Name = variable.Name,
                    ProcessingTypeId = variable.ProcessingTypeId,
                    Mean = variable.Mean,
                    StandardDeviation = variable.StandardDeviation,
                    Maximum = 100,
                    Minimum = -100,
                    NormalisationTypeId = variable.NormalisationTypeId,
                    VariableSequence = sequence + 1,
                    CategoricalFieldId = fieldId,
                    CategoricalIndicatorIndex = fieldId.HasValue ? variable.CategoricalIndicatorIndex : null
                });

                await dbContext.InsertWithInt32IdentityAsync(new ExhaustiveSearchInstanceTrialInstanceVariable
                {
                    ExhaustiveSearchInstanceVariableId = variableId,
                    ExhaustiveSearchInstanceTrialInstanceId = trialId,
                    VariableSequence = sequence + 1
                });
            }

            await dbContext.GetTable<ExhaustiveSearchInstance>().Where(w => w.Id == instance.Id)
                .Set(w => w.Active, (byte?)1).UpdateAsync();

            await EntityApprovalSeed.ApproveAsync(dbContext, EntityApprovalKind.ExhaustiveSearchInstance,
                instance.Id);

            await ModelSync.SyncAsync(fixture.Engine, scaffold);
            await WaitUntilLoadedAsync(fixture, result.Guid);

            return result;
        }

        public async ValueTask DisposeAsync()
        {
            await using var dbContext =
                DataConnectionDbContext.GetResilientDbContextDataConnection(ModelScaffold.ConnectionString,
                    TestLog.NoOp);

            await EntityApprovalSeed.RemoveForEntityAsync(dbContext, EntityApprovalKind.ExhaustiveSearchInstance,
                instanceId);
            await dbContext.GetTable<ExhaustiveSearchInstancePromotedTrialInstance>()
                .Where(w => w.ExhaustiveSearchInstanceTrialInstance.ExhaustiveSearchInstanceId == instanceId)
                .DeleteAsync();
            await dbContext.GetTable<ExhaustiveSearchInstanceTrialInstanceVariable>()
                .Where(w => w.ExhaustiveSearchInstanceTrialInstance.ExhaustiveSearchInstanceId == instanceId)
                .DeleteAsync();
            await dbContext.GetTable<ExhaustiveSearchInstanceVariable>()
                .Where(w => w.ExhaustiveSearchInstanceId == instanceId).DeleteAsync();

            foreach (var id in categoricalFieldIds)
            {
                await dbContext.GetTable<ExhaustiveSearchInstanceCategoricalField>().Where(w => w.Id == id)
                    .DeleteAsync();
            }

            await dbContext.GetTable<ExhaustiveSearchInstanceTrialInstance>()
                .Where(w => w.ExhaustiveSearchInstanceId == instanceId).DeleteAsync();
            await dbContext.GetTable<ExhaustiveSearchInstanceVersion>()
                .Where(w => w.ExhaustiveSearchInstanceId == instanceId).DeleteAsync();
            await dbContext.GetTable<ExhaustiveSearchInstance>().Where(w => w.Id == instanceId).DeleteAsync();
        }

        private static async Task WaitUntilLoadedAsync(ModelScaffoldFixture fixture, Guid guid)
        {
            var deadline = DateTime.UtcNow + patience;

            while (DateTime.UtcNow < deadline)
            {
                var model = fixture.Engine.FindActiveModel(fixture.Shared.ModelGuid);

                if (model != null && model.Snapshot.ExhaustiveModels.Any(a => a.Guid == guid))
                {
                    return;
                }

                await Task.Delay(100);
            }

            throw new TimeoutException($"The engine did not load the trained instance {guid} in time.");
        }
    }
}
