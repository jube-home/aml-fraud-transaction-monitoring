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

using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Xml.Linq;

namespace Jube.Test.Process
{
    public static class LibraryStepsTable
    {
        private static readonly XNamespace bpmn = "http://www.omg.org/spec/BPMN/20100524/MODEL";
        private static readonly XNamespace camunda = "http://camunda.org/schema/1.0/bpmn";

        public static string BeginMarker(string key)
        {
            return $"<!-- steps:{key} -->";
        }

        public const string EndMarker = "<!-- /steps -->";

        public static string Block(string key, string xml)
        {
            return BeginMarker(key) + "\n" + Render(xml) + EndMarker;
        }

        public static string Render(string xml)
        {
            var process = XDocument.Parse(xml).Descendants(bpmn + "process").Single();
            var flows = process.Elements(bpmn + "sequenceFlow").ToList();
            var nodes = process.Elements().Where(e => e.Name != bpmn + "sequenceFlow" && e.Attribute("id") is not null)
                .Where(e => e.Name.LocalName is not ("boundaryEvent" or "documentation" or "extensionElements"))
                .ToDictionary(e => (string)e.Attribute("id")!);

            var order = new List<string>();
            var queue = new Queue<string>();
            var starts = nodes.Values.Where(n => n.Name.LocalName == "startEvent")
                .Select(n => (string)n.Attribute("id")!);

            foreach (var start in starts)
            {
                queue.Enqueue(start);
            }

            foreach (var boundary in process.Elements(bpmn + "boundaryEvent"))
            {
                var host = (string?)boundary.Attribute("attachedToRef");

                if (host is not null && boundary.Element(bpmn + "timerEventDefinition") is not null)
                {
                    nodes[(string)boundary.Attribute("id")!] = boundary;
                }
            }

            while (queue.Count > 0)
            {
                var id = queue.Dequeue();

                if (order.Contains(id))
                {
                    continue;
                }

                order.Add(id);

                foreach (var target in flows.Where(f => (string?)f.Attribute("sourceRef") == id)
                             .Select(flow => (string?)flow.Attribute("targetRef")))
                {
                    if (target is not null && nodes.ContainsKey(target))
                    {
                        queue.Enqueue(target);
                    }
                }

                foreach (var boundary in process.Elements(bpmn + "boundaryEvent")
                             .Where(b => (string?)b.Attribute("attachedToRef") == id
                                         && b.Element(bpmn + "timerEventDefinition") is not null))
                {
                    queue.Enqueue((string)boundary.Attribute("id")!);
                }
            }

            var text = new StringBuilder();

            text.Append("| Step | Kind | What happens |\n");
            text.Append("|------|------|--------------|\n");

            foreach (var id in order)
            {
                var node = nodes[id];
                var outgoing = flows.Where(f => (string?)f.Attribute("sourceRef") == id).ToList();
                var (kind, what) = Describe(node, outgoing, nodes);

                text.Append($"| {Cell((string?)node.Attribute("name") ?? id)} | {kind} | {Cell(what)} |\n");
            }

            return text.ToString();
        }

        private static (string Kind, string What) Describe(
            XElement node, List<XElement> outgoing, Dictionary<string, XElement> nodes)
        {
            var documentation = Single((string?)node.Element(bpmn + "documentation") ?? string.Empty);
            var name = (string?)node.Attribute("name") ?? string.Empty;

            switch (node.Name.LocalName)
            {
                case "startEvent":
                    return ("Start", string.IsNullOrWhiteSpace(documentation) ? name : documentation);
                case "userTask":
                    return ("Person", documentation);
                case "serviceTask":
                    return ("Jube", documentation + " (" + (string?)node.Attribute(camunda + "topic") + ")");
                case "businessRuleTask":
                    return ("Decision table",
                        "Applies the decision table " + (string?)node.Attribute(camunda + "decisionRef") + ".");
                case "exclusiveGateway":
                case "inclusiveGateway":
                case "eventBasedGateway":
                    var arrows = string.Join("; ", outgoing.Select(f =>
                        $"{(string?)f.Attribute("name") ?? "(unnamed)"} to {NameOf(nodes, (string?)f.Attribute("targetRef"))}"));

                    return ("Choice", documentation + (arrows.Length == 0 ? string.Empty : " Arrows: " + arrows + "."));
                case "boundaryEvent":
                case "intermediateCatchEvent":
                    return ("Wait", documentation);
                case "endEvent":
                    return ("End", string.IsNullOrWhiteSpace(documentation) ? name : documentation);
                default:
                    return (node.Name.LocalName, documentation);
            }
        }

        private static string NameOf(Dictionary<string, XElement> nodes, string? id)
        {
            return id is not null && nodes.TryGetValue(id, out var node)
                ? (string?)node.Attribute("name") ?? id
                : id ?? string.Empty;
        }

        private static string Single(string text)
        {
            return string.Join(' ', text.Split(['\r', '\n'], System.StringSplitOptions.RemoveEmptyEntries)
                .Select(l => l.Trim()));
        }

        private static string Cell(string text)
        {
            return Single(text).Replace("|", "\\|");
        }
    }
}