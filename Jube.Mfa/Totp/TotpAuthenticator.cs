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

using System.Security.Cryptography;
using System.Text;
using OtpNet;

namespace Jube.Mfa.Totp
{
    public static class TotpAuthenticator
    {
        public const int SecretBytes = 20;
        public const int Digits = 6;
        public const int PeriodSeconds = 30;
        public const int DriftSteps = 1;

        public static byte[] GenerateSecret()
        {
            return RandomNumberGenerator.GetBytes(SecretBytes);
        }

        public static string ToBase32(byte[] secret)
        {
            return Base32Encoding.ToString(secret);
        }

        public static string ProvisioningUri(string issuer, string account, byte[] secret)
        {
            var label = Uri.EscapeDataString(issuer) + ":" + Uri.EscapeDataString(account);

            return $"otpauth://totp/{label}?secret={ToBase32(secret)}&issuer={Uri.EscapeDataString(issuer)}" +
                   $"&algorithm=SHA1&digits={Digits}&period={PeriodSeconds}";
        }

        public static bool Verify(byte[] secret, string? code, long lastAcceptedStep, out long step,
            DateTime? at = null)
        {
            step = 0;

            if (string.IsNullOrWhiteSpace(code) || code.Length != Digits || !code.All(char.IsAsciiDigit))
            {
                return false;
            }

            var moment = at ?? DateTime.UtcNow;

            if (moment.Kind == DateTimeKind.Local)
            {
                moment = moment.ToUniversalTime();
            }

            var currentStep = (moment.Ticks - DateTime.UnixEpoch.Ticks) / TimeSpan.TicksPerSecond / PeriodSeconds;
            // ReSharper disable RedundantArgumentDefaultValue
            var totp = new OtpNet.Totp(secret, PeriodSeconds, OtpHashMode.Sha1, Digits);
            // ReSharper restore RedundantArgumentDefaultValue
            var presented = Encoding.ASCII.GetBytes(code);
            var accepted = false;
            var matched = 0L;

            for (var offset = -DriftSteps; offset <= DriftSteps; offset++)
            {
                var candidate = currentStep + offset;
                var expected = Encoding.ASCII.GetBytes(
                    totp.ComputeTotp(DateTime.UnixEpoch.AddSeconds((double)candidate * PeriodSeconds)));

                var equal = CryptographicOperations.FixedTimeEquals(expected, presented);

                if (!equal || candidate <= lastAcceptedStep || (accepted && candidate <= matched))
                {
                    continue;
                }

                accepted = true;
                matched = candidate;
            }

            step = accepted ? matched : 0;

            return accepted;
        }
    }
}