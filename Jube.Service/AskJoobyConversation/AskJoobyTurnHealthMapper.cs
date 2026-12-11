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

using Jube.AskJooby.Health;
using Jube.AskJooby.Health.Models;
using Jube.Dto.AskJoobyConversation;

namespace Jube.Service.AskJoobyConversation
{
    internal static class AskJoobyTurnHealthMapper
    {
        public static AskJoobyTurnHealthDto ToDto(TurnHealthReport report, TurnHealthLevel? peakLevel = null,
            TurnEffortGrade? peakEffort = null)
        {
            return new AskJoobyTurnHealthDto
            {
                Level = report.Level.ToString(),
                Effort = report.Effort.ToString(),
                Advice = report.Advice.ToString(),
                Summary = report.Summary,
                Reasons =
                [
                    .. report.Reasons.Select(reason => new AskJoobyTurnHealthReasonDto
                    {
                        Code = reason.Code.ToString(),
                        Severity = reason.Severity.ToString(),
                        Value = reason.Value,
                        Limit = reason.Limit,
                        Text = reason.Text,
                        Subject = reason.Subject
                    })
                ],
                Meters =
                [
                    .. report.Meters.Select(meter => new AskJoobyTurnHealthMeterDto
                    {
                        Key = meter.Key.ToString(), Used = meter.Used, Limit = meter.Limit, Percent = meter.Percent
                    })
                ],
                PeakLevel = TurnHealthEvaluator.Peak(report.Level, peakLevel ?? report.Level).ToString(),
                PeakEffort = TurnHealthEvaluator.Peak(report.Effort, peakEffort ?? report.Effort).ToString(),
                Measures =
                [
                    .. (report.Measures ?? []).Select(measure => new AskJoobyTurnHealthMeasureDto
                    {
                        Code = measure.Code.ToString(), Value = measure.Value, Heavy = measure.Heavy,
                        Grade = measure.Grade.ToString()
                    })
                ]
            };
        }
    }
}
