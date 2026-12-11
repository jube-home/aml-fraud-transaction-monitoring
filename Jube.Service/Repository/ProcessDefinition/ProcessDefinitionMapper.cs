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

using Jube.Data.Poco;
using Jube.Data.Repository.Models;
using Jube.Dto.Repository.ProcessDefinition;
using Newtonsoft.Json;

namespace Jube.Service.Repository.ProcessDefinition
{
    internal static class ProcessDefinitionMapper
    {
        public static ProcessDefinitionVersionDto ToDto(
            Data.Poco.ProcessDefinition definition, ProcessDefinitionVersion version, bool includeContent)
        {
            return new ProcessDefinitionVersionDto
            {
                Id = version.Id,
                ProcessDefinitionId = version.ProcessDefinitionId,
                DefinitionKey = definition.DefinitionKey,
                Kind = definition.KindId,
                VersionNumber = version.VersionNumber,
                Status = version.StatusId,
                ContentHash = version.ContentHash,
                GuardVersion = version.GuardVersion,
                HistoryTimeToLiveDays = version.HistoryTimeToLiveDays,
                Topics = Strings(version.TopicsJson),
                CalledDefinitionKeys = Strings(version.CalledKeysJson),
                DecisionKeys = Strings(version.DecisionKeysJson),
                RunAsUser = version.RunAsUser,
                RequiredPermissions = Integers(version.RequiredPermissionsJson),
                SubmittedUser = version.SubmittedUser,
                SubmittedDate = version.SubmittedDate,
                DecidedUser = version.DecidedUser,
                DecidedDate = version.DecidedDate,
                DecisionReason = version.DecisionReason,
                DeploymentId = version.DeploymentId,
                EngineDefinitionId = version.EngineDefinitionId,
                DeployedDate = version.DeployedDate,
                CreatedUser = version.CreatedUser,
                CreatedDate = version.CreatedDate,
                Content = includeContent ? version.Content : null
            };
        }

        public static ProcessDefinitionDto ToDto(
            Data.Poco.ProcessDefinition definition, IReadOnlyList<ProcessDefinitionVersion> versions)
        {
            var latest = versions.OrderByDescending(v => v.VersionNumber).FirstOrDefault();

            var approved = versions
                .Where(v => v.StatusId == (byte)ProcessDefinitionVersionStatus.Approved)
                .OrderByDescending(v => v.VersionNumber)
                .FirstOrDefault();

            return new ProcessDefinitionDto
            {
                Id = definition.Id,
                DefinitionKey = definition.DefinitionKey,
                Kind = definition.KindId,
                Name = definition.Name,
                LatestVersionNumber = latest?.VersionNumber ?? 0,
                LatestStatus = latest?.StatusId ?? 0,
                ApprovedVersionNumber = approved?.VersionNumber,
                CreatedUser = definition.CreatedUser,
                CreatedDate = definition.CreatedDate,
                ProcessTypeId = definition.ProcessTypeId
            };
        }

        public static string ToJson<T>(IEnumerable<T> values)
        {
            return JsonConvert.SerializeObject(values);
        }

        private static List<string> Strings(string? json)
        {
            return string.IsNullOrWhiteSpace(json)
                ? []
                : JsonConvert.DeserializeObject<List<string>>(json) ?? [];
        }

        public static List<int> ToIntList(string? json)
        {
            return Integers(json);
        }

        private static List<int> Integers(string? json)
        {
            return string.IsNullOrWhiteSpace(json)
                ? []
                : JsonConvert.DeserializeObject<List<int>>(json) ?? [];
        }
    }
}
