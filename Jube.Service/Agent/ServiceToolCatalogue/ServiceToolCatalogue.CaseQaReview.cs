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
using Jube.Service.Repository.CaseQaReview;

namespace Jube.Service.Agent.ServiceToolCatalogue
{
    public static partial class ServiceToolCatalogue
    {
        static partial void AddCaseQaReview(List<ServiceToolDescriptor> tools)
        {
            tools.AddRange(
            [
                new ServiceToolDescriptor(
                    "CaseQaReviewList", OperationKind.Read, true, false,
                    "Says whether the caller may quality-review a closed case (it was picked for sampling, is " +
                    "closed, and was not closed by the caller) and lists the reviews already made of it.",
                    CaseQaReviewService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "CaseQaReviewSubmit", OperationKind.Write, false, false,
                    "Records the caller's quality review of a closed case that was picked for sampling: a pass " +
                    "or fail verdict on how the analyst handled it, a verdict on the triage agent's " +
                    "recommendation where there was one, and an optional comment.",
                    CaseQaReviewService.RequiredPermissions)
            ]);
        }
    }
}
