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

namespace Jube.Dto.Repository.CaseAgentReplay
{
    [Description("A request to replay the triage prompt over closed cases and compare it with what people decided.")]
    [MessagePackObject]
    public class CaseAgentReplayRequestDto
    {
        [Description("Cases closed at or after this instant, in UTC. Required.")]
        [Key(0)]
        public DateTime FromDate { get; set; }

        [Description("Cases closed before this instant, in UTC. Required, after FromDate and within 366 days of it.")]
        [Key(1)]
        public DateTime ToDate { get; set; }

        [Description("The most cases to replay, newest closed first; 1 to 200. Defaults to 50.")]
        [Key(2)]
        public int MaximumCases { get; set; } = 50;

        [Description(
            "Minutes after a case was created at which the facts are cut off; 0 to 10080. Defaults to 60. Nothing later is shown to the model.")]
        [Key(3)]
        public int AsOfMinutes { get; set; } = 60;

        [Description("Only cases of this workflow, when given.")]
        [Key(4)]
        public Guid? CaseWorkflowGuid { get; set; }

        [Description(
            "A prompt to test in place of the built-in replay prompt, at most 4000 characters. Replaying the same window with two prompts compares them.")]
        [Key(5)]
        public string? Prompt { get; set; }
    }
}