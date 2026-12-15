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

using System.Xml;
using System.Xml.Linq;
using Jube.Service.Process.DryRun.Models;

namespace Jube.Service.Process.DryRun
{
    public static class ProcessDiagramParser
    {
        private static readonly HashSet<string> nodeKinds = new(StringComparer.Ordinal)
        {
            "startEvent", "endEvent", "intermediateCatchEvent", "intermediateThrowEvent", "boundaryEvent",
            "serviceTask", "userTask", "businessRuleTask", "callActivity", "exclusiveGateway", "parallelGateway",
            "inclusiveGateway", "eventBasedGateway", "subProcess"
        };

        public static ProcessDiagramModel? Parse(string xml)
        {
            try
            {
                var settings = new XmlReaderSettings
                {
                    DtdProcessing = DtdProcessing.Prohibit,
                    XmlResolver = null,
                    IgnoreComments = true
                };

                using var text = new StringReader(xml);
                using var reader = XmlReader.Create(text, settings);

                var document = XDocument.Load(reader);

                var messages = document.Descendants().Where(e => e.Name.LocalName == "message")
                    .Where(e => e.Attribute("id") is not null)
                    .GroupBy(e => (string)e.Attribute("id")!)
                    .ToDictionary(g => g.Key, g => (string?)g.First().Attribute("name") ?? g.Key,
                        StringComparer.Ordinal);

                var process = document.Descendants().FirstOrDefault(e => e.Name.LocalName == "process"
                                                                         && e.Elements().Any(c =>
                                                                             c.Name.LocalName == "startEvent"));

                if (process is null)
                {
                    return null;
                }

                var nodes = new List<ProcessDiagramNode>();
                var flows = new List<ProcessDiagramFlow>();

                foreach (var element in process.Elements())
                {
                    var kind = element.Name.LocalName;
                    var id = (string?)element.Attribute("id");

                    if (string.IsNullOrEmpty(id))
                    {
                        continue;
                    }

                    if (kind == "sequenceFlow")
                    {
                        flows.Add(new ProcessDiagramFlow(id, (string?)element.Attribute("name"),
                            (string?)element.Attribute("sourceRef") ?? string.Empty,
                            (string?)element.Attribute("targetRef") ?? string.Empty,
                            element.Elements().FirstOrDefault(c => c.Name.LocalName == "conditionExpression")?.Value
                                .Trim()));
                    }
                    else if (nodeKinds.Contains(kind))
                    {
                        nodes.Add(ToNode(element, kind, id, messages));
                    }
                }

                return new ProcessDiagramModel((string?)process.Attribute("id") ?? string.Empty, nodes, flows);
            }
            catch (XmlException)
            {
                return null;
            }
        }

        private static ProcessDiagramNode ToNode(
            XElement element, string kind, string id, IReadOnlyDictionary<string, string> messages)
        {
            string? eventKind = null;
            string? eventDetail = null;

            foreach (var definition in element.Elements().Where(e => e.Name.LocalName.EndsWith("EventDefinition",
                         StringComparison.Ordinal)))
            {
                eventKind = definition.Name.LocalName[..^"EventDefinition".Length];

                eventDetail = eventKind switch
                {
                    "timer" => definition.Elements().FirstOrDefault()?.Value.Trim(),
                    "message" => (string?)definition.Attribute("messageRef") is { } reference
                        ? messages.GetValueOrDefault(reference, reference)
                        : null,
                    _ => null
                };
            }

            var parameters = element.Elements().Where(e => e.Name.LocalName == "extensionElements")
                .SelectMany(e => e.Elements()).Where(e => e.Name.LocalName == "inputOutput")
                .SelectMany(e => e.Elements()).ToList();

            return new ProcessDiagramNode(id, kind, (string?)element.Attribute("name"), Attribute(element, "topic"),
                (string?)element.Attribute("attachedToRef"), eventKind, eventDetail,
                (string?)element.Attribute("calledElement"), Attribute(element, "decisionRef"),
                Attribute(element, "resultVariable"), (string?)element.Attribute("default"),
                Attribute(element, "candidateGroups"),
                [.. parameters.Where(p => p.Name.LocalName == "inputParameter").Select(ToParameter)],
                [.. parameters.Where(p => p.Name.LocalName == "outputParameter").Select(ToParameter)]);

            ProcessDiagramParameter ToParameter(XElement e)
            {
                return new ProcessDiagramParameter((string?)e.Attribute("name") ?? string.Empty, e.Value,
                    (string?)e.Attributes().FirstOrDefault(a => a.Name.LocalName == "variable"
                                                                && a.Name.NamespaceName != string.Empty));
            }
        }

        private static string? Attribute(XElement element, string localName)
        {
            return element.Attributes().FirstOrDefault(a => a.Name.LocalName == localName
                                                            && a.Name.NamespaceName != string.Empty)?.Value
                   ?? (string?)element.Attribute(localName);
        }
    }
}