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
using Jube.Data.Repository.Models;
using Jube.Dto.Repository.Preservation;
using Jube.Preservation;
using Jube.Preservation.Diff;
using Jube.Preservation.Exceptions;
using Jube.Preservation.Models;
using Jube.Resources;
using Jube.Service.Process;
using log4net;
using Microsoft.Extensions.Localization;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SnapshotRow = Jube.Data.Poco.PreservationSnapshot;
using UserRow = Jube.Data.Poco.UserRegistry;
using NotFoundException = Jube.Service.Exceptions.Repository.PreservationSnapshot.NotFoundException;
using Jube.Data.Query.GetCarriedPermissionsByTenantRegistryIdQuery;
using Jube.Data.Query.GetPreservationInFlightInstancesQuery;
using Jube.Data.Query.GetPreservationLargeOptionSizesQuery;
using Jube.Data.Query.GetPreservationSummarySectionsQuery;

namespace Jube.Service.Repository.Preservation
{
    using Library = Jube.Preservation.Preservation;

    internal sealed class PreservationComparer(
        DbContext dbContext,
        string userName,
        int tenantRegistryId,
        IStringLocalizer strings,
        ILog log,
        PreservationLimits limits)
    {
        private const int OrphanNamesShown = 50;

        private static readonly string[] summarySectionKeys =
        [
            "models", "visualisations", "roles", "lists", "dictionaries", "exhaustive", "advancedAnalytics",
            "approvals", "processes", "graphs"
        ];

        private static readonly ExportOptions everything = new()
        {
            Exhaustive = true,
            Lists = true,
            Dictionaries = true,
            Visualisations = true,
            Roles = true,
            AdvancedAnalytics = true,
            ExhaustiveTrainingDetail = true,
            ExhaustiveDatasetRows = true,
            DatasetUploadContent = true
        };

        private static readonly ExportOptions summarised = new()
        {
            Exhaustive = true,
            Lists = true,
            Dictionaries = true,
            Visualisations = true,
            Roles = true,
            AdvancedAnalytics = true,
            ExhaustiveTrainingDetail = false,
            ExhaustiveDatasetRows = false,
            DatasetUploadContent = false
        };

        internal async Task<PreservationSummaryDto> SummaryAsync(CancellationToken token)
        {
            using var budget = CancellationTokenSource.CreateLinkedTokenSource(token);
            budget.CancelAfter(limits.SummaryBudget);

            var measured = await WithinBudgetAsync(
                async spent => (await new GetPreservationSummarySectionsQuery(dbContext, tenantRegistryId)
                        .ExecuteAsync(spent).ConfigureAwait(false))
                    .ToDictionary(t => t.Section, StringComparer.Ordinal),
                new Dictionary<string, GetPreservationSummarySectionsQueryDto>(StringComparer.Ordinal), budget,
                token).ConfigureAwait(false);

            var sections = summarySectionKeys.Select(key => MeasuredSection(key, measured)).ToList();
            var totalBytes = sections.Sum(t => t.Bytes);

            var sizes = await WithinBudgetAsync(
                spent => new GetPreservationLargeOptionSizesQuery(dbContext, tenantRegistryId)
                    .ExecuteAsync(spent),
                new GetPreservationLargeOptionSizesQueryDto(), budget, token).ConfigureAwait(false);

            sections.Add(new PreservationSummarySectionDto
            {
                Key = "exhaustiveTrainingDetail",
                Count = (int)Math.Min(sizes.TrainingDataRows + sizes.PredictedActualRows, int.MaxValue),
                Rows = (int)Math.Min(sizes.PredictedActualVariableValueRows, int.MaxValue),
                Bytes = Library.EstimateTrainingDetailBytes(sizes)
            });

            sections.Add(new PreservationSummarySectionDto
            {
                Key = "exhaustiveDatasetRows",
                Count = (int)Math.Min(sizes.DatasetCount, int.MaxValue),
                Rows = (int)Math.Min(sizes.DatasetRows, int.MaxValue),
                Bytes = sizes.DatasetBytes
            });

            sections.Add(new PreservationSummarySectionDto
            {
                Key = "datasetUploadContent",
                Count = (int)Math.Min(sizes.UploadContentFiles, int.MaxValue),
                Rows = 0,
                Bytes = sizes.UploadContentBytes
            });

            var inFlight = await WithinBudgetAsync(
                spent => new GetPreservationInFlightInstancesQuery(dbContext, tenantRegistryId)
                    .ExecuteAsync(spent),
                [], budget, token).ConfigureAwait(false);

            return new PreservationSummaryDto
            {
                Sections = sections,
                TotalBytes = totalBytes,
                MaximumExportBytes = limits.MaximumExportBytes,
                Warnings = PreservationInFlightWarning.ForExport(strings, InFlightInstances.From(inFlight))
            };
        }

        private static async Task<T> WithinBudgetAsync<T>(Func<CancellationToken, Task<T>> read, T unmeasured,
            CancellationTokenSource budget, CancellationToken token)
        {
            try
            {
                return await read(budget.Token).ConfigureAwait(false);
            }
            catch (Exception) when (budget.IsCancellationRequested && !token.IsCancellationRequested)
            {
                return unmeasured;
            }
        }

        private static PreservationSummarySectionDto MeasuredSection(string key,
            Dictionary<string, GetPreservationSummarySectionsQueryDto> measured)
        {
            measured.TryGetValue(key, out var row);

            return new PreservationSummarySectionDto
            {
                Key = key,
                Count = key == "advancedAnalytics" ? 1 : (int)Math.Min(row?.Count ?? 0, int.MaxValue),
                Rows = (int)Math.Min(row?.Rows ?? 0, int.MaxValue),
                Bytes = row?.Bytes ?? 0
            };
        }

        internal async Task<PreservationDiffDto> CompareSnapshotsAsync(int? leftId, int? rightId,
            CancellationToken token)
        {
            if (leftId is null && rightId is null)
            {
                throw new ArgumentException(strings[PreservationResources.DiffNeedsSnapshot]);
            }

            if (leftId is not null && leftId == rightId)
            {
                throw new ArgumentException(strings[PreservationResources.DiffSameSnapshot]);
            }

            var left = leftId is null ? null : await SnapshotAsync(leftId.Value, token).ConfigureAwait(false);
            var right = rightId is null ? null : await SnapshotAsync(rightId.Value, token).ConfigureAwait(false);

            var leaveOutLargeSections = (left is null || right is null)
                                        && await LiveIsTooLargeToCompareAsync(token).ConfigureAwait(false);

            var leftPayload = left is null
                ? await LiveAsync(leaveOutLargeSections ? summarised : everything, token).ConfigureAwait(false)
                : Comparable(PreservationDiffer.PayloadOf(left.Json), leaveOutLargeSections);

            var rightPayload = right is null
                ? await LiveAsync(leaveOutLargeSections ? summarised : everything, token).ConfigureAwait(false)
                : Comparable(PreservationDiffer.PayloadOf(right.Json), leaveOutLargeSections);

            var kind = left is not null && right is not null
                ? PreservationDiffKind.TwoSnapshots
                : PreservationDiffKind.SnapshotAgainstLive;

            return await RecordAsync(kind, Side(left), Side(right), PreservationDiffer.Compare(leftPayload,
                rightPayload), leaveOutLargeSections, token).ConfigureAwait(false);
        }

        internal async Task<PreservationImportPreviewDto> PreviewSnapshotAsync(int id, CancellationToken token)
        {
            var snapshot = await SnapshotAsync(id, token).ConfigureAwait(false);
            var wrapper = JObject.Parse(snapshot.Json);

            var leaveOutLargeSections = await LiveIsTooLargeToCompareAsync(token).ConfigureAwait(false);

            var preview = await PreviewAsync(PreservationDiffKind.SnapshotRestorePreview, Side(snapshot),
                Comparable(wrapper["Payload"] as JObject ?? [], leaveOutLargeSections), (int?)wrapper["Version"] ?? 0,
                Guid.TryParse((string?)wrapper["Guid"], out var guid) ? guid : Guid.Empty, snapshot.Id,
                leaveOutLargeSections, token).ConfigureAwait(false);

            Describe(preview, (wrapper["Options"] as JObject)?.ToObject<PackageOptions>());

            return preview;
        }

        internal async Task<PreservationImportPreviewDto> PreviewPackageAsync(byte[] bytes, string? password,
            byte[]? keyMaterial, bool skipInvalidProcessDefinitions,
            Func<IReadOnlyList<ReadOnlyMemory<byte>>, CancellationToken, Task> inspectFiles, CancellationToken token)
        {
            var library = new Library(dbContext, userName, ProcessGuardProvider.Current);
            var package = Library.ReadPackage(bytes,
                new ImportOptions
                {
                    Password = password,
                    KeyMaterial = keyMaterial,
                    MaximumDecompressedBytes = limits.MaximumDecompressedBytes,
                    LegacySalt = limits.LegacyPackageSalt,
                    LegacyFixedInitialisationVectorEnabled = limits.LegacyFixedInitialisationVectorEnabled
                }, keyMaterial is not null, out var unpackedBytes);

            await inspectFiles(PackageFiles.Of(package), token).ConfigureAwait(false);

            var leaveOutLargeSections = OverSnapshotCap(unpackedBytes)
                                        || await LiveIsTooLargeToCompareAsync(token).ConfigureAwait(false);

            if (leaveOutLargeSections && package.Payload is not null)
            {
                PayloadLightener.Lighten(package.Payload);
            }

            var payload = package.Payload is null
                ? []
                : JObject.Parse(Library.PayloadJson(package.Payload));

            var preview = await PreviewAsync(PreservationDiffKind.PackageImportPreview,
                new PreservationDiffSideDto { Label = package.Guid.ToString() }, payload, package.Version,
                package.Guid, null, leaveOutLargeSections, token).ConfigureAwait(false);

            Describe(preview, package.Options);

            if (package.Payload is null)
            {
                return preview;
            }

            try
            {
                foreach (var skipped in library.InspectProcess(package.Payload, tenantRegistryId,
                             skipInvalidProcessDefinitions))
                {
                    preview.Warnings.Add(Warning("ProcessDefinitionSkipped",
                        PreservationResources.WarningProcessDefinitionSkipped, skipped.DefinitionKey,
                        string.Join(", ", skipped.Codes)));
                }
            }
            catch (ProcessDefinitionRefusedException ex)
            {
                preview.Blockers.Add(Warning("ProcessDefinitionRefused",
                    ex.FindingCodes.Contains("DelimiterNotAllowed")
                        ? PreservationResources.BlockerProcessDefinitionEarlierForm
                        : PreservationResources.BlockerProcessDefinitionRefused, ex.DefinitionKey,
                    string.Join(", ", ex.FindingCodes)));
            }

            return preview;
        }

        private static void Describe(PreservationImportPreviewDto preview, PackageOptions? options)
        {
            preview.OptionsRecorded = options is not null;
            preview.Options = options is null ? [] : [.. options.Keys()];
        }

        private async Task<PreservationImportPreviewDto> PreviewAsync(PreservationDiffKind kind,
            PreservationDiffSideDto incoming, JObject payload, int version, Guid guid, int? snapshotId,
            bool leaveOutLargeSections, CancellationToken token)
        {
            var live = await LiveAsync(leaveOutLargeSections ? summarised : everything, token).ConfigureAwait(false);
            var diff = PreservationDiffer.Compare(live, payload);

            var recorded = await RecordAsync(kind, LiveSide(), incoming, diff, leaveOutLargeSections, token,
                snapshotId).ConfigureAwait(false);

            var preview = new PreservationImportPreviewDto
            {
                Diff = recorded,
                PackageVersion = version,
                PackageGuid = guid
            };

            preview.Warnings.AddRange(PreservationInFlightWarning.ForImport(strings, InFlightInstances.From(payload)));

            if (leaveOutLargeSections)
            {
                preview.Warnings.Add(Warning("LargeSectionsNotCompared",
                    PreservationResources.LargeSectionsNotCompared));
            }

            await AddAdviceAsync(preview, live, payload, token).ConfigureAwait(false);

            return preview;
        }

        private async Task AddAdviceAsync(PreservationImportPreviewDto preview, JObject live, JObject payload,
            CancellationToken token)
        {
            const int currentVersion = 2;

            if (preview.PackageVersion < currentVersion)
            {
                preview.Warnings.Add(Warning("OlderFormat", PreservationResources.WarningOlderFormat,
                    preview.PackageVersion, currentVersion));
            }

            if (payload["EntityApproval"] is null)
            {
                preview.Warnings.Add(Warning("NoApprovalHistory", PreservationResources.WarningNoApprovalHistory));
            }

            var summary = PreservationSummariser.Summarise(payload);

            var sensitive = Rows("lists") + Rows("dictionaries") + Rows("exhaustive");

            if (sensitive > 0)
            {
                preview.Warnings.Add(Warning("ProductionData", PreservationResources.WarningProductionData,
                    Rows("lists"), Rows("dictionaries"), Rows("exhaustive")));
            }

            var incomingRoles = (payload["RoleRegistry"] as JArray)?
                .Select(r => Guid.TryParse((string?)r["Guid"], out var g) ? g : Guid.Empty)
                .Where(g => g != Guid.Empty).ToHashSet() ?? [];

            var liveRoles = (live["RoleRegistry"] as JArray)?.Count ?? 0;

            if (incomingRoles.Count == 0 && liveRoles > 0)
            {
                preview.Warnings.Add(Warning("NoRoles", PreservationResources.WarningNoRoles, liveRoles));
            }

            var users = await TenantUsersAsync(token).ConfigureAwait(false);

            var missingRunAs = RunAsUsersMissing(payload, users);

            if (missingRunAs.Versions > 0)
            {
                preview.Warnings.Add(Warning("RunAsUserMissing", PreservationResources.WarningRunAsUserMissing,
                    missingRunAs.Versions, string.Join(", ", missingRunAs.Names)));
            }

            var survivingRoles = await RolesOfOtherTenantsAsync(token).ConfigureAwait(false);
            survivingRoles.UnionWith(incomingRoles);

            var orphaned = users.Where(u => !survivingRoles.Contains(u.RoleRegistryGuid)).ToList();

            preview.OrphanedUsers = new PreservationOrphanedUsersDto
            {
                Count = orphaned.Count,
                Names = [.. orphaned.Select(u => u.Name).Order(StringComparer.Ordinal).Take(OrphanNamesShown)],
                ImporterStaysActive = orphaned.Any(u => u.Name == userName)
            };

            if (await ImportWouldExceedCallerPrivilegeAsync(payload, token).ConfigureAwait(false))
            {
                preview.Blockers.Add(Warning("Privilege", PreservationResources.BlockerPrivilege));
            }

            return;

            int Rows(string key) => summary.First(s => s.Key == key).Rows;
        }

        private static (int Versions, List<string> Names) RunAsUsersMissing(JObject payload, List<UserRow> users)
        {
            var known = users.Select(s => s.Name).ToHashSet(StringComparer.Ordinal);

            var missing = (payload["Process"]?["ProcessDefinitionVersion"] as JArray ?? [])
                .Where(w => (int?)w["StatusId"] == (int)ProcessDefinitionVersionStatus.Approved)
                .Select(s => (string?)s["RunAsUser"])
                .Where(w => !string.IsNullOrEmpty(w) && !known.Contains(w))
                .Select(s => s!)
                .ToList();

            return (missing.Count, [
                .. missing.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)
                    .Take(OrphanNamesShown)
            ]);
        }

