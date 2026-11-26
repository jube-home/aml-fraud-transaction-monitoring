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
    [Description("What a user presents to confirm a new authenticator: their user name and password, and the six " +
                 "digit code the authenticator app shows for the secret they were given at set up.")]
    [MessagePackObject]
    public class TotpEnrolmentConfirmRequestDto
    {
        [Description("The user name of the user confirming the authenticator.")]
        [Key(0)]
        public string? UserName { get; set; }

        [Description("The user's password, protected in the same way as at sign-in.")]
        [Key(1)]
        public string? Password { get; set; }

        [Description("The six digit code the authenticator app currently shows.")]
        [Key(2)]
        public string? Mfa { get; set; }
    }
}
