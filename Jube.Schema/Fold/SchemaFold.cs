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

using Jube.Schema.DoBlocks;
using Jube.Schema.DoBlocks.Interfaces;
using Jube.Schema.DoBlocks.Models;
using Jube.Schema.Fold.Handlers;
using Jube.Schema.Fold.Interfaces;
using Jube.Schema.Fold.Describers;
using Jube.Schema.Fold.Models;
using Jube.Schema.Recording.Interfaces;
using Jube.Schema.Recording.Models;
using Jube.Schema.Statements;
using PgSqlParser;

namespace Jube.Schema.Fold
{
    public sealed class SchemaFold : ISchemaFold, ISchemaExistenceOracle
    {
        private readonly IDoBlockInterpreter? interpreter;
        private readonly IReadOnlyList<DoBlockExclusion> exclusions;
        private readonly string countPrefix;
        private FoldState state;

        public SchemaFold() : this((IDoBlockInterpreter?)null)
        {
        }

        public SchemaFold(IDoBlockInterpreter? interpreter) : this(interpreter, DoBlockExclusions.All)
        {
        }

        public SchemaFold(IDoBlockInterpreter? interpreter, IReadOnlyList<DoBlockExclusion> exclusions)
        {
            this.interpreter = interpreter;
            this.exclusions = exclusions;
            state = new FoldState();
            countPrefix = "Statements:";
        }

        private SchemaFold(FoldState state)
        {
            interpreter = null;
            exclusions = [];
            this.state = state;
            countPrefix = "DoBlockStatements:";
        }

        public FoldOutcome Apply(FoldStatement statement)
        {
            var parsed = PgSqlParser.Parser.Parse(statement.Text);

            if (parsed.Error != null || parsed.Value == null)
            {
                var failure = state.Unhandled(
                    new FoldContext(statement.MigrationVersion, statement.MigrationName, statement.Ordinal, 1,
                        statement.Text), UnhandledKind.Unparseable, parsed.Error?.Message ?? "No parse tree.");

                state.Count(countPrefix + failure);

                return failure;
            }

            var worst = FoldOutcome.NoSchemaEffect;
            var position = 0;

            foreach (var raw in parsed.Value.Stmts)
            {
                position++;

                var context = new FoldContext(statement.MigrationVersion, statement.MigrationName,
                    statement.Ordinal, position, statement.Text);

                var outcome = Dispatch(context, raw.Stmt);

                state.Count(countPrefix + outcome);

                if (outcome > worst)
                {
                    worst = outcome;
                }
            }

            return worst;
        }

        public void Apply(IEnumerable<FoldStatement> statements, CancellationToken cancellationToken)
        {
            foreach (var statement in statements)
            {
                cancellationToken.ThrowIfCancellationRequested();

                Apply(statement);
            }
        }

        public void ApplyMigration(RecordedMigration migration)
        {
            Observe(migration.Version, migration.Name, migration.Statements);
        }

        public SchemaDescription Describe()
        {
            return state.Describe();
        }

        public bool SchemaExists(string schemaName)
        {
            return state.HasSchema(QualifiedNames.Resolve(schemaName));
        }

        public bool TableExists(string schemaName, string tableName)
        {
            return state.Find(QualifiedNames.Resolve(schemaName), tableName) != null;
        }

        public bool ColumnExists(string schemaName, string tableName, string columnName)
        {
            return state.Find(QualifiedNames.Resolve(schemaName), tableName)?.Columns
                .Any(c => c.Name == columnName) == true;
        }

        public bool ConstraintExists(string schemaName, string tableName, string constraintName)
        {
            return state.Find(QualifiedNames.Resolve(schemaName), tableName)?.Constraints
                .Any(c => c.Name == constraintName) == true;
        }

        public bool IndexExists(string schemaName, string tableName, string indexName)
        {
            return state.Find(QualifiedNames.Resolve(schemaName), tableName)?.Indexes
                .Any(i => i.Name == indexName) == true;
        }

        public void Observe(long version, string name, IReadOnlyList<RecordedStatement> statements)
        {
            foreach (var statement in statements)
            {
                Apply(new FoldStatement(version, name, statement.Ordinal, statement.Text));
            }
        }

        private FoldOutcome Dispatch(FoldContext context, Node node)
        {
            return node.NodeCase switch
            {
                Node.NodeOneofCase.CreateStmt => CreateTableHandler.Apply(state, context, node.CreateStmt),
                Node.NodeOneofCase.AlterTableStmt => AlterTableHandler.Apply(state, context, node.AlterTableStmt),
                Node.NodeOneofCase.IndexStmt => CreateIndexHandler.Apply(state, context, node.IndexStmt),
                Node.NodeOneofCase.DropStmt => DropHandler.Apply(state, context, node.DropStmt),
                Node.NodeOneofCase.RenameStmt => RenameHandler.Apply(state, context, node.RenameStmt),
                Node.NodeOneofCase.CommentStmt => CommentHandler.Apply(state, context, node.CommentStmt),
                Node.NodeOneofCase.CreateExtensionStmt =>
                    ExtensionAndSchemaHandler.Create(state, node.CreateExtensionStmt),
                Node.NodeOneofCase.CreateSchemaStmt =>
                    ExtensionAndSchemaHandler.Create(state, context, node.CreateSchemaStmt),
                Node.NodeOneofCase.DoStmt => Pend(context, node.DoStmt),
                Node.NodeOneofCase.CreateFunctionStmt => Function(context, node.CreateFunctionStmt),
                Node.NodeOneofCase.CreateTableAsStmt => CreateTableAs(context, node.CreateTableAsStmt),
                Node.NodeOneofCase.InsertStmt or Node.NodeOneofCase.UpdateStmt or Node.NodeOneofCase.DeleteStmt =>
                    NoEffect(NoSchemaEffectReason.DataManipulation),
                Node.NodeOneofCase.SelectStmt => NoEffect(NoSchemaEffectReason.Query),
                Node.NodeOneofCase.VacuumStmt => NoEffect(NoSchemaEffectReason.Maintenance),
                _ => state.Unhandled(context, UnhandledKind.UnsupportedStatement, node.NodeCase.ToString())
            };
        }

