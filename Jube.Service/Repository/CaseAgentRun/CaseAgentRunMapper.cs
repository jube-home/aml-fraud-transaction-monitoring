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

using Jube.Dto.Repository.CaseAgentRun;
using Newtonsoft.Json;
using RulePoco = Jube.Data.Poco.CaseAgentRun;

namespace Jube.Service.Repository.CaseAgentRun
{
    internal static class CaseAgentRunMapper
    {
        public static CaseAgentRunDto ToDto(RulePoco rulePoco)
        {
            return new CaseAgentRunDto
            {
                Guid = rulePoco.Guid,
                RecommendedOutcomeId = rulePoco.RecommendedOutcomeId,
                Rationale = rulePoco.Rationale,
                Evidence = ToEvidence(rulePoco.Evidence),
                StateId = rulePoco.StateId,
                OverrideReason = rulePoco.OverrideReason,
                DecidedUser = rulePoco.DecidedUser,
                DecidedDate = rulePoco.DecidedDate is null
                    ? null
                    : new DateTimeOffset(DateTime.SpecifyKind(rulePoco.DecidedDate.Value, DateTimeKind.Utc)),
                CreatedDate = new DateTimeOffset(DateTime.SpecifyKind(rulePoco.CreatedDate, DateTimeKind.Utc)),
                ModelName = rulePoco.ModelName
            };
        }

        public static List<CaseAgentRunDto> ToDto(IEnumerable<RulePoco> rulePocos)
        {
            return [.. rulePocos.Select(ToDto)];
        }

        private static List<string> ToEvidence(string? json)
        {
            if (string.IsNullOrEmpty(json))
            {
                return [];
            }

            try
            {
                return JsonConvert.DeserializeObject<List<string>>(json) ?? [];
            }
            catch (JsonException)
            {
                return [];
            }
        }
    }
}
