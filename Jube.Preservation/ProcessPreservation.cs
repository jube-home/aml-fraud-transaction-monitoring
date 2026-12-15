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

using System.Text;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Preservation.Exceptions;
using Jube.Preservation.Models;
using Jube.Process.Abstractions.Interfaces;
using Jube.Process.Abstractions.Models;
using Newtonsoft.Json;

namespace Jube.Preservation
{
    internal sealed class ProcessPreservation(DbContext dbContext, int tenantRegistryId, string userName)
    {
        private const int MaximumMessageLength = 300;
        private const int MaximumKeyLength = 64;
        private const int MaximumNameLength = 100;
        private const int MaximumCalendarDays = 28;
        private const int MaximumHolidays = 500;
        private const int MaximumHolidayNameLength = 200;
        private const int MinutesInDay = 1440;
        private const string UnspecifiedFindingCode = "Refused";
        private const string KeyMismatchCode = "DefinitionKeyMismatch";
        private const string HashMismatchCode = "ContentHashMismatch";

        private static readonly byte[] inspectedStatuses =
        [
            (byte)ProcessDefinitionVersionStatus.Draft,
            (byte)ProcessDefinitionVersionStatus.PendingApproval,
            (byte)ProcessDefinitionVersionStatus.Approved
        ];

        public async Task<ProcessPayload> ExportAsync(CancellationToken token)
        {
            var definitions = await new ProcessDefinitionRepository(dbContext, tenantRegistryId, userName)
                .ListAsync(token).ConfigureAwait(false);

            var versions = await new ProcessDefinitionVersionRepository(dbContext, userName)
                .ListByDefinitionIdsAsync([.. definitions.Select(s => s.Id)], token).ConfigureAwait(false);

            var offers = await new ProcessOfferRepository(dbContext, tenantRegistryId, userName)
                .ListAsync(token).ConfigureAwait(false);

            var bindings = await new ProcessBindingRepository(dbContext, tenantRegistryId, userName)
                .ListAsync(token).ConfigureAwait(false);

            var hooks = await new ProcessHookRepository(dbContext, tenantRegistryId, userName)
                .ListAsync(token).ConfigureAwait(false);

            var calendar = await new WorkingCalendarRepository(dbContext, tenantRegistryId, userName)
                .GetAsync(token).ConfigureAwait(false);

            List<WorkingCalendar> calendars = calendar is null ? [] : [calendar.Calendar];
            var days = calendar?.Days.ToList() ?? [];
            var holidays = calendar?.Holidays.ToList() ?? [];

            foreach (var definition in definitions)
            {
                definition.TenantRegistryId = 0;
                definition.ImportId = null;
            }

            foreach (var version in versions)
            {
                version.ImportId = null;
            }

            foreach (var offer in offers)
            {
                offer.TenantRegistryId = 0;
                offer.ImportId = null;
            }

            foreach (var binding in bindings)
            {
                binding.TenantRegistryId = 0;
                binding.ImportId = null;
            }

            foreach (var hook in hooks)
            {
                hook.TenantRegistryId = 0;
                hook.ImportId = null;
            }

            foreach (var row in calendars)
            {
                row.TenantRegistryId = 0;
                row.ImportId = null;
            }

            foreach (var day in days)
            {
                day.ImportId = null;
            }

            foreach (var holiday in holidays)
            {
                holiday.ImportId = null;
            }

            DateTimeKinds.MarkUtc(definitions);
            DateTimeKinds.MarkUtc(versions);
            DateTimeKinds.MarkUtc(offers);
            DateTimeKinds.MarkUtc(bindings);
            DateTimeKinds.MarkUtc(hooks);
            DateTimeKinds.MarkUtc(calendars);

            return new ProcessPayload
            {
                ProcessDefinition = definitions,
                ProcessDefinitionVersion = versions,
                ProcessOffer = offers,
                ProcessBinding = bindings,
                ProcessHook = hooks,
                WorkingCalendar = calendars,
                WorkingCalendarDay = days,
                WorkingCalendarHoliday = holidays
            };
        }