        private async Task<bool> ImportWouldExceedCallerPrivilegeAsync(JObject payload, CancellationToken token)
        {
            var caller = await new global::Jube.Data.Security.PermissionValidation()
                .GetPermissionsAsync(dbContext, userName, log).ConfigureAwait(false);

            if (caller.Landlord)
            {
                return false;
            }

            var held = caller.Permissions.ToHashSet();

            var imported = (payload["RoleRegistry"] as JArray ?? [])
                .SelectMany(r => r["RoleRegistryPermission"] as JArray ?? [])
                .Select(g => (int?)g["PermissionSpecificationId"])
                .Where(id => id.HasValue)
                .Select(id => id.GetValueOrDefault());

            var replaced = await new GetCarriedPermissionsByTenantRegistryIdQuery(
                dbContext, tenantRegistryId).ExecuteAsync(token).ConfigureAwait(false);

            return imported.Concat(replaced).Any(id => !held.Contains(id));
        }

        private async Task<HashSet<Guid>> RolesOfOtherTenantsAsync(CancellationToken token)
        {
            var existing = await new RoleRegistryRepository(dbContext, tenantRegistryId)
                .GetAllTenantsAsync(token).ConfigureAwait(false);

            return [.. existing.Where(r => r.TenantRegistryId != tenantRegistryId).Select(r => r.Guid)];
        }

