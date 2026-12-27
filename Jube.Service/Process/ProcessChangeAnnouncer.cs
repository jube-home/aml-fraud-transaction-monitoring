/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using Jube.Service.Process.Models;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Reactivity.Models;
using Jube.BackgroundJobs.PlatformHold;
using log4net;

namespace Jube.Service.Process
{
    public sealed class ProcessChangeAnnouncer(
        IServiceChangeBus bus,
        TimeSpan window,
        ILog? log = null,
        TimeSpan? settle = null)
    {
        public const string Actor = "process-engine";
        public const string TaskArea = "ProcessTask";
        public const string InstanceArea = "ProcessInstance";
        public const string SearchArea = "ProcessSearch";
        public const string DecisionArea = "CaseDecisionRequest";

        public static readonly TimeSpan DefaultWindow = TimeSpan.FromSeconds(1);
        public static readonly TimeSpan DefaultSettle = TimeSpan.FromSeconds(3);

        private static readonly ConditionalWeakTable<IServiceChangeBus, ProcessChangeAnnouncer> shared = new();

        private readonly ConcurrentDictionary<int, ProcessChangeAnnouncementState> settling = new();
        private readonly TimeSpan settleAfter = settle ?? DefaultSettle;
        private readonly ConcurrentDictionary<(int Tenant, string Area), ProcessChangeAnnouncementState> slots = new();

        public static ProcessChangeAnnouncer For(IServiceChangeBus bus)
        {
            return shared.GetValue(bus, b => new ProcessChangeAnnouncer(b, DefaultWindow));
        }

        public static int? CaseOf(string? businessKey)
        {
            return int.TryParse(businessKey, out var parsed) ? parsed : null;
        }

        public void AnnounceProcess(int tenantRegistryId, int? caseId)
        {
            Announce(tenantRegistryId, caseId, TaskArea, InstanceArea, SearchArea);
            Settle(tenantRegistryId, caseId);
        }

        public void AnnounceDecision(int tenantRegistryId, int? caseId)
        {
            Announce(tenantRegistryId, caseId, DecisionArea);
        }

        public void Announce(int tenantRegistryId, int? caseId, params string[] areas)
        {
            foreach (var area in areas)
            {
                var slot = slots.GetOrAdd((tenantRegistryId, area), _ => new ProcessChangeAnnouncementState());

                bool now;
                var wait = TimeSpan.Zero;

                lock (slot)
                {
                    var since = DateTime.UtcNow - slot.Last;

                    if (window <= TimeSpan.Zero || since >= window)
                    {
                        slot.Last = DateTime.UtcNow;
                        slot.Waiting = false;
                        now = true;
                    }
                    else
                    {
                        now = false;

                        if (slot.Waiting)
                        {
                            slot.CaseId = slot.CaseId == caseId ? slot.CaseId : null;

                            continue;
                        }

                        slot.Waiting = true;
                        slot.CaseId = caseId;
                        wait = window - since;
                    }
                }

                if (now)
                {
                    Publish(tenantRegistryId, area, caseId);
                }
                else
                {
                    _ = TrailAsync(tenantRegistryId, area, slot, wait);
                }
            }
        }

        private void Settle(int tenantRegistryId, int? caseId)
        {
            if (settleAfter <= TimeSpan.Zero || PlatformHoldGate.IsHeld())
            {
                return;
            }

            var slot = settling.GetOrAdd(tenantRegistryId, _ => new ProcessChangeAnnouncementState());

            lock (slot)
            {
                if (slot.Waiting)
                {
                    slot.CaseId = slot.CaseId == caseId ? slot.CaseId : null;

                    return;
                }

                slot.Waiting = true;
                slot.CaseId = caseId;
            }

            _ = SettleAsync(tenantRegistryId, slot);
        }

        private async Task SettleAsync(int tenantRegistryId, ProcessChangeAnnouncementState slot)
        {
            using var run = bus.BackgroundJobs.Register("ProcessChangeAnnouncerTrail", oneShot: true).Start();

            try
            {
                await Task.Delay(settleAfter, PlatformHoldShutdown.Stopping).ConfigureAwait(false);

                int? caseId;

                lock (slot)
                {
                    caseId = slot.CaseId;
                    slot.Waiting = false;
                }

                if (PlatformHoldGate.IsHeld())
                {
                    run.Skipped();

                    return;
                }

                Publish(tenantRegistryId, TaskArea, caseId);
                Publish(tenantRegistryId, InstanceArea, caseId);
                Publish(tenantRegistryId, SearchArea, caseId);
                run.Items(3);
            }
            catch (OperationCanceledException) when (PlatformHoldShutdown.Stopping.IsCancellationRequested)
            {
                run.Skipped();
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                run.Failed(ex);
                log?.Warn($"ProcessChange: a settled change announcement failed ({ex.GetType().Name}).");
            }
        }

        private async Task TrailAsync(int tenantRegistryId, string area, ProcessChangeAnnouncementState slot,
            TimeSpan wait)
        {
            using var run = bus.BackgroundJobs.Register("ProcessChangeAnnouncerTrail", oneShot: true).Start();

            try
            {
                await Task.Delay(wait, PlatformHoldShutdown.Stopping).ConfigureAwait(false);

                int? caseId;

                lock (slot)
                {
                    caseId = slot.CaseId;
                    slot.Waiting = false;
                    slot.Last = DateTime.UtcNow;
                }

                if (PlatformHoldGate.IsHeld())
                {
                    run.Skipped();

                    return;
                }

                Publish(tenantRegistryId, area, caseId);
                run.Items(1);
            }
            catch (OperationCanceledException) when (PlatformHoldShutdown.Stopping.IsCancellationRequested)
            {
                run.Skipped();
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                run.Failed(ex);
                log?.Warn($"{area}: a coalesced change announcement failed ({ex.GetType().Name}).");
            }
        }

        private void Publish(int tenantRegistryId, string area, int? caseId)
        {
            Observability.ObservedChangePublish.FireAndForget(bus, new ServiceChangeEvent(area, tenantRegistryId,
                ServiceChangeKind.Updated, caseId, null, Actor, DateTimeOffset.UtcNow, "-"), log, area);
        }
    }
}