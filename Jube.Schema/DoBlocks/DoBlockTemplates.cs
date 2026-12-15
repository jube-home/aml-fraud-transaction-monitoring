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
using Jube.Schema.DoBlocks.Tree;

namespace Jube.Schema.DoBlocks
{
    internal static class DoBlockTemplates
    {
        public static DoBlockTemplate Of(PlFunction function)
        {
            var found = new Features();

            Visit(function.Body, found);

            if (found.Loop)
            {
                return DoBlockTemplate.CatalogueLoop;
            }

            if (found.Lookup)
            {
                return DoBlockTemplate.ScalarLookup;
            }

            if (found.Conditional)
            {
                return found.Dynamic
                    ? DoBlockTemplate.GuardedDynamicStatement
                    : DoBlockTemplate.GuardedLiteralStatement;
            }

            return DoBlockTemplate.LiteralStatements;
        }

        private static void Visit(PlStatement statement, Features found)
        {
            switch (statement)
            {
                case PlBlock block:
                    VisitAll(block.Body, found);

                    break;
                case PlIf conditional:
                    found.Conditional = true;
                    VisitAll(conditional.Then, found);
                    VisitAll(conditional.Else, found);

                    foreach (var branch in conditional.ElseIfs)
                    {
                        VisitAll(branch.Body, found);
                    }

                    break;
                case PlForQuery loop:
                    found.Loop = true;
                    VisitAll(loop.Body, found);

                    break;
                case PlForEach each:
                    found.Loop = true;
                    VisitAll(each.Body, found);

                    break;
                case PlWhile loop:
                    found.Loop = true;
                    VisitAll(loop.Body, found);

                    break;
                case PlOpaqueLoop opaque:
                    found.Loop = true;
                    VisitAll(opaque.Body, found);

                    break;
                case PlExecute:
                    found.Dynamic = true;

                    break;
                case PlSql { Targets.Count: > 0 }:
                    found.Lookup = true;

                    break;
            }
        }

        private static void VisitAll(IEnumerable<PlStatement> statements, Features found)
        {
            foreach (var statement in statements)
            {
                Visit(statement, found);
            }
        }

        private sealed class Features
        {
            public bool Loop { get; set; }

            public bool Lookup { get; set; }

            public bool Conditional { get; set; }

            public bool Dynamic { get; set; }
        }
    }
}