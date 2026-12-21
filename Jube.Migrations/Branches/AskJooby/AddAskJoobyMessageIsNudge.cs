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

namespace Jube.Migrations.Branches.AskJooby
{
    using Announcements;
    using FluentMigrator;

    [Migration(20263107520001)]
    public class AddAskJoobyMessageIsNudge : AnnouncedMigration
    {
        public override void Up()
        {
            Alter.Table("AskJoobyMessage")
                .AddColumn("IsNudge").AsBoolean().Nullable();

            Execute.Sql("""
                        COMMENT ON COLUMN "AskJoobyMessage"."IsNudge" IS
                        'True when this User message was sent while Jooby was already replying to this conversation -- persisted exactly like any other message. NULL for every other message.';
                        """);
        }

        public override void Down()
        {
        }
    }
}