        public static ProcessImportPlan Prepare(ProcessPayload payload, int importTenantRegistryId,
            IProcessDefinitionGuard? processGuard, bool skipInvalidDefinitions = false)
        {
            var definitions = payload.ProcessDefinition?.ToList() ?? [];
            var versions = payload.ProcessDefinitionVersion?.ToList() ?? [];
            var guarded = new Dictionary<int, GuardedDefinition>();
            var skipped = new List<SkippedProcessDefinition>();
            var skippedKeys = new HashSet<string>(StringComparer.Ordinal);

            var duplicateDefinitions = definitions.GroupBy(g => (g.KindId, g.DefinitionKey)).Any(a => a.Count() > 1);

            if (duplicateDefinitions || definitions.Select(s => s.Id).Distinct().Count() != definitions.Count)
            {
                throw Invalid("A process definition appears more than once in the package.");
            }

            if (versions.Select(s => s.Id).Distinct().Count() != versions.Count)
            {
                throw Invalid("A process definition version appears more than once in the package.");
            }

            foreach (var definition in definitions)
            {
                if (definition.KindId is not ((byte)ProcessDefinitionKind.Bpmn or (byte)ProcessDefinitionKind.Dmn)
                    || string.IsNullOrWhiteSpace(definition.DefinitionKey)
                    || definition.DefinitionKey.Length > MaximumKeyLength
                    || string.IsNullOrWhiteSpace(definition.Name) || definition.Name.Length > MaximumNameLength)
                {
                    throw Invalid("A process definition in the package is not valid.");
                }

                var own = versions.Where(w => w.ProcessDefinitionId == definition.Id).ToList();

                if (own.Select(s => s.VersionNumber).Distinct().Count() != own.Count
                    || own.Any(a => a.VersionNumber < 1)
                    || own.Count(c => c.StatusId == (byte)ProcessDefinitionVersionStatus.Approved) > 1)
                {
                    throw Invalid(
                        $"The versions of process definition {definition.DefinitionKey} in the package are not valid.");
                }

                foreach (var version in own.Where(version =>
                             !Enum.IsDefined((ProcessDefinitionVersionStatus)version.StatusId)
                             || string.IsNullOrEmpty(version.Content) || string.IsNullOrEmpty(version.ContentHash)))
                {
                    throw Invalid(
                        $"Version {version.VersionNumber} of process definition {definition.DefinitionKey} " +
                        "in the package is not valid.");
                }

                var accepted = new Dictionary<int, GuardedDefinition>();
                SkippedProcessDefinition? refusal = null;

                foreach (var version in own.Where(w => inspectedStatuses.Contains(w.StatusId)))
                {
                    if (processGuard is null)
                    {
                        throw Invalid("The process definition guard is not available, so the package cannot be " +
                                      "checked.");
                    }

                    var result = processGuard.Inspect(new ProcessDefinitionSubmission(importTenantRegistryId,
                        (ProcessDefinitionKind)definition.KindId, definition.Name,
                        Encoding.UTF8.GetBytes(version.Content)));

                    if (!result.IsAccepted || result.Definition is null)
                    {
                        var codes = result.Findings.Where(w => !w.IsWarning).Select(s => s.Code).Distinct().ToList();

                        refusal = new SkippedProcessDefinition(Printable(definition.DefinitionKey),
                            version.VersionNumber,
                            codes.Count == 0 ? [UnspecifiedFindingCode] : codes);

                        break;
                    }

                    if (!string.Equals(result.Definition.DefinitionKey, definition.DefinitionKey,
                            StringComparison.Ordinal))
                    {
                        refusal = new SkippedProcessDefinition(Printable(definition.DefinitionKey),
                            version.VersionNumber,
                            [KeyMismatchCode]);

                        break;
                    }

                    if (!string.Equals(result.Definition.ContentHash, version.ContentHash, StringComparison.Ordinal))
                    {
                        refusal = new SkippedProcessDefinition(Printable(definition.DefinitionKey),
                            version.VersionNumber,
                            [HashMismatchCode]);

                        break;
                    }

                    accepted[version.Id] = result.Definition;
                }

                if (refusal is null)
                {
                    foreach (var (id, inspected) in accepted)
                    {
                        guarded[id] = inspected;
                    }

                    continue;
                }

                if (!skipInvalidDefinitions)
                {
                    throw new ProcessDefinitionRefusedException(refusal.DefinitionKey, refusal.VersionNumber,
                        refusal.Codes);
                }

                skipped.Add(refusal);
                skippedKeys.Add(definition.DefinitionKey);
            }

            if (versions.Any(a => definitions.All(d => d.Id != a.ProcessDefinitionId)))
            {
                throw Invalid("A process definition version in the package has no process definition.");
            }

            ValidateCalendar(payload);

            return new ProcessImportPlan(guarded, processGuard?.Version ?? 0, skipped, skippedKeys);
        }