        private FoldOutcome NoEffect(NoSchemaEffectReason reason)
        {
            state.Count("NoSchemaEffect:" + reason);

            return FoldOutcome.NoSchemaEffect;
        }

        private FoldOutcome Pend(FoldContext context, DoStmt doStatement)
        {
            var body = doStatement.Args.First(a => a.DefElem.Defname == "as").DefElem.Arg.String.Sval;
            var analysis = DoBlockAnalyser.Analyse(body);

            var block = new PendingDoBlock(context.Version, context.Name, context.Ordinal, context.Position,
                analysis.BodyKind, analysis.Features, body);

            if (interpreter != null)
            {
                return Resolve(context, block, interpreter);
            }

            state.Pend(block);

            return FoldOutcome.Pending;
        }

        private FoldOutcome Resolve(FoldContext context, PendingDoBlock block, IDoBlockInterpreter blockInterpreter)
        {
            var exclusion = exclusions.FirstOrDefault(e => e.MigrationVersion == block.MigrationVersion &&
                                                           e.RecordedOrdinal == block.RecordedOrdinal &&
                                                           e.PositionInRecordedText == block.PositionInRecordedText);

            if (exclusion != null)
            {
                state.Resolve(Resolution(block, DoBlockDisposition.Excluded, DoBlockTemplate.None, exclusion.Detail,
                    0));

                return NoEffect(NoSchemaEffectReason.DateDependent);
            }

            switch (DoBlockClassifier.Classify(block.Body))
            {
                case DoBlockShape.DataOnly:
                    state.Resolve(Resolution(block, DoBlockDisposition.DataOnly, DoBlockTemplate.None, null, 0));

                    return NoEffect(NoSchemaEffectReason.DataManipulation);
                case DoBlockShape.TemporaryObjectsOnly:
                    state.Resolve(Resolution(block, DoBlockDisposition.TemporaryObjectsOnly, DoBlockTemplate.None, null,
                        0));

                    return NoEffect(NoSchemaEffectReason.TemporaryObject);
                case DoBlockShape.NeedsInterpretation:
                default:
                    break;
            }

            var scratchState = state.Clone();
            var scratch = new SchemaFold(scratchState);
            var session = new DoBlockSession(scratch, scratchState, block);
            var evaluation = blockInterpreter.Interpret(block, session);

            if (evaluation.Status == DoBlockStatus.Evaluated)
            {
                scratchState.ReplaceTemporary(state.TemporaryNames);
                state = scratchState;

                state.Resolve(Resolution(block, DoBlockDisposition.Evaluated, evaluation.Template, null,
                    evaluation.Executed.Count));

                return session.Changed ? FoldOutcome.Applied : NoEffect(NoSchemaEffectReason.AlreadySatisfied);
            }

            state.Pend(block);
            state.Resolve(Resolution(block, DoBlockDisposition.NotEvaluable, evaluation.Template, evaluation.Reason,
                0));

            return state.Unhandled(context, UnhandledKind.UnsupportedConstruct,
                "DO block cannot be evaluated: " + evaluation.Reason);
        }

        private static DoBlockResolution Resolution(PendingDoBlock block, DoBlockDisposition disposition,
            DoBlockTemplate template, string? reason, int executed)
        {
            return new DoBlockResolution(block.MigrationVersion, block.MigrationName, block.RecordedOrdinal,
                block.PositionInRecordedText, disposition, template, reason, executed);
        }

        private FoldOutcome Function(FoldContext context, CreateFunctionStmt function)
        {
            var names = function.Funcname.Select(n => n.String.Sval).ToList();

            if (names.Count > 1 && QualifiedNames.IsTemporarySchema(names[0]))
            {
                return NoEffect(NoSchemaEffectReason.TemporaryObject);
            }

            return state.Unhandled(context, UnhandledKind.UnsupportedStatement,
                "CREATE FUNCTION " + string.Join(".", names));
        }

        private FoldOutcome CreateTableAs(FoldContext context, CreateTableAsStmt statement)
        {
            var relation = statement.Into.Rel;

            if (relation.Relpersistence != "t" && !QualifiedNames.IsTemporarySchema(relation.Schemaname))
            {
                return state.Unhandled(context, UnhandledKind.UnsupportedStatement,
                    "CREATE TABLE AS " + relation.Relname);
            }

            state.AddTemporary(relation.Relname);

            return NoEffect(NoSchemaEffectReason.TemporaryObject);
        }
    }
}