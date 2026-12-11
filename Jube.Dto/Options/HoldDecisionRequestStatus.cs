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

namespace Jube.Dto.Options
{
    [Description("Where a request to release or refuse outside a case stands.")]
    public enum HoldDecisionRequestStatus
    {
        [Description("Awaiting approval")]
        AwaitingApproval = 1,

        [Description("Rejected")]
        Rejected = 2,

        [Description("Approved, not applied")]
        ApprovedNotApplied = 3,

        [Description("Applied")]
        Applied = 4,

        [Description("Overtaken")]
        Overtaken = 5
    }
}
