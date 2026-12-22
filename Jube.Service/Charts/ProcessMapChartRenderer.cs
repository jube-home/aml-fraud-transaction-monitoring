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

using System.ComponentModel;
using System.Reflection;
using Jube.Charting.Core.Models;
using Jube.Charting.Diagrams;
using Jube.Charting.Diagrams.Exceptions;
using Jube.Charting.Diagrams.Models;
using Jube.Dto.Options;
using Jube.Dto.Repository.ProcessMap;
using Jube.Resources;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Charts
{
    public static class ProcessMapChartRenderer
    {
        private const int MaxPerLayer = 12;

        public static string Render(ProcessMapDto map, bool dark, IStringLocalizer? strings = null,
            string edgeOffFormat = "{0} (off)")
        {
            var limit = DiagramLimits.MaxGraphNodes;

            while (true)
            {
                try
                {
                    return Build(map, Fitting(map, limit), dark, strings, edgeOffFormat).Render();
                }
                catch (DiagramTooLargeException) when (limit > 4)
                {
                    limit /= 2;
                }
            }
        }

        private static HashSet<string> Fitting(ProcessMapDto map, int limit)
        {
            var byId = map.Nodes.ToDictionary(n => n.Id, StringComparer.Ordinal);
            var parents = map.Edges.Where(e => byId.ContainsKey(e.From)).ToLookup(e => e.To, e => e.From);
            var kept = new HashSet<string>(StringComparer.Ordinal);

            foreach (var edge in map.Edges)
            {
                if (!byId.TryGetValue(edge.To, out var target) || target.KindId != (int)ProcessMapKind.Process
                                                               || !byId.ContainsKey(edge.From))
                {
                    continue;
                }

                var chain = new HashSet<string>(StringComparer.Ordinal) { edge.To };
                var pending = new Stack<string>([edge.From]);

                while (pending.TryPop(out var id))
                {
                    if (!chain.Add(id))
                    {
                        continue;
                    }

                    foreach (var parent in parents[id])
                    {
                        pending.Push(parent);
                    }
                }

                if (kept.Count + chain.Count(id => !kept.Contains(id)) <= limit)
                {
                    kept.UnionWith(chain);
                }
            }

            return kept;
        }

        private static GraphDiagramBuilder Build(ProcessMapDto map, HashSet<string> kept, bool dark,
            IStringLocalizer? strings, string edgeOffFormat)
        {
            var kinds = Enum.GetValues<ProcessMapKind>().ToDictionary(k => (int)k, k => KindName(k, strings));

            var builder = Diagram.Graph().ExternalStyles()
                .Title(ChartText.Of(strings, ProcessMapChartResources.Title, "Process map"))
                .Subtitle(ChartText.Of(strings, ProcessMapChartResources.Subtitle,
                    "Left to right: model, case workflow, item, process. Dashed lines and boxes are switched off."))
                .Theme(dark ? ThemeMode.Dark : ThemeMode.Light)
                .Layout(GraphLayoutKind.Layered)
                .Direction(GraphDirection.LeftToRight)
                .MaxPerLayer(MaxPerLayer)
                .MaxExtent(DiagramLimits.MaxCanvas - 100)
                .GroupOrder([.. kinds.OrderBy(k => k.Key).Select(k => k.Value)]);

            foreach (var node in map.Nodes.Where(n => kept.Contains(n.Id)).OrderBy(n => n.KindId)
                         .ThenBy(n => n.Name, StringComparer.Ordinal))
            {
                var kind = kinds.GetValueOrDefault(node.KindId) ?? string.Empty;

                var detail = node.KindId == (int)ProcessMapKind.Process
                    ? ChartText.Of(strings, ProcessMapChartResources.Runs, "{0} running, {1} in 24 hours",
                        node.Running, node.Runs24Hours)
                    : string.IsNullOrWhiteSpace(node.Detail)
                        ? kind
                        : $"{kind}: {node.Detail}";

                builder.Node(new GraphNode(node.Id, node.Name, GraphNodeRole.Feature, detail)
                    { Group = kind, Dashed = !node.Enabled });
            }

            foreach (var pair in map.Edges.Where(e => kept.Contains(e.From) && kept.Contains(e.To))
                         .GroupBy(e => (e.From, e.To)))
            {
                var label = string.Join(", ", pair.Select(e => e.Label)
                    .Where(l => !string.IsNullOrWhiteSpace(l)).Distinct(StringComparer.Ordinal));

                builder.Edge(pair.Key.From, pair.Key.To, label: label.Length == 0 ? null : label,
                    dashed: pair.All(e => SwitchedOff(e.Label, edgeOffFormat)));
            }

            if (kept.Count == 0)
            {
                builder.Node("none",
                    ChartText.Of(strings, ProcessMapChartResources.Nothing, "No process is attached to anything yet"),
                    GraphNodeRole.Other);
            }

            return builder;
        }

        private static string KindName(ProcessMapKind kind, IStringLocalizer? strings)
        {
            var english = typeof(ProcessMapKind).GetField(kind.ToString())
                ?.GetCustomAttribute<DescriptionAttribute>()?.Description ?? kind.ToString();

            return ChartText.Of(strings, kind.ToString(), english);
        }

        private static bool SwitchedOff(string? label, string edgeOffFormat)
        {
            var parts = edgeOffFormat.Split("{0}");

            return label is not null && parts.Length == 2
                                     && label.StartsWith(parts[0], StringComparison.Ordinal)
                                     && label.EndsWith(parts[1], StringComparison.Ordinal);
        }
    }
}