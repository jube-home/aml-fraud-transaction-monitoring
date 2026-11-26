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

namespace Jube.Migrations.Branches.DescriptionEverywhere
{
    using FluentMigrator;

    [Migration(2026112011200000)]
    public class AddCaseWorkflowFamilyDescriptions : DescriptionMigration
    {
        public override void Up()
        {
            AddDescription("CaseWorkflow", "Case Workflow", true);
            AddDescription("CaseWorkflowStatus", "Case Workflow Status", true);
            AddDescription("CaseWorkflowXPath", "Case Workflow X Path", true);
            AddDescription("CaseWorkflowChecklist", "Case Workflow Checklist", true);
            AddDescription("CaseWorkflowChecklistItem", "Case Workflow Checklist Item", true);
            AddDescription("CaseWorkflowFormValidator", "Case Workflow Form Validator", true);
            AddDescription("CaseWorkflowReleaseHook", "Case Workflow Release Hook", true);
            AddDescription("CaseWorkflowAction", "Case Workflow Action", true);
            AddDescription("CaseWorkflowDisplay", "Case Workflow Display", true);
            AddDescription("CaseWorkflowFilter", "Case Workflow Filter", true);
            AddDescription("CaseWorkflowForm", "Case Workflow Form", true);
            AddDescription("CaseWorkflowMacro", "Case Workflow Macro", true);
        }

        public override void Down()
        {
        }
    }
}
