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
using Jube.Case;
using Jube.Case.Outbound;
using Jube.Data.Naming;
using Jube.Data.Repository;
using Jube.Dto.Repository.EntityAnalysisModelReleaseHook;
using Jube.Resources;
using Microsoft.Extensions.Localization;

namespace Jube.Validations.Repository.EntityAnalysisModelReleaseHook
{
    public sealed class
        EntityAnalysisModelReleaseHookDtoValidator : AbstractValidator<EntityAnalysisModelReleaseHookDto>
    {
        private const int MaxDescriptionLength = 500;
        private const int MaxNameLength = 256;
        private const int MaxSourceFieldLength = 128;
        private const int MaxSourceValueLength = 200;
        private const int MaxBodyLength = 8000;
        private static readonly int[] httpEndpointTypeIds = [1, 2];

        private static readonly string[] urlTokens = ["Hold.Name", "Hold.Elevation", "Hold.EntryGuid"];
        private static readonly string[] bodyTokens = ["Decision.Action", "Decision.Reason", "Decision.User"];

        private static readonly string[] notificationTokens = [.. urlTokens, "Decision.Action"];

        private static readonly Regex tokenPattern = new(@"\[@(.*?)@\]",
            RegexOptions.Compiled | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

        public EntityAnalysisModelReleaseHookDtoValidator(EntityAnalysisModelReleaseHookRepository repository,
            IStringLocalizer localiser, OutboundHostPolicy policy, int tenantRegistryId)
        {
            RuleFor(p => p.Description)
                .MaximumLength(MaxDescriptionLength)
                .WithMessage(_ =>
                    string.Format(localiser[EntityAnalysisModelReleaseHookResources.DescriptionMaxLength],
                        MaxDescriptionLength))
                .WithErrorCode("DescriptionMaximumLength");

            RuleFor(p => p.EntityAnalysisModelId)
                .Cascade(CascadeMode.Stop)
                .MustAsync(async (id, cancellation) =>
                    id > 0 && await repository.ParentModelVisibleAsync(id, cancellation))
                .WithMessage(_ => localiser[EntityAnalysisModelReleaseHookResources.ModelNotFound])
                .WithErrorCode("EntityAnalysisModelIdInvalid");

            RuleFor(p => p.Name)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithMessage(_ => localiser[EntityAnalysisModelReleaseHookResources.NameRequired])
                .WithErrorCode("NameNotEmpty")
                .MaximumLength(MaxNameLength)
                .WithMessage(_ => localiser[EntityAnalysisModelReleaseHookResources.NameTooLong])
                .WithErrorCode("NameMaximumLength")
                .MustAsync(async (dto, name, cancellation) =>
                {
                    var existing = await repository.GetByNameAsync(name!, dto.EntityAnalysisModelId, cancellation);

                    return existing == null || existing.Id == dto.Id;
                })
                .WithMessage(_ => localiser[EntityAnalysisModelReleaseHookResources.NameAlreadyExists])
                .WithErrorCode("NameAlreadyExists");

            RuleFor(p => p.SourceField)
                .Must(m => m!.Length <= MaxSourceFieldLength && TokenName.IsToken(m))
                .WithMessage(_ => localiser[EntityAnalysisModelReleaseHookResources.SourceFieldInvalid])
                .WithErrorCode("SourceFieldInvalid")
                .When(w => !string.IsNullOrWhiteSpace(w.SourceField));

            RuleFor(p => p.SourceValue)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithMessage(_ => localiser[EntityAnalysisModelReleaseHookResources.SourceValueRequired])
                .WithErrorCode("SourceValueNotEmpty")
                .MaximumLength(MaxSourceValueLength)
                .WithMessage(_ => localiser[EntityAnalysisModelReleaseHookResources.SourceValueTooLong])
                .WithErrorCode("SourceValueMaximumLength")
                .When(w => !string.IsNullOrWhiteSpace(w.SourceField));

            RuleFor(p => p.SourceValue)
                .Must(string.IsNullOrWhiteSpace)
                .WithMessage(_ => localiser[EntityAnalysisModelReleaseHookResources.SourceValueWithoutField])
                .WithErrorCode("SourceValueWithoutField")
                .When(w => string.IsNullOrWhiteSpace(w.SourceField));

            RuleFor(p => p.ReleaseUrl)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithMessage(_ => localiser[EntityAnalysisModelReleaseHookResources.ReleaseUrlRequired])
                .WithErrorCode("ReleaseUrlNotEmpty")
                .Must(m => UrlAllowed(m!))
                .WithMessage(_ => localiser[EntityAnalysisModelReleaseHookResources.ReleaseUrlInvalid])
                .WithErrorCode("ReleaseUrlInvalid")
                .Must(m => policy.CheckTemplate(m) == null)
                .WithMessage(_ => localiser[EntityAnalysisModelReleaseHookResources.ReleaseUrlHostBlocked])
                .WithErrorCode("ReleaseUrlHostBlocked");

            RuleFor(p => p.RefuseUrl)
                .Must(m => UrlAllowed(m!))
                .WithMessage(_ => localiser[EntityAnalysisModelReleaseHookResources.RefuseUrlInvalid])
                .WithErrorCode("RefuseUrlInvalid")
                .Must(m => policy.CheckTemplate(m) == null)
                .WithMessage(_ => localiser[EntityAnalysisModelReleaseHookResources.RefuseUrlHostBlocked])
                .WithErrorCode("RefuseUrlHostBlocked")
                .When(w => !string.IsNullOrWhiteSpace(w.RefuseUrl));

            RuleFor(p => p)
                .Custom((dto, context) =>
                {
                    foreach (var token in Unknown(dto.ReleaseUrl, urlTokens))
                    {
                        context.AddFailure(nameof(dto.ReleaseUrl),
                            string.Format(localiser[EntityAnalysisModelReleaseHookResources.TokenUnknown], token));
                    }

                    foreach (var token in Unknown(dto.RefuseUrl, urlTokens))
                    {
                        context.AddFailure(nameof(dto.RefuseUrl),
                            string.Format(localiser[EntityAnalysisModelReleaseHookResources.TokenUnknown], token));
                    }

                    foreach (var token in Unknown(dto.Body, [.. urlTokens, .. bodyTokens]))
                    {
                        context.AddFailure(nameof(dto.Body),
                            string.Format(localiser[EntityAnalysisModelReleaseHookResources.TokenUnknown], token));
                    }
                });

            RuleFor(p => p.HttpEndpointTypeId)
                .Must(m => httpEndpointTypeIds.Contains(m))
                .WithMessage(_ => localiser[EntityAnalysisModelReleaseHookResources.HttpEndpointTypeIdInvalid])
                .WithErrorCode("HttpEndpointTypeIdInvalid");

            RuleFor(p => p.Body)
                .Cascade(CascadeMode.Stop)
                .MaximumLength(MaxBodyLength)
                .WithMessage(_ => localiser[EntityAnalysisModelReleaseHookResources.BodyTooLong])
                .WithErrorCode("BodyMaximumLength")
                .Must(string.IsNullOrWhiteSpace)
                .WithMessage(_ => localiser[EntityAnalysisModelReleaseHookResources.BodyOnlyForPost])
                .WithErrorCode("BodyOnlyForPost")
                .When(w => w.HttpEndpointTypeId == 2);

            RuleFor(p => p.HeaderName)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithMessage(_ => localiser[EntityAnalysisModelReleaseHookResources.HeaderRequired])
                .WithErrorCode("HeaderNameNotEmpty")
                .Must(HookCredentials.IsAllowedHeaderName)
                .WithMessage(_ => localiser[EntityAnalysisModelReleaseHookResources.HeaderInvalid])
                .WithErrorCode("HeaderNameInvalid")
                .When(w => !string.IsNullOrEmpty(w.CredentialVariable));

            RuleFor(p => p.HeaderName)
                .Must(HookCredentials.IsAllowedHeaderName)
                .WithMessage(_ => localiser[EntityAnalysisModelReleaseHookResources.HeaderInvalid])
                .WithErrorCode("HeaderNameInvalid")
                .When(w => !string.IsNullOrEmpty(w.HeaderName) && string.IsNullOrEmpty(w.CredentialVariable));

            RuleFor(p => p.CredentialVariable)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithMessage(_ => localiser[EntityAnalysisModelReleaseHookResources.CredentialRequired])
                .WithErrorCode("CredentialVariableNotEmpty")
                .Must(m => HookCredentials.IsAllowedSecretName(m, tenantRegistryId))
                .WithMessage(_ => localiser[EntityAnalysisModelReleaseHookResources.CredentialInvalid])
                .WithErrorCode("CredentialVariableInvalid")
                .When(w => !string.IsNullOrEmpty(w.HeaderName));

            RuleFor(p => p.CredentialVariable)
                .Must(m => HookCredentials.IsAllowedSecretName(m, tenantRegistryId))
                .WithMessage(_ => localiser[EntityAnalysisModelReleaseHookResources.CredentialInvalid])
                .WithErrorCode("CredentialVariableInvalid")
                .When(w => !string.IsNullOrEmpty(w.CredentialVariable) && string.IsNullOrEmpty(w.HeaderName));

            NotificationRules(localiser);
        }

        private void NotificationRules(IStringLocalizer localiser)
        {
            RuleFor(p => p.NotificationTypeId)
                .Must(m => httpEndpointTypeIds.Contains(m))
                .WithMessage(_ => localiser[EntityAnalysisModelReleaseHookResources.NotificationTypeIdInvalid])
                .WithErrorCode("NotificationTypeIdInvalid")
                .When(w => w.EnableNotification);

            RuleFor(p => p.NotificationDestination)
                .Must((dto, destination) =>
                    HoldNotificationDestination.IsValidTemplate(destination, dto.NotificationTypeId == 2))
                .WithMessage(_ => localiser[EntityAnalysisModelReleaseHookResources.NotificationDestinationInvalid])
                .WithErrorCode("NotificationDestinationInvalid")
                .When(w => w.EnableNotification);

            RuleFor(p => p.ReleaseNotificationBody)
                .Must((dto, _) => !string.IsNullOrWhiteSpace(dto.ReleaseNotificationBody) ||
                                  !string.IsNullOrWhiteSpace(dto.RefuseNotificationBody))
                .WithMessage(_ => localiser[EntityAnalysisModelReleaseHookResources.NotificationBodyRequired])
                .WithErrorCode("NotificationBodyRequired")
                .When(w => w.EnableNotification);

            RuleFor(p => p.ReleaseNotificationBody)
                .MaximumLength(MaxBodyLength)
                .WithMessage(_ => localiser[EntityAnalysisModelReleaseHookResources.NotificationBodyTooLong])
                .WithErrorCode("ReleaseNotificationBodyMaximumLength");

            RuleFor(p => p.RefuseNotificationBody)
                .MaximumLength(MaxBodyLength)
                .WithMessage(_ => localiser[EntityAnalysisModelReleaseHookResources.NotificationBodyTooLong])
                .WithErrorCode("RefuseNotificationBodyMaximumLength");

            RuleFor(p => p.ReleaseNotificationSubject)
                .MaximumLength(MaxNameLength)
                .WithMessage(_ => localiser[EntityAnalysisModelReleaseHookResources.NotificationSubjectTooLong])
                .WithErrorCode("ReleaseNotificationSubjectMaximumLength");

            RuleFor(p => p.RefuseNotificationSubject)
                .MaximumLength(MaxNameLength)
                .WithMessage(_ => localiser[EntityAnalysisModelReleaseHookResources.NotificationSubjectTooLong])
                .WithErrorCode("RefuseNotificationSubjectMaximumLength");

            RuleFor(p => p)
                .Custom((dto, context) =>
                {
                    (string Field, string? Template)[] templates =
                    [
                        (nameof(dto.ReleaseNotificationSubject), dto.ReleaseNotificationSubject),
                        (nameof(dto.ReleaseNotificationBody), dto.ReleaseNotificationBody),
                        (nameof(dto.RefuseNotificationSubject), dto.RefuseNotificationSubject),
                        (nameof(dto.RefuseNotificationBody), dto.RefuseNotificationBody)
                    ];

                    foreach (var (field, template) in templates)
                    {
                        foreach (var token in Unknown(template, notificationTokens))
                        {
                            context.AddFailure(field,
                                string.Format(localiser[EntityAnalysisModelReleaseHookResources.TokenUnknown], token));
                        }
                    }
                });
        }

        private static bool UrlAllowed(string url)
        {
            return WebhookTarget.Resolve(url, template => tokenPattern.Replace(template, "x")).Refusal == null
                   && !Unknown(url, urlTokens).Any();
        }

        private static IEnumerable<string> Unknown(string? template, IEnumerable<string> allowed)
        {
            if (string.IsNullOrEmpty(template))
            {
                return [];
            }

            return tokenPattern.Matches(template)
                .Select(s => s.Groups[1].Value)
                .Where(w => !allowed.Contains(w, StringComparer.OrdinalIgnoreCase)
                            && !w.StartsWith("Payload.", StringComparison.OrdinalIgnoreCase))
                .Distinct();
        }
    }
}