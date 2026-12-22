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

using System;
using System.Text.RegularExpressions;
using Jube.Data.Naming;

namespace Jube.Data.Reporting
{
    public static partial class ParameterReference
    {
        public const string Prefix = "@";

        public static readonly Regex Pattern = GeneratedPattern();

        [GeneratedRegex(Prefix + "(?<name>" + TokenName.Grammar + ")")]
        private static partial Regex GeneratedPattern();

        public static string Of(string name)
        {
            return Prefix + TokenName.Escape(name);
        }

        public static bool IsReferable(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return false;
            }

            try
            {
                var sql = "SELECT " + Prefix + name;
                var references = ParameterTokenRewriter.References(sql);

                return Pattern.Count(sql) == 1 && references.Count == 1 &&
                       string.Equals(references[0], name, StringComparison.Ordinal);
            }
            catch (InvalidOperationException)
            {
                return false;
            }
        }
    }
}