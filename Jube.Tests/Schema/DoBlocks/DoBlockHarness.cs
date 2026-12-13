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

using System.Collections.Generic;
using System.Linq;
using Jube.Schema.DoBlocks;
using Jube.Schema.DoBlocks.Interfaces;
using Jube.Schema.DoBlocks.Models;
using Jube.Schema.Fold;
using Jube.Schema.Fold.Models;
using Jube.Schema.Statements;

namespace Jube.Test.Schema.DoBlocks
{
    public static class DoBlockHarness
    {
        public static DoBlockEvaluation Evaluate(string body, out IReadOnlyList<string> executed, params string[] setup)
        {
            var fold = new SchemaFold();

            for (var i = 0; i < setup.Length; i++)
            {
                fold.Apply(new FoldStatement(1, "Setup", i + 1, setup[i]));
            }

            var description = fold.Describe();
            var host = new RecordingHost(description.Relations);
            var analysis = DoBlockAnalyser.Analyse(body);

            var block = new PendingDoBlock(2, "Block", 1, 1, analysis.BodyKind, analysis.Features, body);

            var evaluation = new DoBlockInterpreter().Interpret(block, host);

            executed = host.Statements;

            return evaluation;
        }

        public static IReadOnlyList<string> ExecutedOver(string body, IReadOnlyList<RelationDescription> relations)
        {
            var host = new RecordingHost(relations);
            var analysis = DoBlockAnalyser.Analyse(body);

            var evaluation = new DoBlockInterpreter().Interpret(
                new PendingDoBlock(2, "Block", 1, 1, analysis.BodyKind, analysis.Features, body), host);

            return evaluation.Status != DoBlockStatus.Evaluated
                ? throw new Xunit.Sdk.XunitException("The block was not evaluated: " + evaluation.Reason)
                : host.Statements;
        }

        public static IReadOnlyList<string> Executed(string body, params string[] setup)
        {
            var evaluation = Evaluate(body, out var executed, setup);

            return evaluation.Status != DoBlockStatus.Evaluated
                ? throw new Xunit.Sdk.XunitException("The block was not evaluated: " + evaluation.Reason)
                : executed;
        }

        public static string Reason(string body, params string[] setup)
        {
            var evaluation = Evaluate(body, out _, setup);

            return evaluation.Status != DoBlockStatus.NotEvaluable
                ? throw new Xunit.Sdk.XunitException("The block was evaluated although it should not be")
                : evaluation.Reason!;
        }

        public static string Do(string body)
        {
            return "DO $$\n" + body + "\n$$";
        }

        public static SchemaDescription Fold(params (long Version, string[] Statements)[] migrations)
        {
            return FoldWith(DoBlockExclusions.All, migrations);
        }

        public static SchemaDescription FoldWith(IReadOnlyList<DoBlockExclusion> exclusions,
            params (long Version, string[] Statements)[] migrations)
        {
            var fold = new SchemaFold(new DoBlockInterpreter(), exclusions);

            foreach (var migration in migrations.OrderBy(m => m.Version))
            {
                var ordinal = 0;

                foreach (var statement in migration.Statements)
                {
                    ordinal++;

                    fold.Apply(new FoldStatement(migration.Version, "Migration" + migration.Version, ordinal,
                        statement));
                }
            }

            return fold.Describe();
        }

        private sealed class RecordingHost(IReadOnlyList<RelationDescription> relations) : IDoBlockHost
        {
            public List<string> Statements { get; } = [];

            public ICatalogueView Catalogue { get; } = new View(relations);

            public FoldOutcome Execute(string sql)
            {
                Statements.Add(sql);

                return FoldOutcome.Applied;
            }

            private sealed class View(IReadOnlyList<RelationDescription> relations) : ICatalogueView
            {
                public IReadOnlyList<RelationDescription> Relations { get; } = relations;
            }
        }
    }
}