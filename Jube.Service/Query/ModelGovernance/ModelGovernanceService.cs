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

using Jube.Service.Agent.Models;
using System.ComponentModel;
using FluentValidation.Results;
using Jube.Data.Context;
using Jube.Data.Query.GetModelGovernanceInventoryQuery;
using Jube.Data.Query.GetModelGovernanceSubjectQuery;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Dto.Query.ModelGovernance;
using Jube.Resources;
using Jube.Service.Exceptions.Query.ModelGovernance;
using Jube.Service.Observability;
using Jube.Service.Query.ModelGovernance.Models;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using Jube.Validations.Query.ModelGovernance;
using LinqToDB;
using LinqToDB.Async;
using log4net;
using Microsoft.Extensions.Localization;
using Jube.Data.Query.GetCurrentModelGovernanceRecordsQuery;

namespace Jube.Service.Query.ModelGovernance
{
    public sealed class ModelGovernanceService
    {
        public const int ModelPermission = 6;
        public const int DueSoonDays = 30;

        private static readonly int[] permissions = [ModelPermission];

        private readonly DbContext dbContext;
        private readonly string userName;
        private readonly int tenantRegistryId;
        private readonly PermissionValidation permissionValidation;
        private readonly ILog log;
        private readonly ILog auditLog;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;

        private ModelGovernanceService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, ILog log, ILog auditLog, IServiceChangeBus serviceChangeBus,
            IStringLocalizer strings)
        {
            this.dbContext = dbContext;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
            this.strings = strings;
        }

        public static IReadOnlyList<int> RequiredPermissions => permissions;

