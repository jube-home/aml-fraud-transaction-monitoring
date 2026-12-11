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

using Jube.Schema.DoBlocks.Models;
using Jube.Schema.Fold.Describers;
using Jube.Schema.Fold.Models;

namespace Jube.Schema.Fold
{
    internal sealed class FoldState
    {
        private readonly Dictionary<(string Schema, string Name), RelationDescription> relations = new();
        private readonly SortedSet<string> schemas = new(StringComparer.Ordinal) { QualifiedNames.DefaultSchema };
        private readonly SortedSet<string> extensions = new(StringComparer.Ordinal);
        private readonly HashSet<string> temporary = new(StringComparer.Ordinal);
        private readonly List<PendingDoBlock> pending = [];
        private readonly List<UnhandledStatement> unhandled = [];
        private readonly List<DoBlockResolution> resolutions = [];
        private readonly Dictionary<string, int> counts = new(StringComparer.Ordinal);

        public FoldState()
        {
        }

        private FoldState(FoldState other)
        {
            foreach (var relation in other.relations)
            {
                relations[relation.Key] = relation.Value;
            }

            schemas.UnionWith(other.schemas);
            extensions.UnionWith(other.extensions);
            temporary.UnionWith(other.temporary);
            pending.AddRange(other.pending);
            unhandled.AddRange(other.unhandled);
            resolutions.AddRange(other.resolutions);

            foreach (var count in other.counts)
            {
                counts[count.Key] = count.Value;
            }
        }

        public IEnumerable<RelationDescription> Relations => relations.Values;

        public IReadOnlyCollection<string> TemporaryNames => temporary;

        public FoldState Clone()
        {
            return new FoldState(this);
        }

        public void ReplaceTemporary(IEnumerable<string> names)
        {
            temporary.Clear();
            temporary.UnionWith(names);
        }

        public void Resolve(DoBlockResolution resolution)
        {
            resolutions.Add(resolution);
        }

        public bool IsTemporary(string? schema, string name)
        {
            if (QualifiedNames.IsTemporarySchema(schema))
            {
                return true;
            }

            return schema == null && temporary.Contains(name);
        }

        public void AddTemporary(string name)
        {
            temporary.Add(name);
        }

        public void RemoveTemporary(string name)
        {
            temporary.Remove(name);
        }

        public bool HasSchema(string schema)
        {
            return schemas.Contains(schema);
        }

        public void AddSchema(string schema)
        {
            schemas.Add(schema);
        }

        public void RemoveSchema(string schema)
        {
            schemas.Remove(schema);
        }

        public bool HasExtension(string extension)
        {
            return extensions.Contains(extension);
        }

        public void AddExtension(string extension)
        {
            extensions.Add(extension);
        }

        public void RemoveExtension(string extension)
        {
            extensions.Remove(extension);
        }

        public RelationDescription? Find(string schema, string name)
        {
            return relations.GetValueOrDefault((schema, name));
        }

        public void Put(RelationDescription relation)
        {
            relations[(relation.Schema, relation.Name)] = relation;
        }

        public void Remove(string schema, string name)
        {
            relations.Remove((schema, name));
        }

        public void Update(string schema, string name, Func<RelationDescription, RelationDescription> change)
        {
            relations[(schema, name)] = change(relations[(schema, name)]);
        }

        public (RelationDescription Relation, IndexDescription Index)? FindIndex(string schema, string name)
        {
            foreach (var relation in relations.Values.Where(r => r.Schema == schema))
            {
                var index = relation.Indexes.FirstOrDefault(i => i.Name == name);

                if (index != null)
                {
                    return (relation, index);
                }
            }

            return null;
        }

        public bool IndexNameInUse(string schema, string name)
        {
            return FindIndex(schema, name) != null;
        }

        public void Pend(PendingDoBlock block)
        {
            pending.Add(block);
        }

        public FoldOutcome Unhandled(FoldContext context, UnhandledKind kind, string detail)
        {
            unhandled.Add(new UnhandledStatement(context.Version, context.Name, context.Ordinal, context.Position,
                kind, detail, context.TextStart));

            return FoldOutcome.Unhandled;
        }

        public void Count(string name)
        {
            counts[name] = counts.GetValueOrDefault(name) + 1;
        }

        public SchemaDescription Describe()
        {
            return new SchemaDescription(
                [.. schemas],
                [.. extensions],
                [
                    .. relations.Values
                        .OrderBy(r => r.Schema, StringComparer.Ordinal)
                        .ThenBy(r => r.Name, StringComparer.Ordinal)
                        .Select(Order)
                ],
                [.. pending],
                [.. unhandled],
                [.. counts.OrderBy(c => c.Key, StringComparer.Ordinal).Select(c => new FoldCount(c.Key, c.Value))])
            {
                DoBlocks = [.. resolutions]
            };
        }

        private static RelationDescription Order(RelationDescription relation)
        {
            return relation with
            {
                Constraints =
                [
                    .. relation.Constraints.OrderBy(c => c.Kind)
                        .ThenBy(c => c.Name, StringComparer.Ordinal)
                ],
                Indexes = [.. relation.Indexes.OrderBy(i => i.Name, StringComparer.Ordinal)]
            };
        }
    }
}
