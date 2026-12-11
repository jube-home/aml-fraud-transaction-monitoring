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
using System.Threading;
using Jube.Migrations.Baseline;
using Jube.Schema.Fold;
using Jube.Schema.Fold.Models;
using Jube.Schema.Recording;
using Jube.Schema.Recording.Models;
using Jube.Schema.Reporting;
using Jube.Schema.Reporting.Models;
using Jube.Schema.Statements;
using Jube.Schema.Statements.Models;

namespace Jube.Test.Schema.Recording
{
    public sealed class SchemaRecordingFixture
    {
        public SchemaRecordingFixture()
        {
            var assembly = typeof(AddActivationWatcherFk).Assembly;

            Assembly = assembly;
            First = new MigrationRecorder().Record(assembly, CancellationToken.None);
            Second = new MigrationRecorder().Record(assembly, CancellationToken.None);
            Parsed = StatementParser.Parse(First, CancellationToken.None);
            Report = RecordingReportBuilder.Build(First, Parsed);
            Oracled = SchemaFolding.Record(assembly, CancellationToken.None);
            OracledParsed = StatementParser.Parse(Oracled, CancellationToken.None);
            Description = SchemaFolding.Fold(Oracled, CancellationToken.None);
        }

        public System.Reflection.Assembly Assembly { get; }

        public IReadOnlyList<RecordedMigration> First { get; }

        public IReadOnlyList<RecordedMigration> Second { get; }

        public ParsedRecording Parsed { get; }

        public RecordingReport Report { get; }

        public IReadOnlyList<RecordedMigration> Oracled { get; }

        public ParsedRecording OracledParsed { get; }

        public SchemaDescription Description { get; }
    }
}
