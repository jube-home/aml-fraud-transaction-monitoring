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

using System.Globalization;
using Jube.Cache.Orchestrator.Exceptions;
using Jube.Cache.Orchestrator.Interfaces;
using Jube.Cache.Orchestrator.Models;
using Newtonsoft.Json;

namespace Jube.Cache.Orchestrator.Etcd
{
    public sealed class EtcdOrchestratorStore(IEtcdGateway gateway, string clusterName) : IRespOrchestratorStore
    {
        private const int StateSchema = 1;

        private static readonly JsonSerializerSettings serializerSettings = new()
        {
            DateTimeZoneHandling = DateTimeZoneHandling.Utc,
            ObjectCreationHandling = ObjectCreationHandling.Replace,
            Culture = CultureInfo.InvariantCulture
        };

        private readonly EtcdKeys keys = new(clusterName);

        public async Task<RespOrchestratorSnapshot> ReadAsync(CancellationToken token)
        {
            var range = await gateway.RangePrefixAsync(keys.Prefix, token).ConfigureAwait(false);

            RespLeaderRecord leader = null;
            RespOrchestratorState state = null;
            long stateModRevision = 0;
            var observers = new Dictionary<string, RespObserverReport>(StringComparer.Ordinal);
            var departed = new List<string>();

            foreach (var keyValue in range.KeyValues)
            {
                if (keyValue.Key == keys.Leader)
                {
                    leader = ToLeader(keyValue);
                }
                else if (keyValue.Key == keys.State)
                {
                    state = ToState(keyValue);
                    stateModRevision = keyValue.ModRevision;
                }
                else if (keyValue.Key.StartsWith(keys.ObserversPrefix, StringComparison.Ordinal))
                {
                    if (keyValue.LeaseId != 0)
                    {
                        observers[keyValue.Key[keys.ObserversPrefix.Length..]] = ToReport(keyValue);
                    }
                }
                else if (keyValue.Key.StartsWith(keys.DepartedPrefix, StringComparison.Ordinal))
                {
                    departed.Add(keyValue.Key[keys.DepartedPrefix.Length..]);
                }
            }

            return new RespOrchestratorSnapshot
            {
                Leader = leader,
                State = state,
                StateModRevision = stateModRevision,
                Observers = observers,
                Departed = departed,
                Revision = range.Revision
            };
        }

        public async Task<RespLeaderRecord> TryAcquireLeaderAsync(string instance, long leaseId, DateTime acquiredUtc,
            CancellationToken token)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(instance);
            ArgumentOutOfRangeException.ThrowIfZero(leaseId);

            var record = new RespLeaderRecord
            {
                Instance = instance,
                AcquiredUtc = acquiredUtc
            };

            var result = await gateway.TransactAsync(
                [new EtcdCompare(keys.Leader, EtcdCompareTarget.Create, 0)],
                [new EtcdOperation(EtcdOperationKind.Put, keys.Leader, Serialize(record), leaseId)],
                [new EtcdOperation(EtcdOperationKind.Range, keys.Leader)],
                token).ConfigureAwait(false);

            if (result.Succeeded)
            {
                return record with { Term = result.Revision, LeaseId = leaseId };
            }

            var holder = result.KeyValues.FirstOrDefault(keyValue => keyValue.Key == keys.Leader);

            return holder == null ? null : ToLeader(holder);
        }

        public async Task<long?> TryWriteStateAsync(long expectedModRevision, long? termOrNull,
            RespOrchestratorState state, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(state);

            if (expectedModRevision < 0 || termOrNull <= 0)
            {
                return null;
            }

            var compares = new List<EtcdCompare>
            {
                new(keys.State, EtcdCompareTarget.Mod, expectedModRevision)
            };

            if (termOrNull.HasValue)
            {
                compares.Add(new EtcdCompare(keys.Leader, EtcdCompareTarget.Create, termOrNull.Value));
            }

            var result = await gateway.TransactAsync(compares,
                [new EtcdOperation(EtcdOperationKind.Put, keys.State, Serialize(state))],
                [], token).ConfigureAwait(false);

            return result.Succeeded ? result.Revision : null;
        }

