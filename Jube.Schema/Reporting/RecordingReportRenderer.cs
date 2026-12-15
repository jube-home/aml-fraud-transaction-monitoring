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

using System.Text;
using Jube.Schema.Reporting.Models;

namespace Jube.Schema.Reporting
{
    public static class RecordingReportRenderer
    {
        public static string Render(RecordingReport report)
        {
            var text = new StringBuilder();

            text.AppendLine($"Migrations: {report.Migrations}");

            foreach (var (status, count) in report.MigrationsByStatus)
            {
                text.AppendLine($"  {status}: {count}");
            }

            text.AppendLine($"Recorded texts: {report.RecordedTexts}");
            text.AppendLine($"Parsed statements: {report.ParsedStatements}");
            text.AppendLine($"Parse failures: {report.ParseFailures.Count}");

            foreach (var failure in report.ParseFailures)
            {
                text.AppendLine(
                    $"  {failure.MigrationVersion} {failure.MigrationName}#{failure.RecordedOrdinal}: {failure.Message} :: {failure.TextStart}");
            }

            text.AppendLine("Statements by kind:");

            foreach (var (kind, count) in report.StatementsByKind)
            {
                text.AppendLine($"  {kind}: {count}");
            }

            text.AppendLine("ALTER TABLE commands:");

            foreach (var (kind, count) in report.AlterTableCommands)
            {
                text.AppendLine($"  {kind}: {count}");
            }

            text.AppendLine($"Volatile statements: {report.VolatileStatements}");
            text.AppendLine($"Literal COMMENT ON: {report.LiteralComments}");
            text.AppendLine(
                $"COMMENT ON statements in DO bodies: {report.CommentStatementsInDoBlocks} ({report.CommentStatementsInDoBlockLoops} inside loops)");
            text.AppendLine($"DO blocks: {report.DoBlocks.Count}");

            foreach (var (kind, count) in report.DoBlocksByBodyKind)
            {
                text.AppendLine($"  {kind}: {count}");
            }

            foreach (var summary in report.DoBlocksByMigration)
            {
                text.AppendLine(
                    $"  {summary.MigrationVersion} {summary.MigrationName} {summary.BodyKind} x{summary.Count} [{summary.Features}] comments={summary.CommentStatements} inLoops={summary.CommentStatementsInLoops}");
            }

            text.AppendLine("Not fully recorded:");

            foreach (var migration in report.NotFullyRecorded)
            {
                text.AppendLine(
                    $"  {migration.Version} {migration.Name} {migration.Status} statements={migration.Statements.Count}");

                foreach (var limitation in migration.Limitations)
                {
                    text.AppendLine($"    {limitation.Kind}: {limitation.Detail}");
                }
            }

            return text.ToString();
        }
    }
}