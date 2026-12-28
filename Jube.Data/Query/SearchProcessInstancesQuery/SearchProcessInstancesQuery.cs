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

namespace Jube.Data.Query.SearchProcessInstancesQuery
{
    using System;
    using System.Globalization;
    using System.Linq;
    using System.Linq.Expressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using Helpers;
    using LinqToDB.Async;
    using Models;
    using Poco;

    public class SearchProcessInstancesQuery(DbContext dbContext, int tenantRegistryId, string userName)
    {
        private const short RunningState = 1;

        public async Task<SearchProcessInstancesQueryDto> ExecuteAsync(SearchProcessInstancesFilter filter,
            CancellationToken token = default)
        {
            var filtered = await FilterAsync(filter, filter.Running, token).ConfigureAwait(false);
            var unstated = await FilterAsync(filter, null, token).ConfigureAwait(false);

            var parameter = Expression.Parameter(typeof(ProcessInstance), "p");
            var key = SortKey(filter, parameter);
            var page = filtered;

            if (filter.CursorValue.HasValue && filter.CursorId.HasValue)
            {
                page = page.Where(KeysetPredicate(key, parameter, filter.CursorValue.Value, filter.CursorId.Value,
                    filter.Ascending));
            }

            var keySelector = Expression.Lambda<Func<ProcessInstance, DateTime?>>(key, parameter);

            var ordered = filter.Ascending
                ? page.OrderBy(keySelector).ThenBy(o => o.Id)
                : page.OrderByDescending(keySelector).ThenByDescending(o => o.Id);

            var rows = await ordered.Take(filter.Limit + 1).ToListAsync(token).ConfigureAwait(false);

            var result = new SearchProcessInstancesQueryDto
            {
                More = rows.Count > filter.Limit,
                Rows = [.. rows.Take(filter.Limit)],
                Total = await filtered.CountAsync(token).ConfigureAwait(false),
                ByState = await unstated.GroupBy(g => g.StateId)
                    .Select(s => new SearchProcessInstancesQueryStateDto { StateId = s.Key, Count = s.Count() })
                    .ToListAsync(token).ConfigureAwait(false),
                ByDefinition = await filtered.GroupBy(g => g.DefinitionKey)
                    .Select(s => new SearchProcessInstancesQueryFacetDto { Name = s.Key, Count = s.Count() })
                    .ToListAsync(token).ConfigureAwait(false),
                ByStep = await filtered.Where(w => w.CurrentStepName != null)
                    .GroupBy(g => g.CurrentStepName)
                    .Select(s => new SearchProcessInstancesQueryFacetDto { Name = s.Key, Count = s.Count() })
                    .ToListAsync(token).ConfigureAwait(false)
            };

            return result;
        }

