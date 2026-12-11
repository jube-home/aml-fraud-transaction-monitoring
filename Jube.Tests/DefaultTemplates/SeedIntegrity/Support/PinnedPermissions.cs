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

using System.Collections.Generic;
namespace Jube.Test.DefaultTemplates.SeedIntegrity.Support;

internal static class PinnedPermissions
{
    public static readonly IReadOnlyDictionary<string, string> ByRegistry = new Dictionary<string, string>
    {
        ["Case: Workflow Dashboard"] = "1,17,18,19,44,45,49",
        ["Cases: Analyst Activity"] = "1,18,19,22",
        ["Cases: Flow and Handoffs"] = "1,18,19",
        ["Cases: Registers"] = "1,17,18,19",
        ["Cases: Suppressions and Overrides"] = "1,2",
        ["Configuration: Inventory and Change Audit"] = "3,6,7,9,10,11,12,13,14,17,37,44,45",
        ["Executive: Audit Readiness"] = "1,2,17,18,19,44,45",
        ["Executive: Board Compliance Overview"] = "1,17,18,19,44,45",
        ["Executive: Detection Effectiveness and Geography"] = "1,17,18,19",
        ["Executive: Rule and Model Governance"] = "1,6,16,17,44,45,61",
        ["Executive: SLA and Bottlenecks"] = "1,18,19",
        ["Executive: Screening Overview"] = "1,11,18,19,29",
        ["Models: Machine Learning"] = "16,48",
        ["Monitoring: Entities"] = "1,17,18,19,30",
        ["Monitoring: Transaction Volumes"] = "1,17",
        ["Network: Graph"] = "49",
        ["Platform: Health and Performance"] = "5,6,26,27,38,65,73,74",
        ["Platform: Reporting Usage"] = "1,28,31,33",
        ["Rules: Activation Rule Performance"] = "1,6,17,18,19",
        ["Rules: Gateway and Sampling"] = "6,10,40",
        ["Rules: Outcomes and Precision"] = "1,17,18,19",
        ["Rules: Overlap and Redundancy"] = "1",
        ["Rules: Shadow and Tuning Evidence"] = "1,17,18,19,61",
        ["Screening: Sanctions Lists"] = "1,11,29"
    };
}
