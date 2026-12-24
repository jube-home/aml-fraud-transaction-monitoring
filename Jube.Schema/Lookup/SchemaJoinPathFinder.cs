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

using System.Collections.Immutable;
using Jube.Schema.Lookup.Models;
using Jube.Schema.Relationships.Models;

namespace Jube.Schema.Lookup
{
    public sealed class SchemaJoinPathFinder
    {
        public const int MaximumSteps = 6;
        public const int MaximumAlternatives = 3;

        private readonly Dictionary<string, SortedDictionary<string, ImmutableArray<SchemaRelationship>>> graph;

        public SchemaJoinPathFinder(IEnumerable<SchemaRelationship> relationships)
        {
            var built =
                new Dictionary<string, SortedDictionary<string, List<SchemaRelationship>>>(StringComparer.Ordinal);

            foreach (var relationship in relationships)
            {
                if (string.Equals(relationship.ChildTable, relationship.ParentTable, StringComparison.Ordinal))
                {
                    continue;
                }

                Add(built, relationship.ChildTable, relationship.ParentTable, relationship);
                Add(built, relationship.ParentTable, relationship.ChildTable, relationship);
            }

            graph = built.ToDictionary(
                n => n.Key,
                n => new SortedDictionary<string, ImmutableArray<SchemaRelationship>>(
                    n.Value.ToDictionary(
                        e => e.Key,
                        e => e.Value.OrderBy(r => (int)r.Origin).ThenBy(r => r.JoinLine, StringComparer.Ordinal)
                            .ToImmutableArray(),
                        StringComparer.Ordinal), StringComparer.Ordinal),
                StringComparer.Ordinal);
        }

        public ImmutableArray<string> Neighbours(string table)
        {
            return graph.TryGetValue(table, out var edges) ? [.. edges.Keys] : [];
        }

        public (ImmutableArray<SchemaJoinStep> Steps, ImmutableArray<ImmutableArray<string>> Alternatives, int
            AlternativeCount)?
            Find(string from, string to)
        {
            if (!graph.ContainsKey(from) || !graph.ContainsKey(to))
            {
                return null;
            }

            var distance = new Dictionary<string, int>(StringComparer.Ordinal) { [from] = 0 };
            var layers = BuildLayers(from, to, distance);

            if (!distance.TryGetValue(to, out var toDistance))
            {
                return null;
            }

            var parents = BuildParents(from, toDistance, distance, layers);

            var chain = new List<string> { to };

            while (chain[^1] != from)
            {
                chain.Add(parents[chain[^1]][0]);
            }

            chain.Reverse();

            var steps = BuildSteps(chain);

            var alternatives = new List<ImmutableArray<string>>();
            var counted = Count(from, to, distance, parents);

            Enumerate(to, from, parents, [to], chain, alternatives);

            return (steps, [.. alternatives],
                counted - 1 < 0 ? 0 : (int)Math.Min(counted - 1, int.MaxValue));
        }

        private List<List<string>> BuildLayers(string from, string to, Dictionary<string, int> distance)
        {
            var layers = new List<List<string>> { new() { from } };

            while (layers[^1].Count > 0 && layers.Count <= MaximumSteps && !distance.ContainsKey(to))
            {
                List<string> next =
                [
                    .. layers[^1].SelectMany(table => graph[table].Keys.Where(n => distance.TryAdd(n, layers.Count)))
                ];

                next.Sort(StringComparer.Ordinal);
                layers.Add(next);
            }

            return layers;
        }

        private Dictionary<string, List<string>> BuildParents(string from, int toDistance,
            Dictionary<string, int> distance, List<List<string>> layers)
        {
            var cost = new Dictionary<string, int>(StringComparer.Ordinal) { [from] = 0 };
            var parents = new Dictionary<string, List<string>>(StringComparer.Ordinal);

            for (var level = 1; level <= toDistance; level++)
            {
                foreach (var table in layers[level])
                {
                    var candidates = graph[table]
                        .Where(e => distance.TryGetValue(e.Key, out var d) && d == level - 1)
                        .Select(e => (Parent: e.Key, Cost: cost[e.Key] + (int)e.Value[0].Origin))
                        .OrderBy(c => c.Cost)
                        .ThenBy(c => c.Parent, StringComparer.Ordinal)
                        .ToList();

                    cost[table] = candidates[0].Cost;
                    parents[table] = [.. candidates.Select(c => c.Parent)];
                }
            }

            return parents;
        }

        private ImmutableArray<SchemaJoinStep> BuildSteps(List<string> chain)
        {
            var steps = ImmutableArray.CreateBuilder<SchemaJoinStep>();

            for (var i = 0; i < chain.Count - 1; i++)
            {
                var joins = graph[chain[i]][chain[i + 1]];

                steps.Add(new SchemaJoinStep(chain[i], chain[i + 1], joins[0], [.. joins.Skip(1)]));
            }

            return steps.ToImmutable();
        }

        private static long Count(string from, string to, Dictionary<string, int> distance,
            Dictionary<string, List<string>> parents)
        {
            var counts = new Dictionary<string, long>(StringComparer.Ordinal) { [from] = 1 };

            foreach (var table in distance.Where(d => d.Value > 0 && d.Value <= distance[to])
                         .OrderBy(d => d.Value).ThenBy(d => d.Key, StringComparer.Ordinal).Select(d => d.Key))
            {
                counts[table] = parents.TryGetValue(table, out var p) ? p.Sum(counts.GetValueOrDefault) : 0;
            }

            return counts[to];
        }

        private static void Enumerate(string current, string from, Dictionary<string, List<string>> parents,
            List<string> reversed, List<string> best, List<ImmutableArray<string>> alternatives)
        {
            if (alternatives.Count >= MaximumAlternatives)
            {
                return;
            }

            if (current == from)
            {
                var chain = Enumerable.Reverse(reversed).ToList();

                if (!chain.SequenceEqual(best, StringComparer.Ordinal))
                {
                    alternatives.Add([.. chain]);
                }

                return;
            }

            foreach (var parent in parents[current])
            {
                reversed.Add(parent);
                Enumerate(parent, from, parents, reversed, best, alternatives);
                reversed.RemoveAt(reversed.Count - 1);
            }
        }

        private static void Add(Dictionary<string, SortedDictionary<string, List<SchemaRelationship>>> built,
            string from, string to, SchemaRelationship relationship)
        {
            if (!built.TryGetValue(from, out var edges))
            {
                built[from] = edges = new SortedDictionary<string, List<SchemaRelationship>>(StringComparer.Ordinal);
            }

            if (!edges.TryGetValue(to, out var list))
            {
                edges[to] = list = [];
            }

            list.Add(relationship);
        }
    }
}