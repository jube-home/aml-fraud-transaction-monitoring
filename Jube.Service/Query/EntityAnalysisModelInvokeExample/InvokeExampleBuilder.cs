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
using System.Text;
using System.Xml.Linq;
using Jube.Service.Query.EntityAnalysisModelInvokeExample.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Jube.Service.Query.EntityAnalysisModelInvokeExample
{
    public static class InvokeExampleBuilder
    {
        private const string DateFormat = "yyyy-MM-ddTHH:mm:ssZ";

        public static InvokeExampleBody Build(bool xml, IReadOnlyList<InvokeExampleField> fields,
            string? entryPath, string? referenceDatePath, DateTime utcNow, Guid entryId, int maximumBytes)
        {
            var values = new List<(string Label, string Path, object Value)>();

            if (!string.IsNullOrWhiteSpace(entryPath))
            {
                values.Add((entryPath, entryPath, entryId.ToString()));
            }

            if (!string.IsNullOrWhiteSpace(referenceDatePath))
            {
                values.Add((referenceDatePath, referenceDatePath, Format(utcNow)));
            }

            values.AddRange(fields.Select(field =>
                (field.Name, field.XPath, ValueOf(field, utcNow))));

            return xml ? BuildXml(values, maximumBytes) : BuildJson(values, maximumBytes);
        }

        private static InvokeExampleBody BuildJson(List<(string Label, string Path, object Value)> values,
            int maximumBytes)
        {
            var root = new JObject();
            var couldNotPlace = new List<string>();

            foreach (var (label, path, value) in values)
            {
                var steps = InvokeExamplePath.ParseJson(path);

                if (steps == null || !PlaceJson(root, steps, value))
                {
                    couldNotPlace.Add(label);
                }
            }

            var body = root.ToString(Formatting.Indented);

            return new InvokeExampleBody(Encoding.UTF8.GetByteCount(body) <= maximumBytes
                ? body
                : root.ToString(Formatting.None), couldNotPlace);
        }

        private static bool PlaceJson(JObject root, List<InvokeExampleStep> steps, object value)
        {
            JToken current = root;

            for (var i = 0; i < steps.Count; i++)
            {
                var step = steps[i];
                var last = i == steps.Count - 1;
                JToken? child;

                if (step.Index is { } index)
                {
                    if (current is not JArray array)
                    {
                        return false;
                    }

                    while (array.Count <= index)
                    {
                        array.Add(JValue.CreateNull());
                    }

                    child = array[index];
                }
                else
                {
                    if (current is not JObject parent)
                    {
                        return false;
                    }

                    child = parent[step.Name];
                }

                var empty = child == null || child.Type == JTokenType.Null;

                if (last)
                {
                    if (!empty)
                    {
                        return child is JValue;
                    }

                    Set(current, step, JToken.FromObject(value));

                    return true;
                }

                if (empty)
                {
                    child = steps[i + 1].Index == null ? new JObject() : new JArray();
                    Set(current, step, child);
                }

                current = child!;
            }

            return false;
        }

        private static void Set(JToken parent, InvokeExampleStep step, JToken value)
        {
            if (step.Index is { } index)
            {
                ((JArray)parent)[index] = value;
            }
            else
            {
                ((JObject)parent)[step.Name] = value;
            }
        }

        private static InvokeExampleBody BuildXml(List<(string Label, string Path, object Value)> values,
            int maximumBytes)
        {
            XElement? root = null;
            var written = new HashSet<XObject>();
            var couldNotPlace = new List<string>();

            foreach (var (label, path, value) in values)
            {
                var steps = InvokeExamplePath.ParseXml(path);

                if (steps == null || (root != null && root.Name.LocalName != steps[0].Name))
                {
                    couldNotPlace.Add(label);

                    continue;
                }

                root ??= new XElement(steps[0].Name);

                if (!PlaceXml(root, steps, Text(value), written))
                {
                    couldNotPlace.Add(label);
                }
            }

            if (root == null)
            {
                return new InvokeExampleBody("<Request />", couldNotPlace);
            }

            var body = root.ToString(SaveOptions.None);

            return new InvokeExampleBody(Encoding.UTF8.GetByteCount(body) <= maximumBytes
                ? body
                : root.ToString(SaveOptions.DisableFormatting), couldNotPlace);
        }

        private static bool PlaceXml(XElement root, List<InvokeExampleStep> steps, string value,
            HashSet<XObject> written)
        {
            var current = root;

            for (var i = 1; i < steps.Count; i++)
            {
                var step = steps[i];

                if (step.Attribute)
                {
                    if (current.Attribute(step.Name) == null)
                    {
                        current.SetAttributeValue(step.Name, value);
                    }

                    return true;
                }

                if (written.Contains(current))
                {
                    return false;
                }

                var index = step.Index ?? 1;

                while (current.Elements(step.Name).Count() < index)
                {
                    current.Add(new XElement(step.Name));
                }

                current = current.Elements(step.Name).ElementAt(index - 1);
            }

            if (written.Contains(current))
            {
                return true;
            }

            if (current.HasElements)
            {
                return false;
            }

            current.Value = value;
            written.Add(current);

            return true;
        }

        private static object ValueOf(InvokeExampleField field, DateTime utcNow)
        {
            var fallback = field.DefaultValue;
            var set = !string.IsNullOrEmpty(fallback);

            switch (field.DataTypeId)
            {
                case 2:
                    return set && int.TryParse(fallback, NumberStyles.Integer, CultureInfo.InvariantCulture,
                        out var integer)
                        ? integer
                        : 1;
                case 3:
                    return Number(fallback, 100.5);
                case 4:
                    if (!set)
                    {
                        return Format(utcNow);
                    }

                    return int.TryParse(fallback, NumberStyles.Integer, CultureInfo.InvariantCulture,
                        out var daysBack) && daysBack is >= -36500 and <= 36500
                        ? Format(utcNow.AddDays(-daysBack))
                        : fallback!;
                case 5:
                    return !set || fallback!.Equals("true", StringComparison.OrdinalIgnoreCase) || fallback == "1";
                case 6:
                    return Number(fallback, 51.5074);
                case 7:
                    return Number(fallback, -0.1278);
                case 8:
                    return set ? fallback! : "203.0.113.1";
                default:
                    return set ? fallback! : "Example";
            }
        }

        private static double Number(string? text, double otherwise)
        {
            return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number)
                   && double.IsFinite(number)
                ? number
                : otherwise;
        }

        private static string Format(DateTime utc)
        {
            return utc.ToString(DateFormat, CultureInfo.InvariantCulture);
        }

        private static string Text(object value)
        {
            return value switch
            {
                bool flag => flag ? "true" : "false",
                double number => number.ToString("R", CultureInfo.InvariantCulture),
                _ => Clean(Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty)
            };
        }

        private static string Clean(string value)
        {
            return new string(value.Where(System.Xml.XmlConvert.IsXmlChar).ToArray());
        }
    }
}