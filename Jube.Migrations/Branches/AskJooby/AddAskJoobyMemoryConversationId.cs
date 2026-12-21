/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using Jube.Migrations.Announcements;
using FluentMigrator;

namespace Jube.Migrations.Branches.AskJooby
{
    [Migration(20260917100000)]
    public class AddAskJoobyMemoryConversationId : AnnouncedMigration
    {
        public override void Up()
        {
            Alter.Table("AskJoobyMemory")
                .AddColumn("AskJoobyConversationId").AsInt32().Nullable();

            Create.Index().OnTable("AskJoobyMemory").OnColumn("AskJoobyConversationId").Ascending();

            Create.ForeignKey().FromTable("AskJoobyMemory").ForeignColumn("AskJoobyConversationId")
                .ToTable("AskJoobyConversation").PrimaryColumn("Id");
        }

        public override void Down()
        {
        }
    }
}