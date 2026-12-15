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

using Jube.Dto.Options;

namespace Jube.Service.Query.CaseTriage
{
    public sealed record ReplayRecommendation(
        CaseAgentReplayRecommendation Recommendation,
        int Cases,
        double? Value,
        double? Threshold)
    {
        public static List<ReplayRecommendation> Compute(ReplayMetrics metrics, ReplayThresholds thresholds,
            int awaitingAudit, int agentFoundRight)
        {
            var list = new List<ReplayRecommendation>();
            var answered = metrics.Scored + metrics.Unusable;

            if (metrics.Scored < thresholds.MinimumScored)
            {
                list.Add(new ReplayRecommendation(CaseAgentReplayRecommendation.TooFewScored, metrics.Scored,
                    metrics.Scored, thresholds.MinimumScored));
            }

            if (answered > 0 && (double)metrics.Unusable / answered > thresholds.MaximumUnusableRate)
            {
                list.Add(new ReplayRecommendation(CaseAgentReplayRecommendation.UnusableAnswers, metrics.Unusable,
                    (double)metrics.Unusable / answered, thresholds.MaximumUnusableRate));
            }

            if (metrics.Scored > 0)
            {
                Over(list, CaseAgentReplayRecommendation.MissedRisk, metrics.MissedRisk, metrics.Scored,
                    thresholds.MaximumMissedRiskRate);

                Over(list, CaseAgentReplayRecommendation.OverEscalation, metrics.OverEscalation, metrics.Scored,
                    thresholds.MaximumOverEscalationRate);

                Over(list, CaseAgentReplayRecommendation.Inconclusive, metrics.Inconclusive, metrics.Scored,
                    thresholds.MaximumInconclusiveRate);

                if (metrics.AgreementRate < thresholds.MinimumAgreementRate)
                {
                    list.Add(new ReplayRecommendation(CaseAgentReplayRecommendation.LowAgreement, metrics.Agreed,
                        metrics.AgreementRate, thresholds.MinimumAgreementRate));
                }
            }

            if (list.Count == 0)
            {
                list.Add(new ReplayRecommendation(CaseAgentReplayRecommendation.WithinThresholds, metrics.Scored,
                    metrics.AgreementRate, thresholds.MinimumAgreementRate));
            }

            if (awaitingAudit > 0)
            {
                list.Add(new ReplayRecommendation(CaseAgentReplayRecommendation.AuditOutstanding, awaitingAudit,
                    null, null));
            }

            if (agentFoundRight > 0)
            {
                list.Add(new ReplayRecommendation(CaseAgentReplayRecommendation.AnalystQuestioned, agentFoundRight,
                    null, null));
            }

            return list;
        }

        private static void Over(List<ReplayRecommendation> list, CaseAgentReplayRecommendation recommendation,
            int cases, int scored, double maximum)
        {
            var rate = (double)cases / scored;

            if (rate > maximum)
            {
                list.Add(new ReplayRecommendation(recommendation, cases, rate, maximum));
            }
        }
    }
}