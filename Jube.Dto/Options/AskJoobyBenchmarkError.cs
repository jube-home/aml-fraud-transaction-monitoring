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

namespace Jube.Dto.Options
{
    using System.ComponentModel;

    public enum AskJoobyBenchmarkError
    {
        [Description("Endpoint Unavailable")] EndpointUnavailable = 1,
        [Description("Unauthorised")] Unauthorised = 2,
        [Description("Host Blocked")] HostBlocked = 3,

        [Description("Resolves To Blocked Address")]
        ResolvesToBlockedAddress = 4,
        [Description("Host Not Resolved")] HostNotResolved = 5,
        [Description("Redirect Refused")] RedirectRefused = 6,
        [Description("Key Unreadable")] KeyUnreadable = 7,

        [Description("Demonstration Data Missing")]
        DemonstrationDataMissing = 8,

        [Description("Starter Not In Demonstration Tenant")]
        StarterNotInDemonstrationTenant = 9,
        [Description("Profile Deleted")] ProfileDeleted = 10,
        [Description("Stale")] Stale = 11,
        [Description("Unexpected")] Unexpected = 12,
        [Description("Build Changed")] BuildChanged = 13
    }
}