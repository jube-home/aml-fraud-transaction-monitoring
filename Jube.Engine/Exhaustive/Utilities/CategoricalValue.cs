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
using Jube.Analytics.Categorical;
using Jube.Dictionary;
using Newtonsoft.Json.Linq;

namespace Jube.Engine.Exhaustive.Utilities
{
    public static class CategoricalValue
    {
        public static string FromToken(JToken token)
        {
            if (token == null)
            {
                return null;
            }

            return token.Type switch
            {
                JTokenType.String => token.Value<string>(),
                JTokenType.Integer => Convert.ToString(((JValue)token).Value, CultureInfo.InvariantCulture),
                JTokenType.Float => CategoricalNormaliser.ToRaw(token.Value<double>()),
                JTokenType.Boolean => CategoricalNormaliser.ToRaw(token.Value<bool>()),
                JTokenType.Date or JTokenType.Guid or JTokenType.Uri or JTokenType.TimeSpan =>
                    ((JValue)token).ToString(CultureInfo.InvariantCulture),
                _ => null
            };
        }

        public static string FromInternalValue(InternalValue value)
        {
            return value.Type switch
            {
                InternalValue.ValueType.String => value.AsString(),
                InternalValue.ValueType.Int => CategoricalNormaliser.ToRaw(value.AsInt()),
                InternalValue.ValueType.Double => CategoricalNormaliser.ToRaw(value.AsDouble()),
                InternalValue.ValueType.Bool => CategoricalNormaliser.ToRaw(value.AsBool()),
                InternalValue.ValueType.DateTime => value.AsDateTime().ToString("o", CultureInfo.InvariantCulture),
                InternalValue.ValueType.Guid => value.AsGuid().ToString("D"),
                _ => null
            };
        }
    }
}