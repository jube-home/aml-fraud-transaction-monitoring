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

using FluentValidation;
using Jube.Data.Query;
using Jube.Data.Query.GetPendingEntityApprovalEntityIdsQuery;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Dto.EntityAnalysisModel;
using Jube.Resources;
using Microsoft.Extensions.Localization;

namespace Jube.Validations.EntityAnalysisModel
{
    public sealed class EntityAnalysisModelDtoValidator : AbstractValidator<EntityAnalysisModelDto>
    {
        private const int MaxDescriptionLength = 500;
        private const int MaxNameLength = 256;
        private const int MaxXPathLength = 1024;
        private static readonly byte[] allowedPayloadLocationTypeIds = [1, 3];
        private static readonly char[] allowedIntervals = ['s', 'n', 'h', 'd'];

        private const int MaxOffendersListed = 10;

        private static bool IsValidFor(int format, string path)
        {
            return format == 2
                ? !string.IsNullOrWhiteSpace(path) && IsValidXPath(path)
                : Data.Helpers.BoundedJsonPath.IsValid(path);
        }

        private static bool IsValidXPath(string? path)
        {
            try
            {
                System.Xml.XPath.XPathExpression.Compile(path ?? string.Empty);
                return true;
            }
            catch (System.Xml.XPath.XPathException)
            {
                return false;
            }
        }

