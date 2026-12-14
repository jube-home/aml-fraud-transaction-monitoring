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

namespace Jube.Dto.Repository.ProcessMonitoring
{
    [MessagePackObject]
    public class ProcessMonitoringStatusDto
    {
        [Description("The engine as seen by a health call. Read-only.")]
        [Key(0)]
        public ProcessMonitoringEngineStatusDto Engine { get; set; } = new();

        [Description("Engine load for the tenant; null when the engine could not be asked. Read-only.")]
        [Key(1)]
        public ProcessMonitoringLoadDto? Load { get; set; }

        [Description("External task backlog per topic the tenant has approved. Read-only.")]
        [Key(2)]
        public List<ProcessMonitoringBacklogDto> Backlog { get; set; } = [];

        [Description("Jube-side event queue. Read-only.")]
        [Key(3)]
        public ProcessMonitoringOutboxSummaryDto Outbox { get; set; } = new();

        [Description("Jube-side step outcomes. Read-only.")]
        [Key(4)]
        public ProcessMonitoringStepSummaryDto Steps { get; set; } = new();

        [Description("Every attempt to hand an event to the process machinery, by outcome. Read-only.")]
        [Key(100)]
        public ProcessMonitoringEmissionSummaryDto Emissions { get; set; } = new();

        [Description("Decision log rows whose engine history is still to be deleted. Read-only.")]
        [Key(101)]
        public ProcessMonitoringDecisionLogSummaryDto DecisionLog { get; set; } = new();

        [Description("Enabled hooks. Read-only.")]
        [Key(5)]
        public int EnabledHooks { get; set; }

        [Description("Per process: approved version and instances started. Read-only.")]
        [Key(6)]
        public List<ProcessMonitoringDefinitionSummaryDto> Definitions { get; set; } = [];

        [Description("This node's counters. Read-only.")]
        [Key(7)]
        public ProcessMonitoringMetricsDto Metrics { get; set; } = new();
    }
}