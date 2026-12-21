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
using Jube.Process.Abstractions.Models;

namespace Jube.Service.Process.Tools
{
    public static class ProcessStepInputs
    {
        private static readonly ConcurrentDictionary<string, IReadOnlyDictionary<string, IReadOnlySet<string>>> cache =
            new();

        public static IReadOnlySet<string> Declared(string versionKey, string? xml, string activityId)
        {
            if (string.IsNullOrWhiteSpace(xml))
            {
                return new HashSet<string>();
            }

            var activities = cache.GetOrAdd(versionKey, _ => Parse(xml));

            return activities.TryGetValue(activityId, out var names) ? names : new HashSet<string>();
        }

        public static IReadOnlyDictionary<string, IReadOnlySet<string>> Parse(string xml)
        {
            var result = new Dictionary<string, IReadOnlySet<string>>(StringComparer.Ordinal);

            try
            {
                var document = XDocument.Parse(xml, LoadOptions.None);

                foreach (var activity in document.Descendants().Where(e => e.Attribute("id") is not null))
                {
                    var names = activity.Elements().Where(e => e.Name.LocalName == "extensionElements")
                        .SelectMany(e => e.Elements()).Where(e => e.Name.LocalName == "inputOutput")
                        .SelectMany(e => e.Elements()).Where(e => e.Name.LocalName == "inputParameter")
                        .Select(e => (string?)e.Attribute("name")).Where(n => !string.IsNullOrEmpty(n))
                        .Select(n => n!).ToHashSet(StringComparer.Ordinal);

                    if (names.Count > 0)
                    {
                        result[(string)activity.Attribute("id")!] = names;
                    }
                }
            }
            catch (XmlException)
            {
                return new Dictionary<string, IReadOnlySet<string>>();
            }

            return result;
        }

        public static IReadOnlyDictionary<string, ProcessVariable> Restrict(
            IReadOnlyDictionary<string, ProcessVariable> variables, IReadOnlySet<string> declared)
        {
            return variables.Where(pair => declared.Contains(pair.Key))
                .ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);
        }
    }
}