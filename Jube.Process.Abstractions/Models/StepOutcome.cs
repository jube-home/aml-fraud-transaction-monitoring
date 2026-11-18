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

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Process.Abstractions.Models
{
    public sealed record StepOutcome
    {
        private StepOutcome(StepOutcomeKind kind, IReadOnlyDictionary<string, object?> variables, string? code,
            string? message)
        {
            Kind = kind;
            Variables = variables;
            Code = code;
            Message = message;
        }

        public StepOutcomeKind Kind { get; }
        public IReadOnlyDictionary<string, object?> Variables { get; }
        public string? Code { get; }
        public string? Message { get; }

        public static StepOutcome Completed(IReadOnlyDictionary<string, object?>? variables = null)
        {
            return new StepOutcome(StepOutcomeKind.Completed, variables ?? new Dictionary<string, object?>(), null,
                null);
        }

        public static StepOutcome BpmnError(string code, string? message = null,
            IReadOnlyDictionary<string, object?>? variables = null)
        {
            return new StepOutcome(StepOutcomeKind.BpmnError, variables ?? new Dictionary<string, object?>(), code,
                message);
        }

        public static StepOutcome Failed(string message)
        {
            return new StepOutcome(StepOutcomeKind.Failed, new Dictionary<string, object?>(), "StepFailed", message);
        }
    }
}