        private async Task<IQueryable<ProcessInstance>> FilterAsync(SearchProcessInstancesFilter filter,
            bool? running, CancellationToken token)
        {
            var visible = filter.DefinitionVersionIds.ToList();

            var filtered = dbContext.ProcessInstance
                .Where(w => w.TenantRegistryId == tenantRegistryId && visible.Contains(w.DefinitionVersionId));

            filtered = running switch
            {
                true => filtered.Where(w => w.StateId == RunningState),
                // codeql[cs/constant-condition]
                false => filtered.Where(w => w.StateId != RunningState),
                _ => filtered
            };

            var hidden = ProcessCaseScope.HiddenBusinessKeys(dbContext, tenantRegistryId, userName);

            filtered = filtered.Where(w => !hidden.Contains(w.BusinessKey));

            if (filter.DefinitionKey != null)
            {
                var definitionKey = filter.DefinitionKey;

                filtered = filtered.Where(w => w.DefinitionKey == definitionKey);
            }

            if (filter.BusinessKey != null)
            {
                var businessKey = filter.BusinessKey;

                filtered = filtered.Where(w => w.BusinessKey == businessKey);
            }

            if (filter.CaseKeyValue != null)
            {
                var value = filter.CaseKeyValue;

                var caseKeys = (await ProcessCaseScope.VisibleCases(dbContext, tenantRegistryId, userName)
                        .Where(c => c.CaseKeyValue == value).Select(c => c.Id)
                        .Take(filter.MaximumCaseKeyMatches).ToListAsync(token).ConfigureAwait(false))
                    .Select(id => id.ToString(CultureInfo.InvariantCulture)).ToList();

                filtered = filtered.Where(w => caseKeys.Contains(w.BusinessKey));
            }

            if (filter.StartedUser != null)
            {
                var startedUser = filter.StartedUser;

                filtered = filtered.Where(w => w.StartedUser == startedUser);
            }

            switch (filter.WaitingOn)
            {
                case SearchProcessInstancesWaitingOn.Role:
                case SearchProcessInstancesWaitingOn.User:
                    var name = filter.WaitingOnName;
                    var kind = filter.WaitingOn == SearchProcessInstancesWaitingOn.Role ? 1 : 2;

                    filtered = filtered.Where(w => w.StateId == RunningState && w.WaitingOnKindId == kind
                                                                             && w.WaitingOnName == name);

                    break;
                case SearchProcessInstancesWaitingOn.Me:
                    var me = userName;

                    var role = await (from u in dbContext.UserRegistry
                        join r in dbContext.RoleRegistry on u.RoleRegistryGuid equals r.Guid
                        where u.Name == me && r.TenantRegistryId == tenantRegistryId
                                           && (r.Deleted == 0 || r.Deleted == null)
                        select r.Name).FirstOrDefaultAsync(token).ConfigureAwait(false);

                    filtered = filtered.Where(w => w.StateId == RunningState);

                    filtered = role != null
                        ? filtered.Where(w => (w.WaitingOnKindId == 2 && w.WaitingOnName == me)
                                              || (w.WaitingOnKindId == 1 && w.WaitingOnName == role))
                        : filtered.Where(w => w.WaitingOnKindId == 2 && w.WaitingOnName == me);

                    break;
                case SearchProcessInstancesWaitingOn.Any:
                    filtered = filtered.Where(w => w.StateId == RunningState
                                                   && (w.WaitingOnKindId == 1 || w.WaitingOnKindId == 2));

                    break;
                case SearchProcessInstancesWaitingOn.None:
                    filtered = filtered.Where(w => w.WaitingOnKindId == null || w.WaitingOnKindId == 5);

                    break;
                case SearchProcessInstancesWaitingOn.Unfiltered:
                default:
                    break;
            }

            if (filter.StepKey != null)
            {
                var stepKey = filter.StepKey;

                filtered = filtered.Where(w => w.CurrentStepKey == stepKey || w.CurrentStepName == stepKey);
            }

            if (filter.Overdue is { } overdue)
            {
                filtered = filtered.Where(w => w.Overdue == overdue);
            }

            if (filter.HasIncident is { } hasIncident)
            {
                filtered = filtered.Where(w => w.HasIncident == hasIncident);
            }

            if (filter.StartedFrom is { } startedFrom)
            {
                filtered = filtered.Where(w => w.CreatedDate >= startedFrom);
            }

            if (filter.StartedBefore is { } startedBefore)
            {
                filtered = filtered.Where(w => w.CreatedDate < startedBefore);
            }

            if (filter.EndedFrom is { } endedFrom)
            {
                filtered = filtered.Where(w => w.EndedDate >= endedFrom);
            }

            if (filter.EndedBefore is { } endedBefore)
            {
                filtered = filtered.Where(w => w.EndedDate < endedBefore);
            }

            return filtered;
        }

        private static Expression SortKey(SearchProcessInstancesFilter filter, ParameterExpression parameter)
        {
            var created = Expression.Convert(Expression.Property(parameter, nameof(ProcessInstance.CreatedDate)),
                typeof(DateTime?));

            return filter.Sort switch
            {
                SearchProcessInstancesSort.Due => Expression.Coalesce(
                    Expression.Property(parameter, nameof(ProcessInstance.DueDate)),
                    Expression.Constant(filter.NoDueDate, typeof(DateTime?))),
                SearchProcessInstancesSort.LastChange => Expression.Coalesce(
                    Expression.Property(parameter, nameof(ProcessInstance.LastChangeDate)), created),
                _ => created
            };
        }

        private static Expression<Func<ProcessInstance, bool>> KeysetPredicate(Expression key,
            ParameterExpression parameter, DateTime cursorValue, long cursorId, bool ascending)
        {
            var holder = new SearchProcessInstancesCursor { Value = cursorValue, Id = cursorId };

            var value = Expression.Convert(
                Expression.Property(Expression.Constant(holder), nameof(SearchProcessInstancesCursor.Value)),
                typeof(DateTime?));

            var id = Expression.Property(Expression.Constant(holder), nameof(SearchProcessInstancesCursor.Id));
            var rowId = Expression.Property(parameter, nameof(ProcessInstance.Id));

            var beyond = ascending ? Expression.GreaterThan(key, value) : Expression.LessThan(key, value);
            var tie = ascending ? Expression.GreaterThan(rowId, id) : Expression.LessThan(rowId, id);

            return Expression.Lambda<Func<ProcessInstance, bool>>(
                Expression.OrElse(beyond, Expression.AndAlso(Expression.Equal(key, value), tie)), parameter);
        }
    }
}