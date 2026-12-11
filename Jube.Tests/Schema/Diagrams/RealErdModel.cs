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
using System.Linq;
using System.Threading;
using Jube.Schema.Diagrams;
using Jube.Schema.Constitution;
using Jube.Schema.Poco.Models;
using Jube.Schema.Relationships;
using Jube.Schema.Relationships.Models;
using Jube.Schema.Rendering;
using Jube.Schema.Rendering.Models;

namespace Jube.Test.Schema.Diagrams
{
    public sealed class RealErdModel
    {
        private static readonly Lock gate = new();
        private static RealErdModel? cached;

        private RealErdModel()
        {
            Joined = SchemaConstitution.Join(typeof(Jube.Data.Poco.TenantRegistry).Assembly);
            Analysis = RelationshipCatalogue.Analyse(Joined);
            Pages = SchemaPageBuilder.Build(Joined);

            var rendered = Joined.Relations.Where(SchemaPageBuilder.IsRendered).ToList();

            Graph = RelationshipGraph.From(rendered, Analysis.Relationships);
        }

        public JoinedSchema Joined { get; }

        public RelationshipAnalysis Analysis { get; }

        public ImmutableArray<GeneratedPage> Pages { get; }

        public RelationshipGraph Graph { get; }

        public static RealErdModel For()
        {
            lock (gate)
            {
                return cached ??= new RealErdModel();
            }
        }

        public string Page(string table)
        {
            return Pages.Single(p => p.Path == PagePath.Table(SchemaAreas.For(table).Directory, table)).Content;
        }

        public string AreaPage(SchemaArea area)
        {
            return Pages.Single(p => p.Path == PagePath.Area(area.Directory)).Content;
        }

        public string Overview => Pages.Single(p => p.Path == PagePath.Overview).Content;

        public string RelationshipsSection(string table)
        {
            var page = Page(table);
            var start = page.IndexOf($"## {table} relationships", System.StringComparison.Ordinal);
            var end = page.IndexOf($"## {table} code", System.StringComparison.Ordinal);

            return page[start..end];
        }
    }
}
