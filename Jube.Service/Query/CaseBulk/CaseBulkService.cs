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

using Jube.Service.Agent.Models;
using System.ComponentModel;
using Jube.Service.Exceptions.Query.CaseBulk;
using Jube.Validations.Query.CaseBulk;
using FluentValidation.Results;
using Jube.Resources;
using Microsoft.Extensions.Localization;
using Jube.Dto.Options;
using Jube.Dto.Query.CaseBulk;
using Jube.Dto.Query.CaseSupervision;
using Jube.Service.Query.CaseSupervision;
using Jube.Service.Repository.Case;
using Jube.Data.Context;
using Jube.Service.Reactivity.Interfaces;
using log4net;
using CaseExceptions = Jube.Service.Exceptions.Repository.Case;
using EngineJsonSerializationHelper = Jube.Engine.Helpers.JsonSerializationHelper;
using SupervisionExceptions = Jube.Service.Exceptions.Query.CaseSupervision;

namespace Jube.Service.Query.CaseBulk
{
    public sealed class CaseBulkService(
        CaseService caseService,
        CaseSupervisionService supervisionService,
        ILog log,
        IStringLocalizerFactory stringLocalizerFactory)
    {
        public const int MaximumCases = CaseBulkLimits.MaximumCases;

        private static readonly int[] permissions =
            [.. CaseService.RequiredPermissions, .. CaseSupervisionService.RequiredPermissions];

        private readonly IStringLocalizer strings = stringLocalizerFactory.Create(typeof(CaseBulkResources));

        public static IReadOnlyList<int> RequiredPermissions => permissions;

        public static async Task<CaseBulkService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            EngineJsonSerializationHelper jsonSerializationHelper, CancellationToken token = default)
        {
            var caseService = await CaseService.CreateAsync(dbContext, userName, log, stringLocalizerFactory,
                serviceChangeBus, dynamicEnvironment, jsonSerializationHelper, token).ConfigureAwait(false);

            var supervisionService = await CaseSupervisionService.CreateAsync(dbContext, userName, log,
                stringLocalizerFactory, serviceChangeBus, token).ConfigureAwait(false);

            return new CaseBulkService(caseService, supervisionService, log, stringLocalizerFactory);
        }

        private static List<int> Distinct(List<int> ids)
        {
            return [.. ids.Where(i => i > 0).Distinct()];
        }

