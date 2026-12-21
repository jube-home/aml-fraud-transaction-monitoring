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

using System.ComponentModel;
using Jube.Data.Context;
using Jube.Data.Query.GetArchiveKeyIndexStatisticsQuery;
using Jube.Data.Query.GetArchiveKeyKeyEstimateQuery;
using Jube.Data.Query.GetArchiveKeyReindexListQuery;
using Jube.Data.Query.GetArchiveKeyTableStatisticsQuery;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Dto.Repository.ArchiveKeyStatistics;
using Jube.Resources;
using Jube.Service.Agent.Models;
using Jube.Service.Exceptions.Repository.ArchiveKeyStatistics;
using Jube.Service.Observability;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Repository.ArchiveKeyStatistics
{
    public sealed class ArchiveKeyStatisticsService
    {
        public const string ArchiveKeyTableName = "ArchiveKey";
        public const string UniqueIndexName = "IX_ArchiveKey_Entry_Kind_Key";
        public const string LegacyRequestIndexName = "IX_ArchiveKey_Entry_Request";
        public const string ForeignKeyIndexName = "IX_ArchiveKey_EntryGuid_Fk";
        public const string LiveRowsIndexSuffix = "_Partial";
        public const int AwaitingSynchronisationMinutes = 60;
        public const int StaleStatisticsDays = 7;
        public const double DeadTupleRatioLimit = 0.2;
        public const long DeadTupleMinimum = 10000;
        public const double ModificationsSinceAnalyseRatioLimit = 0.2;
        public const long ModificationsSinceAnalyseMinimum = 1000;
        public const int MaxKeyEstimates = 100;

        private static readonly string[] partialIndexNames =
        [
            UniqueIndexName, "IX_ArchiveKey_Key_KeyValueString", "IX_ArchiveKey_Key_KeyValueInteger",
            "IX_ArchiveKey_Key_KeyValueFloat", "IX_ArchiveKey_Key_KeyValueBoolean", "IX_ArchiveKey_Key_KeyValueDate",
            "IX_ArchiveKey_EntryGuid"
        ];

        private static readonly int[] permissions = [];
        private readonly ILog auditLog;
        private readonly DbContext dbContext;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly string userName;

        private ArchiveKeyStatisticsService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, ILog log, ILog auditLog, IServiceChangeBus serviceChangeBus,
            IStringLocalizer strings)
        {
            this.dbContext = dbContext;
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
            this.strings = strings;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
        }

        public static IReadOnlyList<int> RequiredPermissions => permissions;

        public static bool RequiresLandlord => true;

        public static Task<ArchiveKeyStatisticsService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<ArchiveKeyStatisticsService> CreateAsync(DbContext dbContext, string? userName,
            ILog log, IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            ILog auditLog, CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(ArchiveKeyStatisticsResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("ArchiveKeyStatistics.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[ArchiveKeyStatisticsResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"ArchiveKeyStatistics.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[ArchiveKeyStatisticsResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new ArchiveKeyStatisticsService(dbContext, userName, resolvedTenantRegistryId.Value,
                permissionValidation, log, auditLog, serviceChangeBus, strings);
        }

        [Description("Returns the state of the Archive Keys across the platform without reading the keys themselves: " +
                     "the size of the Archive Keys and archive tables, the indexes on the Archive Keys with their " +
                     "size, scans, validity and filter, an estimate of how many rows each of the most common key " +
                     "names has, the estimated keys per archived transaction, the exact counts the last build of " +
                     "each field stored, and findings, most pressing first, each with a code, a severity (1 information, " +
                     "2 advisory, 3 action required), a plain sentence, what it means and what to do, such as an invalid or missing index, stale statistics or fields that failed. Index " +
                     "sizes are for the whole database, so this is for the platform owner only.")]
        [ServiceOperation("ArchiveKeyStatisticsGet", OperationKind.Read, Idempotent = true)]
        public async Task<ArchiveKeyStatisticsDto> GetAsync(CancellationToken token = default)
        {
            using var op = OperationScope.Start("ArchiveKeyStatistics", "Get", userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            try
            {
                EnsurePermitted("ArchiveKeyStatistics.Get");

                var now = DateTime.UtcNow;

                var tables = await new GetArchiveKeyTableStatisticsQuery(dbContext).ExecuteAsync(token)
                    .ConfigureAwait(false);

                var indexes = await new GetArchiveKeyIndexStatisticsQuery(dbContext).ExecuteAsync(token)
                    .ConfigureAwait(false);

                var estimates = await new GetArchiveKeyKeyEstimateQuery(dbContext).ExecuteAsync(token)
                    .ConfigureAwait(false);

                var fields = await new GetArchiveKeyReindexListQuery(dbContext)
                    .ExecuteAsync(new GetArchiveKeyReindexListQueryFilter { Take = 5000 }, token)
                    .ConfigureAwait(false);

                var keyTable = tables.FirstOrDefault(f => f.TableName == ArchiveKeyTableName);
                var archiveTable = tables.FirstOrDefault(f => f.TableName == "Archive");

                var statistics = new ArchiveKeyStatisticsDto
                {
                    ReadDate = now,
                    ArchiveKeyTable = keyTable is null ? null : ArchiveKeyStatisticsMapper.ToDto(keyTable),
                    ArchiveTable = archiveTable is null ? null : ArchiveKeyStatisticsMapper.ToDto(archiveTable),
                    KeysPerArchivedTransaction = keyTable is not null && archiveTable is { EstimatedRows: > 0 }
                        ? Math.Round(keyTable.EstimatedRows / archiveTable.EstimatedRows, 2)
                        : 0,
                    Indexes = [.. indexes.Select(ArchiveKeyStatisticsMapper.ToDto)],
                    KeyEstimates =
                    [
                        .. estimates.Take(MaxKeyEstimates).Select(ArchiveKeyStatisticsMapper.ToDto)
                    ],
                    Fields = [.. fields.Select(ArchiveKeyStatisticsMapper.ToDto)],
                    Findings = Findings(tables, indexes, fields, now)
                };

                op.Rows(statistics.Indexes.Count);

                return statistics;
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"ArchiveKeyStatistics.Get: unexpected failure user={userName}", ex);
                throw;
            }
        }

        internal static bool AwaitsRebuild(GetArchiveKeyIndexStatisticsQueryDto index,
            IReadOnlyList<GetArchiveKeyIndexStatisticsQueryDto> indexes)
        {
            if (!index.IsValid || !string.IsNullOrWhiteSpace(index.Predicate))
            {
                return false;
            }

            var name = index.IndexName.EndsWith(LiveRowsIndexSuffix, StringComparison.Ordinal)
                ? index.IndexName[..^LiveRowsIndexSuffix.Length]
                : index.IndexName;

            return partialIndexNames.Contains(name)
                   && !indexes.Any(a => a.IndexName == name + LiveRowsIndexSuffix && a.IsValid
                       && !string.IsNullOrWhiteSpace(a.Predicate));
        }

        internal List<ArchiveKeyStatisticsFindingDto> Findings(
            IReadOnlyList<GetArchiveKeyTableStatisticsQueryDto> tables,
            IReadOnlyList<GetArchiveKeyIndexStatisticsQueryDto> indexes,
            IReadOnlyList<GetArchiveKeyReindexListQueryDto> fields, DateTime now)
        {
            List<ArchiveKeyStatisticsFindingDto> findings =
            [
                .. indexes.Where(w => !w.IsValid).Select(index => Finding(
                    ArchiveKeyFindingCodes.IndexInvalid, ArchiveKeyFindingSeverity.ActionRequired, index.IndexName,
                    ArchiveKeyStatisticsResources.FindingIndexInvalid,
                    ArchiveKeyStatisticsResources.FindingIndexInvalidMeaning,
                    ArchiveKeyStatisticsResources.FindingIndexInvalidAction, index.IndexName))
            ];

            if (!indexes.Any(a => a is { IndexName: UniqueIndexName, IsValid: true }))
            {
                findings.Add(Finding(ArchiveKeyFindingCodes.UniqueIndexAbsent, ArchiveKeyFindingSeverity.ActionRequired,
                    UniqueIndexName, ArchiveKeyStatisticsResources.FindingUniqueIndexAbsent,
                    ArchiveKeyStatisticsResources.FindingUniqueIndexAbsentMeaning,
                    ArchiveKeyStatisticsResources.FindingUniqueIndexAbsentAction));
            }

            findings.AddRange(indexes.Where(w => AwaitsRebuild(w, indexes)).Select(index => Finding(
                ArchiveKeyFindingCodes.PartialPredicateMissing, ArchiveKeyFindingSeverity.Advisory, index.IndexName,
                ArchiveKeyStatisticsResources.FindingPartialPredicateMissing,
                ArchiveKeyStatisticsResources.FindingPartialPredicateMissingMeaning,
                ArchiveKeyStatisticsResources.FindingPartialPredicateMissingAction, index.IndexName)));

            findings.AddRange(indexes.Where(w => w.IndexName == LegacyRequestIndexName).Select(index => Finding(
                ArchiveKeyFindingCodes.LegacyRequestIndexPresent, ArchiveKeyFindingSeverity.Advisory, index.IndexName,
                ArchiveKeyStatisticsResources.FindingLegacyRequestIndexPresent,
                ArchiveKeyStatisticsResources.FindingLegacyRequestIndexPresentMeaning,
                ArchiveKeyStatisticsResources.FindingLegacyRequestIndexPresentAction, index.IndexName)));

            findings.AddRange(indexes
                .Where(w => w is
                    { IsValid: true, IsUnique: false, IndexScans: 0, IndexName: not LegacyRequestIndexName })
                .Select(index => NeverScannedFinding(index, indexes)));

            foreach (var table in tables)
            {
                var hasRows = table.LiveTuples > 0 || table.EstimatedRows > 0;

                var stale = hasRows && (table.LastAnalyseDate is null
                                        || ((now - table.LastAnalyseDate.Value).TotalDays > StaleStatisticsDays
                                            && table.ModificationsSinceAnalyse > Math.Max(
                                                ModificationsSinceAnalyseMinimum,
                                                table.LiveTuples * ModificationsSinceAnalyseRatioLimit)));

                if (stale)
                {
                    findings.Add(Finding(ArchiveKeyFindingCodes.StatisticsStale, ArchiveKeyFindingSeverity.Advisory,
                        table.TableName, ArchiveKeyStatisticsResources.FindingStatisticsStale,
                        ArchiveKeyStatisticsResources.FindingStatisticsStaleMeaning,
                        ArchiveKeyStatisticsResources.FindingStatisticsStaleAction, table.TableName));
                }

                var tuples = table.LiveTuples + table.DeadTuples;

                if (table.DeadTuples > DeadTupleMinimum && tuples > 0
                                                        && table.DeadTuples / (double)tuples > DeadTupleRatioLimit)
                {
                    findings.Add(Finding(ArchiveKeyFindingCodes.DeadTuplesHigh, ArchiveKeyFindingSeverity.Advisory,
                        table.TableName, ArchiveKeyStatisticsResources.FindingDeadTuplesHigh,
                        ArchiveKeyStatisticsResources.FindingDeadTuplesHighMeaning,
                        ArchiveKeyStatisticsResources.FindingDeadTuplesHighAction, table.TableName));
                }
            }

            var failed = fields.Count(c => c.Row.StatusId == (short)ArchiveKeyReindexStatus.Failed);

            if (failed > 0)
            {
                findings.Add(Finding(ArchiveKeyFindingCodes.FieldsFailed, ArchiveKeyFindingSeverity.ActionRequired,
                    string.Empty, ArchiveKeyStatisticsResources.FindingFieldsFailed,
                    ArchiveKeyStatisticsResources.FindingFieldsFailedMeaning,
                    ArchiveKeyStatisticsResources.FindingFieldsFailedAction, failed));
            }

            var waitingSince = now.AddMinutes(-AwaitingSynchronisationMinutes);

            var waiting = fields.Count(c => c.Row.StatusId == (short)ArchiveKeyReindexStatus.AwaitingSynchronisation
                                            && c.Row.RequestedDate < waitingSince);

            if (waiting > 0)
            {
                findings.Add(Finding(ArchiveKeyFindingCodes.FieldsAwaitingSynchronisation,
                    ArchiveKeyFindingSeverity.Advisory,
                    string.Empty, ArchiveKeyStatisticsResources.FindingFieldsAwaiting,
                    ArchiveKeyStatisticsResources.FindingFieldsAwaitingMeaning,
                    ArchiveKeyStatisticsResources.FindingFieldsAwaitingAction, waiting,
                    AwaitingSynchronisationMinutes));
            }

            return [.. findings.OrderByDescending(o => o.SeverityId)];
        }

        internal static ArchiveKeyUnscannedIndexKind ClassifyUnscanned(GetArchiveKeyIndexStatisticsQueryDto index,
            IReadOnlyList<GetArchiveKeyIndexStatisticsQueryDto> indexes)
        {
            if (string.IsNullOrWhiteSpace(index.Predicate) && partialIndexNames.Contains(index.IndexName)
                                                           && indexes.Any(a =>
                                                               a.IndexName == index.IndexName + LiveRowsIndexSuffix
                                                               && a.IsValid
                                                               && !string.IsNullOrWhiteSpace(a.Predicate)))
            {
                return ArchiveKeyUnscannedIndexKind.Superseded;
            }

            var name = index.IndexName.EndsWith(LiveRowsIndexSuffix, StringComparison.Ordinal)
                ? index.IndexName[..^LiveRowsIndexSuffix.Length]
                : index.IndexName;

            return partialIndexNames.Contains(name) || name == ForeignKeyIndexName
                ? ArchiveKeyUnscannedIndexKind.Kept
                : ArchiveKeyUnscannedIndexKind.Unknown;
        }

        private ArchiveKeyStatisticsFindingDto NeverScannedFinding(GetArchiveKeyIndexStatisticsQueryDto index,
            IReadOnlyList<GetArchiveKeyIndexStatisticsQueryDto> indexes)
        {
            var (severity, meaning, action) = ClassifyUnscanned(index, indexes) switch
            {
                ArchiveKeyUnscannedIndexKind.Superseded => (ArchiveKeyFindingSeverity.Information,
                    ArchiveKeyStatisticsResources.FindingIndexSupersededMeaning,
                    ArchiveKeyStatisticsResources.FindingIndexSupersededAction),
                ArchiveKeyUnscannedIndexKind.Kept => (ArchiveKeyFindingSeverity.Information,
                    ArchiveKeyStatisticsResources.FindingIndexKeptMeaning,
                    ArchiveKeyStatisticsResources.FindingIndexKeptAction),
                _ => (ArchiveKeyFindingSeverity.Advisory,
                    ArchiveKeyStatisticsResources.FindingIndexUnknownMeaning,
                    ArchiveKeyStatisticsResources.FindingIndexUnknownAction)
            };

            return Finding(ArchiveKeyFindingCodes.IndexNeverScanned, severity, index.IndexName,
                ArchiveKeyStatisticsResources.FindingIndexNeverScanned, meaning, action, index.IndexName,
                index.IndexName + LiveRowsIndexSuffix);
        }

        private ArchiveKeyStatisticsFindingDto Finding(string code, ArchiveKeyFindingSeverity severity, string subject,
            string message, string meaning, string action, params object[] arguments)
        {
            return new ArchiveKeyStatisticsFindingDto
            {
                Code = code,
                Subject = subject,
                SeverityId = (int)severity,
                Message = string.Format(strings[message], arguments),
                Meaning = string.Format(strings[meaning], arguments),
                Action = string.Format(strings[action], arguments)
            };
        }

        private void EnsurePermitted(string op)
        {
            if (permissionValidation.Landlord)
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"{op}: permission denied (landlord only) user={userName}");
            }

            throw new ForbiddenException(strings[ArchiveKeyStatisticsResources.PermissionDenied], permissions);
        }
    }
}