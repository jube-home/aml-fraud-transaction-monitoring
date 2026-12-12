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

namespace Jube.Migrations.Branches.VueVapor
{
    using System.Collections.Generic;
    using ArchiveKeyUpgrade;
    using DynamicEnvironment;
    using Announcements;
    using FluentMigrator;
    using Interfaces;

    [Migration(2026120212000200, TransactionBehavior.None)]
    public class WriteArchiveKeyHistoryAndMakeKeysUnique(DynamicEnvironment dynamicEnvironment)
        : AnnouncedMigration, IMigrationWorkerStatements
    {
        public static IReadOnlyList<string> WorkerStatements { get; } =
        [
            .. ArchiveKeyUpgradeSchema.Statements,
            .. ArchiveKeyUpgradeIdentity.Statements,
            .. ArchiveKeyUpgradeLookupIndexes.Statements
        ];

        protected override bool AnnouncesStartAndFinish => false;

        public override void Up()
        {
            var connectionString = dynamicEnvironment.AppSettings("MigrationConnectionString")
                                   ?? dynamicEnvironment.AppSettings("ConnectionString");

#pragma warning disable VSTHRD002
            Execute.WithConnection((_, _) =>
                new ArchiveKeyUpgradeRunner(connectionString, MigrationAnnouncer.Write)
                    .RunAsync().GetAwaiter().GetResult());
#pragma warning restore VSTHRD002
        }

        public override void Down()
        {
        }
    }
}