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
using Jube.Schema.DoBlocks.Exceptions;
using Jube.Schema.DoBlocks.Values;

namespace Jube.Schema.DoBlocks.Functions
{
    public static class PostgresValues
    {
        public static string ToText(object? value)
        {
            return value switch
            {
                string text => text,
                bool flag => flag ? "t" : "f",
                long number => number.ToString(CultureInfo.InvariantCulture),
                double number => number.ToString("R", CultureInfo.InvariantCulture),
                PlRegclass regclass => RenderRegclass(regclass),
                _ => throw new NotEvaluableException("A value of this kind has no text form in the model")
            };
        }

        private static string RenderRegclass(PlRegclass regclass)
        {
            var name = PostgresQuoting.QuoteIdentifier(regclass.Name);

            return regclass.Schema == "public" ? name : PostgresQuoting.QuoteIdentifier(regclass.Schema) + "." + name;
        }
    }
}
