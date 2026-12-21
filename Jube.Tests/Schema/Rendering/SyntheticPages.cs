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
using Jube.Schema.Constitution;
using Jube.Schema.Poco;
using Jube.Schema.Poco.Models;
using Jube.Schema.Rendering;
using Jube.Schema.Rendering.Models;
using Jube.Test.Schema.Fold;

namespace Jube.Test.Schema.Rendering
{
    public static class SyntheticPages
    {
        public static JoinedSchema Joined(params string[] statements)
        {
            return SchemaPocoJoin.Join(FoldSql.Fold(statements), []);
        }

        public static ImmutableArray<GeneratedPage> Pages(params string[] statements)
        {
            return SchemaPageBuilder.Build(Joined(statements));
        }

        public static GeneratedPage TablePage(string table, params string[] statements)
        {
            return Pages(statements).Single(p =>
                p.Path.EndsWith("/" + PagePath.FileName(table) + ".md", System.StringComparison.Ordinal));
        }

        public static (string Expected, string Actual) RoundTrip(params string[] statements)
        {
            var joined = Joined(statements);
            var folded = SchemaRoundTrip.Fold(SchemaPageBuilder.Build(joined));

            return (SchemaRoundTrip.Expected(joined), SchemaRoundTrip.Actual(folded));
        }
    }
}