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

    public enum CaseSuppressionDecideBlock
    {
        [Description("None")] None = 0,
        [Description("Not pending")] NotPending = 1,
        [Description("Lapsed or expired")] Lapsed = 2,
        [Description("Own request")] OwnRequest = 3,

        [Description("Already approved by the caller")]
        AlreadyApproved = 4,

        [Description("The caller lacks the approval permission")]
        NoPermission = 5
    }
}