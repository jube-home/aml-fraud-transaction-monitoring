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

using System.ComponentModel;
using System.Text.Json;
using FluentValidation.Results;
using Jube.Data.Context;
using Jube.Data.Query.AcquireTransactionAdvisoryLockQuery;
using Jube.Data.Query.GetCaseChecklistItemValidationQuery;
using Jube.Data.Poco;
using LinqToDB;
using LinqToDB.Async;
using LinqToDB.Data;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Dto.Query.CaseChecklist;
using Jube.Resources;
using Jube.Service.Agent.Models;
using Jube.Service.Exceptions.Query.CaseChecklist;
using Jube.Service.Observability;
using Jube.Service.Query.CaseChecklist.Interfaces;
using Jube.Service.Query.CaseChecklist.Models;
using Jube.Service.Query.CaseSearch;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.CaseWorkflowFormValidator;
using Jube.Service.Repository.CaseWorkflowFormValidator.Interfaces;
using Jube.Service.Security;
using log4net;
using Microsoft.Extensions.Localization;
using CaseRow = Jube.Data.Poco.Case;

namespace Jube.Service.Query.CaseChecklist
{
    internal static class CaseChecklistMapper
    {
        public static CaseChecklistDto ToDto(int caseId, Guid currentStatusGuid,
            IReadOnlyList<CaseChecklistItem> rows, IReadOnlyDictionary<Guid, int> checklistPriorities, DateTime now)
        {
            var visible = rows.Where(w => w.CaseWorkflowStatusGuid == currentStatusGuid
                                          && w.StateId != (byte)CaseChecklistItemState.Hidden).ToList();

            var groups = visible.GroupBy(g => g.CaseWorkflowChecklistGuid)
                .Select(g => new
                {
                    Guid = g.Key,
                    Name = g.First().ChecklistName,
                    Order = checklistPriorities.GetValueOrDefault(g.Key),
                    Items = g.OrderBy(o => o.Priority).ThenBy(o => o.ItemName, StringComparer.Ordinal)
                        .ThenBy(o => o.Id).Select(i => ToDto(i, now)).ToList()
                })
                .OrderBy(o => o.Order).ThenBy(o => o.Name, StringComparer.Ordinal).ToList();

            var open = visible.Count(w => w.StateId == (byte)CaseChecklistItemState.Shown);
            var done = visible.Count(w => w.StateId == (byte)CaseChecklistItemState.Done);

            return new CaseChecklistDto
            {
                CaseId = caseId,
                Checklists = groups.Select(g => new CaseChecklistGroupDto
                {
                    CaseWorkflowChecklistGuid = g.Guid, Name = g.Name, Items = g.Items
                }).ToList(),
                Required = open + done,
                Done = done,
                Open = open,
                Breached = visible.Count(w => w.StateId == (byte)CaseChecklistItemState.Shown
                                              && w.DueDate.HasValue && now > w.DueDate.Value),
                Complete = open == 0
            };
        }

        public static CaseChecklistItemDto ToDto(CaseChecklistItem row, DateTime now)
        {
            var done = row.StateId == (byte)CaseChecklistItemState.Done;
            var sla = CaseChecklistSlaState.None;
            int? minutes = null;

            if (row.DueDate.HasValue)
            {
                if (done)
                {
                    sla = row.CompletedDate.HasValue && row.CompletedDate.Value > row.DueDate.Value
                        ? CaseChecklistSlaState.CompletedLate
                        : CaseChecklistSlaState.CompletedOnTime;
                }
                else
                {
                    sla = now > row.DueDate.Value ? CaseChecklistSlaState.Breached : CaseChecklistSlaState.OnTrack;
                    minutes = (int)Math.Floor((row.DueDate.Value - now).TotalMinutes);
                }
            }

            return new CaseChecklistItemDto
            {
                Id = row.Id,
                CaseWorkflowChecklistItemGuid = row.CaseWorkflowChecklistItemGuid,
                Name = row.ItemName,
                Priority = row.Priority,
                StateId = row.StateId,
                FirstShownDate = CaseSearchMapper.Utc(row.FirstShownDate),
                ShownDate = CaseSearchMapper.Utc(row.ShownDate),
                DueDate = CaseSearchMapper.Utc(row.DueDate),
                SlaBreachedDate = CaseSearchMapper.Utc(row.SlaBreachedDate),
                CompletedDate = CaseSearchMapper.Utc(row.CompletedDate),
                CompletedUser = row.CompletedUser,
                SlaStateId = (int)sla,
                MinutesRemaining = minutes
            };
        }

        public static CaseChecklistOverrideDto ToDto(int caseId, CaseChecklistOverride grant)
        {
            var names = new List<string>();

            if (!string.IsNullOrWhiteSpace(grant.OpenItemsJson))
            {
                using var document = JsonDocument.Parse(grant.OpenItemsJson);

                foreach (var element in document.RootElement.EnumerateArray())
                {
                    if (element.TryGetProperty("Name", out var name) && name.GetString() != null)
                    {
                        names.Add(name.GetString()!);
                    }
                }
            }

            return new CaseChecklistOverrideDto
            {
                Id = grant.Id,
                CaseId = caseId,
                Reason = grant.Reason,
                GrantedUser = grant.GrantedUser,
                GrantedDate = CaseSearchMapper.Utc(grant.GrantedDate),
                OpenItems = names
            };
        }
    }
}