        public Task PublishObservationAsync(string instance, long leaseId, RespObserverReport report,
            CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(report);
            ArgumentOutOfRangeException.ThrowIfZero(leaseId);

            return gateway.TransactAsync([],
            [
                new EtcdOperation(EtcdOperationKind.Put, keys.Observer(instance), Serialize(report), leaseId),
                new EtcdOperation(EtcdOperationKind.Delete, keys.Departed(instance))
            ], [], token);
        }

        public Task MarkDepartedAsync(string instance, DateTime departedUtc, CancellationToken token)
        {
            return gateway.TransactAsync([],
            [
                new EtcdOperation(EtcdOperationKind.Put, keys.Departed(instance), Serialize(new { departedUtc }))
            ], [], token);
        }

        public Task ClearDepartedAsync(string instance, CancellationToken token)
        {
            return gateway.TransactAsync([new EtcdCompare(keys.Observer(instance), EtcdCompareTarget.Create, 0)],
                [new EtcdOperation(EtcdOperationKind.Delete, keys.Departed(instance))], [], token);
        }

        public async Task ReleaseAsync(string instance, long leaseId, long? term, CancellationToken token)
        {
            ArgumentOutOfRangeException.ThrowIfZero(leaseId);
            var observer = keys.Observer(instance);

            try
            {
                if (term > 0)
                {
                    await gateway.TransactAsync(
                        [new EtcdCompare(keys.Leader, EtcdCompareTarget.Create, term.Value)],
                        [new EtcdOperation(EtcdOperationKind.Delete, keys.Leader)],
                        [], token).ConfigureAwait(false);
                }

                await gateway.TransactAsync([], [new EtcdOperation(EtcdOperationKind.Delete, observer)], [], token)
                    .ConfigureAwait(false);
            }
            finally
            {
                await TryRevokeAsync(leaseId, token).ConfigureAwait(false);
            }
        }

        public IAsyncEnumerable<EtcdWatchEvent> WatchAsync(long startRevision, CancellationToken token)
        {
            return gateway.WatchPrefixAsync(keys.Prefix, startRevision, token);
        }

        private async Task TryRevokeAsync(long leaseId, CancellationToken token)
        {
            try
            {
                await gateway.RevokeLeaseAsync(leaseId, token).ConfigureAwait(false);
            }
            // codeql[cs/empty-catch-block]
            catch (EtcdUnavailableException)
            {
            }
        }

        private static RespLeaderRecord ToLeader(EtcdKeyValue keyValue)
        {
            var record = TryDeserialize<RespLeaderRecord>(keyValue.Value) ?? new RespLeaderRecord();

            return record with { Term = keyValue.CreateRevision, LeaseId = keyValue.LeaseId };
        }

        private static RespOrchestratorState ToState(EtcdKeyValue keyValue)
        {
            var state = TryDeserialize<RespOrchestratorState>(keyValue.Value);

            return state is { Schema: StateSchema }
                ? state with { Roster = state.Roster ?? new Dictionary<string, DateTime>() }
                : throw new EtcdUnavailableException("read of the orchestrator state");
        }

        private static RespObserverReport ToReport(EtcdKeyValue keyValue)
        {
            var report = TryDeserialize<RespObserverReport>(keyValue.Value);

            if (report == null || !keyValue.Value.Contains("\"primaryReachable\"", StringComparison.Ordinal))
            {
                return new RespObserverReport { PrimaryReachable = true };
            }

            return report with { ReachableEndpoints = report.ReachableEndpoints ?? [] };
        }

        private static string Serialize(object value)
        {
            return JsonConvert.SerializeObject(value, serializerSettings);
        }

        private static T TryDeserialize<T>(string value) where T : class
        {
            try
            {
                return JsonConvert.DeserializeObject<T>(value, serializerSettings);
            }
            catch (JsonException)
            {
                return null;
            }
        }
    }
}