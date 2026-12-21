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

namespace Jube.Migrations.Branches.MakerCheckerRetractResubmit
{
    using Announcements;
    using FluentMigrator;

    [Migration(20263107520000)]
    public class AddEntityApprovalRetractResubmitSchema : AnnouncedMigration
    {
        public override void Up()
        {
            Alter.Table("EntityApproval")
                .AddColumn("ReturnedDate").AsDateTime2().Nullable()
                .AddColumn("ReturnedUser").AsString().Nullable()
                .AddColumn("ReturnedNote").AsCustom("text").Nullable()
                .AddColumn("ReturnKindId").AsInt32().Nullable()
                .AddColumn("CarriedForwardFromVersion").AsInt32().Nullable();
        }

        public override void Down()
        {
        }
    }
}