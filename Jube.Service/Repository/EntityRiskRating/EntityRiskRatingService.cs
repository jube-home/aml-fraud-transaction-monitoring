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
using Jube.Validations.Repository.EntityRiskRating;
using FluentValidation.Results;
using Jube.Resources;
using Microsoft.Extensions.Localization;
using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Dto.Repository.EntityRiskRating;
using Jube.Dto.Validation;
using Jube.Service.Exceptions.Repository.EntityRiskRating;
using Jube.Service.Observability;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using log4net;
using Jube.Data.Query.GetEntityRiskRatingsDueQuery;
using Jube.Data.Query.GetEntityRiskEvidenceQuery;
using Jube.Data.Query.GetCurrentEntityRiskRatingsQuery;
using Jube.Data.Query.GetOpenCasesByCaseKeyQuery;
using Jube.Data.Query.MarkCaseRiskRecheckByEntityKeyQuery;
using Jube.CaseRisk;
using Jube.CaseRisk.Models;
using System.Text.Json;

namespace Jube.Service.Repository.EntityRiskRating
{
    public sealed class EntityRiskRatingService
    {
        public const int ReadPermission = 1;
        public const int WritePermission = 18;
        public const int ApprovePermission = 80;
        public const int MaximumKeyName = EntityRiskRatingDtoValidator.MaxKeyNameLength;
        public const int MaximumKeyValue = EntityRiskRatingDtoValidator.MaxKeyValueLength;
        public const int MaximumReason = EntityRiskRatingDtoValidator.MaxReasonLength;
        public const int MaximumImport = 500;
        private static readonly int[] readPermissions = [ReadPermission, WritePermission, ApprovePermission];
        private static readonly int[] writePermissions = [WritePermission];
        private static readonly int[] approvePermissions = [ApprovePermission];

        private readonly DbContext dbContext;
        private readonly string userName;
        private readonly int tenantRegistryId;
        private readonly PermissionValidation permissionValidation;
        private readonly ILog log;
        private readonly ILog auditLog;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly EntityRiskRatingDtoValidator validator;
        private readonly EntityRiskRatingDtoValidator importValidator;

        private EntityRiskRatingService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, ILog log, ILog auditLog, IServiceChangeBus serviceChangeBus,
            IStringLocalizer strings)
        {
            this.strings = strings;
            validator = new EntityRiskRatingDtoValidator(strings, true);
            importValidator = new EntityRiskRatingDtoValidator(strings, false);
            this.dbContext = dbContext;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
        }

        public static IReadOnlyList<int> ApprovePermissions => approvePermissions;
        public static IReadOnlyList<int> RequiredPermissions => readPermissions;
        public static IReadOnlyList<int> WritePermissions => writePermissions;

