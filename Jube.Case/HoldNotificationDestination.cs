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

using System.Net.Mail;
using System.Text.RegularExpressions;

namespace Jube.Case
{
    public static class HoldNotificationDestination
    {
        public const int MaximumRecipients = 10;

        private static readonly Regex payloadToken = new(@"^\[@(Payload\.[^@\[\],;]+)@\]\z",
            RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

        private static readonly Regex telephone = new(@"^\+?[0-9 ()\-]{5,32}\z", RegexOptions.CultureInvariant,
            TimeSpan.FromSeconds(1));

        public static bool IsValidTemplate(string? template, bool sms)
        {
            var parts = Split(template);

            return parts.Length > 0 && parts.Length <= (sms ? 1 : MaximumRecipients) &&
                   parts.All(p => payloadToken.IsMatch(p) || IsAddress(p, sms));
        }

        public static string? Resolve(string? template, IReadOnlyDictionary<string, string?> values, bool sms)
        {
            if (!IsValidTemplate(template, sms))
            {
                return null;
            }

            var resolved = new List<string>();

            foreach (var part in Split(template))
            {
                var match = payloadToken.Match(part);
                var value = match.Success
                    ? values.FirstOrDefault(f =>
                        string.Equals(f.Key, match.Groups[1].Value, StringComparison.OrdinalIgnoreCase)).Value?.Trim()
                    : part;

                if (value == null || !IsAddress(value, sms))
                {
                    return null;
                }

                resolved.Add(value);
            }

            return string.Join(",", resolved);
        }

        private static string[] Split(string? template)
        {
            return (template ?? string.Empty).Split([',', ';'],
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        }

        private static bool IsAddress(string value, bool sms)
        {
            if (value.Any(char.IsControl))
            {
                return false;
            }

            if (sms)
            {
                return telephone.IsMatch(value);
            }

            return value.Length <= 320 && MailAddress.TryCreate(value, out var address) && address.Address == value;
        }
    }
}
