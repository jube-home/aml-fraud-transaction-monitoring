/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using Jube.Service.Agent.Models;
using System.ComponentModel;
using System.Globalization;
using System.Text;
using FluentValidation.Results;
using Jube.Data.Context;
using Jube.Data.Query.GetProcessDefinitionVersionPermissionsQuery;
using Jube.Data.Query.GetProcessInstanceStatisticsQuery;
using Jube.Data.Query.GetProcessVisibleCasesByIdsQuery;
using Jube.Data.Query.SearchProcessInstancesQuery;
using Jube.Data.Query.SearchProcessInstancesQuery.Models;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Dto.Repository.ProcessSearch;
using Jube.Resources;
using Jube.Service.Exceptions.Repository.Process;
using Jube.Service.Observability;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.ProcessDefinition;
using Jube.Service.Repository.ProcessSearch.Models;
using Jube.Service.Security;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Repository.ProcessSearch
{
    public sealed class ProcessSearchService
    {
        public const int ViewPermission = 82;
        public const int DefaultLimit = 50;
        public const int MaximumLimit = 200;
        public const int MaximumCaseKeyMatches = 1000;
        private const short RunningState = 1;
        private const short CompletedState = 2;

        private static readonly int[] permissions = [ViewPermission];
        private static readonly DateTime noDueDate = new(9999, 1, 1, 0, 0, 0, DateTimeKind.Unspecified);

        private readonly ILog auditLog;
        private readonly DbContext dbContext;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly string userName;

        private ProcessSearchService(DbContext dbContext, string userName, int tenantRegistryId,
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

        public static Task<ProcessSearchService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<ProcessSearchService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus, ILog auditLog,
            CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(ProcessSearchResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("ProcessSearch.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[ProcessSearchResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"ProcessSearch.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[ProcessSearchResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new ProcessSearchService(dbContext, userName, resolvedTenantRegistryId.Value, permissionValidation,
                log, auditLog,
                serviceChangeBus, strings);
        }

        [Description("Searches process instances by state (running, completed or all), process, business key, " +
                     "case, starter, who they wait on, step, overdue and incident, and returns the matches, " +
                     "capped by the optional limit. Use ProcessInstanceList for the plain list and this to " +
                     "filter.")]
        [ServiceOperation("ProcessSearchList", OperationKind.Read, Idempotent = true)]
        public async Task<ProcessSearchResultDto> SearchAsync(
            [Description(
                "The filters, all optional: state, definition key, business key, case key value, started user, waiting on (me, any or none), step key, overdue and has-incident flags, and a limit.")]
            ProcessSearchRequestDto query,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("ProcessSearch", "Search", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted("ProcessSearch.Search");

                var state = (query.State ?? "all").Trim().ToLowerInvariant();

                if (state is not ("running" or "completed" or "all"))
                {
                    throw Invalid("State", ProcessSearchResources.StateInvalid, "StateInvalid");
                }

                var sort = (query.Sort ?? "started").Trim().ToLowerInvariant();

                if (sort is not ("started" or "age" or "due" or "lastchange"))
                {
                    throw Invalid("Sort", ProcessSearchResources.SortInvalid, "SortInvalid");
                }

                var limit = Math.Clamp(query.Limit ?? DefaultLimit, 1, MaximumLimit);
                var descending = query.Descending ?? true;

                var visible = await VisibleVersionsAsync(token).ConfigureAwait(false);
                var ascending = sort == "age" ? descending : !descending;

                var filter = BuildFilter(query, visible, state, sort, ascending, limit);

                if (!string.IsNullOrWhiteSpace(query.Cursor))
                {
                    var (cursorValue, cursorId) = DecodeCursor(query.Cursor, sort);

                    filter.CursorValue = cursorValue;
                    filter.CursorId = cursorId;
                }

                var found = await new SearchProcessInstancesQuery(dbContext, tenantRegistryId, userName)
                    .ExecuteAsync(filter, token).ConfigureAwait(false);

                var rows = found.Rows;

                var result = new ProcessSearchResultDto
                {
                    Total = found.Total
                };

                if (found.More)
                {
                    var last = rows[^1];

                    result.NextCursor = EncodeCursor(sort, SortValue(sort, last), last.Id);
                }

                var nameOf = (await new ProcessDefinitionRepository(dbContext, tenantRegistryId, userName)
                        .ListAsync(token)
                        .ConfigureAwait(false))
                    .GroupBy(n => n.DefinitionKey, StringComparer.Ordinal)
                    .ToDictionary(g => g.Key, g => g.First().Name, StringComparer.Ordinal);

                var cases = await CasesAsync(rows, token).ConfigureAwait(false);

                result.Rows =
                [
                    .. rows.Select(r =>
                    {
                        cases.TryGetValue(r.BusinessKey, out var caseRow);

                        return new ProcessSearchRowDto
                        {
                            InstanceId = r.Id,
                            DefinitionKey = r.DefinitionKey,
                            DefinitionName = nameOf.GetValueOrDefault(r.DefinitionKey, r.DefinitionKey),
                            BusinessKey = r.BusinessKey,
                            CaseId = caseRow?.Id,
                            CaseKeyValue = caseRow?.CaseKeyValue,
                            StateId = r.StateId is RunningState or CompletedState
                                ? r.StateId
                                : (int)ProcessSearchRowState.Cancelled,
                            StepName = r.CurrentStepName,
                            WaitingOnKindId = r.WaitingOnKindId is { } kind and >= 1 and <= 5 ? kind : null,
                            WaitingOnName = r.WaitingOnName,
                            WaitingSince = r.WaitingSince,
                            DueDate = r.DueDate,
                            Overdue = r.Overdue,
                            HasIncident = r.HasIncident,
                            StartedUser = r.StartedUser,
                            CreatedDate = r.CreatedDate,
                            EndedDate = r.EndedDate,
                            Outcome = r.Outcome,
                            MirroredDate = r.MirroredDate,
                            StartedVia = r.StartedVia
                        };
                    })
                ];

                result.ByState =
                [
                    .. found.ByState
                        .GroupBy(g => StateName(g.StateId))
                        .Select(g => new ProcessSearchFacetDto { Name = g.Key, Count = g.Sum(x => x.Count) })
                        .OrderBy(o => o.Name, StringComparer.Ordinal)
                ];

                result.ByDefinition =
                [
                    .. found.ByDefinition
                        .OrderByDescending(o => o.Count).ThenBy(o => o.Name, StringComparer.Ordinal)
                        .Select(s => new ProcessSearchFacetDto { Name = s.Name, Count = s.Count })
                ];

                result.ByStep =
                [
                    .. found.ByStep
                        .OrderByDescending(o => o.Count).ThenBy(o => o.Name, StringComparer.Ordinal)
                        .Select(s => new ProcessSearchFacetDto { Name = s.Name, Count = s.Count })
                ];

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
                log.Error($"ProcessSearch.Search: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Counts, for every process and each of its steps, the instances running, overdue and with " +
                     "an incident, instances finished in the last 24 hours and the average minutes a step " +
                     "takes.")]
        [ServiceOperation("ProcessSearchGetStatistics", OperationKind.Read, Idempotent = true)]
        public async Task<List<ProcessSearchStatisticsRowDto>> StatisticsAsync(CancellationToken token = default)
        {
            using var op = OperationScope.Start("ProcessSearch", "Statistics", userName, tenantRegistryId, auditLog,
                log,
                serviceChangeBus);

            try
            {
                EnsurePermitted("ProcessSearch.Statistics");

                var visible = await VisibleVersionsAsync(token).ConfigureAwait(false);
                var since = DateTime.UtcNow.AddHours(-24);

                var statistics = await new GetProcessInstanceStatisticsQuery(dbContext, tenantRegistryId)
                    .ExecuteAsync(visible, since, token).ConfigureAwait(false);

                var steps = statistics.Steps;

                var completed = statistics.Completed
                    .ToDictionary(r => r.DefinitionKey, r => r.Count, StringComparer.Ordinal);

                var ledger = statistics.Durations
                    .ToDictionary(r => (r.DefinitionKey, r.ActivityId!), r => r.Seconds);

                var names = (await new ProcessDefinitionRepository(dbContext, tenantRegistryId, userName)
                        .ListAsync(token)
                        .ConfigureAwait(false))
                    .GroupBy(n => n.DefinitionKey, StringComparer.Ordinal)
                    .ToDictionary(g => g.Key, g => g.First().Name, StringComparer.Ordinal);

                var keys = steps.Select(s => s.DefinitionKey).Union(completed.Keys).Distinct(StringComparer.Ordinal)
                    .OrderBy(k => k, StringComparer.Ordinal);

                var rows = new List<ProcessSearchStatisticsRowDto>();

                foreach (var key in keys)
                {
                    var own = steps.Where(s => s.DefinitionKey == key).ToList();
                    var name = names.GetValueOrDefault(key, key);

                    rows.Add(new ProcessSearchStatisticsRowDto
                    {
                        DefinitionKey = key,
                        DefinitionName = name,
                        Running = own.Sum(s => s.Running),
                        CompletedLast24Hours = completed.GetValueOrDefault(key),
                        Overdue = own.Sum(s => s.Overdue),
                        Incidents = own.Sum(s => s.Incidents)
                    });

                    rows.AddRange(own.Where(s => s.CurrentStepKey is not null)
                        .OrderByDescending(s => s.Running).ThenBy(s => s.CurrentStepName, StringComparer.Ordinal)
                        .Select(step => new ProcessSearchStatisticsRowDto
                        {
                            DefinitionKey = key,
                            DefinitionName = name,
                            StepKey = step.CurrentStepKey,
                            StepName = step.CurrentStepName,
                            Running = step.Running,
                            Overdue = step.Overdue,
                            Incidents = step.Incidents,
                            AverageMinutesInStep = ledger.TryGetValue((key, step.CurrentStepKey!), out var seconds) &&
                                                   seconds.HasValue
                                ? Math.Round(seconds.Value / 60d, 2)
                                : null
                        }));
                }

                return rows;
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
                log.Error($"ProcessSearch.Statistics: unexpected failure user={userName}", ex);
                throw;
            }
        }

        private SearchProcessInstancesFilter BuildFilter(ProcessSearchRequestDto query, List<int> visible,
            string state, string sort, bool ascending, int limit)
        {
            var filter = new SearchProcessInstancesFilter
            {
                DefinitionVersionIds = visible,
                Running = state switch
                {
                    "running" => true,
                    "completed" => false,
                    _ => null
                },
                DefinitionKey = string.IsNullOrWhiteSpace(query.DefinitionKey) ? null : query.DefinitionKey.Trim(),
                BusinessKey = string.IsNullOrWhiteSpace(query.BusinessKey) ? null : query.BusinessKey.Trim(),
                CaseKeyValue = string.IsNullOrWhiteSpace(query.CaseKeyValue) ? null : query.CaseKeyValue.Trim(),
                MaximumCaseKeyMatches = MaximumCaseKeyMatches,
                StartedUser = string.IsNullOrWhiteSpace(query.StartedUser) ? null : query.StartedUser.Trim(),
                StepKey = string.IsNullOrWhiteSpace(query.StepKey) ? null : query.StepKey.Trim(),
                Overdue = query.Overdue,
                HasIncident = query.HasIncident,
                StartedFrom = query.StartedFrom,
                StartedBefore = query.StartedTo is { } startedTo
                    ? startedTo.TimeOfDay == TimeSpan.Zero ? startedTo.AddDays(1) : startedTo
                    : null,
                EndedFrom = query.EndedFrom,
                EndedBefore = query.EndedTo is { } endedTo
                    ? endedTo.TimeOfDay == TimeSpan.Zero ? endedTo.AddDays(1) : endedTo
                    : null,
                Sort = sort switch
                {
                    "due" => SearchProcessInstancesSort.Due,
                    "lastchange" => SearchProcessInstancesSort.LastChange,
                    _ => SearchProcessInstancesSort.Started
                },
                NoDueDate = noDueDate,
                Ascending = ascending,
                Limit = limit
            };

            if (string.IsNullOrWhiteSpace(query.WaitingOn))
            {
                return filter;
            }

            var waiting = query.WaitingOn.Trim();

            if (waiting.StartsWith("role:", StringComparison.OrdinalIgnoreCase)
                || waiting.StartsWith("user:", StringComparison.OrdinalIgnoreCase))
            {
                filter.WaitingOn = waiting.StartsWith("role:", StringComparison.OrdinalIgnoreCase)
                    ? SearchProcessInstancesWaitingOn.Role
                    : SearchProcessInstancesWaitingOn.User;

                filter.WaitingOnName = waiting[5..].Trim();

                return filter;
            }

            filter.WaitingOn = waiting.ToLowerInvariant() switch
            {
                "" => SearchProcessInstancesWaitingOn.Unfiltered,
                "me" => SearchProcessInstancesWaitingOn.Me,
                "any" => SearchProcessInstancesWaitingOn.Any,
                "none" => SearchProcessInstancesWaitingOn.None,
                _ => throw Invalid("WaitingOn", ProcessSearchResources.WaitingOnInvalid, "WaitingOnInvalid")
            };

            return filter;
        }

        private async Task<List<int>> VisibleVersionsAsync(CancellationToken token)
        {
            var versions = await new GetProcessDefinitionVersionPermissionsQuery(dbContext, tenantRegistryId)
                .ExecuteAsync(token).ConfigureAwait(false);

            var visible = versions
                .Where(v => permissionValidation.HoldsAll(ProcessDefinitionMapper.ToIntList(v.RequiredPermissionsJson)))
                .Select(v => v.Id).ToList();

            return visible.Count == 0 ? [-1] : visible;
        }

        private async Task<Dictionary<string, ProcessSearchCaseMatch>> CasesAsync(
            List<Data.Poco.ProcessInstance> rows, CancellationToken token)
        {
            var ids = rows.Select(r => int.TryParse(r.BusinessKey, NumberStyles.None, CultureInfo.InvariantCulture,
                    out var id)
                    ? id
                    : (int?)null)
                .Where(i => i is not null).Select(i => i!.Value).Distinct().ToList();

            if (ids.Count == 0)
            {
                return [];
            }

            var found = (await new GetProcessVisibleCasesByIdsQuery(dbContext, tenantRegistryId, userName)
                    .ExecuteAsync(ids, token).ConfigureAwait(false))
                .Select(c => new ProcessSearchCaseMatch { Id = c.Id, CaseKeyValue = c.CaseKeyValue })
                .ToList();

            return found.GroupBy(f => f.Id.ToString(CultureInfo.InvariantCulture))
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
        }

        private static DateTime SortValue(string sort, Data.Poco.ProcessInstance row)
        {
            return sort switch
            {
                "due" => row.DueDate ?? noDueDate,
                "lastchange" => row.LastChangeDate ?? row.CreatedDate,
                _ => row.CreatedDate
            };
        }

        private static string EncodeCursor(string sort, DateTime value, long id)
        {
            var text =
                $"{sort}|{value.Ticks.ToString(CultureInfo.InvariantCulture)}|{id.ToString(CultureInfo.InvariantCulture)}";

            return Convert.ToBase64String(Encoding.UTF8.GetBytes(text)).Replace('+', '-').Replace('/', '_')
                .TrimEnd('=');
        }

        private (DateTime Value, long Id) DecodeCursor(string cursor, string sort)
        {
            try
            {
                var padded = cursor.Replace('-', '+').Replace('_', '/');

                padded = padded.PadRight(padded.Length + (4 - padded.Length % 4) % 4, '=');

                var parts = Encoding.UTF8.GetString(Convert.FromBase64String(padded)).Split('|');

                if (parts.Length == 3 && parts[0] == sort)
                {
                    return (new DateTime(long.Parse(parts[1], CultureInfo.InvariantCulture), DateTimeKind.Unspecified),
                        long.Parse(parts[2], CultureInfo.InvariantCulture));
                }
            }
            // codeql[cs/empty-catch-block]
            catch (Exception ex) when (ex is FormatException or ArgumentException or OverflowException)
            {
            }

            throw Invalid("Cursor", ProcessSearchResources.CursorInvalid, "CursorInvalid");
        }

        private static string StateName(short state)
        {
            return state switch
            {
                RunningState => "RUNNING",
                CompletedState => "COMPLETED",
                _ => "CANCELLED"
            };
        }

        private void EnsurePermitted(string op)
        {
            if (permissionValidation.ActiveUser && permissionValidation.Validate(permissions))
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"{op}: permission denied user={userName} specs=[{string.Join(",", permissions)}]");
            }

            throw new ForbiddenException(strings[ProcessSearchResources.PermissionDenied], permissions);
        }

        private DtoValidationException Invalid(string propertyName, string resourceKey, string errorCode,
            params object[] arguments)
        {
            if (log.IsWarnEnabled)
            {
                log.Warn($"ProcessSearch: validation failed user={userName} props=[{propertyName}] code={errorCode}");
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