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

namespace Jube.Service.Process
{
    public static class ProcessTaskPolicies
    {
        public const string DifferentPersonProperty = "jube.differentPerson";
        public const string DueProperty = "jube.due";

        private static readonly ConcurrentDictionary<string, IReadOnlyDictionary<string, TaskPolicy>> cache = new();

        public static IReadOnlyDictionary<string, TaskPolicy> Of(string versionKey, string? xml)
        {
            if (string.IsNullOrWhiteSpace(xml))
            {
                return new Dictionary<string, TaskPolicy>();
            }

            return cache.GetOrAdd(versionKey, _ => Parse(xml));
        }

        public static IReadOnlyDictionary<string, TaskPolicy> Parse(string xml)
        {
            var policies = new Dictionary<string, TaskPolicy>(StringComparer.Ordinal);

            try
            {
                var document = XDocument.Parse(xml, LoadOptions.None);

                foreach (var task in document.Descendants().Where(e => e.Name.LocalName == "userTask"))
                {
                    var key = (string?)task.Attribute("id");

                    if (string.IsNullOrEmpty(key))
                    {
                        continue;
                    }

                    var differentPerson = false;
                    TimeSpan? due = null;

                    foreach (var property in task.Descendants().Where(e => e.Name.LocalName == "property"))
                    {
                        var name = (string?)property.Attribute("name");
                        var value = (string?)property.Attribute("value");

                        if (name == DifferentPersonProperty)
                        {
                            differentPerson = string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);
                        }
                        else if (name == DueProperty && value is not null)
                        {
                            try
                            {
                                due = XmlConvert.ToTimeSpan(value);
                            }
                            catch (FormatException)
                            {
                                due = null;
                            }
                        }
                    }

                    if (differentPerson || due is not null)
                    {
                        policies[key] = new TaskPolicy(differentPerson, due);
                    }
                }
            }
            catch (XmlException)
            {
                return new Dictionary<string, TaskPolicy>();
            }

            return policies;
        }

        public sealed record TaskPolicy(bool DifferentPerson, TimeSpan? Due);
    }
}