        public static Task<EntityRiskRatingService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<EntityRiskRatingService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus, ILog auditLog,
            CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(EntityRiskRatingResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("EntityRiskRating.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[EntityRiskRatingResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"EntityRiskRating.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[EntityRiskRatingResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new EntityRiskRatingService(dbContext, userName, resolvedTenantRegistryId.Value,
                permissionValidation, log,
                auditLog, serviceChangeBus, strings);
        }

        [Description("Returns the current risk rating of an entity key (for example an Account value) and its " +
                     "version history. The current rating is empty when the key has never been rated.")]
        [ServiceOperation("EntityRiskRatingGet", OperationKind.Read, Idempotent = true)]
        public async Task<EntityRiskRatingHistoryDto> GetAsync(
            [Description("The key field name, for example Account.")]
            string? keyName,
            [Description("The key value exactly as stored against transactions and cases.")]
            string? keyValue,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityRiskRating", "Get", userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            try
            {
                EnsurePermitted("EntityRiskRating.Get", readPermissions);

                if (string.IsNullOrWhiteSpace(keyName))
                {
                    throw Invalid("EntityRiskRating.Get", nameof(EntityRiskRatingDto.KeyName),
                        EntityRiskRatingResources.KeyNameRequired, "KeyNameNotEmpty");
                }

                if (string.IsNullOrEmpty(keyValue))
                {
                    throw Invalid("EntityRiskRating.Get", nameof(EntityRiskRatingDto.KeyValue),
                        EntityRiskRatingResources.KeyValueRequired, "KeyValueNotEmpty");
                }

                var history = await new EntityRiskRatingRepository(dbContext, tenantRegistryId)
                    .GetByKeyNameKeyValueOrderByVersionDescAsync(keyName, keyValue, 50, token).ConfigureAwait(false);

                op.Rows(history.Count);

                return new EntityRiskRatingHistoryDto
                {
                    Current = history.Count == 0 ? null : EntityRiskRatingMapper.ToDto(history[0]),
                    History = [.. history.Select(EntityRiskRatingMapper.ToDto)]
                };
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (DtoValidationException)
            {
                op.Outcome("invalid");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"EntityRiskRating.Get: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Returns what the platform holds about an entity key (closed and confirmed cases, open cases, " +
                     "graph distance from a confirmed case, sanctions matches) and the tier that evidence suggests, " +
                     "with the factors behind it. The suggestion changes nothing; propose a rating with " +
                     "EntityRiskRatingSet.")]
        [ServiceOperation("EntityRiskRatingEvidenceGet", OperationKind.Read, Idempotent = true)]
        public async Task<EntityRiskRatingEvidenceDto> GetEvidenceAsync(
            [Description("The key field name, for example Account.")]
            string? keyName,
            [Description("The key value exactly as stored against transactions and cases.")]
            string? keyValue,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityRiskRating", "Evidence", userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            try
            {
                EnsurePermitted("EntityRiskRating.Evidence", readPermissions);

                if (string.IsNullOrWhiteSpace(keyName) || keyName.Length > MaximumKeyName)
                {
                    throw Invalid("EntityRiskRating.Evidence", nameof(EntityRiskRatingDto.KeyName),
                        EntityRiskRatingResources.KeyNameRequired, "KeyNameNotEmpty");
                }

                if (string.IsNullOrEmpty(keyValue) || keyValue.Length > MaximumKeyValue)
                {
                    throw Invalid("EntityRiskRating.Evidence", nameof(EntityRiskRatingDto.KeyValue),
                        EntityRiskRatingResources.KeyValueRequired, "KeyValueNotEmpty");
                }

                var evidence = await EvidenceAsync(keyName, keyValue, token).ConfigureAwait(false);

                if (permissionValidation.Validate([ReadPermission]))
                {
                    evidence.OpenCaseId = await OpenCaseIdAsync(keyName, keyValue, token).ConfigureAwait(false);
                }

                op.Rows(1);

                return evidence;
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (DtoValidationException)
            {
                op.Outcome("invalid");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"EntityRiskRating.Evidence: unexpected failure user={userName}", ex);
                throw;
            }
        }

        private async Task<EntityRiskRatingEvidenceDto> EvidenceAsync(string keyName, string keyValue,
            CancellationToken token)
        {
            var facts = await new GetEntityRiskEvidenceQuery(dbContext, tenantRegistryId)
                .ExecuteAsync(keyName, keyValue, DateTime.UtcNow, token).ConfigureAwait(false);
            var node = await new GraphNodeRepository(dbContext, tenantRegistryId)
                .GetByKeyValueAsync(keyName, keyValue, token).ConfigureAwait(false);
            int? distance = node?.DistanceToConfirmed;

            var suggestion = EntityRiskSuggester.Suggest(new EntityRiskEvidence(facts.ClosedCases,
                facts.ConfirmedCases, facts.ConfirmedWithinYear, distance, facts.SanctionMatchesNotExempted));

            return new EntityRiskRatingEvidenceDto
            {
                ClosedCases = facts.ClosedCases,
                ConfirmedCases = facts.ConfirmedCases,
                ConfirmedWithinYear = facts.ConfirmedWithinYear,
                NewestConfirmedDate = facts.NewestConfirmedDate is null
                    ? null
                    : DateTime.SpecifyKind(facts.NewestConfirmedDate.Value, DateTimeKind.Utc),
                OpenCases = facts.OpenCases,
                DistanceToConfirmed = distance,
                SanctionMatches = facts.SanctionMatches,
                SanctionMatchesNotExempted = facts.SanctionMatchesNotExempted,
                SuggestedTierId = suggestion.TierId,
                FactorIds = [.. suggestion.Factors.Select(f => (int)f)]
            };
        }

        [Description("Lists the current ratings whose review date has passed or is due, so that they can be " +
                     "reviewed.")]
        [ServiceOperation("EntityRiskRatingListDue", OperationKind.Read, Idempotent = true)]
        public async Task<List<EntityRiskRatingDto>> ListDueAsync(CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityRiskRating", "ListDue", userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            try
            {
                EnsurePermitted("EntityRiskRating.ListDue", readPermissions);

                var dtos = (await new GetEntityRiskRatingsDueQuery(dbContext, tenantRegistryId)
                        .ExecuteAsync(DateTime.UtcNow, 200, token).ConfigureAwait(false))
                    .Select(EntityRiskRatingMapper.ToDto).ToList();

                if (permissionValidation.Validate([ReadPermission]))
                {
                    await AddOpenCasesAsync(dtos, token).ConfigureAwait(false);
                }

                op.Rows(dtos.Count);

                return dtos;
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"EntityRiskRating.ListDue: unexpected failure user={userName}", ex);
                throw;
            }
        }

        private async Task AddOpenCasesAsync(IEnumerable<EntityRiskRatingDto> ratings, CancellationToken token)
        {
            foreach (var rating in ratings)
            {
                rating.OpenCaseId = await OpenCaseIdAsync(rating.KeyName, rating.KeyValue, token)
                    .ConfigureAwait(false);
            }
        }

        private async Task<int?> OpenCaseIdAsync(string keyName, string keyValue, CancellationToken token)
        {
            var ids = await new GetOpenCasesByCaseKeyQuery(dbContext, tenantRegistryId)
                .ExecuteAsync(keyName, keyValue, token).ConfigureAwait(false);
            var visible = await new CaseRepository(dbContext, userName)
                .GetVisibleIdsActiveOnlyAsync(ids, token).ConfigureAwait(false);

            return visible.Count == 0 ? null : visible.Max();
        }

        [Description("Lists the current rating of every rated entity key, optionally narrowed to a key field name " +
                     "and to key values containing a text, at most 500.")]
        [ServiceOperation("EntityRiskRatingList", OperationKind.Read, Idempotent = true)]
        public async Task<List<EntityRiskRatingDto>> ListAsync(
            [Description("The key field name, for example Account. Empty for every key field.")]
            string? keyName = null,
            [Description("Text the key value contains. Empty for every value.")]
            string? keyValue = null,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityRiskRating", "List", userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            try
            {
                EnsurePermitted("EntityRiskRating.List", readPermissions);

                if (keyName?.Length > MaximumKeyName)
                {
                    throw Invalid("EntityRiskRating.List", nameof(EntityRiskRatingDto.KeyName),
                        EntityRiskRatingResources.KeyNameRequired, "KeyNameMaximumLength");
                }

                if (keyValue?.Length > MaximumKeyValue)
                {
                    throw Invalid("EntityRiskRating.List", nameof(EntityRiskRatingDto.KeyValue),
                        EntityRiskRatingResources.KeyValueRequired, "KeyValueMaximumLength");
                }

                var dtos = (await new GetCurrentEntityRiskRatingsQuery(dbContext, tenantRegistryId)
                        .ExecuteAsync(keyName?.Trim() ?? string.Empty, keyValue ?? string.Empty, MaximumImport, token)
                        .ConfigureAwait(false))
                    .Select(EntityRiskRatingMapper.ToDto).ToList();

                op.Rows(dtos.Count);

                return dtos;
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (DtoValidationException)
            {
                op.Outcome("invalid");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"EntityRiskRating.List: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Proposes a new risk rating (low, medium or high) for the entity key of a case the caller " +
                     "may see, with a mandatory reason. Like every proposal it waits for a second person to " +
                     "approve it before it takes effect.")]
        [ServiceOperation("EntityRiskRatingProposeForCase", OperationKind.Write)]
        public async Task<EntityRiskRatingRequestDto> ProposeForCaseAsync(
            [Description("The id of the case whose key is rated.")]
            int caseId,
            [Description("The tier: 1 Low, 2 Medium, 3 High.")]
            int tierId,
            [Description("Why the change is proposed, at most 500 characters.")]
            string? reason,
            CancellationToken token = default)
        {
            EnsurePermitted("EntityRiskRating.ProposeForCase", [ReadPermission]);
            EnsurePermitted("EntityRiskRating.ProposeForCase", writePermissions);

            var found = await new CaseRepository(dbContext, userName).GetByIdActiveOnlyAsync(caseId, token)
                .ConfigureAwait(false);

            if (found is null || string.IsNullOrWhiteSpace(found.CaseKey) || string.IsNullOrEmpty(found.CaseKeyValue))
            {
                throw new NotFoundException(strings[EntityRiskRatingResources.CaseNotFound]);
            }

            return await SetAsync(new EntityRiskRatingDto
            {
                KeyName = found.CaseKey, KeyValue = found.CaseKeyValue, TierId = tierId, Reason = reason
            }, token).ConfigureAwait(false);
        }

        [Description("Proposes a new risk rating (low, medium or high) for an entity key, with a mandatory " +
                     "reason. The proposal waits for a second person to approve it before it takes effect, and " +
                     "is refused when one is already pending for the key. The evidence held about the key and the tier " +
                     "it suggests are stored with the proposal.")]
        [ServiceOperation("EntityRiskRatingSet", OperationKind.Write)]
        public async Task<EntityRiskRatingRequestDto> SetAsync(
            [Description(
                "The rating: key name, key value, the tier (1 Low, 2 Medium, 3 High), the reason (at most 500 characters) and an optional review-by date in UTC.")]
            EntityRiskRatingDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityRiskRating", "Propose", userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted("EntityRiskRating.Propose", writePermissions);

                var results = await validator.ValidateAsync(model, token).ConfigureAwait(false);

                if (!results.IsValid)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn($"EntityRiskRating.Propose: validation failed user={userName} " +
                                 $"props=[{string.Join(",", results.Errors.Select(e => e.PropertyName).Distinct())}]");
                    }

                    throw new DtoValidationException(results);
                }

                var requests = new EntityRiskRatingRequestRepository(dbContext, tenantRegistryId);

                if (await requests.CountByKeyNameKeyValuePendingOnlyAsync(model.KeyName, model.KeyValue, token)
                        .ConfigureAwait(false) > 0)
                {
                    throw new ConflictException(strings[EntityRiskRatingResources.RequestAlreadyPending]);
                }

                var current = await new EntityRiskRatingRepository(dbContext, tenantRegistryId)
                    .GetLastByKeyNameKeyValueAsync(model.KeyName, model.KeyValue, token).ConfigureAwait(false);

                var evidence = await EvidenceAsync(model.KeyName, model.KeyValue, token).ConfigureAwait(false);

                var created = await requests.InsertAsync(new Data.Poco.EntityRiskRatingRequest
                {
                    TenantRegistryId = tenantRegistryId,
                    KeyName = model.KeyName,
                    KeyValue = model.KeyValue,
                    TierId = (short)model.TierId,
                    ReviewByDate = model.ReviewByDate,
                    SuggestedTierId = (short?)evidence.SuggestedTierId,
                    EvidenceJson = JsonSerializer.Serialize(evidence),
                    Reason = model.Reason!.Trim(),
                    BasedOnVersion = current?.Version ?? 0,
                    StateId = (short)EntityRiskRequestState.Pending,
                    RequestedUser = userName
                }, token).ConfigureAwait(false);

                op.Entity(created.Id);
                op.Created();

                return EntityRiskRatingMapper.ToDto(created);
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (DtoValidationException)
            {
                op.Outcome("invalid");
                throw;
            }
            catch (NotFoundException)
            {
                op.Outcome("not_found");
                throw;
            }
            catch (ConflictException)
            {
                op.Outcome("conflict");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"EntityRiskRating.Propose: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Lists the proposed ratings waiting for approval. Approving or rejecting is a human act " +
                     "and no tool does it.")]
        [ServiceOperation("EntityRiskRatingListPending", OperationKind.Read, Idempotent = true)]
        public async Task<List<EntityRiskRatingRequestDto>> ListPendingAsync(CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityRiskRating", "ListPending", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            try
            {
                EnsurePermitted("EntityRiskRating.ListPending", readPermissions);

                var dtos = (await new EntityRiskRatingRequestRepository(dbContext, tenantRegistryId)
                        .GetPendingOrderByIdAsync(200, token).ConfigureAwait(false))
                    .Select(EntityRiskRatingMapper.ToDto).ToList();

                op.Rows(dtos.Count);

                return dtos;
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"EntityRiskRating.ListPending: unexpected failure user={userName}", ex);
                throw;
            }
        }

