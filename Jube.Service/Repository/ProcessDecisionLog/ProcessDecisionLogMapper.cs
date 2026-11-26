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

using Jube.Dto.Repository.ProcessDecisionLog;
using Newtonsoft.Json;
using ProcessDecisionLogPoco = Jube.Data.Poco.ProcessDecisionLog;

namespace Jube.Service.Repository.ProcessDecisionLog
{
    internal static class ProcessDecisionLogMapper
    {
        public static List<ProcessDecisionLogDto> ToDto(IEnumerable<ProcessDecisionLogPoco> rows)
        {
            return rows.Select(ToDto).ToList();
        }

        public static ProcessDecisionLogDto ToDto(ProcessDecisionLogPoco row)
        {
            return new ProcessDecisionLogDto
            {
                Id = row.Id,
                CaseId = row.CaseId,
                ProcessInstanceId = row.ProcessInstanceId,
                StepKey = row.StepKey,
                DecisionKey = row.DecisionKey,
                DefinitionVersion = row.DefinitionVersion,
                Inputs = Parse<ProcessDecisionLogInputDto>(row.InputsJson),
                Outputs = Parse<ProcessDecisionLogOutputDto>(row.OutputsJson),
                MatchedRuleIds = Parse<string>(row.MatchedRuleIdsJson),
                EvaluatedUser = row.EvaluatedUser,
                EvaluatedDate = row.EvaluatedDate,
                EngineHistoryOutstanding = row.EngineDecisionInstanceId is not null && row.EngineDeletedDate is null
            };
        }

        private static List<T> Parse<T>(string json)
        {
            try
            {
                return JsonConvert.DeserializeObject<List<T>>(json) ?? [];
            }
            catch (JsonException)
            {
                return [];
            }
        }
    }
}