        public async Task ClearAsync(int importId, CancellationToken token)
        {
            await new ProcessHookRepository(dbContext, tenantRegistryId, userName).DeleteAllAsync(importId, token)
                .ConfigureAwait(false);

            await new ProcessBindingRepository(dbContext, tenantRegistryId, userName).DeleteAllAsync(importId, token)
                .ConfigureAwait(false);

            await new ProcessOfferRepository(dbContext, tenantRegistryId, userName).DeleteAllAsync(importId, token)
                .ConfigureAwait(false);

            await new WorkingCalendarRepository(dbContext, tenantRegistryId, userName)
                .DeleteAllAsync(importId, token).ConfigureAwait(false);

            await ClearDefinitionsAsync(importId, token).ConfigureAwait(false);
        }

        public async Task ImportAsync(ProcessPayload payload, ProcessImportPlan plan,
            ProcessImportReferences references, int importId, CancellationToken token)
        {
            await ImportDefinitionsAsync(payload, plan, plan.SkippedKeys, importId, token).ConfigureAwait(false);

            await InsertBindingsOffersAndHooksAsync(payload, references, plan.SkippedKeys, importId, token)
                .ConfigureAwait(false);

            await InsertCalendarAsync(payload, importId, token).ConfigureAwait(false);
        }

        private async Task ClearDefinitionsAsync(int importId, CancellationToken token)
        {
            var definitionRepository = new ProcessDefinitionRepository(dbContext, tenantRegistryId, userName);
            var versionRepository = new ProcessDefinitionVersionRepository(dbContext, userName);

            var localDefinitions = await definitionRepository.ListAsync(token).ConfigureAwait(false);
            var localVersions = await versionRepository
                .ListByDefinitionIdsAsync([.. localDefinitions.Select(s => s.Id)], token).ConfigureAwait(false);

            var localVersionIds = localVersions.Select(s => s.Id).ToList();

            var versionsInUse = (await new ProcessInstanceRepository(dbContext, tenantRegistryId)
                    .ListDefinitionVersionIdByDefinitionVersionIdsAsync(localVersionIds, token).ConfigureAwait(false))
                .ToHashSet();

            foreach (var local in localDefinitions)
            {
                var versions = localVersions.Where(w => w.ProcessDefinitionId == local.Id).ToList();

                foreach (var gone in versions.Where(w => !versionsInUse.Contains(w.Id)))
                {
                    await versionRepository.DeleteAsync(gone.Id, importId, token).ConfigureAwait(false);
                }

                if (versions.All(a => !versionsInUse.Contains(a.Id)))
                {
                    await definitionRepository.DeleteAsync(local.Id, importId, token).ConfigureAwait(false);
                }
                else
                {
                    await versionRepository.MarkApprovedVersionsAsync(local.Id, 0,
                        ProcessDefinitionVersionStatus.Retired, token).ConfigureAwait(false);
                }
            }
        }