        private async Task<List<UserRow>> TenantUsersAsync(CancellationToken token)
        {
            var names = await UserInTenantRepository.ListUserByTenantRegistryIdAsync(dbContext, tenantRegistryId, token)
                .ConfigureAwait(false);

            return await new UserRegistryRepository(dbContext).GetByNamesAsync(names, token).ConfigureAwait(false);
        }

        private bool OverSnapshotCap(long bytes)
        {
            return limits.MaximumSnapshotBytes > 0 && bytes > limits.MaximumSnapshotBytes;
        }

        private async Task<bool> LiveIsTooLargeToCompareAsync(CancellationToken token)
        {
            if (limits.MaximumSnapshotBytes <= 0)
            {
                return false;
            }

            var sizes = await new GetPreservationLargeOptionSizesQuery(dbContext, tenantRegistryId)
                .ExecuteAsync(token).ConfigureAwait(false);

            return OverSnapshotCap(Library.EstimateTrainingDetailBytes(sizes) + sizes.UploadContentBytes
                                                                              + sizes.DatasetBytes);
        }

        private static JObject Comparable(JObject payload, bool leaveOutLargeSections)
        {
            if (leaveOutLargeSections)
            {
                PayloadLightener.Lighten(payload);
            }

            return payload;
        }

        private PreservationImportWarningDto Warning(string code, string resource, params object[] arguments)
        {
            return new PreservationImportWarningDto
            {
                Code = code,
                Message = string.Format(System.Globalization.CultureInfo.CurrentUICulture, strings[resource].Value,
                    arguments)
            };
        }

