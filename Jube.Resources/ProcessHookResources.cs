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

namespace Jube.Resources
{
    public sealed class ProcessHookResources
    {
        public const string NotAuthenticated = nameof(NotAuthenticated);
        public const string PermissionDenied = nameof(PermissionDenied);
        public const string ManagedByBindingChange = nameof(ManagedByBindingChange);
        public const string ManagedByBindingRemove = nameof(ManagedByBindingRemove);
        public const string NameLength = nameof(NameLength);
        public const string DescriptionMaxLength = nameof(DescriptionMaxLength);
        public const string EventKindInvalid = nameof(EventKindInvalid);
        public const string ModeInvalid = nameof(ModeInvalid);
        public const string MessageNameRequired = nameof(MessageNameRequired);
        public const string MaxStartsPerMinuteRange = nameof(MaxStartsPerMinuteRange);
        public const string MaxConcurrentInstancesRange = nameof(MaxConcurrentInstancesRange);
        public const string CompletionPolicyInvalid = nameof(CompletionPolicyInvalid);
        public const string CompletionPolicyStartOnly = nameof(CompletionPolicyStartOnly);
        public const string VariableNameNotAllowed = nameof(VariableNameNotAllowed);
        public const string VariableSourceNotExposed = nameof(VariableSourceNotExposed);
        public const string DefinitionKeyNotFound = nameof(DefinitionKeyNotFound);
        public const string DefinitionNotApproved = nameof(DefinitionNotApproved);
        public const string HookNotFound = nameof(HookNotFound);
        public const string ProcessTypeMismatch = nameof(ProcessTypeMismatch);
        public const string CaseWorkflowRequired = nameof(CaseWorkflowRequired);
        public const string CaseWorkflowNotFound = nameof(CaseWorkflowNotFound);
        public const string EventSetOnActivationRule = nameof(EventSetOnActivationRule);
        public const string EventKindFixed = nameof(EventKindFixed);
        public const string AppliesToEveryCaseWorkflow = nameof(AppliesToEveryCaseWorkflow);
        public const string AppliesToThisCaseWorkflow = nameof(AppliesToThisCaseWorkflow);
    }
}