        private async Task ImportDefinitionsAsync(ProcessPayload payload, ProcessImportPlan plan,
            IReadOnlySet<string> skippedKeys, int importId, CancellationToken token)
        {
            var definitionRepository = new ProcessDefinitionRepository(dbContext, tenantRegistryId, userName);
            var versionRepository = new ProcessDefinitionVersionRepository(dbContext, userName);

            var localDefinitions = await definitionRepository.ListAsync(token).ConfigureAwait(false);
            var localVersions = await versionRepository
                .ListByDefinitionIdsAsync([.. localDefinitions.Select(s => s.Id)], token).ConfigureAwait(false);

            var incomingDefinitions = payload.ProcessDefinition?.ToList() ?? [];
            var incomingVersions = payload.ProcessDefinitionVersion?.ToList() ?? [];

            foreach (var incoming in incomingDefinitions.Where(w => !skippedKeys.Contains(w.DefinitionKey))
                         .OrderBy(o => o.KindId).ThenBy(o => o.DefinitionKey, StringComparer.Ordinal))
            {
                var local = localDefinitions.FirstOrDefault(f =>
                    f.KindId == incoming.KindId && f.DefinitionKey == incoming.DefinitionKey);

                int definitionId;

                if (local is null)
                {
                    definitionId = (await definitionRepository.InsertAsync(new ProcessDefinition
                    {
                        DefinitionKey = incoming.DefinitionKey,
                        KindId = incoming.KindId,
                        Name = incoming.Name,
                        ImportId = importId,
                        ProcessTypeId = incoming.ProcessTypeId,
                        DefaultTemplateGuid = incoming.DefaultTemplateGuid
                    }, token).ConfigureAwait(false)).Id;
                }
                else
                {
                    definitionId = local.Id;

                    if (!string.Equals(local.Name, incoming.Name, StringComparison.Ordinal))
                    {
                        await definitionRepository.UpdateNameAsync(local.Id, incoming.Name, token)
                            .ConfigureAwait(false);
                    }

                    if (local.ProcessTypeId is null && incoming.ProcessTypeId is { } processTypeId)
                    {
                        await definitionRepository.UpdateProcessTypeIdWhereNullAsync(local.Id, processTypeId, token)
                            .ConfigureAwait(false);
                    }
                }

                var existing = localVersions.Where(w => w.ProcessDefinitionId == definitionId).ToList();
                var own = incomingVersions.Where(w => w.ProcessDefinitionId == incoming.Id)
                    .OrderBy(o => o.VersionNumber).ToList();

                var matches = new Dictionary<int, ProcessDefinitionVersion>();

                foreach (var version in own)
                {
                    var match = existing.FirstOrDefault(f => !matches.ContainsValue(f)
                                                             && f.ContentHash == version.ContentHash);

                    if (match is not null)
                    {
                        matches[version.Id] = match;
                    }
                }

                var usedNumbers = existing.Select(s => s.VersionNumber).ToHashSet();
                var approvedId = 0;

                foreach (var version in own)
                {
                    plan.GuardedByVersionId.TryGetValue(version.Id, out var guarded);

                    if (matches.TryGetValue(version.Id, out var match))
                    {
                        var wasApproved = match.StatusId == (byte)ProcessDefinitionVersionStatus.Approved;

                        CopyLifecycle(version, match, guarded, plan.GuardVersion);

                        if (match.StatusId == (byte)ProcessDefinitionVersionStatus.Approved && !wasApproved)
                        {
                            ClearDeployment(match);
                        }

                        await versionRepository.UpdateAsync(match, token).ConfigureAwait(false);

                        if (match.StatusId == (byte)ProcessDefinitionVersionStatus.Approved)
                        {
                            approvedId = match.Id;
                        }

                        continue;
                    }

                    var number = usedNumbers.Contains(version.VersionNumber)
                        ? usedNumbers.Max() + 1
                        : version.VersionNumber;

                    usedNumbers.Add(number);

                    var inserted = new ProcessDefinitionVersion
                    {
                        ProcessDefinitionId = definitionId,
                        VersionNumber = number,
                        Content = version.Content,
                        ContentHash = version.ContentHash,
                        HistoryTimeToLiveDays = version.HistoryTimeToLiveDays,
                        TopicsJson = version.TopicsJson,
                        CalledKeysJson = version.CalledKeysJson,
                        DecisionKeysJson = version.DecisionKeysJson,
                        GuardVersion = version.GuardVersion,
                        ImportId = importId
                    };

                    CopyLifecycle(version, inserted, guarded, plan.GuardVersion);
                    ClearDeployment(inserted);

                    inserted = await versionRepository.InsertAsync(inserted, token).ConfigureAwait(false);

                    if (inserted.StatusId == (byte)ProcessDefinitionVersionStatus.Approved)
                    {
                        approvedId = inserted.Id;
                    }
                }

                if (approvedId > 0)
                {
                    await versionRepository.MarkApprovedVersionsAsync(definitionId, approvedId,
                        ProcessDefinitionVersionStatus.Superseded, token).ConfigureAwait(false);
                }
                else
                {
                    await versionRepository.MarkApprovedVersionsAsync(definitionId, 0,
                        ProcessDefinitionVersionStatus.Retired, token).ConfigureAwait(false);
                }
            }
        }

