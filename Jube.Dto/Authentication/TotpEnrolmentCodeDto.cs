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

namespace Jube.Dto.Authentication
{
    [Description("The single use code an administrator gives a user so that they can set up an authenticator app. " +
                 "Returned once, when the authenticator is reset, and never retrievable again.")]
    [MessagePackObject]
    public class TotpEnrolmentCodeDto
    {
        [Description("The enrolment code, to be passed to the user by a channel other than their password. It is " +
                     "valid until the authenticator is confirmed or the lifetime in hours set by " +
                     "MfaTotpEnrolmentCodeLifetimeHours has passed, and is replaced by the next reset.")]
        [Key(0)]
        public string EnrolmentCode { get; set; } = string.Empty;
    }
}
