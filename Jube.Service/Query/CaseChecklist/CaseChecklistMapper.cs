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

using System.Text.Json;
using Jube.Data.Poco;
using Jube.Dto.Options;
using Jube.Dto.Query.CaseChecklist;
using Jube.Service.Query.CaseSearch;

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
                Checklists =
                [
                    .. groups.Select(g => new CaseChecklistGroupDto
                    {
                        CaseWorkflowChecklistGuid = g.Guid, Name = g.Name, Items = g.Items
                    })
                ],
                Required = open + done,
                Done = done,
                Open = open,
                Breached = visible.Count(w => w.StateId == (byte)CaseChecklistItemState.Shown
                                              && now > w.DueDate),
                Complete = open == 0
            };
        }

        public static CaseChecklistItemDto ToDto(CaseChecklistItem row, DateTime now)
        {
            var done = row.StateId == (byte)CaseChecklistItemState.Done;

            if (!row.DueDate.HasValue)
            {
                return Build(CaseChecklistSlaState.None, null);
            }

            if (done)
            {
                return Build(
                    row.CompletedDate.HasValue && row.CompletedDate.Value > row.DueDate.Value
                        ? CaseChecklistSlaState.CompletedLate
                        : CaseChecklistSlaState.CompletedOnTime, null);
            }

            return Build(now > row.DueDate.Value ? CaseChecklistSlaState.Breached : CaseChecklistSlaState.OnTrack,
                (int)Math.Floor((row.DueDate.Value - now).TotalMinutes));

            CaseChecklistItemDto Build(CaseChecklistSlaState sla, int? minutes)
            {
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
        }

        public static CaseChecklistOverrideDto ToDto(int caseId, CaseChecklistOverride grant)
        {
            return new CaseChecklistOverrideDto
            {
                Id = grant.Id,
                CaseId = caseId,
                Reason = grant.Reason,
                GrantedUser = grant.GrantedUser,
                GrantedDate = CaseSearchMapper.Utc(grant.GrantedDate),
                OpenItems = OpenItemNames(grant.OpenItemsJson)
            };
        }

        private static List<string> OpenItemNames(string? openItemsJson)
        {
            var names = new List<string>();

            if (string.IsNullOrWhiteSpace(openItemsJson))
            {
                return names;
            }

            using var document = JsonDocument.Parse(openItemsJson);

            foreach (var element in document.RootElement.EnumerateArray())
            {
                if (element.TryGetProperty("Name", out var name) && name.GetString() != null)
                {
                    names.Add(name.GetString()!);
                }
            }

            return names;
        }
    }
}