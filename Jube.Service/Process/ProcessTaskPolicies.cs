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
using System.Net;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace Jube.Service.Process
{
    public static class ProcessTaskPolicies
    {
        public const string DifferentPersonProperty = "jube.differentPerson";
        public const string DueProperty = "jube.due";
        public const string DueBusinessProperty = "jube.dueBusiness";
        public const string OutcomesProperty = "jube.outcomes";
        public const string OutcomeNeedsReasonProperty = "jube.outcomeNeedsReason";
        public const int MaximumDocumentationCharacters = 600;
        public const int MaximumOutcomes = 12;
        public const int MaximumLabelCharacters = 100;

        private static readonly Regex tags = new("<[^>]*>", RegexOptions.Compiled);
        private static readonly Regex whitespace = new("\\s+", RegexOptions.Compiled);
        private static readonly Regex outcomeKey = new("^[a-z][a-z0-9-]{0,31}$", RegexOptions.Compiled);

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
                    TimeSpan? dueBusiness = null;
                    string? outcomes = null;
                    string? needReason = null;
                    string? formVariables = null;

                    foreach (var property in task.Descendants().Where(e => e.Name.LocalName == "property"))
                    {
                        var name = (string?)property.Attribute("name");
                        var value = (string?)property.Attribute("value");

                        if (name == DifferentPersonProperty)
                        {
                            differentPerson = string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);
                        }
                        else if (name == OutcomesProperty)
                        {
                            outcomes = value;
                        }
                        else if (name == ProcessFormVariables.Property)
                        {
                            formVariables = value;
                        }
                        else if (name == OutcomeNeedsReasonProperty)
                        {
                            needReason = value;
                        }
                        else if (name == DueProperty && value is not null)
                        {
                            due = Duration(value);
                        }
                        else if (name == DueBusinessProperty && value is not null)
                        {
                            dueBusiness = Duration(value);
                        }
                    }

                    var documentation = Documentation(task);
                    var declared = Outcomes(outcomes, needReason);

                    var mappings = ProcessFormVariables.Parse(formVariables);

                    if (differentPerson || due is not null || dueBusiness is not null || documentation is not null || declared.Count > 0
                        || mappings.Count > 0)
                    {
                        policies[key] = new TaskPolicy(differentPerson, due, documentation, declared, mappings, dueBusiness);
                    }
                }
            }
            catch (XmlException)
            {
                return new Dictionary<string, TaskPolicy>();
            }

            return policies;
        }

        private static TimeSpan? Duration(string value)
        {
            try
            {
                return XmlConvert.ToTimeSpan(value);
            }
            catch (FormatException)
            {
                return null;
            }
        }

        public static string? Documentation(XElement task)
        {
            var element = task.Elements().FirstOrDefault(e => e.Name.LocalName == "documentation");

            if (element is null)
            {
                return null;
            }

            var text = WebUtility.HtmlDecode(whitespace.Replace(tags.Replace(element.Value, " "), " ")).Trim();

            if (text.Length == 0)
            {
                return null;
            }

            return text.Length <= MaximumDocumentationCharacters
                ? text
                : text[..MaximumDocumentationCharacters].TrimEnd();
        }

        private static List<TaskOutcome> Outcomes(string? declared, string? needReason)
        {
            var result = new List<TaskOutcome>();

            if (string.IsNullOrWhiteSpace(declared))
            {
                return result;
            }

            var reasons = (needReason ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToHashSet(StringComparer.Ordinal);

            foreach (var part in declared.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var colon = part.IndexOf(':');

                if (colon <= 0)
                {
                    continue;
                }

                var key = part[..colon].Trim();
                var label = part[(colon + 1)..].Trim();

                if (!outcomeKey.IsMatch(key) || label.Length == 0 || result.Any(r => r.Key == key))
                {
                    continue;
                }

                if (label.Length > MaximumLabelCharacters)
                {
                    label = label[..MaximumLabelCharacters];
                }

                result.Add(new TaskOutcome(key, label, reasons.Contains(key)));

                if (result.Count == MaximumOutcomes)
                {
                    break;
                }
            }

            return result;
        }

        public sealed record TaskPolicy(
            bool DifferentPerson, TimeSpan? Due, string? Documentation, IReadOnlyList<TaskOutcome> Outcomes,
            IReadOnlyList<FormVariableMapping>? FormVariables = null, TimeSpan? DueBusiness = null);

        public sealed record TaskOutcome(string Key, string Label, bool NeedsReason);
    }
}
