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
using Accord.Neuro;
using Jube.Engine.Exhaustive.Calibration;
using Jube.Engine.AdvancedAnalytics.Recall.Models;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Engine.Exhaustive.Models
{
    public class ExhaustiveSearchInstance
    {
        public string Name { get; set; }
        public bool ResponsePayload { get; set; }
        public bool ReportTable { get; set; }
        public double? MonitoringThreshold { get; set; }
        public int Id { get; init; }
        public Guid Guid { get; init; }
        public ActivationNetwork TopologyNetwork { get; set; }
        public AdvancedAnalyticsRecallModel ChallengerRecall { get; set; }
        public ExhaustiveCalibration Calibration { get; set; } = ExhaustiveCalibration.Identity;
        public List<ExhaustiveSearchInstancePromotedTrialInstanceVariable> NetworkVariablesInOrder { get; } = [];
    }
}