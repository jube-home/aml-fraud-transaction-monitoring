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

using System.Data;
using FluentMigrator;
using FluentMigrator.Expressions;
using FluentMigrator.Runner.Processors;
using Jube.Schema.Recording.Exceptions;
using Jube.Schema.Recording.Interfaces;
using Jube.Schema.Recording.Models;
using Microsoft.Extensions.Logging.Abstractions;

namespace Jube.Schema.Recording
{
    public sealed class RecordingProcessor(IMigrationGenerator generator, ISchemaExistenceOracle? oracle = null)
        : ProcessorBase(generator, NullLogger.Instance, new ProcessorOptions())
    {
        private readonly List<RecordedStatement> statements = [];
        private readonly List<RecordingLimitation> limitations = [];
        private IMigrationExpression? current;

        public IReadOnlyList<RecordedStatement> Statements => statements;

        public IReadOnlyList<RecordingLimitation> Limitations => limitations;

        [Obsolete("Recording has no connection string.")]
        public override string ConnectionString => string.Empty;

        public override string DatabaseType => "Postgres";

        public override IList<string> DatabaseTypeAliases { get; } = ["PostgreSQL"];

        public void Record(IMigrationExpression expression)
        {
            current = expression;

            try
            {
                expression.ExecuteWith(this);
            }
            finally
            {
                current = null;
            }
        }

        public void RecordWorkerStatements(IEnumerable<string> workerStatements)
        {
            foreach (var sql in workerStatements)
            {
                statements.Add(new RecordedStatement(statements.Count + 1, sql, StatementOrigin.UpgradeWorker,
                    "WorkerStatement", false));
            }
        }

        protected override void Process(string sql)
        {
            Add(sql);
        }

        public override void Execute(string template, params object[] args)
        {
            Add(string.Format(template, args));
        }

        public override void Process(PerformDBOperationExpression expression)
        {
            var method = expression.Operation?.Method;

            var detail = method == null
                ? "Execute.WithConnection delegate"
                : $"Execute.WithConnection delegate {method.DeclaringType?.FullName}.{method.Name}";

            limitations.Add(new RecordingLimitation(RecordingLimitationKind.WithConnectionDelegate, detail));
        }

        public override bool Exists(string template, params object[] args)
        {
            throw new RecordingConnectionRequiredException(nameof(Exists));
        }

        public override DataSet ReadTableData(string schemaName, string tableName)
        {
            throw new RecordingConnectionRequiredException(nameof(ReadTableData));
        }

        public override DataSet Read(string template, params object[] args)
        {
            throw new RecordingConnectionRequiredException(nameof(Read));
        }

        public override bool SchemaExists(string schemaName)
        {
            return oracle?.SchemaExists(schemaName) ??
                   throw new RecordingConnectionRequiredException(nameof(SchemaExists));
        }

        public override bool TableExists(string schemaName, string tableName)
        {
            return oracle?.TableExists(schemaName, tableName) ??
                   throw new RecordingConnectionRequiredException(nameof(TableExists));
        }

        public override bool ColumnExists(string schemaName, string tableName, string columnName)
        {
            return oracle?.ColumnExists(schemaName, tableName, columnName) ??
                   throw new RecordingConnectionRequiredException(nameof(ColumnExists));
        }

        public override bool ConstraintExists(string schemaName, string tableName, string constraintName)
        {
            return oracle?.ConstraintExists(schemaName, tableName, constraintName) ??
                   throw new RecordingConnectionRequiredException(nameof(ConstraintExists));
        }

        public override bool IndexExists(string schemaName, string tableName, string indexName)
        {
            return oracle?.IndexExists(schemaName, tableName, indexName) ??
                   throw new RecordingConnectionRequiredException(nameof(IndexExists));
        }

        public override bool SequenceExists(string schemaName, string sequenceName)
        {
            throw new RecordingConnectionRequiredException(nameof(SequenceExists));
        }

        public override bool DefaultValueExists(string schemaName, string tableName, string columnName,
            object defaultValue)
        {
            throw new RecordingConnectionRequiredException(nameof(DefaultValueExists));
        }

        protected override void Dispose(bool isDisposing)
        {
        }

        private void Add(string sql)
        {
            if (string.IsNullOrWhiteSpace(sql))
            {
                return;
            }

            var origin = current switch
            {
                ExecuteSqlStatementExpression => StatementOrigin.ExecuteSql,
                ExecuteSqlScriptExpression => StatementOrigin.ExecuteScript,
                ExecuteEmbeddedSqlScriptExpression => StatementOrigin.EmbeddedScript,
                _ => StatementOrigin.FluentExpression
            };

            statements.Add(new RecordedStatement(statements.Count + 1, sql, origin,
                current?.GetType().Name ?? "Unknown", false));
        }
    }
}
