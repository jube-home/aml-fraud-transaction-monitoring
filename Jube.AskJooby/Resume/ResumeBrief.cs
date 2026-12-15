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

using System.Globalization;
using System.Text;
using Jube.AskJooby.Planning;
using Jube.AskJooby.Resume.Models;

namespace Jube.AskJooby.Resume
{
    public static class ResumeBrief
    {
        public const string Marker = "[Turn anchor";

        public static string Build(ResumeContext resume, int maxAskCharacters)
        {
            var ask = resume.PriorAsk.Length > maxAskCharacters
                ? resume.PriorAsk[..maxAskCharacters].TrimEnd() + "..."
                : resume.PriorAsk;

            var builder = new StringBuilder();

            builder.AppendLine($"{Marker}, added by the platform for this call only, not said by anyone]");
            builder.AppendLine("This turn continues an earlier one that stopped before it finished. "
                               + $"It stopped because of: {resume.StopReason}.");
            builder.AppendLine("The caller asked, verbatim:");
            builder.AppendLine(ask);

            if (resume.Plan is { } plan)
            {
                builder.AppendLine(
                    $"The plan when it stopped, revision {plan.Revision.ToString(CultureInfo.InvariantCulture)}:");
                builder.AppendLine(PlanText.RenderCompact(plan, 100));
            }
            else
            {
                builder.AppendLine("No plan had been written when it stopped.");
            }

            if (!string.IsNullOrWhiteSpace(resume.Digest))
            {
                builder.AppendLine(
                    "What it had gathered, taken from the record of that turn and not written by the model:");
                builder.AppendLine(resume.Digest.Trim());
            }

            builder.Append("Carry on from the first step that is not done. Do not repeat work the evidence above "
                           + "already covers, and answer the caller's original request.");

            return builder.ToString();
        }
    }
}