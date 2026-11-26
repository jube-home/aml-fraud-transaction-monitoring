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
using System.Text.Json.Serialization;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Authentication
{
    [Description("Which single sign-on methods this installation has switched on, so a sign-in page can try them " +
                 "before it asks for a user name and password. Neither is on by default.")]
    [MessagePackObject]
    public class AuthenticationMethodsDto
    {
        [Description("True when Windows integrated (Negotiate) authentication is enabled.")]
        [Key(0)]
        public bool Negotiate { get; init; }

        [Description("True when sign-in is delegated to an OpenID Connect identity provider.")]
        [JsonPropertyName("oauth")]
        [Key(1)]
        public bool OAuth { get; init; }

        [Description("True when multi-factor authentication is on and uses an authenticator app (TOTP), so the " +
                     "sign-in page offers to set one up.")]
        [Key(2)]
        public bool Totp { get; init; }

        [Description("The Base64 encoded PEM RSA public key the sign-in page encrypts the password with before it " +
                     "sends it, with RSA-OAEP and SHA-256. Present only when PasswordAsymmetricEncryption is True, " +
                     "otherwise null and the password is sent as it is. It is a public key and not a secret.")]
        [Key(3)]
        public string? PasswordPublicKey { get; init; }
    }
}