        public EntityAnalysisModelDtoValidator(EntityAnalysisModelRepository repository, IStringLocalizer localiser,
            EntityAnalysisModelRequestXpathRepository? requestXPathRepository = null,
            GetPendingEntityApprovalEntityIdsQuery? pendingQuery = null, ApprovalRequirements? approvalDefaults = null)
        {
            Include(new FiniteNumberValidator<EntityAnalysisModelDto>());

            RuleForEach(p => p.ApprovalRequirements)
                .Must(m => Enum.IsDefined(typeof(EntityApprovalKind), m.EntityApprovalKindId))
                .WithMessage((_, m) => string.Format(
                    localiser[EntityAnalysisModelResources.ApprovalRequirementKindInvalid], m.EntityApprovalKindId))
                .WithErrorCode("ApprovalRequirementKindInvalid")
                .Must(m => m.RequiredApprovals is >= ApprovalRequirements.Minimum and <= ApprovalRequirements.Maximum)
                .WithMessage(_ => string.Format(localiser[EntityAnalysisModelResources.ApprovalRequirementRange],
                    ApprovalRequirements.Minimum, ApprovalRequirements.Maximum))
                .WithErrorCode("ApprovalRequirementRange");

            RuleFor(p => p.ApprovalRequirements)
                .Must(m => m!.Select(s => s.EntityApprovalKindId).Distinct().Count() == m!.Count)
                .WithMessage(_ => localiser[EntityAnalysisModelResources.ApprovalRequirementDuplicate])
                .WithErrorCode("ApprovalRequirementDuplicate")
                .When(p => p.ApprovalRequirements != null);

            RuleFor(p => p.ApprovalRequirements)
                .CustomAsync(async (requested, context, cancellation) =>
                {
                    var dto = context.InstanceToValidate;
                    var current = await repository.GetByIdAsync(dto.Id, cancellation);

                    if (current == null)
                    {
                        return;
                    }

                    var defaults = approvalDefaults ?? ApprovalRequirements.Defaults;
                    var before = defaults.WithModel(current.ApprovalRequirements);

                    var after = defaults.WithModel(ApprovalRequirements.Format(requested!
                        .Where(w => Enum.IsDefined(typeof(EntityApprovalKind), w.EntityApprovalKindId))
                        .GroupBy(g => (EntityApprovalKind)g.EntityApprovalKindId)
                        .ToDictionary(k => k.Key, v => v.Last().RequiredApprovals)));

                    foreach (var kind in Enum.GetValues<EntityApprovalKind>())
                    {
                        if (after.For(kind) >= before.For(kind))
                        {
                            continue;
                        }

                        var pending = await pendingQuery!.ExecuteAsync(kind, dto.Id, cancellation);

                        if (pending.Count == 0)
                        {
                            continue;
                        }

                        context.AddFailure(new FluentValidation.Results.ValidationFailure(
                            nameof(EntityAnalysisModelDto.ApprovalRequirements),
                            string.Format(
                                localiser[EntityAnalysisModelResources.ApprovalRequirementLoweredWhilePending],
                                kind, pending.Count))
                        {
                            ErrorCode = "ApprovalRequirementLoweredWhilePending"
                        });
                    }
                })
                .When(p => pendingQuery != null && p.Id > 0 && p.ApprovalRequirements != null);

            RuleFor(p => p.Description)
                .MaximumLength(MaxDescriptionLength)
                .WithMessage(_ =>
                    string.Format(localiser[EntityAnalysisModelResources.DescriptionMaxLength], MaxDescriptionLength))
                .WithErrorCode("DescriptionMaximumLength");

            RuleFor(p => p.Name)
                .NotEmpty()
                .WithMessage(_ => localiser[EntityAnalysisModelResources.NameRequired])
                .WithErrorCode("NameNotEmpty")
                .MaximumLength(MaxNameLength)
                .WithMessage(_ => string.Format(localiser[EntityAnalysisModelResources.NameMaxLength], MaxNameLength))
                .WithErrorCode("NameMaximumLength")
                .MustAsync(async (dto, name, cancellation) =>
                {
                    var existing = await repository.GetByNameAsync(name, cancellation);

                    return existing == null || existing.Id == dto.Id;
                })
                .WithMessage(_ => localiser[EntityAnalysisModelResources.NameAlreadyExists])
                .WithErrorCode("NameDuplicate");

            RuleFor(p => p.EntryName)
                .NotEmpty()
                .WithMessage(_ => localiser[EntityAnalysisModelResources.EntryNameRequired])
                .WithErrorCode("EntryNameNotEmpty")
                .MaximumLength(MaxNameLength)
                .WithMessage(_ =>
                    string.Format(localiser[EntityAnalysisModelResources.EntryNameMaxLength], MaxNameLength))
                .WithErrorCode("EntryNameMaximumLength");

            RuleFor(p => p.EntryXPath)
                .NotEmpty()
                .WithMessage(_ => localiser[EntityAnalysisModelResources.EntryXPathRequired])
                .WithErrorCode("EntryXPathNotEmpty")
                .MaximumLength(MaxXPathLength)
                .WithMessage(_ =>
                    string.Format(localiser[EntityAnalysisModelResources.EntryXPathMaxLength], MaxXPathLength))
                .WithErrorCode("EntryXPathMaximumLength")
                .Must(x => x is null || !x.Contains("=~"))
                .WithMessage(_ => localiser[EntityAnalysisModelResources.XPathRegexNotPermitted])
                .WithErrorCode("XPathRegexNotPermitted");

            RuleFor(p => p.ReferenceDateName)
                .NotEmpty()
                .WithMessage(_ => localiser[EntityAnalysisModelResources.ReferenceDateNameRequired])
                .WithErrorCode("ReferenceDateNameNotEmpty")
                .MaximumLength(MaxNameLength)
                .WithMessage(_ =>
                    string.Format(localiser[EntityAnalysisModelResources.ReferenceDateNameMaxLength], MaxNameLength))
                .WithErrorCode("ReferenceDateNameMaximumLength");

            RuleFor(p => p.EntryPayloadLocationTypeId)
                .Must(m => m is 0 or 1 or 2)
                .WithMessage(_ => localiser[EntityAnalysisModelResources.EntryPayloadLocationTypeIdInvalid])
                .WithErrorCode("EntryPayloadLocationTypeIdInvalid");

            RuleFor(p => p.EntryPayloadLocationTypeId)
                .CustomAsync(async (format, context, cancellation) =>
                {
                    var dto = context.InstanceToValidate;

                    if (requestXPathRepository == null)
                    {
                        return;
                    }

                    var current = await repository.GetByIdAsync(dto.Id, cancellation);

                    if (current == null)
                    {
                        return;
                    }

                    var newFormat = format == 2 ? 2 : 1;

                    if ((current.EntryPayloadLocationTypeId == 2 ? 2 : 1) == newFormat)
                    {
                        return;
                    }

                    var offenders = (await requestXPathRepository.GetByEntityAnalysisModelIdOrderByIdAsync(dto.Id,
                            token: cancellation))
                        .Where(w => w.Active == 1 && !IsValidFor(newFormat, w.XPath))
                        .Select(w => w.Name)
                        .ToList();

                    if (offenders.Count == 0)
                    {
                        return;
                    }

                    var listed = string.Join(", ", offenders.Take(MaxOffendersListed));

                    if (offenders.Count > MaxOffendersListed)
                    {
                        listed += ", ...";
                    }

                    context.AddFailure(new FluentValidation.Results.ValidationFailure(
                        nameof(EntityAnalysisModelDto.EntryPayloadLocationTypeId),
                        string.Format(localiser[EntityAnalysisModelResources.PayloadFormatRequestPathsInvalid],
                            offenders.Count, listed))
                    {
                        ErrorCode = "PayloadFormatRequestPathsInvalid"
                    });
                })
                .When(p => requestXPathRepository != null && p.Id > 0 && p.EntryPayloadLocationTypeId is 0 or 1 or 2);

            RuleFor(p => p.EntryXPath)
                .Must(IsValidXPath)
                .WithMessage(_ => localiser[EntityAnalysisModelResources.XPathInvalid])
                .WithErrorCode("EntryXPathInvalid")
                .When(p => p.EntryPayloadLocationTypeId == 2 && !string.IsNullOrEmpty(p.EntryXPath));

            RuleFor(p => p.ReferenceDateXPath)
                .Must(IsValidXPath)
                .WithMessage(_ => localiser[EntityAnalysisModelResources.XPathInvalid])
                .WithErrorCode("ReferenceDateXPathInvalid")
                .When(p => p.EntryPayloadLocationTypeId == 2 && p.ReferenceDatePayloadLocationTypeId != 3 &&
                           !string.IsNullOrEmpty(p.ReferenceDateXPath));

            RuleFor(p => p.EntryXPath)
                .Must(x => Data.Helpers.BoundedJsonPath.IsValid(x))
                .WithMessage(_ => localiser[EntityAnalysisModelResources.JsonPathInvalid])
                .WithErrorCode("EntryJsonPathInvalid")
                .When(p => p.EntryPayloadLocationTypeId != 2 && !string.IsNullOrEmpty(p.EntryXPath));

            RuleFor(p => p.ReferenceDateXPath)
                .Must(x => Data.Helpers.BoundedJsonPath.IsValid(x))
                .WithMessage(_ => localiser[EntityAnalysisModelResources.JsonPathInvalid])
                .WithErrorCode("ReferenceDateJsonPathInvalid")
                .When(p => p.EntryPayloadLocationTypeId != 2 && p.ReferenceDatePayloadLocationTypeId != 3 &&
                           !string.IsNullOrEmpty(p.ReferenceDateXPath));

            RuleFor(p => p.ReferenceDatePayloadLocationTypeId)
                .Must(m => allowedPayloadLocationTypeIds.Contains(m))
                .WithMessage(_ => localiser[EntityAnalysisModelResources.ReferenceDatePayloadLocationTypeIdInvalid])
                .WithErrorCode("ReferenceDatePayloadLocationTypeIdInvalid");

            RuleFor(p => p.ReferenceDateXPath)
                .NotEmpty()
                .WithMessage(_ => localiser[EntityAnalysisModelResources.ReferenceDateXPathRequired])
                .WithErrorCode("ReferenceDateXPathNotEmpty")
                .MaximumLength(MaxXPathLength)
                .WithMessage(_ => string.Format(localiser[EntityAnalysisModelResources.ReferenceDateXPathMaxLength],
                    MaxXPathLength))
                .WithErrorCode("ReferenceDateXPathMaximumLength")
                .Must(x => x is null || !x.Contains("=~"))
                .WithMessage(_ => localiser[EntityAnalysisModelResources.XPathRegexNotPermitted])
                .WithErrorCode("XPathRegexNotPermitted")
                .When(p => p.ReferenceDatePayloadLocationTypeId != 3);

            RuleFor(p => p.CacheFetchLimit)
                .GreaterThanOrEqualTo(0)
                .WithMessage(_ => localiser[EntityAnalysisModelResources.CacheFetchLimitRange])
                .WithErrorCode("CacheFetchLimitRange");

            RuleFor(p => p.CacheTtlInterval)
                .Must(m => allowedIntervals.Contains(m))
                .WithMessage(_ => localiser[EntityAnalysisModelResources.CacheTtlIntervalInvalid])
                .WithErrorCode("CacheTtlIntervalInvalid");

            RuleFor(p => p.CacheTtlIntervalValue)
                .GreaterThanOrEqualTo(0)
                .WithMessage(_ => localiser[EntityAnalysisModelResources.CacheTtlIntervalValueRange])
                .WithErrorCode("CacheTtlIntervalValueRange");

            RuleFor(p => p.MaxResponseElevation)
                .GreaterThanOrEqualTo(0)
                .WithMessage(_ => localiser[EntityAnalysisModelResources.MaxResponseElevationRange])
                .WithErrorCode("MaxResponseElevationRange");

            RuleFor(p => p.MaxResponseElevationInterval)
                .Must(m => allowedIntervals.Contains(m))
                .WithMessage(_ => localiser[EntityAnalysisModelResources.MaxResponseElevationIntervalInvalid])
                .WithErrorCode("MaxResponseElevationIntervalInvalid")
                .When(p => p.EnableResponseElevationLimit);

            RuleFor(p => p.MaxResponseElevationInterval)
                .Must(m => m == '\0' || allowedIntervals.Contains(m))
                .WithMessage(_ => localiser[EntityAnalysisModelResources.MaxResponseElevationIntervalInvalid])
                .WithErrorCode("MaxResponseElevationIntervalInvalid")
                .When(p => !p.EnableResponseElevationLimit);

            RuleFor(p => p.MaxResponseElevationValue)
                .GreaterThanOrEqualTo(0)
                .WithMessage(_ => localiser[EntityAnalysisModelResources.MaxResponseElevationValueRange])
                .WithErrorCode("MaxResponseElevationValueRange")
                .When(p => p.EnableResponseElevationLimit);

            RuleFor(p => p.MaxResponseElevationThreshold)
                .GreaterThanOrEqualTo(0)
                .WithMessage(_ => localiser[EntityAnalysisModelResources.MaxResponseElevationThresholdRange])
                .WithErrorCode("MaxResponseElevationThresholdRange")
                .When(p => p.EnableResponseElevationLimit);

            RuleFor(p => p.MaxActivationWatcherInterval)
                .Must(m => allowedIntervals.Contains(m))
                .WithMessage(_ => localiser[EntityAnalysisModelResources.MaxActivationWatcherIntervalInvalid])
                .WithErrorCode("MaxActivationWatcherIntervalInvalid")
                .When(p => p.EnableActivationWatcher);

            RuleFor(p => p.MaxActivationWatcherInterval)
                .Must(m => m == '\0' || allowedIntervals.Contains(m))
                .WithMessage(_ => localiser[EntityAnalysisModelResources.MaxActivationWatcherIntervalInvalid])
                .WithErrorCode("MaxActivationWatcherIntervalInvalid")
                .When(p => !p.EnableActivationWatcher);

            RuleFor(p => p.MaxActivationWatcherValue)
                .GreaterThanOrEqualTo(0)
                .WithMessage(_ => localiser[EntityAnalysisModelResources.MaxActivationWatcherValueRange])
                .WithErrorCode("MaxActivationWatcherValueRange")
                .When(p => p.EnableActivationWatcher);

            RuleFor(p => p.MaxActivationWatcherThreshold)
                .GreaterThanOrEqualTo(0)
                .WithMessage(_ => localiser[EntityAnalysisModelResources.MaxActivationWatcherThresholdRange])
                .WithErrorCode("MaxActivationWatcherThresholdRange")
                .When(p => p.EnableActivationWatcher);

            RuleFor(p => p.ActivationWatcherSample)
                .InclusiveBetween(0, 1)
                .WithMessage(_ => localiser[EntityAnalysisModelResources.ActivationWatcherSampleRange])
                .WithErrorCode("ActivationWatcherSampleRange")
                .When(p => p.EnableActivationWatcher);

            RuleFor(p => p.ImplicitAsyncTimeoutMilliseconds)
                .GreaterThan(0)
                .WithMessage(_ => localiser[EntityAnalysisModelResources.ImplicitAsyncTimeoutMillisecondsRange])
                .WithErrorCode("ImplicitAsyncTimeoutMillisecondsRange")
                .When(p => p.EnableImplicitAsync);

            RuleFor(p => p.LogsWarnThresholdMilliseconds)
                .GreaterThan(0)
                .WithMessage(_ => localiser[EntityAnalysisModelResources.LogsWarnThresholdMillisecondsRange])
                .WithErrorCode("LogsWarnThresholdMillisecondsRange")
                .When(p => p.EnableLogsWarnThreshold);

            RuleFor(p => p.SamplePercentage)
                .GreaterThan(0)
                .LessThanOrEqualTo(100)
                .WithMessage(_ => localiser[EntityAnalysisModelResources.SamplePercentageRange])
                .WithErrorCode("SamplePercentageRange")
                .When(p => p.EnableLogsInfo && p.EnableSampling);
        }
    }
}