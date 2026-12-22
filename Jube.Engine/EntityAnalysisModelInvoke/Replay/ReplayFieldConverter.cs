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

using System;
using System.Globalization;
using System.Numerics;
using Jube.Dictionary;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Jube.Engine.EntityAnalysisModelInvoke.Replay
{
    public static class ReplayFieldConverter
    {
        public static bool TryAddTyped(DictionaryNoBoxing<string> payload, string name, JToken token, int dataTypeId)
        {
            if (token.Type is JTokenType.Null or JTokenType.Undefined)
            {
                return true;
            }

            switch (dataTypeId)
            {
                case 2:
                    if (!TryInteger(token, out var integer))
                    {
                        return false;
                    }

                    payload.TryAdd(name, integer);

                    return true;
                case 3:
                case 6:
                case 7:
                    if (!TryDouble(token, out var number))
                    {
                        return false;
                    }

                    payload.TryAdd(name, number);

                    return true;
                case 4:
                    if (!TryDate(token, out var date))
                    {
                        return false;
                    }

                    payload.TryAdd(name, date);

                    return true;
                case 5:
                    if (!TryBoolean(token, out var flag))
                    {
                        return false;
                    }

                    payload.TryAdd(name, flag);

                    return true;
                default:
                    payload.TryAdd(name, AsText(token));

                    return true;
            }
        }

        public static void AddCarried(DictionaryNoBoxing<string> payload, string name, JToken token)
        {
            switch (token.Type)
            {
                case JTokenType.Null:
                case JTokenType.Undefined:
                    return;
                case JTokenType.Boolean:
                    payload.TryAdd(name, token.Value<bool>());

                    return;
                case JTokenType.Integer:
                    var whole = token.Value<long>();

                    if (whole is >= int.MinValue and <= int.MaxValue)
                    {
                        payload.TryAdd(name, (int)whole);
                    }
                    else
                    {
                        payload.TryAdd(name, whole);
                    }

                    return;
                case JTokenType.Float:
                    payload.TryAdd(name, token.Value<double>());

                    return;
                case JTokenType.String:
                    payload.TryAdd(name, token.Value<string>());

                    return;
                case JTokenType.None:
                case JTokenType.Object:
                case JTokenType.Array:
                case JTokenType.Constructor:
                case JTokenType.Property:
                case JTokenType.Comment:
                case JTokenType.Date:
                case JTokenType.Raw:
                case JTokenType.Bytes:
                case JTokenType.Guid:
                case JTokenType.Uri:
                case JTokenType.TimeSpan:
                default:
                    payload.TryAdd(name, token.ToString(Formatting.None));

                    return;
            }
        }

        public static bool TryDouble(JToken token, out double value)
        {
            value = 0;

            switch (token.Type)
            {
                case JTokenType.Integer:
                case JTokenType.Float:
                    value = token.Value<double>();

                    return double.IsFinite(value);
                case JTokenType.String:
                    return double.TryParse(token.Value<string>()?.Trim(), NumberStyles.Float,
                               CultureInfo.InvariantCulture, out value)
                           && double.IsFinite(value);
                case JTokenType.None:
                case JTokenType.Object:
                case JTokenType.Array:
                case JTokenType.Constructor:
                case JTokenType.Property:
                case JTokenType.Comment:
                case JTokenType.Boolean:
                case JTokenType.Null:
                case JTokenType.Undefined:
                case JTokenType.Date:
                case JTokenType.Raw:
                case JTokenType.Bytes:
                case JTokenType.Guid:
                case JTokenType.Uri:
                case JTokenType.TimeSpan:
                default:
                    return false;
            }
        }

        public static bool TryDate(JToken token, out DateTime value)
        {
            value = default;

            return token.Type == JTokenType.String
                   && DateTime.TryParse(token.Value<string>()?.Trim(), CultureInfo.InvariantCulture,
                       DateTimeStyles.RoundtripKind, out value);
        }

        private static bool TryInteger(JToken token, out int value)
        {
            value = 0;

            switch (token.Type)
            {
                case JTokenType.Integer:
                    if (token is JValue { Value: BigInteger })
                    {
                        return false;
                    }

                    var whole = token.Value<long>();

                    if (whole is < int.MinValue or > int.MaxValue)
                    {
                        return false;
                    }

                    value = (int)whole;

                    return true;
                case JTokenType.Float:
                    var number = token.Value<double>();

                    // ReSharper disable once CompareOfFloatsByEqualityOperator
                    if (!double.IsFinite(number) || number != Math.Floor(number) || number < int.MinValue ||
                        number > int.MaxValue)
                    {
                        return false;
                    }

                    value = (int)number;

                    return true;
                case JTokenType.String:
                    return int.TryParse(token.Value<string>()?.Trim(), NumberStyles.Integer,
                        CultureInfo.InvariantCulture, out value);
                case JTokenType.None:
                case JTokenType.Object:
                case JTokenType.Array:
                case JTokenType.Constructor:
                case JTokenType.Property:
                case JTokenType.Comment:
                case JTokenType.Boolean:
                case JTokenType.Null:
                case JTokenType.Undefined:
                case JTokenType.Date:
                case JTokenType.Raw:
                case JTokenType.Bytes:
                case JTokenType.Guid:
                case JTokenType.Uri:
                case JTokenType.TimeSpan:
                default:
                    return false;
            }
        }

        private static bool TryBoolean(JToken token, out bool value)
        {
            value = false;

            switch (token.Type)
            {
                case JTokenType.Boolean:
                    value = token.Value<bool>();

                    return true;
                case JTokenType.Integer:
                    var whole = token.Value<long>();
                    value = whole == 1;

                    return whole is 0 or 1;
                case JTokenType.String:
                    switch (token.Value<string>()?.Trim().ToLowerInvariant())
                    {
                        case "true":
                        case "t":
                        case "yes":
                        case "y":
                        case "on":
                        case "1":
                            value = true;

                            return true;
                        case "false":
                        case "f":
                        case "no":
                        case "n":
                        case "off":
                        case "0":
                            return true;
                        default:
                            return false;
                    }
                case JTokenType.None:
                case JTokenType.Object:
                case JTokenType.Array:
                case JTokenType.Constructor:
                case JTokenType.Property:
                case JTokenType.Comment:
                case JTokenType.Float:
                case JTokenType.Null:
                case JTokenType.Undefined:
                case JTokenType.Date:
                case JTokenType.Raw:
                case JTokenType.Bytes:
                case JTokenType.Guid:
                case JTokenType.Uri:
                case JTokenType.TimeSpan:
                default:
                    return false;
            }
        }

        private static string AsText(JToken token)
        {
            return token.Type switch
            {
                JTokenType.String => token.Value<string>(),
                JTokenType.Boolean => token.Value<bool>() ? "true" : "false",
                JTokenType.Integer => token.Value<long>().ToString(CultureInfo.InvariantCulture),
                JTokenType.Float => token.Value<double>().ToString("R", CultureInfo.InvariantCulture),
                _ => token.ToString(Formatting.None)
            };
        }
    }
}