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

namespace Jube.Migrations.Branches.ActivationRuleProcess
{
    using FluentMigrator;

    [Migration(2026112201000000)]
    public class AddActivationRuleProcess : Migration
    {
        public override void Up()
        {
            Alter.Table("EntityAnalysisModelActivationRule")
                .AddColumn("EnableProcess").AsByte().Nullable()
                .AddColumn("ProcessDefinitionKey").AsString(64).Nullable();

            Alter.Table("EntityAnalysisModelActivationRuleVersion")
                .AddColumn("EnableProcess").AsByte().Nullable()
                .AddColumn("ProcessDefinitionKey").AsString(64).Nullable();

            Execute.Sql("""
                        UPDATE "EntityAnalysisModelActivationRule" SET "EnableProcess" = 0 WHERE "EnableProcess" IS NULL;
                        UPDATE "EntityAnalysisModelActivationRuleVersion" SET "EnableProcess" = 0 WHERE "EnableProcess" IS NULL;
                        COMMENT ON COLUMN public."EntityAnalysisModelActivationRule"."EnableProcess" IS 'Flag (1 true, 0 false). When true a match of the rule queues an Activation rule matched process event that starts the process named by ProcessDefinitionKey. The process has no case. A shadow rule never starts a process.';
                        COMMENT ON COLUMN public."EntityAnalysisModelActivationRule"."ProcessDefinitionKey" IS 'The definition key of the approved BPMN process started when the rule matches. Required when EnableProcess is true.';
                        COMMENT ON COLUMN public."EntityAnalysisModelActivationRuleVersion"."EnableProcess" IS 'Flag (1 true, 0 false). Version history of EntityAnalysisModelActivationRule.EnableProcess.';
                        COMMENT ON COLUMN public."EntityAnalysisModelActivationRuleVersion"."ProcessDefinitionKey" IS 'Version history of EntityAnalysisModelActivationRule.ProcessDefinitionKey.';
                        """);
        }

        public override void Down()
        {
        }
    }
}