        private async Task<JObject> LiveAsync(ExportOptions options, CancellationToken token)
        {
            var library = new Library(dbContext, userName);
            var payload = await library.LivePayloadAsync(options, token).ConfigureAwait(false);

            return JObject.Parse(Library.PayloadJson(payload));
        }

        private async Task<SnapshotRow> SnapshotAsync(int id, CancellationToken token)
        {
            var snapshot = await new PreservationSnapshotRepository(dbContext, userName).GetByIdAsync(id, token)
                .ConfigureAwait(false);

            if (snapshot is null || string.IsNullOrEmpty(snapshot.Json))
            {
                throw new NotFoundException("The snapshot was not found.");
            }

            return snapshot;
        }

        private static PreservationDiffSideDto Side(SnapshotRow? snapshot)
        {
            return snapshot is null
                ? LiveSide()
                : new PreservationDiffSideDto
                {
                    SnapshotId = snapshot.Id,
                    Label = string.IsNullOrWhiteSpace(snapshot.Name) ? "#" + snapshot.Id : snapshot.Name,
                    CreatedDate = snapshot.CreatedDate
                };
        }

        private static PreservationDiffSideDto LiveSide()
        {
            return new PreservationDiffSideDto { Label = "Live" };
        }

        private async Task<PreservationDiffDto> RecordAsync(PreservationDiffKind kind, PreservationDiffSideDto left,
            PreservationDiffSideDto right, DiffResult result, bool largeSectionsNotCompared, CancellationToken token,
            int? restoreSnapshotId = null)
        {
            var dto = new PreservationDiffDto
            {
                DiffKindId = kind,
                LargeSectionsNotCompared = largeSectionsNotCompared,
                Left = left,
                Right = right,
                Identical = result.Identical,
                Added = result.Added,
                Removed = result.Removed,
                Changed = result.Changed,
                Unchanged = result.Unchanged,
                ReferencesIgnored = result.ReferencesIgnored,
                Truncated = result.Truncated,
                Sections =
                [
                    .. result.Sections.Select(s => new PreservationDiffSectionDto
                    {
                        Name = s.Name, Added = s.Added, Removed = s.Removed, Changed = s.Changed,
                        Unchanged = s.Unchanged
                    })
                ],
                Entries =
                [
                    .. result.Entries.Select(e => new PreservationDiffEntryDto
                    {
                        Section = e.Section,
                        Path = [.. e.Path],
                        KindId = (PreservationDiffEntryKind)(byte)e.Kind,
                        NestedCount = e.NestedCount,
                        Changes =
                        [
                            .. e.Changes.Select(c => new PreservationDiffChangeDto
                            {
                                Property = c.Property, Before = c.Before, After = c.After
                            })
                        ]
                    })
                ]
            };

            var repository = new PreservationDiffRepository(dbContext, userName);

            var row = await repository.InsertAsync(new PreservationDiff
            {
                Guid = Guid.NewGuid(),
                DiffKindId = (byte)kind,
                LeftSnapshotId = left.SnapshotId,
                RightSnapshotId = right.SnapshotId ?? restoreSnapshotId,
                RightLabel = right.SnapshotId is null && restoreSnapshotId is null ? right.Label : null,
                AddedCount = result.Added,
                RemovedCount = result.Removed,
                ChangedCount = result.Changed,
                Json = JsonConvert.SerializeObject(dto, Formatting.Indented),
                CompletedDate = DateTime.UtcNow
            }, token).ConfigureAwait(false);

            dto.Id = row.Id;

            if (log.IsDebugEnabled)
            {
                log.Debug($"Preservation.Diff: id={row.Id} kind={kind} user={userName}");
            }

            return dto;
        }
    }
}