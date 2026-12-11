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
    public sealed class ProcessDryRunResources
    {
        public const string NotAuthenticated = nameof(NotAuthenticated);
        public const string PermissionDenied = nameof(PermissionDenied);
        public const string VariablesMaxCount = nameof(VariablesMaxCount);
        public const string VariableNameInvalid = nameof(VariableNameInvalid);
        public const string VariableValueMaxLength = nameof(VariableValueMaxLength);
        public const string ChoicesMaxCount = nameof(ChoicesMaxCount);
        public const string ChoiceInvalid = nameof(ChoiceInvalid);
        public const string ResultsMaxCount = nameof(ResultsMaxCount);
        public const string ResultInvalid = nameof(ResultInvalid);
        public const string ResultJsonInvalid = nameof(ResultJsonInvalid);
        public const string FailingStepsInvalid = nameof(FailingStepsInvalid);
        public const string VersionNotFound = nameof(VersionNotFound);
        public const string NotAProcess = nameof(NotAProcess);
        public const string ContentChanged = nameof(ContentChanged);
    }
}
