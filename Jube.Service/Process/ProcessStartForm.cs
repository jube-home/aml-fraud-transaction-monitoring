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

using System.Collections.Concurrent;
using System.Xml;
using System.Xml.Linq;
using Jube.Service.Process.Models;

namespace Jube.Service.Process
{
    public static class ProcessStartForm
    {
        public const string FormProperty = "jube.startForm";
        public const string VariablesProperty = "jube.startFormVariables";

        private static readonly ConcurrentDictionary<string, ProcessStartFormDeclaration?> cache = new();

        public static ProcessStartFormDeclaration? Of(string versionKey, string? xml)
        {
            if (string.IsNullOrWhiteSpace(xml))
            {
                return null;
            }

            return cache.GetOrAdd(versionKey, _ => Parse(xml));
        }

        public static ProcessStartFormDeclaration? Parse(string xml)
        {
            try
            {
                var document = XDocument.Parse(xml, LoadOptions.None);

                var process = document.Descendants().FirstOrDefault(e => e.Name.LocalName == "process");

                var properties = process?.Elements().FirstOrDefault(e => e.Name.LocalName == "extensionElements")
                    ?.Elements().FirstOrDefault(e => e.Name.LocalName == "properties")
                    ?.Elements().Where(e => e.Name.LocalName == "property").ToList();

                if (properties is null)
                {
                    return null;
                }

                var form = properties.FirstOrDefault(p => (string?)p.Attribute("name") == FormProperty);

                if (!Guid.TryParse((string?)form?.Attribute("value"), out var formGuid))
                {
                    return null;
                }

                var declared = properties.FirstOrDefault(p => (string?)p.Attribute("name") == VariablesProperty);

                return new ProcessStartFormDeclaration(formGuid,
                    ProcessFormVariables.Parse((string?)declared?.Attribute("value")));
            }
            catch (XmlException)
            {
                return null;
            }
        }
    }
}
