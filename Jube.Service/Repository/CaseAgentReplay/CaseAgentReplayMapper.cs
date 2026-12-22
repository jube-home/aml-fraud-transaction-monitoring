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

using Jube.Data.Poco;
using Jube.Data.Query.GetCaseAgentReplayResultsQuery;
using Jube.Dto.Options;
using Jube.Dto.Repository.CaseAgentReplay;
using Jube.Service.Query.CaseTriage;
using Newtonsoft.Json;
using RulePoco = Jube.Data.Poco.CaseAgentReplay;

namespace Jube.Service.Repository.CaseAgentReplay
{
    internal static class CaseAgentReplayMapper
    {
        public static CaseAgentReplayResultDto ToResultDto(GetCaseAgentReplayResultsQueryDto row)
        {
            return new CaseAgentReplayResultDto
            {
                Id = row.Id,
                CaseId = row.CaseId,
                CaseWorkflowName = row.CaseWorkflowName,
                CaseKey = row.CaseKey,
                CaseKeyValue = row.CaseKeyValue,
                HumanOutcomeId = row.HumanOutcomeId,
                RecommendedOutcomeId = row.RecommendedOutcomeId,
                VerdictId = (int)ReplayVerdict.Of(row.HumanOutcomeId, row.RecommendedOutcomeId),
                AsOfDate = DateTime.SpecifyKind(row.AsOfDate, DateTimeKind.Utc),
                Rationale = row.Rationale,
                Evidence = Citations(row.Evidence),
                DispositionId = row.DispositionId,
                DispositionUser = row.DispositionUser,
                DispositionDate = Utc(row.DispositionDate),
                Notes = row.Notes,
                CaseCreatedDate = Utc(row.CaseCreatedDate),
                ClosedDate = Utc(row.ClosedDate),
                ClosedUser = row.ClosedUser
            };
        }

        public static CaseAgentReplayResultNoteDto ToNoteDto(CaseAgentReplayResultNote note)
        {
            return new CaseAgentReplayResultNoteDto
            {
                Id = note.Id,
                Note = note.Note,
                CreatedUser = note.CreatedUser,
                CreatedDate = DateTime.SpecifyKind(note.CreatedDate, DateTimeKind.Utc)
            };
        }

        private static List<string> Citations(string? evidence)
        {
            if (string.IsNullOrWhiteSpace(evidence))
            {
                return [];
            }

            try
            {
                return JsonConvert.DeserializeObject<List<string>>(evidence) ?? [];
            }
            catch (JsonException)
            {
                return [];
            }
        }

        private static DateTime? Utc(DateTime? value)
        {
            return value is null ? null : DateTime.SpecifyKind(value.Value, DateTimeKind.Utc);
        }

        public static CaseAgentReplayDto ToDto(RulePoco replay, List<CaseAgentReplayResult> results,
            ReplayThresholds thresholds)
        {
            var metrics = ReplayMetrics.Compute(results.Select(r => ((int)r.HumanOutcomeId,
                r.RecommendedOutcomeId is null ? (int?)null : r.RecommendedOutcomeId.Value)));

            var disagreed = results.Where(r => ReplayVerdict.Of(r.HumanOutcomeId, r.RecommendedOutcomeId)
                                               != CaseAgentReplayVerdict.Agreed).ToList();

            var awaitingAudit = disagreed.Count(r => r.DispositionId is null);

            return new CaseAgentReplayDto
            {
                Guid = replay.Guid,
                StatusId = replay.StatusId,
                AgentDefinitionHash = replay.AgentDefinitionHash,
                ModelName = replay.ModelName,
                FromDate = DateTime.SpecifyKind(replay.FromDate, DateTimeKind.Utc),
                ToDate = DateTime.SpecifyKind(replay.ToDate, DateTimeKind.Utc),
                AsOfMinutes = replay.AsOfMinutes,
                CasesSelected = replay.CasesSelected,
                Scored = metrics.Scored,
                Unusable = metrics.Unusable,
                Agreed = metrics.Agreed,
                MissedRisk = metrics.MissedRisk,
                OverEscalation = metrics.OverEscalation,
                Inconclusive = metrics.Inconclusive,
                AgreementRate = metrics.AgreementRate,
                Error = replay.Error,
                CreatedDate = new DateTimeOffset(DateTime.SpecifyKind(replay.CreatedDate, DateTimeKind.Utc)),
                CreatedUser = replay.CreatedUser,
                Prompt = string.IsNullOrWhiteSpace(replay.PromptText) ? CaseTriagePrompt.Replay : replay.PromptText,
                BuiltInPrompt = string.IsNullOrWhiteSpace(replay.PromptText),
                MaximumCases = replay.MaximumCases,
                CaseWorkflowGuid = replay.CaseWorkflowGuid,
                StartedDate = Utc(replay.StartedDate),
                CompletedDate = Utc(replay.CompletedDate),
                Audited = results.Count(r => r.DispositionId is not null),
                AwaitingAudit = awaitingAudit,
                Recommendations = replay.StatusId != (short)CaseAgentReplayStatus.Completed
                    ? []
                    :
                    [
                        .. ReplayRecommendation.Compute(metrics, thresholds, awaitingAudit, disagreed.Count(r =>
                                r.DispositionId == (short)CaseAgentReplayDisposition.AgentRight))
                            .Select(r => new CaseAgentReplayRecommendationDto
                            {
                                RecommendationId = (int)r.Recommendation,
                                Cases = r.Cases,
                                Value = r.Value,
                                Threshold = r.Threshold
                            })
                    ]
            };
        }
    }
}