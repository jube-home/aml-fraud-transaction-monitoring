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

using System.ComponentModel;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Repository.ProcessDecisionLog
{
    [MessagePackObject]
    public class ProcessDecisionLogDto
    {
        [Description("The decision log row id. Read-only.")]
        [Key(0)]
        public long Id { get; set; }

        [Description("The case the decision was evaluated for. Read-only.")]
        [Key(1)]
        public int? CaseId { get; set; }

        [Description(
            "The Jube process instance that evaluated the decision, empty for a standalone evaluation. Read-only.")]
        [Key(2)]
        public long? ProcessInstanceId { get; set; }

        [Description("The id of the decision task in the diagram, empty for a standalone evaluation. Read-only.")]
        [Key(3)]
        public string? StepKey { get; set; }

        [Description("The key of the decision definition. Read-only.")]
        [Key(4)]
        public string DecisionKey { get; set; } = string.Empty;

        [Description("The version of the decision definition at the time. Read-only.")]
        [Key(5)]
        public int DefinitionVersion { get; set; }

        [Description("The inputs the decision was evaluated with. Read-only.")]
        [Key(6)]
        public List<ProcessDecisionLogInputDto> Inputs { get; set; } = [];

        [Description("The outputs the decision produced. Read-only.")]
        [Key(7)]
        public List<ProcessDecisionLogOutputDto> Outputs { get; set; } = [];

        [Description("The ids of the rules that matched. Read-only.")]
        [Key(8)]
        public List<string> MatchedRuleIds { get; set; } = [];

        [Description("The user the process ran as. Read-only.")]
        [Key(9)]
        public string? EvaluatedUser { get; set; }

        [Description("When the decision was evaluated, in UTC. Read-only.")]
        [Key(10)]
        public DateTime EvaluatedDate { get; set; }

        [Description("True while the engine's own history of this evaluation has not yet been deleted. Read-only.")]
        [Key(11)]
        public bool EngineHistoryOutstanding { get; set; }
    }
}