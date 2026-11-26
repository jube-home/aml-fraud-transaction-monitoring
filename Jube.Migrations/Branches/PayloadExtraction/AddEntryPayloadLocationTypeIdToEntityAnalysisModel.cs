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

namespace Jube.Migrations.Branches.PayloadExtraction
{
    using FluentMigrator;

    [Migration(2026112210000000)]
    public class AddEntryPayloadLocationTypeIdToEntityAnalysisModel : Migration
    {
        public override void Up()
        {
            Alter.Table("EntityAnalysisModel")
                .AddColumn("EntryPayloadLocationTypeId").AsByte().Nullable();

            Alter.Table("EntityAnalysisModelVersion")
                .AddColumn("EntryPayloadLocationTypeId").AsByte().Nullable();

            Execute.Sql("""
                        UPDATE public."EntityAnalysisModel" SET "EntryPayloadLocationTypeId" = 1;
                        UPDATE public."EntityAnalysisModelVersion" SET "EntryPayloadLocationTypeId" = 1;

                        COMMENT ON COLUMN public."EntityAnalysisModel"."EntryPayloadLocationTypeId" IS 'The format of the request body and of the response the model answers with: 1 is JSON, 2 is XML. The request paths of the model are JSONPath for 1 and XPath for 2. Everything inside the engine remains JSON for either. Null is treated as 1.';
                        COMMENT ON COLUMN public."EntityAnalysisModelVersion"."EntryPayloadLocationTypeId" IS 'The payload format of the earlier version of the model.';
                        """);
        }

        public override void Down()
        {
        }
    }
}
