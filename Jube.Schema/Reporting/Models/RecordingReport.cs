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
using Jube.Schema.Statements.Models;

namespace Jube.Schema.Reporting.Models
{
    public sealed record RecordingReport(
        int Migrations,
        IReadOnlyDictionary<RecordingStatus, int> MigrationsByStatus,
        IReadOnlyList<RecordedMigration> NotFullyRecorded,
        int RecordedTexts,
        int ParsedStatements,
        IReadOnlyList<StatementParseFailure> ParseFailures,
        IReadOnlyDictionary<StatementKind, int> StatementsByKind,
        IReadOnlyDictionary<AlterTableCommandKind, int> AlterTableCommands,
        IReadOnlyList<DoBlockEntry> DoBlocks,
        IReadOnlyDictionary<DoBlockBodyKind, int> DoBlocksByBodyKind,
        IReadOnlyList<MigrationDoBlockSummary> DoBlocksByMigration,
        int LiteralComments,
        int CommentStatementsInDoBlocks,
        int CommentStatementsInDoBlockLoops,
        int VolatileStatements);
}
