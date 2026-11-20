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

using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Query.GetCaseDecisionApproversQuery;
using Jube.Service.Process;
using Jube.Service.Process.Calendar;
using Jube.Service.Repository.ProcessDefinition;
using LinqToDB;
using LinqToDB.Async;

namespace Jube.Service.Repository.CaseDecisionRequest
{
    public sealed class CaseDecisionApprovers(DbContext dbContext, int tenantRegistryId)
    {
        public const int NamedLimit = 10;
        public const int CompletePermission = 83;
        private const short WaitingOnRole = 1;
        private const short WaitingOnPerson = 2;

        private readonly Dictionary<string, List<string>> eligibleByRole = new(StringComparer.Ordinal);
        private readonly Dictionary<int, ProcessDefinitionVersion?> versions = [];

        public async Task<CaseDecisionApproversResult> ResolveAsync(
            Jube.Data.Poco.CaseDecisionRequest request, Jube.Data.Poco.ProcessInstance instance, string viewer,
            CancellationToken token = default)
        {
            var kind = instance.WaitingOnKindId;

            if (kind is not (WaitingOnRole or WaitingOnPerson) || string.IsNullOrEmpty(instance.WaitingOnName))
            {
                return CaseDecisionApproversResult.Unknown;
            }

            var version = await VersionAsync(instance.DefinitionVersionId, token).ConfigureAwait(false);

            if (version is null)
            {
                return CaseDecisionApproversResult.Unknown;
            }

            var eligible = kind == WaitingOnPerson
                ? [instance.WaitingOnName]
                : await EligibleInRoleAsync(instance.WaitingOnName, version, token).ConfigureAwait(false);

            var excluded = new HashSet<string>([request.Requester], StringComparer.Ordinal);

            var policy = string.IsNullOrEmpty(instance.CurrentStepKey)
                ? null
                : ProcessTaskPolicies.Of($"version:{version.Id}", version.Content)
                    .GetValueOrDefault(instance.CurrentStepKey);

            if (policy is { DifferentPerson: true })
            {
                excluded.Add(instance.StartedUser);

                if (!string.IsNullOrEmpty(instance.EngineInstanceId))
                {
                    var engineInstanceId = instance.EngineInstanceId;
                    var stepKey = instance.CurrentStepKey;

                    var earlier = await dbContext.ProcessTaskCompletion
                        .Where(w => w.TenantRegistryId == tenantRegistryId && w.Deleted == 0
                                    && w.ProcessInstanceId == engineInstanceId
                                    && (w.TaskDefinitionKey == null || w.TaskDefinitionKey != stepKey))
                        .Select(s => s.CompletedUser).ToListAsync(token).ConfigureAwait(false);

                    foreach (var user in earlier)
                    {
                        excluded.Add(user);
                    }
                }
            }

            var remaining = eligible.Where(user => !excluded.Contains(user)).ToList();

            return new CaseDecisionApproversResult(
                true,
                remaining.Count,
                [.. remaining.Take(NamedLimit)],
                remaining.Count == 0 && eligible.Contains(request.Requester, StringComparer.Ordinal),
                remaining.Contains(viewer, StringComparer.Ordinal));
        }

        private async Task<ProcessDefinitionVersion?> VersionAsync(int id, CancellationToken token)
        {
            if (versions.TryGetValue(id, out var cached))
            {
                return cached;
            }

            var version = await dbContext.ProcessDefinitionVersion.Where(w => w.Id == id && w.Deleted == 0)
                .FirstOrDefaultAsync(token).ConfigureAwait(false);

            versions[id] = version;

            return version;
        }

        private async Task<List<string>> EligibleInRoleAsync(
            string roleName, ProcessDefinitionVersion version, CancellationToken token)
        {
            var key = $"{version.Id}/{roleName}";

            if (eligibleByRole.TryGetValue(key, out var cached))
            {
                return cached;
            }

            var permissions = new List<int> { CompletePermission };

            permissions.AddRange(ProcessDefinitionMapper.ToIntList(version.RequiredPermissionsJson));

            var names = await new GetCaseDecisionApproversQuery(dbContext, tenantRegistryId)
                .ExecuteAsync(roleName, permissions, token).ConfigureAwait(false);

            eligibleByRole[key] = names;

            return names;
        }
    }
}
