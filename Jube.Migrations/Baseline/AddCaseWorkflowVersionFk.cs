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
    [Migration(20220813080900)]
    public class AddCaseWorkflowVersionFk : AnnouncedMigration
    {
        public override void Up()
        {
            Create.ForeignKey().FromTable("CaseWorkflowVersion").ForeignColumn("EntityAnalysisModelId")
                .ToTable("EntityAnalysisModel").PrimaryColumn("Id");

            Create.ForeignKey().FromTable("CaseWorkflowVersion").ForeignColumn("CaseWorkflowId")
                .ToTable("CaseWorkflow").PrimaryColumn("Id");

            Create.ForeignKey().FromTable("CaseWorkflowVersion").ForeignColumn("TenantRegistryId")
                .ToTable("TenantRegistry")
                .PrimaryColumn("Id");
        }

        public override void Down()
        {
            Delete.ForeignKey().FromTable("CaseWorkflowVersion").ForeignColumn("EntityAnalysisModelId")
                .ToTable("EntityAnalysisModel").PrimaryColumn("Id");

            Delete.ForeignKey().FromTable("CaseWorkflowVersion").ForeignColumn("CaseWorkflowId")
                .ToTable("CaseWorkflow").PrimaryColumn("Id");

            Delete.ForeignKey().FromTable("CaseWorkflowVersion").ForeignColumn("TenantRegistryId")
                .ToTable("TenantRegistry")
                .PrimaryColumn("Id");
        }
    }
}