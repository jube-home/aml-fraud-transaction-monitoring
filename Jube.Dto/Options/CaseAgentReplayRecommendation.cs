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

namespace Jube.Dto.Options
{
    using System.ComponentModel;

    public enum CaseAgentReplayRecommendation
    {
        [Description("Too few cases were scored")]
        TooFewScored = 1,

        [Description("Too many answers were unusable")]
        UnusableAnswers = 2,
        [Description("Risk was missed")] MissedRisk = 3,

        [Description("Too many cases were over-escalated")]
        OverEscalation = 4,

        [Description("Too many cases were inconclusive")]
        Inconclusive = 5,
        [Description("Agreement is low")] LowAgreement = 6,

        [Description("Within every threshold")]
        WithinThresholds = 7,

        [Description("Disagreements are waiting for an audit")]
        AuditOutstanding = 8,

        [Description("The audit sided with the agent")]
        AnalystQuestioned = 9
    }
}