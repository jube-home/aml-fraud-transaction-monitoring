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

using Jube.Migrations.Announcements;
using FluentMigrator;

namespace Jube.Migrations.Baseline
{
    [Migration(20220613092000)]
    public class AddCaseKeyJournalSessionTableIndex : AnnouncedMigration
    {
        public override void Up()
        {
            Create.Table("SessionCaseJournal")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("Json").AsCustom("jsonb").Nullable()
                .WithColumn("CreatedDate").AsDateTime2().Nullable()
                .WithColumn("CreatedUser").AsString().Nullable()
                .WithColumn("CaseWorkflowId").AsInt32().Nullable();

            Create.Index().OnTable("SessionCaseJournal")
                .OnColumn("CreatedUser").Ascending()
                .OnColumn("CaseWorkflowId").Ascending();
        }

        public override void Down()
        {
            Delete.Table("SessionCaseJournal");
        }
    }
}