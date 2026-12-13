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

using Jube.Data.Repository.Models;

namespace Jube.Data.Query
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Models;

    public static class EntityApprovalResolver
    {
        public static int? EffectiveVersion(IEnumerable<EntityApprovalRow> approvals, int currentVersion)
        {
            ArgumentNullException.ThrowIfNull(approvals);

            int? effective = null;

            foreach (var byVersion in approvals.Where(w => w.EntityVersion <= currentVersion)
                         .GroupBy(g => g.EntityVersion))
            {
                if (effective.HasValue && byVersion.Key <= effective.Value)
                {
                    continue;
                }

                if (!IsApproved(byVersion))
                {
                    continue;
                }

                effective = byVersion.Key;
            }

            return effective;
        }

        public static Dictionary<int, int> EffectiveVersionsByEntity(IEnumerable<EntityApprovalRow> approvals,
            IReadOnlyDictionary<int, int> currentVersionByEntityId)
        {
            ArgumentNullException.ThrowIfNull(approvals);
            ArgumentNullException.ThrowIfNull(currentVersionByEntityId);

            var byEntity = approvals.GroupBy(g => g.EntityId)
                .ToDictionary(k => k.Key, v => v.ToList());

            var effective = new Dictionary<int, int>();

            foreach (var (entityId, currentVersion) in currentVersionByEntityId)
            {
                if (!byEntity.TryGetValue(entityId, out var rows))
                {
                    continue;
                }

                var version = EffectiveVersion(rows, currentVersion);

                if (version.HasValue)
                {
                    effective.Add(entityId, version.Value);
                }
            }

            return effective;
        }

        public static bool IsRejected(IEnumerable<EntityApprovalRow> approvals, int version)
        {
            ArgumentNullException.ThrowIfNull(approvals);

            return approvals.Any(a => a.EntityVersion == version && a.State == EntityApprovalState.Rejected);
        }

        public static bool IsPending(IEnumerable<EntityApprovalRow> approvals, int version)
        {
            ArgumentNullException.ThrowIfNull(approvals);

            var rows = approvals.Where(w => w.EntityVersion == version).ToList();

            return !IsApproved(rows)
                   && rows.All(a => a.State != EntityApprovalState.Rejected);
        }

        public static int RequiredApprovals(IEnumerable<EntityApprovalRow> approvals, int version)
        {
            ArgumentNullException.ThrowIfNull(approvals);

            return RequiredOf(approvals.Where(w => w.EntityVersion == version));
        }

        private static bool IsApproved(IEnumerable<EntityApprovalRow> versionApprovals)
        {
            var approvers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var rows = versionApprovals.ToList();

            foreach (var approval in rows)
            {
                // ReSharper disable once SwitchStatementMissingSomeEnumCasesNoDefault, SwitchStatementHandlesSomeKnownEnumValuesWithDefault, SwitchExpressionHandlesSomeKnownEnumValuesWithExceptionInDefault
                switch (approval.State)
                {
                    case EntityApprovalState.Rejected:
                        return false;
                    case EntityApprovalState.Approved:
                        approvers.Add(approval.CreatedUser ?? string.Empty);

                        break;
                }
            }

            return approvers.Count > 0 && approvers.Count >= RequiredOf(rows);
        }

        private static int RequiredOf(IEnumerable<EntityApprovalRow> versionApprovals)
        {
            var required = 0;
            var recorded = false;

            foreach (var approval in versionApprovals)
            {
                if (approval.State != EntityApprovalState.Approved)
                {
                    continue;
                }

                recorded = true;
                required = Math.Max(required, approval.RequiredApprovals ?? ApprovalRequirements.Default);
            }

            return recorded ? required : ApprovalRequirements.Default;
        }
    }
}