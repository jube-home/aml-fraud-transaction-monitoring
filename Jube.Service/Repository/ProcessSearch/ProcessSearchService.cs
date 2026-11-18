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

using System.Globalization;
using System.Linq.Expressions;
using System.Text;
using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Dto.Repository.ProcessSearch;
using Jube.Service.Exceptions.Repository.ProcessDefinition;
using Jube.Service.Repository.ProcessDefinition;
using Jube.Service.Security;
using LinqToDB;
using LinqToDB.Async;
using log4net;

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
        private static readonly string[] kindNames = ["NONE", "ROLE", "PERSON", "TIMER", "MESSAGE", "NONE"];

        private readonly DbContext dbContext;
        private readonly PermissionValidation permissionValidation;
        private readonly int tenantRegistryId;
        private readonly string userName;

        private ProcessSearchService(
            DbContext dbContext, string userName, int tenantRegistryId, PermissionValidation permissionValidation)
        {
            this.dbContext = dbContext;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
        }

        public static IReadOnlyList<int> RequiredPermissions => permissions;

        public static async Task<ProcessSearchService> CreateAsync(
            DbContext dbContext, string? userName, ILog log, CancellationToken token = default)
        {
            if (string.IsNullOrWhiteSpace(userName))
            {
                throw new NotAuthenticatedException("The request is not authenticated.");
            }

            var tenant = await UserInTenantRepository.GetTenantRegistryIdAsync(dbContext, userName, token)
                .ConfigureAwait(false) ?? throw new NotAuthenticatedException("The request is not authenticated.");

            return new ProcessSearchService(dbContext, userName, tenant,
                await PermissionValidation.CreateAsync(dbContext, userName, log, token).ConfigureAwait(false));
        }

        public async Task<ProcessSearchResultDto> SearchAsync(ProcessSearchQuery query, CancellationToken token = default)
        {
            Require();

            var state = (query.State ?? "all").Trim().ToLowerInvariant();

            if (state is not ("running" or "completed" or "all"))
            {
                throw new ValidationException("State must be running, completed or all.");
            }

            var sort = (query.Sort ?? "started").Trim().ToLowerInvariant();

            if (sort is not ("started" or "age" or "due" or "lastchange"))
            {
                throw new ValidationException("Sort must be started, age, due or lastChange.");
            }

            var limit = Math.Clamp(query.Limit ?? DefaultLimit, 1, MaximumLimit);
            var descending = query.Descending ?? true;

            var visible = await VisibleVersionsAsync(token).ConfigureAwait(false);
            var filtered = await FilterAsync(query, visible, state, token).ConfigureAwait(false);
            var unstated = await FilterAsync(query, visible, "all", token).ConfigureAwait(false);

            var holder = new CursorHolder();
            var ascending = sort == "age" ? descending : !descending;
            var parameter = Expression.Parameter(typeof(Data.Poco.ProcessInstance), "p");
            var key = SortKey(sort, parameter);
            var page = filtered;

            if (!string.IsNullOrWhiteSpace(query.Cursor))
            {
                (holder.Value, holder.Id) = DecodeCursor(query.Cursor, sort);

                page = page.Where(KeysetPredicate(key, parameter, holder, ascending));
            }

            var keySelector = Expression.Lambda<Func<Data.Poco.ProcessInstance, DateTime?>>(key, parameter);
            var ordered = ascending
                ? page.OrderBy(keySelector).ThenBy(o => o.Id)
                : page.OrderByDescending(keySelector).ThenByDescending(o => o.Id);

            var rows = await ordered.Take(limit + 1).ToListAsync(token).ConfigureAwait(false);
            var more = rows.Count > limit;

            rows = [.. rows.Take(limit)];

            var result = new ProcessSearchResultDto
            {
                Total = await filtered.CountAsync(token).ConfigureAwait(false)
            };

            if (more)
            {
                var last = rows[^1];

                result.NextCursor = EncodeCursor(sort, SortValue(sort, last), last.Id);
            }

            var names = await dbContext.ProcessDefinition
                .Where(w => w.TenantRegistryId == tenantRegistryId)
                .Select(s => new { s.DefinitionKey, s.Name }).ToListAsync(token).ConfigureAwait(false);

            var nameOf = names.GroupBy(n => n.DefinitionKey, StringComparer.Ordinal)
                .ToDictionary(g => g.Key, g => g.First().Name, StringComparer.Ordinal);

            var cases = await CasesAsync(rows, token).ConfigureAwait(false);

            result.Rows = [.. rows.Select(r =>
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
                    State = StateName(r.StateId),
                    StepName = r.CurrentStepName,
                    WaitingOnKind = r.WaitingOnKindId is { } kind && kind is >= 1 and <= 5 ? kindNames[kind] : null,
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
            })];

            result.ByState = [.. (await unstated.GroupBy(g => g.StateId)
                    .Select(s => new { s.Key, Count = s.Count() }).ToListAsync(token).ConfigureAwait(false))
                .GroupBy(g => StateName(g.Key))
                .Select(g => new ProcessSearchFacetDto { Name = g.Key, Count = g.Sum(x => x.Count) })
                .OrderBy(o => o.Name, StringComparer.Ordinal)];

            result.ByDefinition = [.. (await filtered.GroupBy(g => g.DefinitionKey)
                    .Select(s => new { s.Key, Count = s.Count() }).ToListAsync(token).ConfigureAwait(false))
                .OrderByDescending(o => o.Count).ThenBy(o => o.Key, StringComparer.Ordinal)
                .Select(s => new ProcessSearchFacetDto { Name = s.Key, Count = s.Count })];

            result.ByStep = [.. (await filtered.Where(w => w.CurrentStepName != null)
                    .GroupBy(g => g.CurrentStepName!).Select(s => new { s.Key, Count = s.Count() })
                    .ToListAsync(token).ConfigureAwait(false))
                .OrderByDescending(o => o.Count).ThenBy(o => o.Key, StringComparer.Ordinal)
                .Select(s => new ProcessSearchFacetDto { Name = s.Key, Count = s.Count })];

            return result;
        }

        public async Task<List<ProcessStatisticsRowDto>> StatisticsAsync(CancellationToken token = default)
        {
            Require();

            var visible = await VisibleVersionsAsync(token).ConfigureAwait(false);
            var since = DateTime.UtcNow.AddHours(-24);

            var tenant = dbContext.ProcessInstance
                .Where(w => w.TenantRegistryId == tenantRegistryId && visible.Contains(w.DefinitionVersionId));

            var steps = await tenant.Where(w => w.StateId == RunningState)
                .GroupBy(g => new { g.DefinitionKey, g.CurrentStepKey, g.CurrentStepName })
                .Select(s => new
                {
                    s.Key.DefinitionKey,
                    s.Key.CurrentStepKey,
                    s.Key.CurrentStepName,
                    Running = s.Count(),
                    Overdue = s.Count(c => c.Overdue),
                    Incidents = s.Count(c => c.HasIncident)
                }).ToListAsync(token).ConfigureAwait(false);

            var completed = (await tenant.Where(w => w.StateId == CompletedState && w.EndedDate >= since)
                    .GroupBy(g => g.DefinitionKey).Select(s => new { s.Key, Count = s.Count() })
                    .ToListAsync(token).ConfigureAwait(false))
                .ToDictionary(r => r.Key, r => r.Count, StringComparer.Ordinal);

            var ledger = (await dbContext.ProcessStepLedger
                    .Where(w => w.TenantRegistryId == tenantRegistryId && w.FinishedDate != null
                                                                       && w.ActivityId != null)
                    .GroupBy(g => new { g.DefinitionKey, g.ActivityId })
                    .Select(s => new
                    {
                        s.Key.DefinitionKey,
                        s.Key.ActivityId,
                        Seconds = s.Average(a => Sql.DateDiff(Sql.DateParts.Second, a.StartedDate, a.FinishedDate!.Value))
                    }).ToListAsync(token).ConfigureAwait(false))
                .ToDictionary(r => (r.DefinitionKey, r.ActivityId!), r => r.Seconds);

            var names = (await dbContext.ProcessDefinition.Where(w => w.TenantRegistryId == tenantRegistryId)
                    .Select(s => new { s.DefinitionKey, s.Name }).ToListAsync(token).ConfigureAwait(false))
                .GroupBy(n => n.DefinitionKey, StringComparer.Ordinal)
                .ToDictionary(g => g.Key, g => g.First().Name, StringComparer.Ordinal);

            var keys = steps.Select(s => s.DefinitionKey).Union(completed.Keys).Distinct(StringComparer.Ordinal)
                .OrderBy(k => k, StringComparer.Ordinal);

            var rows = new List<ProcessStatisticsRowDto>();

            foreach (var key in keys)
            {
                var own = steps.Where(s => s.DefinitionKey == key).ToList();
                var name = names.GetValueOrDefault(key, key);

                rows.Add(new ProcessStatisticsRowDto
                {
                    DefinitionKey = key,
                    DefinitionName = name,
                    Running = own.Sum(s => s.Running),
                    CompletedLast24Hours = completed.GetValueOrDefault(key),
                    Overdue = own.Sum(s => s.Overdue),
                    Incidents = own.Sum(s => s.Incidents)
                });

                foreach (var step in own.Where(s => s.CurrentStepKey is not null)
                             .OrderByDescending(s => s.Running).ThenBy(s => s.CurrentStepName, StringComparer.Ordinal))
                {
                    rows.Add(new ProcessStatisticsRowDto
                    {
                        DefinitionKey = key,
                        DefinitionName = name,
                        StepKey = step.CurrentStepKey,
                        StepName = step.CurrentStepName,
                        Running = step.Running,
                        Overdue = step.Overdue,
                        Incidents = step.Incidents,
                        AverageMinutesInStep = ledger.TryGetValue((key, step.CurrentStepKey!), out var seconds)
                            ? Math.Round((double)seconds / 60d, 2)
                            : null
                    });
                }
            }

            return rows;
        }

        private async Task<IQueryable<Data.Poco.ProcessInstance>> FilterAsync(
            ProcessSearchQuery query, List<int> visible, string state, CancellationToken token)
        {
            var filtered = dbContext.ProcessInstance
                .Where(w => w.TenantRegistryId == tenantRegistryId && visible.Contains(w.DefinitionVersionId));

            filtered = state switch
            {
                "running" => filtered.Where(w => w.StateId == RunningState),
                "completed" => filtered.Where(w => w.StateId != RunningState),
                _ => filtered
            };

            if (!string.IsNullOrWhiteSpace(query.DefinitionKey))
            {
                var definitionKey = query.DefinitionKey.Trim();

                filtered = filtered.Where(w => w.DefinitionKey == definitionKey);
            }

            if (!string.IsNullOrWhiteSpace(query.BusinessKey))
            {
                var businessKey = query.BusinessKey.Trim();

                filtered = filtered.Where(w => w.BusinessKey == businessKey);
            }

            if (!string.IsNullOrWhiteSpace(query.CaseKeyValue))
            {
                var value = query.CaseKeyValue.Trim();

                var caseKeys = (await (from c in dbContext.Case
                                       join w in dbContext.CaseWorkflow on c.CaseWorkflowGuid equals w.Guid
                                       from m in dbContext.EntityAnalysisModel.Where(m => m.Id == w.EntityAnalysisModelId)
                                           .DefaultIfEmpty()
                                       where c.CaseKeyValue == value && (w.TenantRegistryId ?? m.TenantRegistryId) == tenantRegistryId
                                                                     && (w.Deleted == 0 || w.Deleted == null)
                                       select c.Id).Take(MaximumCaseKeyMatches).ToListAsync(token).ConfigureAwait(false))
                    .Select(id => id.ToString(CultureInfo.InvariantCulture)).ToList();

                filtered = filtered.Where(w => caseKeys.Contains(w.BusinessKey));
            }

            if (!string.IsNullOrWhiteSpace(query.StartedUser))
            {
                var startedUser = query.StartedUser.Trim();

                filtered = filtered.Where(w => w.StartedUser == startedUser);
            }

            if (!string.IsNullOrWhiteSpace(query.WaitingOn))
            {
                var waiting = query.WaitingOn.Trim();

                if (waiting.StartsWith("role:", StringComparison.OrdinalIgnoreCase)
                    || waiting.StartsWith("user:", StringComparison.OrdinalIgnoreCase))
                {
                    var name = waiting[5..].Trim();
                    var kind = waiting.StartsWith("role:", StringComparison.OrdinalIgnoreCase) ? 1 : 2;

                    filtered = filtered.Where(w => w.StateId == RunningState && w.WaitingOnKindId == kind
                                                                              && w.WaitingOnName == name);
                    waiting = string.Empty;
                }

                switch (waiting.ToLowerInvariant())
                {
                    case "":
                        break;
                    case "me":
                        var me = userName;
                        var role = await (from u in dbContext.UserRegistry
                                          join r in dbContext.RoleRegistry on u.RoleRegistryGuid equals r.Guid
                                          where u.Name == me && r.TenantRegistryId == tenantRegistryId
                                          select r.Name).FirstOrDefaultAsync(token).ConfigureAwait(false);

                        filtered = filtered.Where(w => w.StateId == RunningState
                                                       && ((w.WaitingOnKindId == 2 && w.WaitingOnName == me)
                                                           || (w.WaitingOnKindId == 1 && role != null
                                                               && w.WaitingOnName == role)));

                        break;
                    case "any":
                        filtered = filtered.Where(w => w.StateId == RunningState
                                                       && (w.WaitingOnKindId == 1 || w.WaitingOnKindId == 2));

                        break;
                    case "none":
                        filtered = filtered.Where(w => w.WaitingOnKindId == null || w.WaitingOnKindId == 5);

                        break;
                    default:
                        throw new ValidationException("WaitingOn must be me, any, none, role:NAME or user:NAME.");
                }
            }

            if (!string.IsNullOrWhiteSpace(query.StepKey))
            {
                var stepKey = query.StepKey.Trim();

                filtered = filtered.Where(w => w.CurrentStepKey == stepKey || w.CurrentStepName == stepKey);
            }

            if (query.Overdue is { } overdue)
            {
                filtered = filtered.Where(w => w.Overdue == overdue);
            }

            if (query.HasIncident is { } hasIncident)
            {
                filtered = filtered.Where(w => w.HasIncident == hasIncident);
            }

            if (query.StartedFrom is { } startedFrom)
            {
                filtered = filtered.Where(w => w.CreatedDate >= startedFrom);
            }

            if (query.StartedTo is { } startedTo)
            {
                var startedBefore = startedTo.TimeOfDay == TimeSpan.Zero ? startedTo.AddDays(1) : startedTo;

                filtered = filtered.Where(w => w.CreatedDate < startedBefore);
            }

            if (query.EndedFrom is { } endedFrom)
            {
                filtered = filtered.Where(w => w.EndedDate >= endedFrom);
            }

            if (query.EndedTo is { } endedTo)
            {
                var endedBefore = endedTo.TimeOfDay == TimeSpan.Zero ? endedTo.AddDays(1) : endedTo;

                filtered = filtered.Where(w => w.EndedDate < endedBefore);
            }

            return filtered;
        }

        private async Task<List<int>> VisibleVersionsAsync(CancellationToken token)
        {
            var versions = await (from v in dbContext.ProcessDefinitionVersion
                                  join d in dbContext.ProcessDefinition on v.ProcessDefinitionId equals d.Id
                                  where d.TenantRegistryId == tenantRegistryId
                                  select new { v.Id, v.RequiredPermissionsJson })
                .ToListAsync(token).ConfigureAwait(false);

            var visible = versions
                .Where(v => permissionValidation.HoldsAll(ProcessDefinitionMapper.ToIntList(v.RequiredPermissionsJson)))
                .Select(v => v.Id).ToList();

            return visible.Count == 0 ? [-1] : visible;
        }

        private async Task<Dictionary<string, CaseMatch>> CasesAsync(
            List<Data.Poco.ProcessInstance> rows, CancellationToken token)
        {
            var ids = rows.Select(r => int.TryParse(r.BusinessKey, NumberStyles.None, CultureInfo.InvariantCulture,
                    out var id) ? id : (int?)null)
                .Where(i => i is not null).Select(i => i!.Value).Distinct().ToList();

            if (ids.Count == 0)
            {
                return [];
            }

            var found = await (from c in dbContext.Case
                               join w in dbContext.CaseWorkflow on c.CaseWorkflowGuid equals w.Guid
                               from m in dbContext.EntityAnalysisModel.Where(m => m.Id == w.EntityAnalysisModelId)
                                   .DefaultIfEmpty()
                               where ids.Contains(c.Id) && (w.TenantRegistryId ?? m.TenantRegistryId) == tenantRegistryId
                                                         && (w.Deleted == 0 || w.Deleted == null)
                               select new CaseMatch { Id = c.Id, CaseKeyValue = c.CaseKeyValue })
                .ToListAsync(token).ConfigureAwait(false);

            return found.GroupBy(f => f.Id.ToString(CultureInfo.InvariantCulture))
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
        }

        private static Expression SortKey(string sort, ParameterExpression parameter)
        {
            var created = Expression.Convert(Expression.Property(parameter, nameof(Data.Poco.ProcessInstance.CreatedDate)),
                typeof(DateTime?));

            return sort switch
            {
                "due" => Expression.Coalesce(
                    Expression.Property(parameter, nameof(Data.Poco.ProcessInstance.DueDate)),
                    Expression.Constant(noDueDate, typeof(DateTime?))),
                "lastchange" => Expression.Coalesce(
                    Expression.Property(parameter, nameof(Data.Poco.ProcessInstance.LastChangeDate)), created),
                _ => created
            };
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

        private static Expression<Func<Data.Poco.ProcessInstance, bool>> KeysetPredicate(
            Expression key, ParameterExpression parameter, CursorHolder holder, bool ascending)
        {
            var value = Expression.Convert(Expression.Property(Expression.Constant(holder), nameof(CursorHolder.Value)),
                typeof(DateTime?));
            var id = Expression.Property(Expression.Constant(holder), nameof(CursorHolder.Id));
            var rowId = Expression.Property(parameter, nameof(Data.Poco.ProcessInstance.Id));

            var beyond = ascending ? Expression.GreaterThan(key, value) : Expression.LessThan(key, value);
            var tie = ascending ? Expression.GreaterThan(rowId, id) : Expression.LessThan(rowId, id);

            return Expression.Lambda<Func<Data.Poco.ProcessInstance, bool>>(
                Expression.OrElse(beyond, Expression.AndAlso(Expression.Equal(key, value), tie)), parameter);
        }

        private static string EncodeCursor(string sort, DateTime value, long id)
        {
            var text = $"{sort}|{value.Ticks.ToString(CultureInfo.InvariantCulture)}|{id.ToString(CultureInfo.InvariantCulture)}";

            return Convert.ToBase64String(Encoding.UTF8.GetBytes(text)).Replace('+', '-').Replace('/', '_')
                .TrimEnd('=');
        }

        private static (DateTime Value, long Id) DecodeCursor(string cursor, string sort)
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
            catch (Exception ex) when (ex is FormatException or ArgumentException or OverflowException)
            {
            }

            throw new ValidationException("The cursor is not valid for this sort; start again from the first page.");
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

        private void Require()
        {
            if (!permissionValidation.ActiveUser || !permissionValidation.Validate(permissions))
            {
                throw new ForbiddenException("The permission needed to search processes is not held.", permissions);
            }
        }

        private sealed class CursorHolder
        {
            public DateTime Value { get; set; }
            public long Id { get; set; }
        }

        private sealed class CaseMatch
        {
            public int Id { get; set; }
            public string? CaseKeyValue { get; set; }
        }
    }
}