        private static void CopyLifecycle(ProcessDefinitionVersion from, ProcessDefinitionVersion to,
            GuardedDefinition? guarded, int guardVersion)
        {
            to.StatusId = from.StatusId;
            to.RunAsUser = from.RunAsUser;
            to.RequiredPermissionsJson = from.RequiredPermissionsJson;
            to.SubmittedUser = from.SubmittedUser;
            to.SubmittedDate = from.SubmittedDate;
            to.DecidedUser = from.DecidedUser;
            to.DecidedDate = from.DecidedDate;
            to.DecisionReason = from.DecisionReason;
            to.RetiredDate = from.RetiredDate;

            if (guarded is null)
            {
                return;
            }

            to.GuardVersion = guardVersion;
            to.HistoryTimeToLiveDays = guarded.HistoryTimeToLiveDays;
            to.TopicsJson = JsonConvert.SerializeObject(guarded.Topics);
            to.CalledKeysJson = JsonConvert.SerializeObject(guarded.CalledDefinitionKeys);
            to.DecisionKeysJson = JsonConvert.SerializeObject(guarded.DecisionKeys);
        }

        private static void ClearDeployment(ProcessDefinitionVersion version)
        {
            version.DeploymentId = null;
            version.EngineDefinitionId = null;
            version.DeployedDate = null;
        }

        private async Task InsertBindingsOffersAndHooksAsync(ProcessPayload payload,
            ProcessImportReferences references, IReadOnlySet<string> skippedKeys, int importId,
            CancellationToken token)
        {
            var bindingRepository = new ProcessBindingRepository(dbContext, tenantRegistryId, userName);
            var hookRepository = new ProcessHookRepository(dbContext, tenantRegistryId, userName);
            var offerRepository = new ProcessOfferRepository(dbContext, tenantRegistryId, userName);
            var bindingIdMap = new Dictionary<int, int>();

            foreach (var offer in (payload.ProcessOffer ?? []).Where(w => !skippedKeys.Contains(w.DefinitionKey)))
            {
                if (offer.EntityKindId is not (ProcessOfferRepository.StatusKind or ProcessOfferRepository.WorkflowKind)
                    || references.Resolve(offer.EntityKindId, offer.EntityGuid) is not { } entityGuid)
                {
                    continue;
                }

                await offerRepository.InsertAsync(new ProcessOffer
                {
                    Guid = Guid.NewGuid(),
                    EntityKindId = offer.EntityKindId,
                    EntityGuid = entityGuid,
                    DefinitionKey = offer.DefinitionKey,
                    SortOrder = offer.SortOrder,
                    ImportId = importId
                }, token).ConfigureAwait(false);
            }

            foreach (var binding in (payload.ProcessBinding ?? []).Where(w => !skippedKeys.Contains(w.DefinitionKey)))
            {
                if (!Enum.IsDefined((ProcessBindingEntityKind)binding.EntityKindId)
                    || references.Resolve(binding.EntityKindId, binding.EntityGuid) is not { } entityGuid)
                {
                    continue;
                }

                var oldId = binding.Id;
                binding.EntityGuid = entityGuid;
                binding.UpdatedDate = null;
                binding.UpdatedUser = null;
                binding.ImportId = importId;

                bindingIdMap[oldId] = (await bindingRepository.InsertAsync(binding, token).ConfigureAwait(false)).Id;
            }

            foreach (var hook in (payload.ProcessHook ?? []).Where(w => !skippedKeys.Contains(w.DefinitionKey)))
            {
                if (hook.BindingId is { } oldBindingId)
                {
                    if (!bindingIdMap.TryGetValue(oldBindingId, out var newBindingId))
                    {
                        continue;
                    }

                    hook.BindingId = newBindingId;
                }

                if (hook.ScopeId is { } oldScopeId)
                {
                    if (references.ResolveCaseWorkflowId(oldScopeId) is not { } newScopeId)
                    {
                        continue;
                    }

                    hook.ScopeId = newScopeId;
                }

                hook.UpdatedDate = null;
                hook.UpdatedUser = null;
                hook.ImportId = importId;

                await hookRepository.InsertAsync(hook, token).ConfigureAwait(false);
            }
        }

