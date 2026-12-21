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

namespace Jube.Dto.Repository.FirstResponderInstance
{
    [Description("One run of the first responder report: the window it read, its status and how many checks matched.")]
    [MessagePackObject]
    public class FirstResponderInstanceDto
    {
        [Description("The identity of the run.")]
        [Key(0)]
        public Guid Guid { get; set; }

        [Description("The status of the run: 1 Pending, 2 Running, 3 Succeeded, 4 Failed, 5 Cancelled.")]
        [Key(1)]
        public int StatusId { get; set; }

        [Description("The start of the window the checks read, in UTC.")]
        [Key(2)]
        public DateTime WindowFromDate { get; set; }

        [Description("The end of the window the checks read, in UTC.")]
        [Key(3)]
        public DateTime WindowToDate { get; set; }

        [Description("How many check evaluations were made, one per check and subject, whether or not they matched.")]
        [Key(4)]
        public int ChecksEvaluated { get; set; }

        [Description("How many evaluations matched with severity Alert.")]
        [Key(5)]
        public int AlertCount { get; set; }

        [Description("How many evaluations matched with severity Note.")]
        [Key(6)]
        public int NoteCount { get; set; }

        [Description("How many groups of checks could not be read. Each is also listed as an alert.")]
        [Key(7)]
        public int SourcesFailed { get; set; }

        [Description("How many matching evaluations were not kept because the run reached its cap on results.")]
        [Key(8)]
        public int ResultsDropped { get; set; }

        [Description(
            "A fingerprint of the checks and default thresholds that ran, the same for two runs of the same catalogue.")]
        [Key(9)]
        public string CatalogueHash { get; set; } = string.Empty;

        [Description("The share of the run completed, from 0 to 1.")]
        [Key(10)]
        public double Progress { get; set; }

        [Description("A plain reason a failed run failed.")]
        [Key(11)]
        public string? Error { get; set; }

        [Description("The user who asked for the run.")]
        [Key(12)]
        public string CreatedUser { get; set; } = string.Empty;

        [Description("When the run was asked for, in UTC.")]
        [Key(13)]
        public DateTime CreatedDate { get; set; }

        [Description("When the run began, in UTC. Empty while it is pending.")]
        [Key(14)]
        public DateTime? StartedDate { get; set; }

        [Description("When the run succeeded or failed, in UTC. Empty until then.")]
        [Key(15)]
        public DateTime? CompletedDate { get; set; }

        [Description("The start of the contrast window the same checks were also evaluated over, in UTC.")]
        [Key(16)]
        public DateTime ContrastFromDate { get; set; }

        [Description("The end of the contrast window, in UTC.")]
        [Key(17)]
        public DateTime ContrastToDate { get; set; }

        [Description("How many of the alerts did not also match in the contrast window, so are new since it.")]
        [Key(18)]
        public int NewAlertCount { get; set; }

        [Description(
            "A fingerprint of the threshold overrides in force when the run started, the same for two runs with the same overrides. Null when every check used its default.")]
        [Key(19)]
        public string? ThresholdHash { get; set; }

        [Description("True when a stop has been asked for and the run has not yet stopped.")]
        [Key(20)]
        public bool CancelRequested { get; set; }
    }
}