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

namespace Jube.Validations.Repository.CaseWorkflowXPath
{
    using FluentValidation.Results;
    using Jube.Data.Extraction.Models;
    using Jube.Resources;
    using Microsoft.Extensions.Localization;

    public static class CompositionFailure
    {
        public static ValidationFailure Of(string property, ExtractionCompositionError error,
            IStringLocalizer localiser)
        {
            var (resource, code) = error.Failure switch
            {
                ExtractionCompositionFailure.Required => (CaseWorkflowXPathResources.CompositionRequired,
                    "CompositionNotEmpty"),
                ExtractionCompositionFailure.Inputs => (CaseWorkflowXPathResources.CompositionInputsInvalid,
                    "CompositionInputsInvalid"),
                ExtractionCompositionFailure.Step => (CaseWorkflowXPathResources.CompositionStepInvalid,
                    "CompositionStepInvalid"),
                ExtractionCompositionFailure.Case => (CaseWorkflowXPathResources.CompositionCaseInvalid,
                    "CompositionCaseInvalid"),
                ExtractionCompositionFailure.FieldUnknown => (CaseWorkflowXPathResources.CompositionFieldUnknown,
                    "CompositionFieldUnknown"),
                ExtractionCompositionFailure.Text => (CaseWorkflowXPathResources.CompositionTextInvalid,
                    "CompositionTextInvalid"),
                _ => (CaseWorkflowXPathResources.CompositionInvalid, "CompositionInvalid")
            };

            return new ValidationFailure(property, string.Format(localiser[resource], error.Position))
            {
                ErrorCode = code
            };
        }
    }
}