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

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Reflection;
using FluentMigrator;
using Jube.Schema.Recording;
using Jube.Schema.Recording.Models;
using Jube.Schema.Statements;
using Jube.Schema.Statements.Models;
using Jube.Test.Schema.Recording.Synthetic;

namespace Jube.Test.Schema.Recording
{
    public sealed class SyntheticRecordingFixture : IDisposable
    {
        private readonly string scriptPath;

        public SyntheticRecordingFixture()
        {
            scriptPath = Path.Combine(Path.GetTempPath(), $"jube-synthetic-{Guid.NewGuid():N}.sql");

            File.WriteAllText(scriptPath, "CREATE TABLE \"SyntheticFromFile\" (\"Id\" integer NOT NULL);");

            SyntheticScriptFile.Path = scriptPath;
            SyntheticWithConnection.Invocations = 0;

            var types = typeof(SyntheticCreateTable).Assembly.GetTypes()
                .Where(t => t.Namespace == typeof(SyntheticCreateTable).Namespace &&
                            t.GetCustomAttribute<MigrationAttribute>() != null)
                .ToList();

            Descriptors = MigrationDiscovery.Discover(types);
            Recorded = new MigrationRecorder().Record(Descriptors, CancellationToken.None);
            Parsed = StatementParser.Parse(Recorded, CancellationToken.None);
        }

        public IReadOnlyList<MigrationDescriptor> Descriptors { get; }

        public IReadOnlyList<RecordedMigration> Recorded { get; }

        public ParsedRecording Parsed { get; }

        public RecordedMigration Get<T>() where T : IMigration
        {
            var version = typeof(T).GetCustomAttribute<MigrationAttribute>()!.Version;

            return Recorded.Single(r => r.Version == version);
        }

        public IReadOnlyList<ParsedStatement> ParsedFor<T>() where T : IMigration
        {
            var version = typeof(T).GetCustomAttribute<MigrationAttribute>()!.Version;

            return [.. Parsed.Statements.Where(s => s.MigrationVersion == version)];
        }

        public void Dispose()
        {
            File.Delete(scriptPath);
        }
    }
}
