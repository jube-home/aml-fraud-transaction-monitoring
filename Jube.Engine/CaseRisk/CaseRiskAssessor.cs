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

namespace Jube.Engine.CaseRisk
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Data.Context;
    using Data.Poco;
    using Data.Query.GetCaseEntityTierOutcomesQuery;
    using Data.Query.GetCaseKeyOutcomeHistoryQuery;
    using Data.Query.GetCaseOutcomeScoresQuery;
    using Models;
    using Data.Query.GetCaseRiskCandidatesQuery;
    using Data.Query.GetCaseWorkflowOutcomeCountsQuery;
    using Data.Query.GetTenantRegistryIdByCaseWorkflowGuidQuery;
    using Data.Repository;
    using Dto.Options;
    using Jube.CaseRisk;
    using Newtonsoft.Json;
    using Newtonsoft.Json.Serialization;
    using Jube.CaseRisk.Models;

    public sealed class CaseRiskAssessor(DbContext dbContext, CaseRiskSettings defaults)
    {
        public const string EntityRatingFamily = "EntityRating";
        public const string SubjectGroup = "Subject";

        private static readonly JsonSerializerSettings jsonSettings = new()
        {
            ContractResolver = new CamelCasePropertyNamesContractResolver()
        };

        private readonly CaseRiskAssessmentRepository assessments = new(dbContext);
        private readonly Dictionary<Guid, GetCaseWorkflowOutcomeCountsQueryDto> outcomes = new();
        private readonly Dictionary<Guid, string> ruleNames = new();
        private readonly Dictionary<Guid, Dictionary<(short, string), ScoreBandHistory>> scoreHistories = new();
        private readonly Dictionary<(Guid, short), GetCaseEntityTierOutcomesQueryDto> tierOutcomes = new();
        private readonly Dictionary<Guid, CaseWorkflow> workflows = new();

        public async Task<bool> AssessAsync(GetCaseRiskCandidatesQueryDto candidate, DateTime now,
            CancellationToken token = default)
        {
            var workflow = await GetWorkflowAsync(candidate.CaseWorkflowGuid, token);
            var settings = CaseWorkflowRiskSettings.For(defaults, workflow);
            var workflowOutcomes = await GetOutcomesAsync(candidate.CaseWorkflowGuid, token);

            var evidence = new List<EvidenceItem>();
            var exposureUplift = 0;
            var breadthUplift = 0;

            if (candidate.EntityAnalysisModelActivationRuleGuid.HasValue)
            {
                var ruleGuid = candidate.EntityAnalysisModelActivationRuleGuid.Value;
                var rule = workflowOutcomes.Rules.FirstOrDefault(r => r.RuleGuid == ruleGuid);

                if (rule is { Closed: > 0 })
                {
                    evidence.Add(new EvidenceItem("Rule", await GetRuleNameAsync(ruleGuid, token),
                        "Closed cases this activation rule created", null, rule.Confirmed, rule.Closed));
                }
            }

            if (!string.IsNullOrEmpty(candidate.CaseKey) && !string.IsNullOrEmpty(candidate.CaseKeyValue))
            {
                var history = await new GetCaseKeyOutcomeHistoryQuery(dbContext).ExecuteAsync(
                    candidate.CaseWorkflowGuid, candidate.CaseKey, candidate.CaseKeyValue, candidate.CaseId, token);

                if (history.Confirmed > 0)
                {
                    exposureUplift = 1;
                }

                if (history.Closed > 0)
                {
                    var age = history.NewestClosedDate.HasValue
                        ? Math.Max(0, (now - history.NewestClosedDate.Value).TotalDays)
                        : 0;

                    evidence.Add(new EvidenceItem("KeyHistory",
                        $"{candidate.CaseKey} {candidate.CaseKeyValue}: {history.Closed} earlier closed cases",
                        "Earlier closed cases on the same case key", SubjectGroup, history.Confirmed, history.Closed,
                        age, settings.KeyHistoryHalfLifeDays));
                }
            }

            var rating = await GetRatingEvidenceAsync(workflow, candidate, token);

            if (rating != null)
            {
                evidence.Add(rating);
            }

            if (workflow.TenantRegistryId.HasValue && !string.IsNullOrEmpty(candidate.CaseKey)
                                                   && !string.IsNullOrEmpty(candidate.CaseKeyValue))
            {
                var network = await CaseNetworkEvidence.BuildAsync(dbContext, workflow.TenantRegistryId.Value,
                    candidate.CaseWorkflowGuid, candidate.CaseId, candidate.CaseKey, candidate.CaseKeyValue, now,
                    settings.NetworkHalfLifeDays, token);

                if (network.Count > 0)
                {
                    breadthUplift = 1;
                }

                evidence.AddRange(network);
            }

            var scores = CaseScoreReader.Read(candidate.Json);

            if (scores.Count > 0)
            {
                evidence.AddRange(CaseModelScoreEvidence.Build(scores,
                    await GetScoreHistoryAsync(candidate.CaseWorkflowGuid, token)));
            }

            var value = CaseValueReader.Read(candidate.Json, workflow.ValueField);

            var lane = CaseDiaryLane.Inputs(now, candidate.Diary == 1, candidate.DiaryDate,
                Enum.IsDefined((CaseDiaryType)candidate.DiaryTypeId)
                    ? (CaseDiaryType)candidate.DiaryTypeId
                    : CaseDiaryType.Review);

            var minimumImpact = await new CaseNoteRepository(dbContext).ExistsFindingByCaseIdAsync(candidate.CaseId,
                token)
                ? 2
                : 1;

            var result = CaseRiskCalculator.Assess(new CaseRiskInputs(workflowOutcomes.Confirmed,
                workflowOutcomes.Closed, evidence,
                new ImpactInputs(workflow.TypologySeverityId, value, exposureUplift, breadthUplift, minimumImpact),
                lane), settings);

            await DecideQaSampleAsync(candidate, result, settings, now, token);

            var latest = await assessments.GetLastByCaseIdAsync(candidate.CaseId, token);
            var written = false;

            if (latest == null || Differs(latest, result))
            {
                await assessments.InsertAsync(
                    ToPoco(candidate, result, TriggerOf(candidate, latest), workflowOutcomes.Closed),
                    token);
                written = true;
            }

            await new CaseRepository(dbContext).UpdateRiskCheckedAsync(candidate.CaseId, candidate.RiskCheckedDate,
                candidate.RiskRecheckTriggerId, now, token);

            return written;
        }

        private async Task<Dictionary<(short, string), ScoreBandHistory>> GetScoreHistoryAsync(Guid guid,
            CancellationToken token)
        {
            if (scoreHistories.TryGetValue(guid, out var history))
            {
                return history;
            }

            var closed = await new GetCaseOutcomeScoresQuery(dbContext).ExecuteByCaseWorkflowGuidAsync(guid, token);
            history = CaseModelScoreEvidence.History(closed
                .Select(c => (CaseScoreReader.Read(c.Json), c.Confirmed)));
            scoreHistories[guid] = history;

            return history;
        }

        private async Task<EvidenceItem> GetRatingEvidenceAsync(CaseWorkflow workflow,
            GetCaseRiskCandidatesQueryDto candidate, CancellationToken token)
        {
            if (!workflow.TenantRegistryId.HasValue || string.IsNullOrEmpty(candidate.CaseKey)
                                                    || string.IsNullOrEmpty(candidate.CaseKeyValue))
            {
                return null;
            }

            var tenantRegistryId = workflow.TenantRegistryId.Value;
            var rating = await new EntityRiskRatingRepository(dbContext, tenantRegistryId)
                .GetLastByKeyNameKeyValueAsync(candidate.CaseKey, candidate.CaseKeyValue, token);

            if (rating == null)
            {
                return null;
            }

            var key = (candidate.CaseWorkflowGuid, rating.TierId);

            if (tierOutcomes.TryGetValue(key, out var cached))
            {
                return Evidence(cached);
            }

            var counts = await new GetCaseEntityTierOutcomesQuery(dbContext)
                .ExecuteAsync(tenantRegistryId, candidate.CaseWorkflowGuid, rating.TierId, token);
            tierOutcomes[key] = counts;

            return Evidence(counts);

            EvidenceItem Evidence(GetCaseEntityTierOutcomesQueryDto tierCounts)
            {
                return tierCounts.Closed == 0
                    ? null
                    : new EvidenceItem(EntityRatingFamily,
                        $"{candidate.CaseKey} {candidate.CaseKeyValue} rated {(EntityRiskTier)rating.TierId}",
                        "Closed cases in the workflow whose key held the same rating when the case was raised",
                        SubjectGroup, tierCounts.Confirmed, tierCounts.Closed);
            }
        }

        private async Task DecideQaSampleAsync(GetCaseRiskCandidatesQueryDto candidate, CaseRiskResult result,
            CaseRiskSettings settings, DateTime now, CancellationToken token)
        {
            if (candidate.QaSampleStatusId != 0 || settings.QaSampleRate <= 0
                                                || !QaSampler.Eligible(result.Lane.Lane, result.Priority, settings))
            {
                return;
            }

            var picked = QaSampler.Picked(candidate.CaseWorkflowGuid, candidate.CaseId, settings.QaSampleRate);

            var decided = await new CaseRepository(dbContext).UpdateQaSampleStatusIdAsync(candidate.CaseId, 0,
                (byte)(picked ? 2 : 1), picked ? now : null, token);

            if (picked && decided > 0)
            {
                await new CaseEventRepository(dbContext, "Administrator").InsertAsync(new CaseEvent
                {
                    CaseId = candidate.CaseId,
                    CaseKey = candidate.CaseKey,
                    CaseKeyValue = candidate.CaseKeyValue,
                    CaseEventTypeId = 20,
                    After = settings.QaSampleRate.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture)
                }, token);
            }
        }

        private static CaseRiskTrigger TriggerOf(GetCaseRiskCandidatesQueryDto candidate, CaseRiskAssessment latest)
        {
            if (latest == null)
            {
                return CaseRiskTrigger.Initial;
            }

            if (candidate.RiskRecheckTriggerId.HasValue
                && Enum.IsDefined((CaseRiskTrigger)candidate.RiskRecheckTriggerId.Value))
            {
                return (CaseRiskTrigger)candidate.RiskRecheckTriggerId.Value;
            }

            return candidate.RiskCheckedDate == null ? CaseRiskTrigger.ModelChanged : CaseRiskTrigger.ScheduledSweep;
        }

        private static bool Differs(CaseRiskAssessment latest, CaseRiskResult result)
        {
            return latest.LaneId != (byte)result.Lane.Lane
                   || latest.ImpactId != (byte)result.Impact.Band
                   || latest.LikelihoodBandId != (byte)result.Likelihood.Band
                   || latest.Priority != result.Priority
                   || latest.DeadlineBreached != (byte)(result.Lane.Breached ? 1 : 0)
                   || latest.NextDeadlineDate != result.Lane.NextDeadline
                   || Math.Abs(latest.LikelihoodProbability - result.Likelihood.Probability) >= 0.005;
        }

        private static CaseRiskAssessment ToPoco(GetCaseRiskCandidatesQueryDto candidate, CaseRiskResult result,
            CaseRiskTrigger trigger, int closedInWorkflow) => new()
        {
            CaseId = candidate.CaseId,
            TriggerId = (byte)trigger,
            MethodId = (byte)CaseRiskMethod.ColdStart,
            BaseRate = result.Likelihood.BaseRate,
            LikelihoodProbability = result.Likelihood.Probability,
            LikelihoodBandId = (byte)result.Likelihood.Band,
            EvidenceCount = closedInWorkflow,
            ContributionsJson = JsonConvert.SerializeObject(result.Likelihood.Contributions, jsonSettings),
            ImpactId = (byte)result.Impact.Band,
            ImpactComponentsJson = JsonConvert.SerializeObject(result.Impact, jsonSettings),
            LaneId = (byte)result.Lane.Lane,
            LaneReason = result.Lane.Reason,
            NextDeadlineDate = result.Lane.NextDeadline,
            DeadlineBreached = (byte)(result.Lane.Breached ? 1 : 0),
            ExpectedHarm = result.ExpectedHarm,
            Priority = result.Priority
        };

        private async Task<CaseWorkflow> GetWorkflowAsync(Guid guid, CancellationToken token)
        {
            if (workflows.TryGetValue(guid, out var workflow))
            {
                return workflow;
            }

            var tenantRegistryId = await new GetTenantRegistryIdByCaseWorkflowGuidQuery(dbContext)
                .ExecuteAsync(guid, token);

            workflow = await new CaseWorkflowRepository(dbContext, tenantRegistryId.GetValueOrDefault())
                           .GetByGuidAsync(guid, token)
                       ?? throw new InvalidOperationException($"Case workflow {guid} was not found.");

            workflows[guid] = workflow;

            return workflow;
        }

        private async Task<GetCaseWorkflowOutcomeCountsQueryDto> GetOutcomesAsync(Guid guid,
            CancellationToken token)
        {
            if (outcomes.TryGetValue(guid, out var counts))
            {
                return counts;
            }

            counts = await new GetCaseWorkflowOutcomeCountsQuery(dbContext).ExecuteAsync(guid, token);
            outcomes[guid] = counts;

            return counts;
        }

        private async Task<string> GetRuleNameAsync(Guid guid, CancellationToken token)
        {
            if (ruleNames.TryGetValue(guid, out var name))
            {
                return name;
            }

            name = (await new EntityAnalysisModelActivationRuleRepository(dbContext).GetByGuidAsync(guid, token))
                ?.Name ?? "An activation rule";
            ruleNames[guid] = name;

            return name;
        }
    }
}