        private void EnsureValid(string op, ValidationResult results)
        {
            if (results.IsValid)
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"CaseBulk.{op}: validation failed " +
                         $"props=[{string.Join(",", results.Errors.Select(e => e.PropertyName).Distinct())}]");
            }

            throw new DtoValidationException(results);
        }

        private static CaseBulkResultDto Result(List<CaseBulkItemDto> items)
        {
            return new CaseBulkResultDto
            {
                Items = items,
                Done = items.Count(i => i.Done),
                Skipped = items.Count(i => !i.Done)
            };
        }

        private static CaseBulkItemDto Done(int caseId)
        {
            return new CaseBulkItemDto { CaseId = caseId, Done = true };
        }

        private static CaseBulkItemDto Skip(int caseId, CaseBulkSkipReason reason)
        {
            return new CaseBulkItemDto { CaseId = caseId, SkipReasonId = (byte)reason };
        }

        [Description("Closes up to 500 cases at once with one closing reason, and reports for each case " +
                     "whether it was closed or skipped (not found, already closed, still has open checklist " +
                     "items or steps, or not permitted). A repeat skips the cases already closed. Use " +
                     "CaseUpdate to close a single case with its own note.")]
        [ServiceOperation("CaseBulkClose", OperationKind.Write, Idempotent = true)]
        public async Task<CaseBulkResultDto> CloseAsync(
            [Description(
                "The bulk close request: the list of numeric case ids (1 to 500), the numeric CaseCloseReason, and an optional note recorded on every case.")]
            CaseBulkCloseDto? model,
            CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(model);

            EnsureValid("Close", await new CaseBulkCloseDtoValidator(strings).ValidateAsync(model, token)
                .ConfigureAwait(false));

            var ids = Distinct(model.CaseIds);

            var items = new List<CaseBulkItemDto>(ids.Count);

            foreach (var id in ids)
            {
                token.ThrowIfCancellationRequested();

                try
                {
                    var current = await caseService.GetByIdAsync(id, token).ConfigureAwait(false);

                    if (current == null)
                    {
                        items.Add(Skip(id, CaseBulkSkipReason.NotFound));

                        continue;
                    }

                    if (current.ClosedStatusId == 3)
                    {
                        items.Add(Skip(id, CaseBulkSkipReason.AlreadyClosed));

                        continue;
                    }

                    current.ClosedStatusId = 3;
                    current.ClosedReasonId = model.ClosedReasonId;
                    current.ClosedReasonNote = model.ClosedReasonNote;
                    current.Payload = null;

                    await caseService.UpdateAsync(current, token).ConfigureAwait(false);
                    items.Add(Done(id));
                }
                catch (CaseExceptions.ChecklistIncompleteException)
                {
                    items.Add(Skip(id, CaseBulkSkipReason.ChecklistIncomplete));
                }
                catch (CaseExceptions.ProcessBlocksActionException)
                {
                    items.Add(Skip(id, CaseBulkSkipReason.ProcessRunning));
                }
                catch (CaseExceptions.DecisionPendingException)
                {
                    items.Add(Skip(id, CaseBulkSkipReason.DecisionPending));
                }
                catch (CaseExceptions.DecisionGateUnavailableException)
                {
                    items.Add(Skip(id, CaseBulkSkipReason.DecisionUnavailable));
                }
                catch (CaseExceptions.ProcessStepGateUnavailableException)
                {
                    items.Add(Skip(id, CaseBulkSkipReason.DecisionUnavailable));
                }
                catch (CaseExceptions.ConflictException)
                {
                    items.Add(Skip(id, CaseBulkSkipReason.Conflict));
                }
                catch (CaseExceptions.NotFoundException)
                {
                    items.Add(Skip(id, CaseBulkSkipReason.NotFound));
                }
                catch (CaseExceptions.DtoValidationException)
                {
                    items.Add(Skip(id, CaseBulkSkipReason.Invalid));
                }
            }

            if (log.IsInfoEnabled)
            {
                log.Info($"CaseBulk.Close: requested={ids.Count} done={items.Count(i => i.Done)}");
            }

            return Result(items);
        }

        [Description("Locks up to 500 open cases to one analyst at once, and reports for each case whether it " +
                     "was reassigned or skipped (not found, conflict or invalid). A repeat reassigns nothing " +
                     "more. Use CaseSupervisionReassign for a single case.")]
        [ServiceOperation("CaseBulkReassign", OperationKind.Write, Idempotent = true)]
        public async Task<CaseBulkResultDto> ReassignAsync(
            [Description(
                "The bulk reassignment request: the list of numeric case ids and the user name of the analyst who takes them.")]
            CaseBulkReassignDto? model,
            CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(model);

            EnsureValid("Reassign", await new CaseBulkReassignDtoValidator(strings).ValidateAsync(model, token)
                .ConfigureAwait(false));

            var ids = Distinct(model.CaseIds);

            var items = new List<CaseBulkItemDto>(ids.Count);

            foreach (var id in ids)
            {
                token.ThrowIfCancellationRequested();

                try
                {
                    await supervisionService.ReassignAsync(
                        new CaseSupervisionReassignDto { CaseId = id, ToUser = model.ToUser },
                        token).ConfigureAwait(false);
                    items.Add(Done(id));
                }
                catch (SupervisionExceptions.ConflictException)
                {
                    items.Add(Skip(id, CaseBulkSkipReason.Conflict));
                }
                catch (SupervisionExceptions.NotFoundException)
                {
                    items.Add(Skip(id, CaseBulkSkipReason.NotFound));
                }
                catch (SupervisionExceptions.DtoValidationException)
                {
                    items.Add(Skip(id, CaseBulkSkipReason.Invalid));
                }
            }

            if (log.IsInfoEnabled)
            {
                log.Info($"CaseBulk.Reassign: requested={ids.Count} done={items.Count(i => i.Done)}");
            }

            return Result(items);
        }
    }
}