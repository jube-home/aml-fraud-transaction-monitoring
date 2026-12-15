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

using System.Text.RegularExpressions;
using FluentValidation;
using Jube.Data.Repository;
using Jube.Dto.EntityAnalysisModelActivationRule;
using Jube.Parser;
using Jube.Resources;
using Jube.Validations.RuleScript;
using Microsoft.Extensions.Localization;

namespace Jube.Validations.EntityAnalysisModelActivationRule
{
    public sealed class
        EntityAnalysisModelActivationRuleDtoValidator : AbstractValidator<EntityAnalysisModelActivationRuleDto>
    {
        private const int MaxDescriptionLength = 500;

        private static readonly Regex hexColour = new(@"^#[0-9A-Fa-f]{6}\z",
            RegexOptions.Compiled | RegexOptions.CultureInvariant,
            TimeSpan.FromSeconds(1));

        private const int MaxNameLength = 256;
        private const int MaxRuleScriptLength = 65536;
        private const int MaxFreeTextLength = 65536;
        private const int MaxShortTextLength = 512;
        private const int MaxProcessDefinitionKeyLength = 64;
        private static readonly int[] allowedRuleScriptTypeIds = [1, 2];
        private static readonly char[] allowedBypassSuspendIntervals = ['n', 'h', 'd', 'm'];

        public EntityAnalysisModelActivationRuleDtoValidator(EntityAnalysisModelActivationRuleRepository repository,
            IStringLocalizer localiser,
            RuleScriptParser? ruleScriptParser = null,
            EntityAnalysisModelResponseElevationRangeRepository? responseElevationRangeRepository = null,
            Func<string, CancellationToken, Task<bool>>? approvedProcessExistsAsync = null,
            Func<string, CancellationToken, Task<bool>>? processTypeAllowedAsync = null)
        {
            Include(new FiniteNumberValidator<EntityAnalysisModelActivationRuleDto>());

            RuleFor(p => p.Description)
                .MaximumLength(MaxDescriptionLength)
                .WithMessage(_ =>
                    string.Format(localiser[EntityAnalysisModelActivationRuleResources.DescriptionMaxLength],
                        MaxDescriptionLength))
                .WithErrorCode("DescriptionMaximumLength");

            RuleFor(p => p.EntityAnalysisModelId)
                .GreaterThan(0)
                .WithMessage(_ => localiser[EntityAnalysisModelActivationRuleResources.EntityAnalysisModelIdInvalid])
                .WithErrorCode("EntityAnalysisModelIdInvalid");

            RuleFor(p => p.EntityAnalysisModelId)
                .MustAsync(repository.ParentModelVisibleAsync)
                .WithMessage(_ => localiser[EntityAnalysisModelActivationRuleResources.EntityAnalysisModelIdInvalid])
                .WithErrorCode("EntityAnalysisModelIdNotFound")
                .When(p => p.Id == 0 && p.EntityAnalysisModelId > 0);

            RuleFor(p => p.Name)
                .NotEmpty()
                .WithMessage(_ => localiser[EntityAnalysisModelActivationRuleResources.NameRequired])
                .WithErrorCode("NameNotEmpty")
                .MaximumLength(MaxNameLength)
                .WithMessage(_ =>
                    string.Format(localiser[EntityAnalysisModelActivationRuleResources.NameMaxLength], MaxNameLength))
                .WithErrorCode("NameMaximumLength")
                .MustAsync(async (dto, name, cancellation) =>
                {
                    var existing = await repository
                        .GetByNameEntityAnalysisModelIdAsync(name, dto.EntityAnalysisModelId, cancellation);

                    return existing == null || existing.Id == dto.Id;
                })
                .WithMessage(_ => localiser[EntityAnalysisModelActivationRuleResources.NameAlreadyExists])
                .WithErrorCode("NameDuplicate");

            RuleFor(p => p.RuleScriptTypeId)
                .Must(m => allowedRuleScriptTypeIds.Contains(m))
                .WithMessage(_ => localiser[EntityAnalysisModelActivationRuleResources.RuleScriptTypeIdInvalid])
                .WithErrorCode("RuleScriptTypeIdInvalid");

            RuleFor(p => p.BuilderRuleScript)
                .NotEmpty()
                .WithMessage(_ => localiser[EntityAnalysisModelActivationRuleResources.BuilderRuleScriptRequired])
                .WithErrorCode("BuilderRuleScriptNotEmpty")
                .MaximumLength(MaxRuleScriptLength)
                .WithMessage(_ =>
                    string.Format(localiser[EntityAnalysisModelActivationRuleResources.BuilderRuleScriptMaxLength],
                        MaxRuleScriptLength))
                .WithErrorCode("BuilderRuleScriptMaximumLength")
                .When(p => p.RuleScriptTypeId == 1);

            RuleFor(p => p.BuilderRuleScript)
                .MaximumLength(MaxRuleScriptLength)
                .WithMessage(_ =>
                    string.Format(localiser[EntityAnalysisModelActivationRuleResources.BuilderRuleScriptMaxLength],
                        MaxRuleScriptLength))
                .WithErrorCode("BuilderRuleScriptMaximumLength");

            RuleFor(p => p.Json)
                .NotEmpty()
                .WithMessage(_ => localiser[EntityAnalysisModelActivationRuleResources.JsonRequired])
                .WithErrorCode("JsonNotEmpty")
                .When(p => p.RuleScriptTypeId == 1);

            RuleFor(p => p.Json)
                .Must(JsonText.IsAcceptable)
                .WithMessage(_ => localiser[EntityAnalysisModelActivationRuleResources.JsonInvalid])
                .WithErrorCode("JsonInvalid");

            RuleFor(p => p.CoderRuleScript)
                .NotEmpty()
                .WithMessage(_ => localiser[EntityAnalysisModelActivationRuleResources.CoderRuleScriptRequired])
                .WithErrorCode("CoderRuleScriptNotEmpty")
                .MaximumLength(MaxRuleScriptLength)
                .WithMessage(_ =>
                    string.Format(localiser[EntityAnalysisModelActivationRuleResources.CoderRuleScriptMaxLength],
                        MaxRuleScriptLength))
                .WithErrorCode("CoderRuleScriptMaximumLength")
                .When(p => p.RuleScriptTypeId == 2);

            RuleFor(p => p.CoderRuleScript)
                .MaximumLength(MaxRuleScriptLength)
                .WithMessage(_ =>
                    string.Format(localiser[EntityAnalysisModelActivationRuleResources.CoderRuleScriptMaxLength],
                        MaxRuleScriptLength))
                .WithErrorCode("CoderRuleScriptMaximumLength");

            RuleFor(p => p.CaseWorkflowGuid)
                .NotEmpty()
                .WithMessage(_ => localiser[EntityAnalysisModelActivationRuleResources.CaseWorkflowGuidRequired])
                .WithErrorCode("CaseWorkflowGuidNotEmpty")
                .When(w => w.EnableCaseWorkflow);

            RuleFor(p => p.CaseWorkflowStatusGuid)
                .NotEmpty()
                .WithMessage(_ =>
                    localiser[EntityAnalysisModelActivationRuleResources.CaseWorkflowStatusGuidRequired])
                .WithErrorCode("CaseWorkflowStatusGuidNotEmpty")
                .When(w => w.EnableCaseWorkflow);

            RuleFor(p => p.CaseWorkflowStatusGuid)
                .MustAsync((dto, statusGuid, cancellation) =>
                    repository.ExistsCaseWorkflowStatusAsync(dto.EntityAnalysisModelId, dto.CaseWorkflowGuid,
                        statusGuid, cancellation))
                .WithMessage(_ =>
                    localiser[EntityAnalysisModelActivationRuleResources.CaseWorkflowStatusGuidNotFound])
                .WithErrorCode("CaseWorkflowStatusGuidNotFound")
                .When(w => w.EnableCaseWorkflow && w.EntityAnalysisModelId > 0
                                                && w.CaseWorkflowGuid != Guid.Empty
                                                && w.CaseWorkflowStatusGuid != Guid.Empty);

            RuleFor(p => p.ProcessDefinitionKey)
                .NotEmpty()
                .WithMessage(_ => localiser[EntityAnalysisModelActivationRuleResources.ProcessDefinitionKeyRequired])
                .WithErrorCode("ProcessDefinitionKeyNotEmpty")
                .MaximumLength(MaxProcessDefinitionKeyLength)
                .WithMessage(_ =>
                    string.Format(localiser[EntityAnalysisModelActivationRuleResources.ProcessDefinitionKeyMaxLength],
                        MaxProcessDefinitionKeyLength))
                .WithErrorCode("ProcessDefinitionKeyMaximumLength")
                .When(w => w.EnableProcess);

            if (approvedProcessExistsAsync is not null)
            {
                RuleFor(p => p.ProcessDefinitionKey)
                    .MustAsync((key, cancellation) => approvedProcessExistsAsync(key!.Trim(), cancellation))
                    .WithMessage(_ =>
                        localiser[EntityAnalysisModelActivationRuleResources.ProcessDefinitionKeyNotApproved])
                    .WithErrorCode("ProcessDefinitionKeyNotApproved")
                    .When(w => w.EnableProcess && !string.IsNullOrWhiteSpace(w.ProcessDefinitionKey)
                                               && w.ProcessDefinitionKey.Length <= MaxProcessDefinitionKeyLength);
            }

            if (processTypeAllowedAsync is not null)
            {
                RuleFor(p => p.ProcessDefinitionKey)
                    .MustAsync((key, cancellation) => processTypeAllowedAsync(key!.Trim(), cancellation))
                    .WithMessage(_ => localiser[EntityAnalysisModelActivationRuleResources.ProcessTypeMismatch])
                    .WithErrorCode("ProcessTypeMismatch")
                    .When(w => w.EnableProcess && !string.IsNullOrWhiteSpace(w.ProcessDefinitionKey)
                                               && w.ProcessDefinitionKey.Length <= MaxProcessDefinitionKeyLength);
            }

            RuleFor(p => p.CaseKey)
                .NotEmpty()
                .WithMessage(_ => localiser[EntityAnalysisModelActivationRuleResources.CaseKeyRequired])
                .WithErrorCode("CaseKeyNotEmpty")
                .MaximumLength(MaxShortTextLength)
                .WithMessage(_ =>
                    string.Format(localiser[EntityAnalysisModelActivationRuleResources.CaseKeyMaxLength],
                        MaxShortTextLength))
                .WithErrorCode("CaseKeyMaximumLength")
                .When(w => w.EnableCaseWorkflow);

            RuleFor(p => p.BypassSuspendSample)
                .InclusiveBetween(0d, 1d)
                .WithMessage(_ => localiser[EntityAnalysisModelActivationRuleResources.BypassSuspendSampleRange])
                .WithErrorCode("BypassSuspendSampleRange")
                .When(w => w.EnableCaseWorkflow && w.EnableBypass);

            RuleFor(p => p.BypassSuspendInterval)
                .Must(m => allowedBypassSuspendIntervals.Contains(m))
                .WithMessage(_ => localiser[EntityAnalysisModelActivationRuleResources.BypassSuspendIntervalInvalid])
                .WithErrorCode("BypassSuspendIntervalInvalid")
                .When(w => w.EnableCaseWorkflow && w.EnableBypass);

            RuleFor(p => p.BypassSuspendValue)
                .GreaterThanOrEqualTo(0)
                .WithMessage(_ => localiser[EntityAnalysisModelActivationRuleResources.BypassSuspendValueRange])
                .WithErrorCode("BypassSuspendValueRange")
                .When(w => w.EnableCaseWorkflow && w.EnableBypass);

            RuleFor(p => p.ResponseElevation)
                .GreaterThanOrEqualTo(0)
                .WithMessage(_ => localiser[EntityAnalysisModelActivationRuleResources.ResponseElevationRange])
                .WithErrorCode("ResponseElevationRange")
                .When(w => w.EnableResponseElevation);

            RuleFor(p => p.ResponseElevation)
                .MustAsync(async (dto, level, cancellation) =>
                    await responseElevationRangeRepository!.GetActiveContainingAsync(dto.EntityAnalysisModelId, level,
                        cancellation) != null)
                .WithMessage(_ =>
                    localiser[EntityAnalysisModelActivationRuleResources.ResponseElevationRangeNotFound])
                .WithErrorCode("ResponseElevationRangeNotFound")
                .When(w => w is { EnableResponseElevation: true, ResponseElevation: >= 0, EntityAnalysisModelId: > 0 }
                           && responseElevationRangeRepository != null);

            RuleFor(p => p.ResponseElevationContent)
                .MaximumLength(MaxFreeTextLength)
                .WithMessage(_ =>
                    string.Format(
                        localiser[EntityAnalysisModelActivationRuleResources.ResponseElevationContentMaxLength],
                        MaxFreeTextLength))
                .WithErrorCode("ResponseElevationContentMaximumLength");

            RuleFor(p => p.ResponseElevationRedirect)
                .MaximumLength(MaxShortTextLength)
                .WithMessage(_ =>
                    string.Format(
                        localiser[EntityAnalysisModelActivationRuleResources.ResponseElevationRedirectMaxLength],
                        MaxShortTextLength))
                .WithErrorCode("ResponseElevationRedirectMaximumLength");

            RuleFor(p => p.ResponseElevationKey)
                .NotEmpty()
                .WithMessage(_ => localiser[EntityAnalysisModelActivationRuleResources.ResponseElevationKeyRequired])
                .WithErrorCode("ResponseElevationKeyNotEmpty")
                .When(w => w.EnableResponseElevation && w.SendToActivationWatcher);

            RuleFor(p => p.ResponseElevationForeColor)
                .NotEmpty()
                .WithMessage(_ =>
                    localiser[EntityAnalysisModelActivationRuleResources.ResponseElevationForeColorRequired])
                .WithErrorCode("ResponseElevationForeColorNotEmpty")
                .Must(m => string.IsNullOrEmpty(m) || hexColour.IsMatch(m))
                .WithMessage(_ =>
                    localiser[EntityAnalysisModelActivationRuleResources.ResponseElevationForeColorInvalid])
                .WithErrorCode("ResponseElevationForeColorInvalid")
                .When(w => w.EnableResponseElevation && w.SendToActivationWatcher);

            RuleFor(p => p.ResponseElevationBackColor)
                .NotEmpty()
                .WithMessage(_ =>
                    localiser[EntityAnalysisModelActivationRuleResources.ResponseElevationBackColorRequired])
                .WithErrorCode("ResponseElevationBackColorNotEmpty")
                .Must(m => string.IsNullOrEmpty(m) || hexColour.IsMatch(m))
                .WithMessage(_ =>
                    localiser[EntityAnalysisModelActivationRuleResources.ResponseElevationBackColorInvalid])
                .WithErrorCode("ResponseElevationBackColorInvalid")
                .When(w => w.EnableResponseElevation && w.SendToActivationWatcher);

            RuleFor(p => p.EntityAnalysisModelGuidTtlCounter)
                .NotEmpty()
                .WithMessage(_ =>
                    localiser[EntityAnalysisModelActivationRuleResources.EntityAnalysisModelGuidTtlCounterRequired])
                .WithErrorCode("EntityAnalysisModelGuidTtlCounterNotEmpty")
                .When(w => w.EnableTtlCounter);

            RuleFor(p => p.EntityAnalysisModelTtlCounterGuid)
                .NotEmpty()
                .WithMessage(_ =>
                    localiser[EntityAnalysisModelActivationRuleResources.EntityAnalysisModelTtlCounterGuidRequired])
                .WithErrorCode("EntityAnalysisModelTtlCounterGuidNotEmpty")
                .When(w => w.EnableTtlCounter);

            RuleFor(p => p.EntityAnalysisModelTtlCounterGuid)
                .MustAsync((dto, counterGuid, cancellation) =>
                    repository.ExistsEntityAnalysisModelTtlCounterAsync(dto.EntityAnalysisModelGuidTtlCounter,
                        counterGuid,
                        cancellation))
                .WithMessage(_ =>
                    localiser[EntityAnalysisModelActivationRuleResources.EntityAnalysisModelTtlCounterGuidNotFound])
                .WithErrorCode("EntityAnalysisModelTtlCounterGuidNotFound")
                .When(w => w.EnableTtlCounter && w.EntityAnalysisModelGuidTtlCounter != Guid.Empty
                                              && w.EntityAnalysisModelTtlCounterGuid != Guid.Empty);

            RuleFor(p => p.ActivationSample)
                .InclusiveBetween(0d, 1d)
                .WithMessage(_ => localiser[EntityAnalysisModelActivationRuleResources.ActivationSampleRange])
                .WithErrorCode("ActivationSampleRange");

            RuleFor(p => p.Priority)
                .GreaterThanOrEqualTo(0)
                .WithMessage(_ => localiser[EntityAnalysisModelActivationRuleResources.PriorityRange])
                .WithErrorCode("PriorityRange");

            if (ruleScriptParser != null)
            {
                RuleSet(RuleScriptParser.SaveRuleSets, () =>
                {
                    RuleFor(p => p).CustomAsync((dto, context, token) => ruleScriptParser.ValidateAsync(context,
                        dto.EntityAnalysisModelId, RuleParse.ActivationRule,
                        dto.RuleScriptTypeId == 1 ? dto.BuilderRuleScript : dto.CoderRuleScript,
                        dto.RuleScriptTypeId == 1 ? "BuilderRuleScript" : "CoderRuleScript",
                        null, token));
                });
            }
        }
    }
}