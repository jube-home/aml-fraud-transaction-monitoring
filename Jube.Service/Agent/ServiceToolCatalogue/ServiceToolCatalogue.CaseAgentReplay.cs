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

using Jube.Service.Agent.Models;
using Jube.Service.Repository.CaseAgentReplay;

namespace Jube.Service.Agent.ServiceToolCatalogue
{
    public static partial class ServiceToolCatalogue
    {
        static partial void AddCaseAgentReplay(List<ServiceToolDescriptor> tools)
        {
            tools.AddRange(
            [
                new ServiceToolDescriptor(
                    "CaseAgentReplayStart", OperationKind.Write, false, false,
                    "Queues a replay of the case triage prompt over cases already closed in a date window, to " +
                    "compare what the model would have recommended with what people decided.",
                    CaseAgentReplayService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "CaseAgentReplayList", OperationKind.Read, true, false,
                    "Lists the replays of the case triage prompt the caller can see, each with its status, the " +
                    "window it covered and its agreement figures.",
                    CaseAgentReplayService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "CaseAgentReplayGet", OperationKind.Read, true, false,
                    "Returns one replay: its status, the exact prompt used, the window, how many cases were " +
                    "selected, scored, agreed, missed or over-escalated, its agreement rate, and what the " +
                    "figures suggest should be done once it has completed.",
                    CaseAgentReplayService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "CaseAgentReplayCompare", OperationKind.Read, true, false,
                    "Compares two replays over the cases both replayed and scored: how many each answered the " +
                    "same, how many each matched the human outcome on, and the cases they answered " +
                    "differently.",
                    CaseAgentReplayService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "CaseAgentReplayListResults", OperationKind.Read, true, false,
                    "Lists the result of every case in one replay: what the model recommended against what " +
                    "people decided, whether the two agreed, and any audit disposition recorded.",
                    CaseAgentReplayService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "CaseAgentReplayListNotes", OperationKind.Read, true, false,
                    "Lists the audit notes added to one result of a replay, with who wrote each.",
                    CaseAgentReplayService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "CaseAgentReplaySetDisposition", OperationKind.Write, true, false,
                    "Records the auditor's finding on one result of a replay: that the agent was right, that " +
                    "the analyst was right, or that it is unclear.",
                    CaseAgentReplayService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "CaseAgentReplayAddNote", OperationKind.Write, false, false,
                    "Adds an audit note to one result of a replay.",
                    CaseAgentReplayService.RequiredPermissions)
            ]);
        }
    }
}
