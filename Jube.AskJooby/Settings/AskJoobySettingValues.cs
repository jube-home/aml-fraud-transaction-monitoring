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

using System.Globalization;
using Jube.AskJooby.Settings.Models;

namespace Jube.AskJooby.Settings
{
    public static class AskJoobySettingValues
    {
        public const int MaximumTextLength = 2000;

        public static AskJoobySettingProblem Validate(AskJoobySettingDefinition definition, string? text,
            out string normalised)
        {
            normalised = string.Empty;

            if (text is null || text.Length > MaximumTextLength)
            {
                return AskJoobySettingProblem.TooLong;
            }

            var trimmed = text.Trim();

            switch (definition.Type)
            {
                case AskJoobySettingType.Int:
                    if (!long.TryParse(trimmed, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture,
                            out var whole))
                    {
                        return AskJoobySettingProblem.NotAWholeNumber;
                    }

                    normalised = whole.ToString(CultureInfo.InvariantCulture);

                    return Range(definition, whole);
                case AskJoobySettingType.Decimal:
                    if (!decimal.TryParse(trimmed, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                            CultureInfo.InvariantCulture, out var real))
                    {
                        return AskJoobySettingProblem.NotANumber;
                    }

                    normalised = real.ToString(CultureInfo.InvariantCulture);

                    return Range(definition, real);
                case AskJoobySettingType.Bool:
                    if (!bool.TryParse(trimmed, out var flag))
                    {
                        return AskJoobySettingProblem.NotTrueOrFalse;
                    }

                    normalised = flag ? "True" : "False";

                    return AskJoobySettingProblem.None;
                case AskJoobySettingType.String:
                default:
                    normalised = trimmed;

                    return AskJoobySettingProblem.None;
            }
        }

        public static bool TryNumber(string? text, out decimal number)
        {
            return decimal.TryParse(text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out number);
        }

        private static AskJoobySettingProblem Range(AskJoobySettingDefinition definition, decimal value)
        {
            if (definition.Min is not null && value < definition.Min)
            {
                return AskJoobySettingProblem.BelowMinimum;
            }

            if (definition.Max is not null && value > definition.Max)
            {
                return AskJoobySettingProblem.AboveMaximum;
            }

            return AskJoobySettingProblem.None;
        }
    }
}