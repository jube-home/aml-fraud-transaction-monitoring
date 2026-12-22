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

namespace Jube.Data.Query.GetCaseWorkflowXPathByCaseWorkflowIdQuery.Models
{
    using System;
    using System.Text.RegularExpressions;

    public static partial class LegacyCaseWorkflowXPath
    {
        private const int StringDataTypeId = 1;

        [GeneratedRegex(@"^(?:\$\.)?payload\.([A-Za-z0-9_]+)$",
            RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
        private static partial Regex PayloadMember();

        public static GetCaseWorkflowXPathByCaseWorkflowIdQueryDto ToDto(string name, string xPath, byte? drill)
        {
            if (string.IsNullOrWhiteSpace(xPath))
            {
                return null;
            }

            var path = Format(xPath.Trim());

            return new GetCaseWorkflowXPathByCaseWorkflowIdQueryDto
            {
                XPath = path,
                Key = KeyOf(name, path),
                DataTypeId = StringDataTypeId,
                Drill = drill == 1,
                SourceNotNamed = true
            };
        }

        public static string Format(string xPath)
        {
            var splits = xPath.Split(".");

            return splits.Length > 1 && splits[0].Equals("data", StringComparison.OrdinalIgnoreCase)
                ? splits[1]
                : xPath;
        }

        private static string KeyOf(string name, string path)
        {
            var match = PayloadMember().Match(path);

            return match.Success ? match.Groups[1].Value : name;
        }
    }
}