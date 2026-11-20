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
using System.Globalization;
using System.Text;
using Jube.AskJooby.Governance.Interfaces;
using Jube.AskJooby.Health.Models;

namespace Jube.AskJooby.Tools.Health
{
    public sealed class CheckTurnHealthTool(ITurnGovernor governor)
    {
        public const string ToolName = "CheckTurnHealth";

        [Description(
            "Reports how this turn is going, from counts the platform keeps and without asking a model: a level " +
            "(OnTrack, Watching or OffTrack), an effort grade (Proportionate, Heavy or Extreme), the reasons, how much " +
            "of each limit is used and one thing to do next. Call it when you are unsure whether to keep " +
            "searching, send out another specialist or answer, and before sending out a specialist for a " +
            "question you may already be able to answer. It is read only, takes no arguments, and does not " +
            "count as a tool call against the turn.")]
        public string CheckTurnHealth()
        {
            return Describe(governor.Health());
        }

        public static string Describe(TurnHealthReport report)
        {
            var builder = new StringBuilder();

            builder.Append("Level: ").Append(report.Level).Append(". Effort: ").Append(report.Effort).AppendLine(".");

            foreach (var reason in report.Reasons)
            {
                builder.Append("- ").AppendLine(reason.Text);
            }

            builder.Append("Used: ").AppendJoin(", ", report.Meters
                    .Where(meter => meter.Limit > 0 && meter.Used > 0)
                    .Select(meter => string.Create(CultureInfo.InvariantCulture,
                        $"{meter.Key} {meter.Used}/{meter.Limit}")))
                .AppendLine(".");

            builder.Append("Next: ").Append(Advice(report.Advice));

            return builder.ToString();
        }

        private static string Advice(TurnHealthAdvice advice)
        {
            return advice switch
            {
                TurnHealthAdvice.AnswerNow => "answer now with what has been found.",
                TurnHealthAdvice.Narrow => "narrow the question and stop widening the search.",
                TurnHealthAdvice.StopDelegating => "stop sending out specialists and use what they returned.",
                _ => "carry on."
            };
        }
    }
}
