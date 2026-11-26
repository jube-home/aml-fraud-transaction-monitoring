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
using Jube.Service.Query.CaseSuppressionCandidates;

namespace Jube.Service.Agent.ServiceToolCatalogue
{
    public static partial class ServiceToolCatalogue
    {
        static partial void AddCaseSuppressionCandidates(List<ServiceToolDescriptor> tools)
        {
            tools.AddRange(
            [
                new ServiceToolDescriptor(
                    "CaseSuppressionCandidatesListKeys", OperationKind.Read, true, false,
                    "Lists the keys a suppression can be made on from a case: the case key of the case, with " +
                    "whether it is flagged Enable Override and so can be suppressed, then every other request " +
                    "XPath of the case workflow model that is.",
                    CaseSuppressionCandidatesService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "CaseSuppressionCandidatesListInForce", OperationKind.Read, true, false,
                    "Lists the overrides already in force, set from any case or on the Override page, for the " +
                    "values that appear in the journal of the case key of a case, for every override key.",
                    CaseSuppressionCandidatesService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "CaseSuppressionCandidatesGetReasonDraft", OperationKind.Read, true, false,
                    "Builds the reason a suppression request starts with, from facts only: what is suppressed, " +
                    "for which key and value, how many transactions on this case carry it, when, how widely it " +
                    "is carried, and the expiry.",
                    CaseSuppressionCandidatesService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "CaseSuppressionCandidatesListValues", OperationKind.Read, true, false,
                    "Lists the distinct values of one override key across the whole journal of the case key of " +
                    "a case (and the merged journal keys when given), each with how many transactions in this " +
                    "case key carry it, first and last seen, and, where the archive index for the key is " +
                    "ready, how many transactions and distinct case keys carry it across the model archive.",
                    CaseSuppressionCandidatesService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "CaseSuppressionCandidatesListTransactions", OperationKind.Read, true, false,
                    "Lists the transactions in the journal of the case key of a case (and merged journal keys) " +
                    "that carry one value of an override key, newest first, at most 200 for each key: when, " +
                    "the response elevation and which visible rules fired.",
                    CaseSuppressionCandidatesService.RequiredPermissions)
            ]);
        }
    }
}
