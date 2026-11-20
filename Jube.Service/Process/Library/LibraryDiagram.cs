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

using System.Globalization;
using System.Text;

namespace Jube.Service.Process.Library
{
    public sealed class LibraryDiagram(string processId, string processName)
    {
        private const int CellWidth = 170;
        private const int CellHeight = 120;
        private const int Margin = 50;

        private readonly List<DiagramNode> nodes = [];
        private readonly List<DiagramFlow> flows = [];
        private readonly StringBuilder extras = new();
        private readonly StringBuilder processProperties = new();
        private string? purpose;

        public LibraryDiagram Node(string id, string kind, int column, int row, string elementXml)
        {
            nodes.Add(new DiagramNode(id, kind, column, row, null, 0, elementXml));

            return this;
        }

        public LibraryDiagram Boundary(string id, string host, int slot, string elementXml)
        {
            nodes.Add(new DiagramNode(id, "boundaryEvent", 0, 0, host, slot, elementXml));

            return this;
        }

        public LibraryDiagram Flow(string id, string from, string to, string? conditionXml = null, string? name = null)
        {
            flows.Add(new DiagramFlow(id, from, to, conditionXml, name));

            return this;
        }

        public LibraryDiagram Purpose(string text)
        {
            purpose = text;

            return this;
        }

        public LibraryDiagram Extra(string xml)
        {
            extras.Append(xml);

            return this;
        }

        public LibraryDiagram ProcessProperty(string name, string value)
        {
            processProperties.Append($"<camunda:property name=\"{name}\" value=\"{System.Security.SecurityElement.Escape(value)}\"/>");

            return this;
        }

