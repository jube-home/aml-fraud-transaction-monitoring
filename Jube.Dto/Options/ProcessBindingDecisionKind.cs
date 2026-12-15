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

namespace Jube.Dto.Options
{
    using System.ComponentModel;

    public enum ProcessBindingDecisionKind
    {
        [Description("Start a process when it is used")]
        StartProcess = 0,
        [Description("Decide closing a case")] CloseCase = 1,

        [Description("Decide moving a case into the status")]
        MoveCaseIntoStatus = 2,

        [Description("Decide reopening a case")]
        ReopenCase = 3,

        [Description("Decide releasing a held payment")]
        ReleaseHeldPayment = 4,

        [Description("Decide refusing a held payment")]
        RefuseHeldPayment = 5,

        [Description("Decide submitting the form")]
        SubmitForm = 6,

        [Description("Decide running the macro")]
        RunMacro = 7,

        [Description("Decide adding a note with the action")]
        AddNoteWithAction = 8,

        [Description("Decide approval of the model's changes")]
        ApproveModelChanges = 9
    }
}