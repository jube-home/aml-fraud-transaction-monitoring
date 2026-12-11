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

using FluentValidation.Results;
using Jube.Data.Query.ArchiveKeyLookup;
using Jube.Dto.Options;
using Jube.Resources;
using Jube.Service.Exceptions.Query.CaseKeyJournal;
using Jube.Service.Query.ArchiveKeyFields;
using Jube.Service.Query.ArchiveKeyFields.Models;
using Jube.Service.Query.CaseKeyJournal.Models;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Query.CaseKeyJournal
{
    public static class JournalLanes
    {
        private const string PayloadFacet = "payload";

        public static Task<IReadOnlyList<ArchiveKeyPredicate>> ResolveAsync(ArchiveKeyFieldResolver resolver,
            int modelId, IReadOnlyList<JournalLane> lanes, IStringLocalizer strings, CancellationToken token,
            string property = "Merge", bool primaryIsCaseKey = false)
        {
            return ResolveFromAsync(resolver, modelId, lanes, 0, strings, token, property, primaryIsCaseKey);
        }

        public static async Task<JournalLaneSet> ResolveWithPayloadScanAsync(ArchiveKeyFieldResolver resolver,
            int modelId, IReadOnlyList<JournalLane> lanes, IStringLocalizer strings, CancellationToken token,
            string property = "Merge", bool primaryIsCaseKey = false)
        {
            var primary = lanes[0];
            var scan = PayloadScanOf(await resolver.ResolveAsync(modelId, primary.Key, primary.Value,
                primary.Operator, primary.Upper, token).ConfigureAwait(false), primary);

            if (scan is null)
            {
                var predicates = await ResolveFromAsync(resolver, modelId, lanes, 0, strings, token, property,
                    primaryIsCaseKey).ConfigureAwait(false);

                return new JournalLaneSet(predicates[0], null, [.. predicates.Skip(1)]);
            }

            var merges = await ResolveFromAsync(resolver, modelId, lanes, 1, strings, token, property,
                primaryIsCaseKey).ConfigureAwait(false);

            return new JournalLaneSet(null, scan, merges);
        }

        public static JournalPayloadScan? PayloadScanOf(ArchiveKeyResolution resolution, JournalLane lane)
        {
            if (resolution.State != ArchiveKeyResolutionState.NotArchiveKey
                || lane.Operator != ArchiveKeyLookupOperator.Equal
                || string.IsNullOrEmpty(lane.Key))
            {
                return null;
            }

            return resolution.Field is { Extraction: ArchiveKeyExtraction.Value, PathSegments: [var facet, var member] }
                ? new JournalPayloadScan(facet, member, lane.Value)
                : new JournalPayloadScan(PayloadFacet, lane.Key, lane.Value);
        }

        private static async Task<IReadOnlyList<ArchiveKeyPredicate>> ResolveFromAsync(
            ArchiveKeyFieldResolver resolver, int modelId, IReadOnlyList<JournalLane> lanes, int first,
            IStringLocalizer strings, CancellationToken token, string property, bool primaryIsCaseKey)
        {
            var predicates = new List<ArchiveKeyPredicate>();
            var failures = new List<ValidationFailure>();

            for (var index = first; index < lanes.Count; index++)
            {
                var lane = lanes[index];
                var resolution = await resolver.ResolveAsync(modelId, lane.Key, lane.Value, lane.Operator,
                    lane.Upper, token).ConfigureAwait(false);

                if (resolution.Resolved)
                {
                    predicates.Add(resolution.Predicate!);
                    continue;
                }

                var name = index == 0 ? "Key" : property;

                failures.Add(resolution.State switch
                {
                    ArchiveKeyResolutionState.ValueInvalid => Failure(strings, name,
                        CaseKeyJournalResources.KeyValueInvalid),
                    ArchiveKeyResolutionState.NotLookupable => Failure(strings, name,
                        CaseKeyJournalResources.KeyNotLookupable),
                    ArchiveKeyResolutionState.OperatorNotAllowed => Failure(strings, name,
                        CaseKeyJournalResources.LaneOperatorNotAllowed),
                    _ => Failure(strings, name, index == 0 && primaryIsCaseKey
                        ? CaseKeyJournalResources.CaseKeyNotArchiveKey
                        : CaseKeyJournalResources.KeyNotArchiveKey)
                });
            }

            return failures.Count > 0
                ? throw new DtoValidationException(new ValidationResult(failures))
                : predicates;
        }

        public static ArchiveKeyLookupOperator OperatorOf(JournalLane lane)
        {
            return lane.Operator;
        }

        private static ValidationFailure Failure(IStringLocalizer strings, string property, string resource)
        {
            return new ValidationFailure(property, strings[resource]) { ErrorCode = resource };
        }
    }
}
