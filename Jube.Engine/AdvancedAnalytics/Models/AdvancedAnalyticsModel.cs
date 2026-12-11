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

using System;
using System.Collections.Generic;
using Jube.Engine.AdvancedAnalytics.Interfaces;

namespace Jube.Engine.AdvancedAnalytics.Models
{
    public class AdvancedAnalyticsModel
    {
        public string Name { get; set; }
        public string Kind { get; set; }
        public bool ResponsePayload { get; set; }
        public bool ReportTable { get; set; }
        public double? MonitoringThreshold { get; set; }
        public int Id { get; init; }
        public Guid Guid { get; init; }
        public int AskJoobyAnalyticsInstanceId { get; init; }
        public int VersionId { get; init; }
        public Func<double[], double[]> Recall { get; set; }
        public Func<double[], IAdvancedAnalyticsExplanation> Explain { get; set; }
        public List<AdvancedAnalyticsModelVariable> VariablesInOrder { get; } = [];
    }
}