        public Task<EntityRiskRatingRequestDto> ApproveAsync(EntityRiskRatingDecisionDto? model,
            CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(model);

            return DecideAsync("Approve", model.Guid, approvePermissions, EntityRiskRequestState.Approved, model.Note,
                false, token);
        }

        public Task<EntityRiskRatingRequestDto> RejectAsync(EntityRiskRatingDecisionDto? model,
            CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(model);

            return DecideAsync("Reject", model.Guid, approvePermissions, EntityRiskRequestState.Rejected, model.Note,
                true, token);
        }

        [Description("Withdraws the caller's own pending rating proposal before it is decided.")]
        [ServiceOperation("EntityRiskRatingRetract", OperationKind.Write)]
        public Task<EntityRiskRatingRequestDto> RetractAsync(
            [Description("Guid of the pending proposal, from EntityRiskRatingListPending.")]
            Guid guid,
            CancellationToken token = default)
        {
            return DecideAsync("Retract", guid, writePermissions, EntityRiskRequestState.Retracted, null, false,
                token);
        }

        private async Task<EntityRiskRatingRequestDto> DecideAsync(string operation, Guid guid, int[] required,
            EntityRiskRequestState to, string? noteText, bool noteRequired, CancellationToken token)
        {
            using var op = OperationScope.Start("EntityRiskRating", operation, userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            try
            {
                EnsurePermitted($"EntityRiskRating.{operation}", required);

                var note = string.IsNullOrWhiteSpace(noteText) ? null : noteText.Trim();

                if (noteRequired && note is null)
                {
                    throw Invalid($"EntityRiskRating.{operation}", nameof(EntityRiskRatingDecisionDto.Note),
                        EntityRiskRatingResources.NoteRequired, "NoteNotEmpty");
                }

                if (note is { Length: > MaximumReason })
                {
                    throw Invalid($"EntityRiskRating.{operation}", nameof(EntityRiskRatingDecisionDto.Note),
                        EntityRiskRatingResources.NoteMaxLength, "NoteMaximumLength", MaximumReason);
                }

                var requests = new EntityRiskRatingRequestRepository(dbContext, tenantRegistryId);
                var request = await requests.GetByGuidAsync(guid, token).ConfigureAwait(false)
                              ?? throw new NotFoundException(strings[EntityRiskRatingResources.RequestNotFound]);

                if (request.StateId != (short)EntityRiskRequestState.Pending)
                {
                    throw new ConflictException(strings[EntityRiskRatingResources.RequestNotPending]);
                }

                var own = string.Equals(request.RequestedUser, userName, StringComparison.OrdinalIgnoreCase);

                if (to == EntityRiskRequestState.Retracted ? !own : own)
                {
                    throw new ConflictException(strings[to == EntityRiskRequestState.Retracted
                        ? EntityRiskRatingResources.RetractByAnotherUser
                        : EntityRiskRatingResources.DecideOwnRequest]);
                }

                await using var transaction = await dbContext.BeginTransactionAsync(token).ConfigureAwait(false);

                if (await requests.DecideAsync(request.Id, to, userName, note, null, token).ConfigureAwait(false) == 0)
                {
                    await transaction.RollbackAsync(token).ConfigureAwait(false);

                    throw new ConflictException(strings[EntityRiskRatingResources.RequestNotPending]);
                }

                if (to == EntityRiskRequestState.Approved)
                {
                    var written = await WriteAsync(new EntityRiskRatingDto
                        {
                            KeyName = request.KeyName, KeyValue = request.KeyValue, TierId = request.TierId,
                            Score = request.Score, ReviewByDate = request.ReviewByDate, Reason = request.Reason
                        }, EntityRiskSource.Manual, request.RequestedUser, request.BasedOnVersion, token)
                        .ConfigureAwait(false);

                    if (written is null)
                    {
                        await transaction.RollbackAsync(token).ConfigureAwait(false);

                        throw new ConflictException(
                            strings[EntityRiskRatingResources.RatingChangedSinceProposed]);
                    }

                    var resulting = written.Version;

                    await requests.SetResultingVersionAsync(request.Id, resulting, token).ConfigureAwait(false);
                }

                await transaction.CommitAsync(token).ConfigureAwait(false);

                op.Entity(request.Id);
                op.Updated();

                return EntityRiskRatingMapper.ToDto(
                    (await requests.GetByGuidAsync(guid, token).ConfigureAwait(false))!);
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (DtoValidationException)
            {
                op.Outcome("invalid");
                throw;
            }
            catch (NotFoundException)
            {
                op.Outcome("not_found");
                throw;
            }
            catch (ConflictException)
            {
                op.Outcome("conflict");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"EntityRiskRating.{operation}: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Imports up to 500 institution-supplied ratings at once, recorded as Imported and taking " +
                     "effect at once rather than waiting for approval; it needs both the write and the " +
                     "approval permission. Each rating is checked on its own and the result lists which were " +
                     "rejected and why.")]
        [ServiceOperation("EntityRiskRatingImport", OperationKind.Write)]
        public async Task<EntityRiskRatingImportResultDto> ImportAsync(
            [Description(
                "The batch: a list of ratings, each with key name, key value, tier and optional score and review date.")]
            EntityRiskRatingImportDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityRiskRating", "Import", userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                ArgumentNullException.ThrowIfNull(model.Ratings);
                EnsurePermitted("EntityRiskRating.Import", writePermissions);
                EnsurePermitted("EntityRiskRating.Import", approvePermissions);

                if (model.Ratings.Count > MaximumImport)
                {
                    throw Invalid("EntityRiskRating.Import", nameof(EntityRiskRatingImportDto.Ratings),
                        EntityRiskRatingResources.RatingsMaxCount, "RatingsMaximumCount", MaximumImport);
                }

                var result = new EntityRiskRatingImportResultDto();
                var repository = new EntityRiskRatingRepository(dbContext, tenantRegistryId);

                for (var i = 0; i < model.Ratings.Count; i++)
                {
                    var rating = model.Ratings[i];
                    var failures = await importValidator.ValidateAsync(rating, token).ConfigureAwait(false);

                    if (!failures.IsValid)
                    {
                        result.Errors.Add(new ValidationErrorDto
                        {
                            PropertyName = $"Ratings[{i}]",
                            ErrorCode = "RatingInvalid",
                            Message = failures.Errors[0].ErrorMessage
                        });

                        continue;
                    }

                    var current = await repository.GetLastByKeyNameKeyValueAsync(rating.KeyName, rating.KeyValue,
                        token).ConfigureAwait(false);

                    if (current is not null && current.TierId == rating.TierId &&
                        Nullable.Equals(current.Score, rating.Score)
                        && current.ReviewByDate == rating.ReviewByDate)
                    {
                        result.Unchanged++;

                        continue;
                    }

                    if (await WriteAsync(rating, EntityRiskSource.Imported, token).ConfigureAwait(false) is null)
                    {
                        result.Errors.Add(new ValidationErrorDto
                        {
                            PropertyName = $"Ratings[{i}]", ErrorCode = "RatingConflict",
                            Message = strings[EntityRiskRatingResources.RatingChangedByAnotherUser]
                        });

                        continue;
                    }

                    result.Written++;
                }

                op.Entity(tenantRegistryId);
                op.Created();

                return result;
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (DtoValidationException)
            {
                op.Outcome("invalid");
                throw;
            }
            catch (NotFoundException)
            {
                op.Outcome("not_found");
                throw;
            }
            catch (ConflictException)
            {
                op.Outcome("conflict");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"EntityRiskRating.Import: unexpected failure user={userName}", ex);
                throw;
            }
        }

        private Task<Data.Poco.EntityRiskRating?> WriteAsync(EntityRiskRatingDto model, EntityRiskSource source,
            CancellationToken token)
        {
            return WriteAsync(model, source, userName, null, token);
        }

        private async Task<Data.Poco.EntityRiskRating?> WriteAsync(EntityRiskRatingDto model, EntityRiskSource source,
            string madeBy, int? expectedVersion, CancellationToken token)
        {
            var repository = new EntityRiskRatingRepository(dbContext, tenantRegistryId);
            var current = await repository.GetLastByKeyNameKeyValueAsync(model.KeyName, model.KeyValue, token)
                .ConfigureAwait(false);

            if (expectedVersion is not null && (current?.Version ?? 0) != expectedVersion)
            {
                return null;
            }

            var row = new Data.Poco.EntityRiskRating
            {
                TenantRegistryId = tenantRegistryId,
                KeyName = model.KeyName,
                KeyValue = model.KeyValue,
                TierId = (short)model.TierId,
                Score = model.Score,
                SourceId = (short)source,
                Reason = string.IsNullOrWhiteSpace(model.Reason) ? null : model.Reason.Trim(),
                ReviewByDate = model.ReviewByDate,
                CreatedUser = madeBy
            };

            if (!await repository.InsertAsync(row, current?.Version ?? 0, token).ConfigureAwait(false))
            {
                return null;
            }

            await new MarkCaseRiskRecheckByEntityKeyQuery(dbContext)
                .ExecuteAsync(tenantRegistryId, row.KeyName, row.KeyValue, CaseRiskTrigger.EntityRatingChanged, token)
                .ConfigureAwait(false);

            return row;
        }

        private void EnsurePermitted(string op, int[] required)
        {
            if (permissionValidation.Validate(required))
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"{op}: permission denied user={userName} specs=[{string.Join(",", required)}]");
            }

            throw new ForbiddenException(strings[EntityRiskRatingResources.PermissionDenied], required);
        }

        private DtoValidationException Invalid(string op, string propertyName, string resourceKey, string errorCode,
            params object[] arguments)
        {
            if (log.IsWarnEnabled)
            {
                log.Warn($"{op}: validation failed user={userName} props=[{propertyName}] code={errorCode}");
            }

            return new DtoValidationException(new ValidationResult(
            [
                new ValidationFailure(propertyName, string.Format(strings[resourceKey], arguments))
                {
                    ErrorCode = errorCode
                }
            ]));
        }
    }
}