        private async Task InsertCalendarAsync(ProcessPayload payload, int importId, CancellationToken token)
        {
            var calendar = payload.WorkingCalendar?.FirstOrDefault();

            if (calendar is null)
            {
                return;
            }

            var oldId = calendar.Id;

            var calendarRepository = new WorkingCalendarRepository(dbContext, tenantRegistryId, userName);

            var newId = (await calendarRepository.InsertAsync(new WorkingCalendar
            {
                Guid = Guid.NewGuid(),
                TimeZoneId = calendar.TimeZoneId,
                ImportId = importId
            }, token).ConfigureAwait(false)).Id;

            foreach (var day in (payload.WorkingCalendarDay ?? []).Where(w => w.WorkingCalendarId == oldId))
            {
                await new WorkingCalendarDayRepository(dbContext, userName).InsertAsync(new WorkingCalendarDay
                {
                    WorkingCalendarId = newId,
                    DayOfWeekId = day.DayOfWeekId,
                    StartMinute = day.StartMinute,
                    EndMinute = day.EndMinute,
                    ImportId = importId
                }, token).ConfigureAwait(false);
            }

            foreach (var holiday in (payload.WorkingCalendarHoliday ?? []).Where(w => w.WorkingCalendarId == oldId))
            {
                await new WorkingCalendarHolidayRepository(dbContext, userName).InsertAsync(new WorkingCalendarHoliday
                {
                    WorkingCalendarId = newId,
                    HolidayDate = holiday.HolidayDate.Date,
                    Name = holiday.Name,
                    ImportId = importId
                }, token).ConfigureAwait(false);
            }
        }

        private static void ValidateCalendar(ProcessPayload payload)
        {
            var calendars = payload.WorkingCalendar?.ToList() ?? [];
            var days = payload.WorkingCalendarDay?.ToList() ?? [];
            var holidays = payload.WorkingCalendarHoliday?.ToList() ?? [];

            if (calendars.Count == 0)
            {
                return;
            }

            if (calendars.Count > 1 || days.Count > MaximumCalendarDays || holidays.Count > MaximumHolidays)
            {
                throw Invalid("The working calendar in the package is not valid.");
            }

            try
            {
                TimeZoneInfo.FindSystemTimeZoneById(calendars[0].TimeZoneId);
            }
            catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException or ArgumentException)
            {
                throw Invalid("The working calendar in the package names a time zone this server does not know.");
            }

            if (days.Any(a => a.DayOfWeekId is < 0 or > 6 || a.StartMinute < 0 || a.StartMinute >= MinutesInDay
                              || a.EndMinute <= a.StartMinute || a.EndMinute > MinutesInDay)
                || holidays.Any(a => string.IsNullOrWhiteSpace(a.Name) || a.Name.Length > MaximumHolidayNameLength)
                || holidays.Select(s => s.HolidayDate.Date).Distinct().Count() != holidays.Count)
            {
                throw Invalid("The working calendar in the package is not valid.");
            }
        }

        private static string Printable(string value)
        {
            return new string([.. value.Select(c => char.IsControl(c) ? ' ' : c)]);
        }

        private static InvalidProcessPreservationException Invalid(string message)
        {
            var printable = Printable(message);

            return new InvalidProcessPreservationException(printable.Length > MaximumMessageLength
                ? printable[..MaximumMessageLength]
                : printable);
        }
    }
}