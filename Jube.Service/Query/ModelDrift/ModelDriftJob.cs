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

using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Service.Query.ModelDrift.Models;
using Jube.Data.Query.GetUserNamesByTenantRegistryIdAndPermissionSpecificationIdQuery;
using Jube.Data.Query.GetEntityAnalysisModelsWithRecentArchiveQuery;
using Jube.Data.Query.GetModelDriftScoreNamesQuery;
using Jube.Data.Query.GetModelDriftRuleNamesQuery;
using Jube.Data.Query.GetModelDriftScoresQuery;
using Jube.Data.Query.GetModelDriftScoreIdentityQuery;
using Jube.Data.Helpers;

namespace Jube.Service.Query.ModelDrift
{
    public static class ModelDriftJob
    {
        public const int ModelPermission = 6;

        public static async Task<ModelDriftResult> RunOnceAsync(DbContext dbContext, DateTime now,
            ModelDriftOptions options, CancellationToken token = default)
        {
            var observationRepository = new ModelDriftObservationRepository(dbContext);
            var modelsQuery = new GetEntityAnalysisModelsWithRecentArchiveQuery(dbContext);
            var scoreNamesQuery = new GetModelDriftScoreNamesQuery(dbContext);
            var ruleNamesQuery = new GetModelDriftRuleNamesQuery(dbContext);
            var scoresQuery = new GetModelDriftScoresQuery(dbContext);
            var permissionHolders = new GetUserNamesByTenantRegistryIdAndPermissionSpecificationIdQuery(dbContext);
            var notifications = new UserNotificationRepository(dbContext);
            var recentFrom = now.AddDays(-options.RecentDays);
            var baselineFrom = recentFrom.AddDays(-options.BaselineDays);
            var observed = 0;
            var significant = 0;
            var notified = 0;

            var identityQuery = new GetModelDriftScoreIdentityQuery(dbContext);

            foreach (var model in await modelsQuery.ExecuteAsync(recentFrom, token)
                         .ConfigureAwait(false))
            {
                foreach (var source in Enum.GetValues<ModelDriftSource>().Select(s => (short)s))
                {
                    var binary = source == (short)ModelDriftSource.ActivationRule;
                    var names = source switch
                    {
                        (short)ModelDriftSource.ResponseElevation => [ModelDriftFacet.ResponseElevationName],
                        (short)ModelDriftSource.ActivationRule => await ruleNamesQuery
                            .ExecuteAsync(model.ModelId, token).ConfigureAwait(false),
                        _ => await scoreNamesQuery.ExecuteAsync(model.ModelId, source, recentFrom, token)
                            .ConfigureAwait(false)
                    };

                    foreach (var name in names)
                    {
                        token.ThrowIfCancellationRequested();

                        var scoreName = name.Length > 500 ? name[..500] : name;
                        var identity = await identityQuery.ExecuteAsync(model.ModelId, source, name, token)
                            .ConfigureAwait(false);

                        if (identity == null && await observationRepository
                                .ExistsByEntityAnalysisModelIdSourceIdScoreNameIdentifiedAsync(model.ModelId, source,
                                    scoreName, token).ConfigureAwait(false))
                        {
                            continue;
                        }

                        var series = identity == null || binary
                            ? []
                            : await observationRepository.GetScoreNamesByModelGuidSourceIdAsync(identity.ModelGuid,
                                source, token).ConfigureAwait(false);
                        series = [.. series.Append(name).Distinct()];

                        var current = await scoresQuery.ExecuteAsync(model.ModelId, source, series, recentFrom,
                            now.AddMinutes(1), options.MaximumSamples, token).ConfigureAwait(false);
                        var baseline = await scoresQuery.ExecuteAsync(model.ModelId, source, series, baselineFrom,
                            recentFrom, options.MaximumSamples, token).ConfigureAwait(false);

                        if (current.Count < options.MinimumSamples
                            || (source is (short)ModelDriftSource.ResponseElevation
                                    or (short)ModelDriftSource.ActivationRule
                                && current.Concat(baseline).All(v => v == 0)))
                        {
                            continue;
                        }

                        var slidingAvailable = baseline.Count >= options.MinimumSamples;
                        DateTime? fixedFrom = null;
                        List<double>? fixedBaseline = null;

                        if (identity?.ApprovedDate is { } approved
                            && approved.AddDays(options.BaselineDays) <= recentFrom)
                        {
                            var scores = await scoresQuery.ExecuteAsync(model.ModelId, source, series, approved,
                                    approved.AddDays(options.BaselineDays), options.MaximumSamples, token)
                                .ConfigureAwait(false);

                            if (scores.Count >= options.MinimumSamples)
                            {
                                fixedFrom = approved;
                                fixedBaseline = scores;
                            }
                        }

                        if (!slidingAvailable && fixedBaseline == null)
                        {
                            continue;
                        }

                        var reference = slidingAvailable || fixedBaseline == null ? baseline : fixedBaseline;

                        var psi = Stability(reference, current, binary, options.Bins);
                        var status = PopulationStability.Status(psi);
                        double? fixedPsi = fixedBaseline == null
                            ? null
                            : Stability(fixedBaseline, current, binary, options.Bins);
                        short? fixedStatus = fixedPsi == null ? null : PopulationStability.Status(fixedPsi.Value);

                        var last = identity == null || binary
                            ? await observationRepository.GetLastByEntityAnalysisModelIdSourceIdScoreNameAsync(
                                model.ModelId, source, scoreName, token).ConfigureAwait(false)
                            : await observationRepository.GetLastByModelGuidSourceIdAsync(identity.ModelGuid, source,
                                token).ConfigureAwait(false);

                        await observationRepository.InsertAsync(new ModelDriftObservation
                        {
                            TenantRegistryId = model.TenantRegistryId,
                            EntityAnalysisModelId = model.ModelId,
                            SourceId = source,
                            ScoreName = scoreName,
                            ObservedDate = now,
                            BaselineCount = reference.Count,
                            CurrentCount = current.Count,
                            Psi = psi,
                            StatusId = status,
                            ModelKindId = identity?.ModelKindId,
                            ModelGuid = identity?.ModelGuid,
                            ModelVersion = identity?.ModelVersion,
                            FixedBaselineFromDate = fixedFrom,
                            FixedBaselineCount = fixedBaseline?.Count,
                            FixedPsi = fixedPsi,
                            FixedStatusId = fixedStatus
                        }, token).ConfigureAwait(false);

                        observed++;

                        const short drifted = (short)ModelDriftStatus.Significant;

                        if (status != drifted && fixedStatus != drifted)
                        {
                            continue;
                        }

                        significant++;

                        if (last != null && (last.StatusId == drifted || last.FixedStatusId == drifted))
                        {
                            continue;
                        }

                        var arguments = System.Text.Json.JsonSerializer.Serialize(new
                        {
                            model = model.Name, modelId = model.ModelId, source, score = name,
                            psi = Math.Round(status == drifted ? psi : fixedPsi.GetValueOrDefault(), 3)
                        });

                        foreach (var user in await permissionHolders.ExecuteAsync(model.TenantRegistryId,
                                     ModelPermission, token).ConfigureAwait(false))
                        {
                            if (await notifications.InsertIfNewAsync(new UserNotification
                                {
                                    Guid = Guid.NewGuid(),
                                    TenantRegistryId = model.TenantRegistryId,
                                    RecipientUser = user,
                                    KindId = (short)NotificationKind.ModelDrift,
                                    PriorityId = (short)NotificationPriority.High,
                                    ArgumentsJson = arguments,
                                    DedupeKey = $"model-drift:{model.ModelId}:{source}:{name}:{now:yyyyMMdd}",
                                    CreatedDate = now
                                }, token).ConfigureAwait(false))
                            {
                                notified++;
                            }
                        }
                    }
                }
            }

            return new ModelDriftResult(observed, significant, notified);
        }

        private static double Stability(IReadOnlyList<double> against, IReadOnlyList<double> current, bool binary,
            int bins)
        {
            return binary
                ? PopulationStability.ComputeBinary(against, current)
                : PopulationStability.Compute(against, current, bins);
        }
    }
}