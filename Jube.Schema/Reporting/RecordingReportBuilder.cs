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

using Jube.Schema.Recording.Models;
using Jube.Schema.Reporting.Models;
using Jube.Schema.Statements.Models;

namespace Jube.Schema.Reporting
{
    public static class RecordingReportBuilder
    {
        public static RecordingReport Build(IReadOnlyList<RecordedMigration> migrations, ParsedRecording parsed)
        {
            var byStatus = new SortedDictionary<RecordingStatus, int>();

            foreach (var status in Enum.GetValues<RecordingStatus>())
            {
                byStatus[status] = migrations.Count(m => m.Status == status);
            }

            var byKind = new SortedDictionary<StatementKind, int>();

            foreach (var group in parsed.Statements.GroupBy(s => s.Kind))
            {
                byKind[group.Key] = group.Count();
            }

            var commands = new SortedDictionary<AlterTableCommandKind, int>();

            foreach (var command in parsed.Statements.SelectMany(s => s.AlterTableCommands).GroupBy(c => c))
            {
                commands[command.Key] = command.Count();
            }

            var doBlocks = parsed.Statements
                .Where(s => s.DoBlock != null)
                .Select(s => new DoBlockEntry(s.MigrationVersion, s.MigrationName, s.RecordedOrdinal, s.IsVolatile,
                    s.DoBlock!))
                .ToList();

            var doByKind = new SortedDictionary<DoBlockBodyKind, int>();

            foreach (var group in doBlocks.GroupBy(d => d.Analysis.BodyKind))
            {
                doByKind[group.Key] = group.Count();
            }

            var summaries = doBlocks
                .GroupBy(d => (d.MigrationVersion, d.MigrationName, d.Analysis.BodyKind, d.Analysis.Features))
                .OrderBy(g => g.Key.MigrationVersion)
                .ThenBy(g => g.Key.BodyKind)
                .ThenBy(g => g.Key.Features)
                .Select(g => new MigrationDoBlockSummary(g.Key.MigrationVersion, g.Key.MigrationName,
                    g.Key.BodyKind, g.Key.Features, g.Count(), g.Sum(d => d.Analysis.CommentStatementCount),
                    g.Sum(d => d.Analysis.CommentStatementsInLoops)))
                .ToList();

            return new RecordingReport(
                migrations.Count,
                byStatus,
                [.. migrations.Where(m => m.Status != RecordingStatus.Full)],
                migrations.Sum(m => m.Statements.Count),
                parsed.Statements.Count,
                parsed.Failures,
                byKind,
                commands,
                doBlocks,
                doByKind,
                summaries,
                parsed.Statements.Count(s => s.Kind is StatementKind.CommentOnTable or StatementKind.CommentOnColumn),
                doBlocks.Sum(d => d.Analysis.CommentStatementCount),
                doBlocks.Sum(d => d.Analysis.CommentStatementsInLoops),
                parsed.Statements.Count(s => s.IsVolatile));
        }
    }
}