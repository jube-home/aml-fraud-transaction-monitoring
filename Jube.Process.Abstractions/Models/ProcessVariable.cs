/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System.Globalization;

namespace Jube.Process.Abstractions.Models
{
    public sealed record ProcessVariable
    {
        public const int MaxTextCharacters = 2000;
        public const int MaxJsonCharacters = 1_000_000;

        private ProcessVariable(ProcessVariableType type, string? raw)
        {
            Type = type;
            Raw = raw;
        }

        public ProcessVariableType Type { get; }
        public string? Raw { get; }

        public static ProcessVariable Empty { get; } = new(ProcessVariableType.Null, null);

        public static ProcessVariable Text(string value)
        {
            if (value.Length > MaxTextCharacters)
            {
                throw new ArgumentException(
                    $"A text process variable is limited to {MaxTextCharacters} characters because the engine " +
                    "stores strings in a field that cannot hold more; send larger values as Json.", nameof(value));
            }

            return new ProcessVariable(ProcessVariableType.Text, value);
        }

        public static ProcessVariable Integer(long value)
        {
            return new ProcessVariable(ProcessVariableType.Integer, value.ToString(CultureInfo.InvariantCulture));
        }

        public static ProcessVariable Decimal(double value)
        {
            return new ProcessVariable(ProcessVariableType.Decimal, value.ToString("R", CultureInfo.InvariantCulture));
        }

        public static ProcessVariable Boolean(bool value)
        {
            return new ProcessVariable(ProcessVariableType.Boolean, value ? "true" : "false");
        }

        public static ProcessVariable Json(string json)
        {
            if (json.Length > MaxJsonCharacters)
            {
                throw new ArgumentException(
                    $"A Json process variable is limited to {MaxJsonCharacters} characters; keep large results " +
                    "behind a data pointer and carry the pointer.", nameof(json));
            }

            return new ProcessVariable(ProcessVariableType.Json, json);
        }

        public static ProcessVariable FromWire(ProcessVariableType type, string? raw)
        {
            return new ProcessVariable(type, raw);
        }
    }
}
