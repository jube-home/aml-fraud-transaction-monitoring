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

using Jube.Process.Abstractions.Models;

namespace Jube.Process.Abstractions
{
    public static class ProcessBindingCatalogue
    {
        public static bool IsDeclared(ProcessBindingEntityKind kind)
        {
            return kind is ProcessBindingEntityKind.Form or ProcessBindingEntityKind.Macro
                or ProcessBindingEntityKind.Status or ProcessBindingEntityKind.Workflow
                or ProcessBindingEntityKind.Action
                or ProcessBindingEntityKind.Model or ProcessBindingEntityKind.ReleaseHook;
        }

        public static short Mode(int decision)
        {
            return decision == 0 ? (short)1 : (short)2;
        }

        public static bool Allows(ProcessBindingEntityKind kind, int decision)
        {
            return kind switch
            {
                ProcessBindingEntityKind.Form => decision is 0 or 6,
                ProcessBindingEntityKind.Macro => decision is 0 or 7,
                ProcessBindingEntityKind.Status => decision is 0 or 2,
                ProcessBindingEntityKind.Workflow => decision is 1 or 3 or 4 or 5,
                ProcessBindingEntityKind.Action => decision is 0 or 8,
                ProcessBindingEntityKind.Model => decision is 9,
                ProcessBindingEntityKind.ReleaseHook => decision is 4 or 5,
                _ => false
            };
        }

        public static int DefaultDecision(ProcessBindingEntityKind kind)
        {
            return kind switch
            {
                ProcessBindingEntityKind.Workflow => 1,
                ProcessBindingEntityKind.ReleaseHook => 4,
                _ => 0
            };
        }

        public static ProcessEventKind EventKind(ProcessBindingEntityKind kind)
        {
            return kind switch
            {
                ProcessBindingEntityKind.Form => ProcessEventKind.CaseFormSubmitted,
                ProcessBindingEntityKind.Macro => ProcessEventKind.CaseMacroRun,
                ProcessBindingEntityKind.Action => ProcessEventKind.CaseNoteAdded,
                _ => ProcessEventKind.CaseStatusChanged
            };
        }

        public static string EventVariable(ProcessBindingEntityKind kind)
        {
            return kind switch
            {
                ProcessBindingEntityKind.Form => "formGuid",
                ProcessBindingEntityKind.Macro => "macroGuid",
                ProcessBindingEntityKind.Action => "actionGuid",
                _ => "statusGuid"
            };
        }

        public static string Name(ProcessBindingEntityKind kind)
        {
            return kind switch
            {
                ProcessBindingEntityKind.Form => "Form",
                ProcessBindingEntityKind.Macro => "Macro",
                ProcessBindingEntityKind.Workflow => "Case Workflow",
                ProcessBindingEntityKind.Action => "Action",
                ProcessBindingEntityKind.Model => "Model",
                ProcessBindingEntityKind.ReleaseHook => "Release hook",
                _ => "Status"
            };
        }
    }
}
