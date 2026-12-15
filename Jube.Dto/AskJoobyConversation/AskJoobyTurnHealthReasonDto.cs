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

using System.ComponentModel;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.AskJoobyConversation
{
    [MessagePackObject]
    public class AskJoobyTurnHealthReasonDto
    {
        [Description(
            "What the reason is about, as a stable code the client translates: BudgetNearLimit, OffPlanSpawns, PlanStalled, NoNewEvidence, NoPlan, RetryLoop, FanOut, Bounce, GuardBlock, AnomalousFinish, OffAsk, NotWhatIAsked, DriftRecorded, EndedOffTrack, EffortRagSearches, EffortToolCalls, EffortDelegations, EffortWastedCalls, EffortCallsAfterEvidence, EffortTokensPerEvidence or EffortSpawnsOverPlan.")]
        [Key(0)]
        public string Code { get; set; } = string.Empty;

        [Description("OnTrack, Watching or OffTrack: the level this reason alone would give the run.")]
        [Key(1)]
        public string Severity { get; set; } = string.Empty;

        [Description("The measured value the reason is about, such as the number of searches made.")]
        [Key(2)]
        public long Value { get; set; }

        [Description("The threshold or limit the value is compared with, or 0 when there is none.")]
        [Key(3)]
        public long Limit { get; set; }

        [Description("The reason in plain English, for readers that do not translate by code.")]
        [Key(4)]
        public string Text { get; set; } = string.Empty;

        [Description(
            "For BudgetNearLimit, the meter it is about: ModelCalls, ToolCalls, RagSearches, Delegations, Tokens or Elapsed. Empty for every other reason.")]
        [Key(5)]
        public string Subject { get; set; } = string.Empty;
    }
}