        public static Task<ModelGovernanceService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<ModelGovernanceService> CreateAsync(DbContext dbContext, string? userName,
            ILog log, IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            ILog auditLog, CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(ModelGovernanceResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                throw new NotAuthenticatedException(strings[ModelGovernanceResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                throw new NotAuthenticatedException(strings[ModelGovernanceResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new ModelGovernanceService(dbContext, userName, resolvedTenantRegistryId.Value,
                permissionValidation, log, auditLog, serviceChangeBus, strings);
        }

        public static ModelReviewStatus ReviewStatus(bool recorded, DateTime? nextReview, DateTime now)
        {
            if (!recorded)
            {
                return ModelReviewStatus.NotRecorded;
            }

            if (nextReview is null)
            {
                return ModelReviewStatus.Current;
            }

            if (nextReview.Value < now)
            {
                return ModelReviewStatus.Overdue;
            }

            return nextReview.Value < now.AddDays(DueSoonDays) ? ModelReviewStatus.DueSoon : ModelReviewStatus.Current;
        }

        [Description("Lists every model of the caller's tenant (entity analysis models and Exhaustive " +
                     "adaptations) with where its governance statement stands: whether one is recorded, the " +
                     "accountable person, the risk tier and whether its review is current, due within 30 days " +
                     "or overdue. Use it to find models with no governance statement.")]
        [ServiceOperation("ModelGovernanceList", OperationKind.Read, Idempotent = true)]
        public async Task<List<ModelGovernanceInventoryRowDto>> InventoryAsync(CancellationToken token = default)
        {
            using var op = OperationScope.Start("ModelGovernance", "Inventory", userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            try
            {
                EnsurePermitted();

                var models = await new GetModelGovernanceInventoryQuery(dbContext)
                    .ExecuteAsync(tenantRegistryId, token).ConfigureAwait(false);
                var records = (await new GetCurrentModelGovernanceRecordsQuery(dbContext, tenantRegistryId)
                    .ExecuteAsync(token).ConfigureAwait(false))
                    .ToDictionary(r => (r.KindId, r.ModelGuid));
                var now = DateTime.UtcNow;

                op.Rows(models.Count);

                return models.Select(m =>
                {
                    records.TryGetValue((m.KindId, m.ModelGuid), out var record);

                    return new ModelGovernanceInventoryRowDto
                    {
                        KindId = m.KindId, ModelGuid = m.ModelGuid, Name = m.Name ?? string.Empty,
                        Recorded = record is not null, OwnerUser = record?.OwnerUser, RiskTierId = record?.RiskTierId,
                        NextReviewDate = record?.NextReviewDate is null
                            ? null
                            : DateTime.SpecifyKind(record.NextReviewDate.Value, DateTimeKind.Utc),
                        ReviewStatusId = (int)ReviewStatus(record is not null, record?.NextReviewDate, now)
                    };
                }).ToList();
            }
            catch (Exception ex)
            {
                op.Error(ex);

                throw;
            }
        }

        [Description("Returns one model's current governance statement (owner, intended purpose, risk tier, " +
                     "human oversight, next review date) and its earlier versions, newest first. The current " +
                     "statement is empty when none was recorded.")]
        [ServiceOperation("ModelGovernanceGet", OperationKind.Read, Idempotent = true)]
        public async Task<ModelGovernanceHistoryDto> GetAsync(
            [Description("Kind of model: 1 Entity analysis model, 2 Exhaustive adaptation.")]
            int kindId,
            [Description("Guid of the model.")]
            Guid modelGuid,
            CancellationToken token = default)
        {
            EnsurePermitted();
            await SubjectAsync(kindId, modelGuid, token).ConfigureAwait(false);

            var history = (await new ModelGovernanceRecordRepository(dbContext, tenantRegistryId)
                .GetByKindIdModelGuidOrderByVersionDescAsync((short)kindId, modelGuid, 50, token).ConfigureAwait(false))
                .Select(s => ModelGovernanceMapper.ToDto(s)).ToList();

            return new ModelGovernanceHistoryDto { Current = history.FirstOrDefault(), History = history };
        }

        [Description("Records a new version of a model's governance statement: the accountable person, what " +
                     "the model is for, its risk tier and how a person oversees it. Earlier versions are kept " +
                     "and the new one becomes current; calling it twice records two versions.")]
        [ServiceOperation("ModelGovernanceSet", OperationKind.Write)]
        public async Task<ModelGovernanceRecordDto> SetAsync(
            [Description("The statement: kind (1 Entity analysis model, 2 Exhaustive adaptation), model guid, owner, intended purpose, risk tier (1 Low, 2 Medium, 3 High), human oversight and an optional next review date in UTC.")]
            ModelGovernanceRecordDto? model,
            CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(model);

            using var op = OperationScope.Start("ModelGovernance", "Set", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted();

                var validation = new ModelGovernanceRecordDtoValidator(strings).Validate(model);

                if (!validation.IsValid)
                {
                    throw new DtoValidationException(validation);
                }

                var owner = model.OwnerUser.Trim();
                var purpose = model.IntendedPurpose.Trim();
                var oversight = model.HumanOversight.Trim();

                await SubjectAsync(model.KindId, model.ModelGuid, token).ConfigureAwait(false);

                var repository = new ModelGovernanceRecordRepository(dbContext, tenantRegistryId);
                var current = await repository.GetLastByKindIdModelGuidAsync((short)model.KindId, model.ModelGuid,
                    token).ConfigureAwait(false);

                var row = new Jube.Data.Poco.ModelGovernanceRecord
                {
                    TenantRegistryId = tenantRegistryId, KindId = (short)model.KindId, ModelGuid = model.ModelGuid,
                    OwnerUser = owner, IntendedPurpose = purpose, RiskTierId = (short)model.RiskTierId,
                    HumanOversight = oversight, NextReviewDate = model.NextReviewDate?.ToUniversalTime(),
                    CreatedUser = userName
                };

                if (!await repository.InsertAsync(row, current?.Version ?? 0, token).ConfigureAwait(false))
                {
                    throw new ConflictException(strings[ModelGovernanceResources.StatementChanged]);
                }

                op.Created();

                return ModelGovernanceMapper.ToDto(row);
            }
            catch (Exception ex)
            {
                op.Error(ex);

                throw;
            }
        }

        public async Task<(string Html, string FileName)> CardAsync(int kindId, Guid modelGuid,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("ModelGovernance", "Card", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted();

                var subject = await SubjectAsync(kindId, modelGuid, token).ConfigureAwait(false);
                var history = await new ModelGovernanceRecordRepository(dbContext, tenantRegistryId)
                    .GetByKindIdModelGuidOrderByVersionDescAsync((short)kindId, modelGuid, 50, token).ConfigureAwait(false);

                var drift = new List<ModelCardDrift>();

                if (kindId == (int)ModelGovernanceKind.EntityAnalysisModel)
                {
                    var modelId = subject.EntityAnalysisModelId;

                    drift = (await new ModelDriftObservationRepository(dbContext)
                            .GetByTenantRegistryIdEntityAnalysisModelIdOrderByObservedDateDescAsync(tenantRegistryId, modelId, 300,
                                token).ConfigureAwait(false))
                        .Select(d => new ModelCardDrift(d.ScoreName, d.ObservedDate, d.Psi, d.StatusId)).ToList();
                }

                var html = ModelCardBuilder.Build(new ModelCardInput(subject.Name ?? string.Empty, kindId, modelGuid,
                    DateTime.UtcNow, userName, history.Count == 0 ? null : ModelGovernanceMapper.ToDto(history[0]), history.Count, drift,
                    kindId == (int)ModelGovernanceKind.ExhaustiveAdaptation
                        ? new ModelCardExhaustive(subject.Score, subject.Models, subject.CompletedDate)
                        : null));

                op.Rows(drift.Count);

                return (html, $"model-card-{modelGuid:N}.html");
            }
            catch (Exception ex)
            {
                op.Error(ex);

                throw;
            }
        }

        private void EnsurePermitted()
        {
            if (!permissionValidation.Validate(permissions))
            {
                throw new ForbiddenException(strings[ModelGovernanceResources.PermissionDenied], permissions);
            }
        }

        private void EnsureKind(int kindId)
        {
            if (!Enum.IsDefined((ModelGovernanceKind)kindId))
            {
                throw new DtoValidationException(new ValidationResult(
                [
                    new ValidationFailure(nameof(ModelGovernanceRecordDto.KindId),
                        strings[ModelGovernanceResources.KindIdInvalid]) { ErrorCode = "KindIdInvalid" }
                ]));
            }
        }

        private async Task<GetModelGovernanceSubjectQueryDto> SubjectAsync(int kindId, Guid guid,
            CancellationToken token)
        {
            EnsureKind(kindId);

            return await new GetModelGovernanceSubjectQuery(dbContext)
                       .ExecuteAsync(tenantRegistryId, (short)kindId, guid, token).ConfigureAwait(false)
                   ?? throw new NotFoundException(strings[ModelGovernanceResources.NotFound]);
        }
    }
}
