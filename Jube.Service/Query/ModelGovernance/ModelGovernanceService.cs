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
using Jube.Data.Query.GetModelDriftLatestStatusesQuery;
using Jube.Data.Query.GetModelDriftSignificantDatesQuery;
using Jube.Data.Query.GetModelGovernanceInventoryQuery;
using Jube.Data.Query.GetModelGovernanceSubjectQuery;
using Jube.Data.Query.GetModelDriftRuleNamesQuery;
using Jube.Data.Query.GetModelMonitoringThresholdsQuery;
using Jube.Data.Query.GetUserNamesByTenantRegistryIdAndPermissionSpecificationIdQuery;
using Jube.Data.Query.GetModelSignalAnalysisQuery;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Dto.Query.ModelGovernance;
using Jube.Resources;
using Jube.Service.Exceptions.Query.ModelGovernance;
using Jube.Service.Observability;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using Jube.Validations.Query.ModelGovernance;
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

        public static ModelReviewStatus ReviewStatus(bool recorded, DateTime? nextReview, DateTime now,
            DateTime? statementDate = null, DateTime? significantDriftDate = null)
        {
            if (!recorded)
            {
                return ModelReviewStatus.NotRecorded;
            }

            if (nextReview < now)
            {
                return ModelReviewStatus.Overdue;
            }

            if (significantDriftDate > statementDate)
            {
                return ModelReviewStatus.ReviewTriggered;
            }

            if (nextReview is null)
            {
                return ModelReviewStatus.Current;
            }

            return nextReview.Value < now.AddDays(DueSoonDays) ? ModelReviewStatus.DueSoon : ModelReviewStatus.Current;
        }

        [Description("Lists every model of the caller's tenant (entity analysis models, Exhaustive " +
                     "adaptations, Advanced Analytics trained models and HTTP Adaptations), with each model's parent, " +
                     "latest drift status and last approval, and with where its governance statement stands: whether one is recorded, the " +
                     "accountable person, the risk tier and whether its review is current, due within 30 days " +
                     "or overdue, or review triggered because a score has drifted significantly since the statement was " +
                     "saved. Use it to find models with no governance statement or needing review.")]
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
                var drifted = (await new GetModelDriftSignificantDatesQuery(dbContext)
                        .ExecuteAsync(tenantRegistryId, token).ConfigureAwait(false))
                    .GroupBy(d => d.ModelGuid)
                    .ToDictionary(g => g.Key, g => g.Max(d => d.ObservedDate));
                var latest = await new GetModelDriftLatestStatusesQuery(dbContext)
                    .ExecuteAsync(tenantRegistryId, token).ConfigureAwait(false);
                var now = DateTime.UtcNow;

                op.Rows(models.Count);

                return
                [
                    .. models.Select(m =>
                    {
                        records.TryGetValue((m.KindId, m.ModelGuid), out var record);
                        DateTime? significant = drifted.TryGetValue(m.ModelGuid, out var observed) ? observed : null;

                        return new ModelGovernanceInventoryRowDto
                        {
                            KindId = m.KindId, ModelGuid = m.ModelGuid, Name = m.Name ?? string.Empty,
                            Recorded = record is not null, OwnerUser = record?.OwnerUser,
                            RiskTierId = record?.RiskTierId,
                            NextReviewDate = record?.NextReviewDate is null
                                ? null
                                : DateTime.SpecifyKind(record.NextReviewDate.Value, DateTimeKind.Utc),
                            ReviewStatusId = (int)ReviewStatus(record is not null, record?.NextReviewDate, now,
                                record?.CreatedDate, significant),
                            ParentModelGuid = m.ParentModelGuid,
                            ParentModelId = m.ParentModelId,
                            DriftStatusId = latest
                                .Where(d => d.ModelGuid == m.ModelGuid ||
                                            (m.KindId == (int)ModelGovernanceKind.EntityAnalysisModel &&
                                             d.EntityAnalysisModelGuid == m.ModelGuid))
                                .Select(d => (int?)Math.Max(d.StatusId, d.FixedStatusId ?? d.StatusId))
                                .Max(),
                            LastApprovedDate = m.LastApprovedDate is null
                                ? null
                                : DateTime.SpecifyKind(m.LastApprovedDate.Value, DateTimeKind.Utc),
                            LastApprovedUser = m.LastApprovedUser
                        };
                    })
                ];
            }
            catch (Exception ex)
            {
                op.Error(ex);

                throw;
            }
        }

        [Description("Returns one model's current governance statement (owner, intended purpose, risk tier, " +
                     "human oversight and next review date) and its earlier versions, newest first. The current " +
                     "statement is empty when none was recorded.")]
        [ServiceOperation("ModelGovernanceGet", OperationKind.Read, Idempotent = true)]
        public async Task<ModelGovernanceHistoryDto> GetAsync(
            [Description(
                "Kind of model: 1 Entity analysis model, 2 Exhaustive adaptation, 3 Advanced Analytics trained model, 4 HTTP Adaptation.")]
            int kindId,
            [Description("Guid of the model.")] Guid modelGuid,
            CancellationToken token = default)
        {
            EnsurePermitted();
            await SubjectAsync(kindId, modelGuid, token).ConfigureAwait(false);

            var history = (await new ModelGovernanceRecordRepository(dbContext, tenantRegistryId)
                    .GetByKindIdModelGuidOrderByVersionDescAsync((short)kindId, modelGuid, 50, token)
                    .ConfigureAwait(false))
                .Select(ModelGovernanceMapper.ToDto).ToList();

            return new ModelGovernanceHistoryDto { Current = history.FirstOrDefault(), History = history };
        }

        [Description("Lists the names of the users who can be the accountable owner of a model: the active users of " +
                     "the caller's tenant who hold Read Write Model.")]
        [ServiceOperation("ModelGovernanceListOwners", OperationKind.Read, Idempotent = true)]
        public async Task<List<string>> ListOwnersAsync(CancellationToken token = default)
        {
            using var op = OperationScope.Start("ModelGovernance", "ListOwners", userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            try
            {
                EnsurePermitted();

                var owners = await OwnerNamesAsync(token).ConfigureAwait(false);

                op.Rows(owners.Count);

                return owners;
            }
            catch (Exception ex)
            {
                op.Error(ex);

                throw;
            }
        }

        [Description("Records a new version of a model's governance statement: the accountable person, what " +
                     "the model is for, its model risk tier and how a person oversees it. The accountable person must be one of the names ModelGovernanceListOwners returns. The offered review interval is 6 months " +
                     "for High, 12 for Medium and 24 for Low. Earlier versions are kept " +
                     "and the new one becomes current; calling it twice records two versions.")]
        [ServiceOperation("ModelGovernanceSet", OperationKind.Write)]
        public async Task<ModelGovernanceRecordDto> SetAsync(
            [Description(
                "The statement: kind (1 Entity analysis model, 2 Exhaustive adaptation, 3 Advanced Analytics trained model, 4 HTTP Adaptation), model guid, owner, intended purpose, risk tier (1 Low, 2 Medium, 3 High), human oversight and an optional next review date in UTC.")]
            ModelGovernanceRecordDto? model,
            CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(model);

            using var op = OperationScope.Start("ModelGovernance", "Set", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted();

                var validation = await new ModelGovernanceRecordDtoValidator(strings).ValidateAsync(model, token)
                    .ConfigureAwait(false);

                if (!validation.IsValid)
                {
                    throw new DtoValidationException(validation);
                }

                var requestedOwner = model.OwnerUser.Trim();
                var purpose = model.IntendedPurpose.Trim();
                var oversight = model.HumanOversight.Trim();

                await SubjectAsync(model.KindId, model.ModelGuid, token).ConfigureAwait(false);

                var owner = (await OwnerNamesAsync(token).ConfigureAwait(false))
                            .FirstOrDefault(name =>
                                string.Equals(name, requestedOwner, StringComparison.OrdinalIgnoreCase))
                            ?? throw new DtoValidationException(new ValidationResult(
                            [
                                new ValidationFailure(nameof(ModelGovernanceRecordDto.OwnerUser),
                                        strings[ModelGovernanceResources.OwnerUserNotAUser])
                                    { ErrorCode = "OwnerUserNotAUser" }
                            ]));

                var repository = new ModelGovernanceRecordRepository(dbContext, tenantRegistryId);
                var current = await repository.GetLastByKindIdModelGuidAsync((short)model.KindId, model.ModelGuid,
                    token).ConfigureAwait(false);

                var row = new Data.Poco.ModelGovernanceRecord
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

                op.Entity(tenantRegistryId);
                op.Version(row.Version);
                op.Created();

                return ModelGovernanceMapper.ToDto(row);
            }
            catch (Exception ex)
            {
                op.Error(ex);

                throw;
            }
        }

        [Description("Lists the drift checks of an entity analysis model's scores (Exhaustive, Advanced " +
                     "Analytics, HTTP Adaptation, response elevation and whether each activation rule matched, " +
                     "scored 1 or 0), newest first, against both the sliding " +
                     "baseline and the fixed baseline of the live version.")]
        [ServiceOperation("ModelGovernanceListDriftObservations", OperationKind.Read, Idempotent = true)]
        public async Task<List<ModelGovernanceDriftObservationDto>> DriftObservationsAsync(
            [Description("Guid of the entity analysis model.")]
            Guid modelGuid,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("ModelGovernance", "DriftObservations", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            try
            {
                EnsurePermitted();
                var subject = await SubjectAsync((int)ModelGovernanceKind.EntityAnalysisModel, modelGuid, token)
                    .ConfigureAwait(false);

                var rows = await new ModelDriftObservationRepository(dbContext)
                    .GetByTenantRegistryIdEntityAnalysisModelIdOrderByObservedDateDescAsync(tenantRegistryId,
                        subject.EntityAnalysisModelId!.Value, 300, token).ConfigureAwait(false);

                op.Rows(rows.Count);

                return [.. rows.Select(ModelGovernanceMapper.ToDto)];
            }
            catch (Exception ex)
            {
                op.Error(ex);

                throw;
            }
        }

        [Description("What an entity analysis model's signals fired on over a period, against the tags people set on " +
                     "its archived transactions. A signal is all transactions, an activation rule (fired means the rule " +
                     "matched, which is what activates) or a score at its monitoring threshold (fired means the score " +
                     "breached the threshold, which is not an activation), against the " +
                     "approved monitoring threshold of each score, or 0.5 where none is set. Each signal is given for the whole period and " +
                     "per month, with how many transactions it fired on, how many of those were held or declined, how " +
                     "many carry each transaction tag and how many carry none. Tags are whatever the model defines; a " +
                     "tag is not assumed to mean fraud.")]
        [ServiceOperation("ModelGovernanceGetSignalAnalysis", OperationKind.Read, Idempotent = true)]
        public async Task<ModelGovernanceSignalAnalysisDto> SignalAnalysisAsync(
            [Description("Guid of the entity analysis model.")]
            Guid modelGuid,
            [Description(
                "Days the period covers, ending now, from 1 to 366. The Governance view offers 30, 90 and 365.")]
            int days,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("ModelGovernance", "SignalAnalysis", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            try
            {
                EnsurePermitted();
                var subject = await SubjectAsync((int)ModelGovernanceKind.EntityAnalysisModel, modelGuid, token)
                    .ConfigureAwait(false);
                var modelId = subject.EntityAnalysisModelId!.Value;
                var period = Math.Clamp(days, SignalAnalysis.MinimumDays, SignalAnalysis.MaximumDays);
                var from = DateTime.UtcNow.AddDays(-period);

                var thresholds = await ApprovedThresholdsAsync(modelId, token).ConfigureAwait(false);
                var rules = await new GetModelDriftRuleNamesQuery(dbContext).ExecuteAsync(modelId, token)
                    .ConfigureAwait(false);
                var tags = (await new EntityAnalysisModelTagRepository(dbContext, tenantRegistryId)
                        .GetByEntityAnalysisModelIdOrderByNameAsync(modelId, token).ConfigureAwait(false))
                    .Select(t => t.Name).ToList();
                var counted = await new GetModelSignalAnalysisQuery(dbContext)
                    .ExecuteAsync(modelId, DateTime.SpecifyKind(from, DateTimeKind.Unspecified), thresholds, token)
                    .ConfigureAwait(false);

                var analysis = SignalAnalysis.Build(period, from, tags, rules, thresholds, counted);

                op.Rows(analysis.Rows.Count);

                return analysis;
            }
            catch (Exception ex)
            {
                op.Error(ex);

                throw;
            }
        }

        private async Task<List<string>> OwnerNamesAsync(CancellationToken token)
        {
            var names = await new GetUserNamesByTenantRegistryIdAndPermissionSpecificationIdQuery(dbContext)
                .ExecuteAsync(tenantRegistryId, ModelPermission, token).ConfigureAwait(false);

            return [.. names.OrderBy(name => name, StringComparer.OrdinalIgnoreCase)];
        }

        private async Task<List<GetModelMonitoringThresholdsQueryDto>> ApprovedThresholdsAsync(int modelId,
            CancellationToken token)
        {
            var rows = await new GetModelMonitoringThresholdsQuery(dbContext)
                .ExecuteAsync(tenantRegistryId, modelId, token).ConfigureAwait(false);
            var exhaustive = await new ExhaustiveSearchInstanceRepository(dbContext, tenantRegistryId)
                .GetApprovedByEntityAnalysisModelIdOrderByIdAsync(modelId, token)
                .ConfigureAwait(false);
            var instances = await new AskJoobyAnalyticsInstanceRepository(dbContext, tenantRegistryId, userName)
                .GetApprovedByEntityAnalysisModelIdOrderByIdAsync(modelId, token)
                .ConfigureAwait(false);
            var adaptations = await new EntityAnalysisModelHttpAdaptationRepository(dbContext, tenantRegistryId)
                .GetApprovedByEntityAnalysisModelIdOrderByPriorityAsync(modelId, token)
                .ConfigureAwait(false);

            return ApprovedMonitoringThresholds.Apply(rows, exhaustive, instances, adaptations);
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