        public string Build()
        {
            var shapes = new Dictionary<string, (int X, int Y, int W, int H)>(StringComparer.Ordinal);

            foreach (var node in nodes.Where(n => n.Host is null))
            {
                var (w, h) = SizeOf(node.Kind);
                var cx = Margin + node.Column * CellWidth + CellWidth / 2;
                var cy = Margin + node.Row * CellHeight + CellHeight / 2;

                shapes[node.Id] = (cx - w / 2, cy - h / 2, w, h);
            }

            foreach (var node in nodes.Where(n => n.Host is not null))
            {
                var host = shapes[node.Host!];

                shapes[node.Id] = (host.X + 18 + node.Slot * 44, host.Y + host.H - 18, 36, 36);
            }

            var xml = new StringBuilder();

            xml.Append("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n");
            xml.Append("<bpmn:definitions xmlns:bpmn=\"http://www.omg.org/spec/BPMN/20100524/MODEL\" ");
            xml.Append("xmlns:bpmndi=\"http://www.omg.org/spec/BPMN/20100524/DI\" ");
            xml.Append("xmlns:dc=\"http://www.omg.org/spec/DD/20100524/DC\" ");
            xml.Append("xmlns:di=\"http://www.omg.org/spec/DD/20100524/DI\" ");
            xml.Append("xmlns:camunda=\"http://camunda.org/schema/1.0/bpmn\" ");
            xml.Append("xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" ");
            xml.Append($"id=\"{processId}-definitions\" targetNamespace=\"http://jube.io/process/library\">\n");
            xml.Append(extras);
            xml.Append($"<bpmn:process id=\"{processId}\" name=\"{processName}\" isExecutable=\"true\" ");
            xml.Append("camunda:historyTimeToLive=\"90\">\n");

            if (purpose is not null)
            {
                xml.Append("<bpmn:documentation>").Append(System.Security.SecurityElement.Escape(purpose))
                    .Append("</bpmn:documentation>\n");
            }

            if (processProperties.Length > 0)
            {
                xml.Append("<bpmn:extensionElements><camunda:properties>").Append(processProperties)
                    .Append("</camunda:properties></bpmn:extensionElements>\n");
            }

            foreach (var node in nodes)
            {
                xml.Append(Documented(node)).Append('\n');
            }

            foreach (var flow in flows)
            {
                xml.Append($"<bpmn:sequenceFlow id=\"{flow.Id}\" sourceRef=\"{flow.From}\" targetRef=\"{flow.To}\"");

                if (flow.Name is not null)
                {
                    xml.Append($" name=\"{System.Security.SecurityElement.Escape(flow.Name)}\"");
                }

                xml.Append(flow.ConditionXml is null
                    ? "/>\n"
                    : $">{flow.ConditionXml}</bpmn:sequenceFlow>\n");
            }

            xml.Append("</bpmn:process>\n");
            xml.Append($"<bpmndi:BPMNDiagram id=\"{processId}-diagram\"><bpmndi:BPMNPlane id=\"{processId}-plane\" ");
            xml.Append($"bpmnElement=\"{processId}\">\n");

            foreach (var node in nodes)
            {
                var s = shapes[node.Id];
                var marker = node.Kind == "exclusiveGateway" || node.Kind == "eventBasedGateway"
                    ? " isMarkerVisible=\"true\""
                    : string.Empty;

                xml.Append($"<bpmndi:BPMNShape id=\"{node.Id}-shape\" bpmnElement=\"{node.Id}\"{marker}>");
                xml.Append($"<dc:Bounds x=\"{s.X}\" y=\"{s.Y}\" width=\"{s.W}\" height=\"{s.H}\"/></bpmndi:BPMNShape>\n");
            }

            foreach (var flow in flows)
            {
                var from = shapes[flow.From];
                var to = shapes[flow.To];
                var fromBoundary = nodes.First(n => n.Id == flow.From).Host is not null;

                var sx = fromBoundary ? from.X + from.W / 2 : from.X + from.W;
                var sy = fromBoundary ? from.Y + from.H : from.Y + from.H / 2;
                var tx = to.X;
                var ty = to.Y + to.H / 2;

                xml.Append($"<bpmndi:BPMNEdge id=\"{flow.Id}-edge\" bpmnElement=\"{flow.Id}\">");

                if (fromBoundary)
                {
                    xml.Append(Point(sx, sy)).Append(Point(sx, ty)).Append(Point(tx, ty));
                }
                else if (sy == ty)
                {
                    xml.Append(Point(sx, sy)).Append(Point(tx, ty));
                }
                else
                {
                    var mx = (sx + tx) / 2;

                    xml.Append(Point(sx, sy)).Append(Point(mx, sy)).Append(Point(mx, ty)).Append(Point(tx, ty));
                }

                xml.Append("</bpmndi:BPMNEdge>\n");
            }

            xml.Append("</bpmndi:BPMNPlane></bpmndi:BPMNDiagram>\n</bpmn:definitions>");

            return xml.ToString();
        }

        private string Documented(DiagramNode node)
        {
            if (node.ElementXml.Contains("<bpmn:documentation>", StringComparison.Ordinal))
            {
                return node.ElementXml;
            }

            var note = NoteFor(node);

            if (note is null)
            {
                return node.ElementXml;
            }

            var documentation = $"<bpmn:documentation>{System.Security.SecurityElement.Escape(note)}</bpmn:documentation>";
            var trimmed = node.ElementXml.TrimEnd();

            if (trimmed.EndsWith("/>", StringComparison.Ordinal) && !trimmed.Contains("</bpmn:", StringComparison.Ordinal))
            {
                var open = trimmed[..^2];
                var name = open[1..].Split(' ', 2)[0];

                return $"{open}>{documentation}</{name}>";
            }

            var close = trimmed.IndexOf('>', StringComparison.Ordinal);

            return trimmed[..(close + 1)] + documentation + trimmed[(close + 1)..];
        }

        private string? NoteFor(DiagramNode node)
        {
            var authored = ProcessLibraryNotes.For(processId, node.Id);

            if (authored is not null)
            {
                return authored;
            }

            if (node.Kind == "boundaryEvent" && node.ElementXml.Contains("<bpmn:errorEventDefinition", StringComparison.Ordinal))
            {
                return ProcessLibraryNotes.StepFailed;
            }

            const string label = "Starts when:";

            if (node.Kind != "startEvent" || purpose is null)
            {
                return null;
            }

            var line = purpose.Split('\n').FirstOrDefault(l => l.StartsWith(label, StringComparison.Ordinal));

            return line is null ? null : line[label.Length..].Trim();
        }

        private static string Point(int x, int y)
        {
            return string.Create(CultureInfo.InvariantCulture, $"<di:waypoint x=\"{x}\" y=\"{y}\"/>");
        }

        private static (int W, int H) SizeOf(string kind)
        {
            return kind switch
            {
                "startEvent" or "endEvent" or "intermediateCatchEvent" => (36, 36),
                "exclusiveGateway" or "eventBasedGateway" => (50, 50),
                _ => (100, 80)
            };
        }

        private sealed record DiagramNode(
            string Id, string Kind, int Column, int Row, string? Host, int Slot, string ElementXml);

        private sealed record DiagramFlow(string Id, string From, string To, string? ConditionXml, string? Name);
    }
}
