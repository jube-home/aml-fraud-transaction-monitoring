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
using Jube.Service.Repository.CaseSuppression;

namespace Jube.Service.Agent.ServiceToolCatalogue
{
    public static partial class ServiceToolCatalogue
    {
        static partial void AddCaseSuppression(List<ServiceToolDescriptor> tools)
        {
            tools.AddRange(
            [
                new ServiceToolDescriptor(
                    "CaseSuppressionListByCase", OperationKind.Read, true, false,
                    "Lists the suppression requests made from one case, newest first, with their targets, evidence " +
                    "transactions, decisions, the counts when requested and what each is now: pending, approved, " +
                    "rejected, retracted, expired or removed.",
                    CaseSuppressionService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "CaseSuppressionRequest", OperationKind.Write, false, false,
                    "Requests that an override key and value be suppressed or forced on models and activation " +
                    "rules, from a case. Nothing changes until different people with the approval permission " +
                    "approve it. The value must be one the case journal carries, proved by archive ids from " +
                    "CaseSuppressionCandidatesListTransactions; a reason and a future expiry are required. Flagged as " +
                    "written by AskJooby.",
                    CaseSuppressionService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "CaseSuppressionRetract", OperationKind.Write, false, false,
                    "Withdraws a suppression request that is still pending, by the person who made it. The request " +
                    "moves to retracted with the note recorded, and it can be resubmitted after. Only the maker may " +
                    "do this, and never once a request has been decided.",
                    CaseSuppressionService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "CaseSuppressionResubmit", OperationKind.Write, false, false,
                    "Resubmits a suppression request that was rejected or retracted, by the person who made it, as " +
                    "a new version awaiting approval again. A new expiry in the future may be given, within the " +
                    "maximum, and the values forced are checked again.",
                    CaseSuppressionService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "CaseSuppressionGet", OperationKind.Read, true, false,
                    "Returns one suppression request: what it asks to suppress or force, the reason, expiry, " +
                    "who made it, every approval recorded, and the case counts when it was made and now.",
                    CaseSuppressionService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "CaseSuppressionListAwaiting", OperationKind.Read, true, false,
                    "Lists the suppression requests still waiting for approval.",
                    CaseSuppressionService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "CaseSuppressionGetVersions", OperationKind.Read, true, false,
                    "Lists every version of one suppression request, each resubmission being a new version, " +
                    "with the decisions recorded on each.",
                    CaseSuppressionService.RequiredPermissions)
            ]);
        }
    }
}
