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
using Jube.Service.Exceptions.Query.Graph;
using FluentValidation.Results;
using Jube.Resources;
using Microsoft.Extensions.Localization;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Dto.Query.Graph;
using Jube.Service.Observability;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using log4net;
using Jube.Data.Query.RecomputeGraphEntityResolutionQuery;

namespace Jube.Service.Query.Graph
{
    public sealed class GraphEntityMatchService
    {
        public const int MaximumList = 500;
        public const int MaximumNote = 500;
        private static readonly int[] readPermissions = [49, 1, 51];
        private static readonly int[] decidePermissions = [51];

        private readonly DbContext dbContext;
        private readonly string userName;
        private readonly int tenantRegistryId;
        private readonly PermissionValidation permissionValidation;
        private readonly ILog log;
        private readonly ILog auditLog;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;

        private GraphEntityMatchService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, ILog log, ILog auditLog, IServiceChangeBus serviceChangeBus,
            IStringLocalizer strings)
        {
            this.strings = strings;
            this.dbContext = dbContext;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
        }

        public static IReadOnlyList<int> RequiredPermissions => readPermissions;

        public static IReadOnlyList<int> DecidePermissions => decidePermissions;

        public static Task<GraphEntityMatchService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<GraphEntityMatchService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus, ILog auditLog,
            CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(GraphResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("GraphEntityMatch.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[GraphResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"GraphEntityMatch.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[GraphResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new GraphEntityMatchService(dbContext, userName, resolvedTenantRegistryId.Value,
                permissionValidation, log,
                auditLog, serviceChangeBus, strings);
        }

        [Description("Lists candidate matches between graph entities that the platform has suggested may be " +
                     "the same real-world entity, optionally filtered to one decision state and capped. Use " +
                     "GraphEntityMatchListByNodeId for the matches around one node.")]
        [ServiceOperation("GraphEntityMatchList", OperationKind.Read, Idempotent = true)]
        public async Task<List<GraphEntityMatchDto>> ListAsync(
            [Description("Optional decision state to filter by: 1 Pending, 2 Confirmed, 3 Rejected. Omit for all.")]
            int? decisionId,
            [Description("Optional maximum number of rows to return. Omit for the service default.")]
            int? limit,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("GraphEntityMatch", "List", userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            try
            {
                EnsurePermitted("GraphEntityMatch.List", readPermissions);

                if (decisionId is { } d && !Enum.IsDefined((GraphEntityMatchDecision)d))
                {
                    throw Invalid("GraphEntityMatch.List", nameof(decisionId), GraphResources.MatchDecisionInvalid,
                        "DecisionIdInvalid");
                }

                var rows = await new GraphEntityMatchRepository(dbContext, tenantRegistryId)
                    .GetByDecisionIdOrderByPosteriorDescAsync(decisionId is null ? null : (short)decisionId.Value,
                        Math.Clamp(limit ?? 100, 1, MaximumList), token)
                    .ConfigureAwait(false);

                return await MapAsync(rows, token).ConfigureAwait(false);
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
                log.Error($"GraphEntityMatch.List: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Lists the candidate entity matches that involve one graph node, whatever their decision " +
                     "state. Returns an empty list when the node has none.")]
        [ServiceOperation("GraphEntityMatchListByNodeId", OperationKind.Read, Idempotent = true)]
        public async Task<List<GraphEntityMatchDto>> ListForNodeAsync(
            [Description("Numeric identifier of the graph node.")]
            long nodeId,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("GraphEntityMatch", "ListForNode", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            try
            {
                EnsurePermitted("GraphEntityMatch.ListForNode", readPermissions);

                var rows = await new GraphEntityMatchRepository(dbContext, tenantRegistryId)
                    .GetByNodeIdOrderByPosteriorDescAsync(nodeId, token).ConfigureAwait(false);

                return await MapAsync(rows, token).ConfigureAwait(false);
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
                log.Error($"GraphEntityMatch.ListForNode: unexpected failure nodeId={nodeId} user={userName}", ex);
                throw;
            }
        }

        [Description("Records the decision on a candidate entity match: confirm it as the same entity, reject " +
                     "it, or undo an earlier decision back to pending. Deciding the state already recorded " +
                     "changes nothing more. Confirmed matches merge the entities in graph views.")]
        [ServiceOperation("GraphEntityMatchDecide", OperationKind.Write, Idempotent = true)]
        public async Task<GraphEntityMatchDto> DecideAsync(
            [Description(
                "The decision: the numeric candidate id, the decision (2 Confirmed, 3 Rejected, 1 Pending to undo) and an optional note.")]
            GraphEntityMatchDecideDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("GraphEntityMatch", "Decide", userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted("GraphEntityMatch.Decide", decidePermissions);

                if (!Enum.IsDefined((GraphEntityMatchDecision)model.DecisionId))
                {
                    throw Invalid("GraphEntityMatch.Decide", nameof(model.DecisionId),
                        GraphResources.MatchDecisionInvalid, "DecisionIdInvalid");
                }

                var note = string.IsNullOrWhiteSpace(model.Note) ? null : model.Note.Trim();

                if (note is { Length: > MaximumNote })
                {
                    throw Invalid("GraphEntityMatch.Decide", nameof(model.Note), GraphResources.MatchNoteMaxLength,
                        "NoteMaximumLength", MaximumNote);
                }

                var repository = new GraphEntityMatchRepository(dbContext, tenantRegistryId);
                var current = await repository.GetByIdAsync(model.Id, token).ConfigureAwait(false);

                if (current is null)
                {
                    throw new NotFoundException(strings[GraphResources.MatchNotFound]);
                }

                if (current.DecisionId == model.DecisionId)
                {
                    throw new ConflictException(strings[GraphResources.MatchAlreadyDecided]);
                }

                var visible = await VisibleNodeIdsAsync([current.NodeIdA, current.NodeIdB], token)
                    .ConfigureAwait(false);

                if (visible.Count != 2)
                {
                    throw new NotFoundException(strings[GraphResources.MatchNotFound]);
                }

                await repository.DecideAsync(model.Id, (short)model.DecisionId,
                        model.DecisionId == (int)GraphEntityMatchDecision.Pending ? null : userName,
                        model.DecisionId == (int)GraphEntityMatchDecision.Pending ? null : note, token)
                    .ConfigureAwait(false);

                if (model.DecisionId == (int)GraphEntityMatchDecision.Pending)
                {
                    await new GraphEntityMatchRepository(dbContext, tenantRegistryId)
                        .UpdateDecidedDateClearedAsync(model.Id, token)
                        .ConfigureAwait(false);
                }

                await new RecomputeGraphEntityResolutionQuery(dbContext, tenantRegistryId).ExecuteAsync(token)
                    .ConfigureAwait(false);

                op.Entity((int)model.Id);
                op.Updated();

                var updated = await repository.GetByIdAsync(model.Id, token).ConfigureAwait(false);

                return (await MapAsync([updated], token).ConfigureAwait(false)).Single();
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
                log.Error($"GraphEntityMatch.Decide: unexpected failure user={userName}", ex);
                throw;
            }
        }

        private async Task<List<long>> VisibleNodeIdsAsync(IReadOnlyCollection<long> ids, CancellationToken token)
        {
            var nodes = await new GraphNodeRepository(dbContext, tenantRegistryId).GetByIdsAsync(ids, token)
                .ConfigureAwait(false);

            return
            [
                .. (await GraphViewerNodes.VisibleAsync(dbContext, tenantRegistryId, userName, nodes, token)
                    .ConfigureAwait(false)).Select(n => n.Id)
            ];
        }

        private async Task<List<GraphEntityMatchDto>> MapAsync(List<GraphEntityMatch> rows, CancellationToken token)
        {
            if (rows.Count == 0)
            {
                return [];
            }

            var ids = rows.SelectMany(r => new[] { r.NodeIdA, r.NodeIdB }).Distinct().ToList();
            var nodes = await new GraphNodeRepository(dbContext, tenantRegistryId).GetByIdsAsync(ids, token)
                .ConfigureAwait(false);

            var visible = (await GraphViewerNodes.VisibleAsync(dbContext, tenantRegistryId, userName, nodes, token)
                .ConfigureAwait(false)).ToDictionary(n => n.Id);

            return
            [
                .. from r in rows
                where visible.ContainsKey(r.NodeIdA) && visible.ContainsKey(r.NodeIdB)
                select new GraphEntityMatchDto
                {
                    Id = r.Id,
                    NodeIdA = r.NodeIdA,
                    KeyA = visible[r.NodeIdA].Key,
                    ValueA = visible[r.NodeIdA].Value,
                    NodeIdB = r.NodeIdB,
                    KeyB = visible[r.NodeIdB].Key,
                    ValueB = visible[r.NodeIdB].Value,
                    SourceId = r.SourceId,
                    Posterior = r.Posterior,
                    Evidence = r.Evidence,
                    DecisionId = r.DecisionId,
                    DecidedUser = r.DecidedUser,
                    DecidedDate = r.DecidedDate is null
                        ? null
                        : new DateTimeOffset(DateTime.SpecifyKind(r.DecidedDate.Value, DateTimeKind.Utc)),
                    DecisionNote = r.DecisionNote,
                    ResolvedEntityId = r.ResolvedEntityId,
                    CreatedDate = new DateTimeOffset(DateTime.SpecifyKind(r.CreatedDate, DateTimeKind.Utc))
                }
            ];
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

            throw new ForbiddenException(strings[GraphResources.PermissionDenied], required);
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