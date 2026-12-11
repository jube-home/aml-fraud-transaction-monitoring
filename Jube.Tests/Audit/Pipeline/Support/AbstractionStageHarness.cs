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

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using Jube.Cache;
using Jube.Dictionary;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload.TasksPerformance;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models;
using Jube.Test.Infrastructure;
using Context = Jube.Engine.EntityAnalysisModelInvoke.Context.Context;
using EntityAnalysisModel = Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel;

namespace Jube.Test.Audit.Pipeline.Support
{
    public sealed class AbstractionStageHarness
    {
        public const int AmountIndex = 5;
        public const string DateName = "TxnDateTime";
        public static readonly DateTime Now = new(2024, 6, 15, 12, 0, 0, DateTimeKind.Utc);

        private readonly List<EntityAnalysisModelAbstractionRule> rules = [];
        private readonly Dictionary<string, DistinctSearchKey> searchKeys = [];

        public AbstractionStageHarness(bool enableCache = true, params string[] keys)
        {
            Log = new TestLog();
            Cache = TestCacheService.Create(out var resp, Log);
            Resp = resp;
            Model = new EntityAnalysisModel
            {
                Instance = { TenantRegistryId = 7, Guid = Guid.NewGuid(), Id = 1 },
                Flags = { EnableCache = enableCache },
                Cache = { CacheTtlLimit = 1000 },
                References = { ReferenceDateName = DateName },
                Services = { CacheService = Cache, Log = Log }
            };

            foreach (var key in keys.Length == 0 ? ["AccountId"] : keys)
            {
                searchKeys[key] = new DistinctSearchKey
                {
                    SearchKey = key,
                    SearchKeyFetchLimit = 1000,
                    SearchKeyTtlInterval = "d",
                    SearchKeyTtlIntervalValue = 30
                };
            }
        }

        public TestLog Log { get; }
        public CacheService Cache { get; }
        public FakeHybridResilientRespDatabase Resp { get; }
        public EntityAnalysisModel Model { get; }

        public void AddRule(string name, int functionType, string searchKey = "AccountId", string interval = "d",
            int intervalValue = 1, string? functionKey = null, EntityAnalysisModelAbstractionRule.Match? match = null)
        {
            rules.Add(new EntityAnalysisModelAbstractionRule
            {
                Id = rules.Count + 1,
                Name = name,
                Search = true,
                SearchKey = searchKey,
                SearchFunctionKey = functionKey,
                AbstractionRuleAggregationFunctionType = functionType,
                AbstractionRuleAggregationFunctionIntervalType = interval,
                AbstractionHistoryIntervalType = interval,
                AbstractionHistoryIntervalValue = intervalValue,
                LogicHash = "hash-" + name,
                AbstractionRuleCompileDelegate = match ?? ((_, _, _, _, _, _) => true)
            });
        }

        public void CacheBackedKey(string key)
        {
            searchKeys[key].SearchKeyCache = true;
        }

        public async Task SeedAsync(string key, string value, double amount, DateTime date, bool storePayload = true)
        {
            var guid = Guid.NewGuid();

            if (storePayload)
            {
                var reduced = new DictionaryNoBoxing<int>();
                reduced.Add(-1, date);
                reduced.Add(AmountIndex, amount);

                await Cache.CachePayloadRepository.InsertAsync(Model.Instance.TenantRegistryId, Model.Instance.Guid,
                    reduced, date, guid);
            }

            await Cache.CachePayloadRepository.InsertPayloadJournalAndLedgerAsync(Model.Instance.TenantRegistryId,
                Model.Instance.Guid, key, value, date, guid);
        }

        public Context NewContext(Action<DictionaryNoBoxing<string>> fill, DateTime? referenceDate = null)
        {
            var snapshot = new ModelSnapshotBuilder(Model.Snapshot)
            {
                ModelAbstractionRules = rules,
                DistinctSearchKeys = new Dictionary<string, DistinctSearchKey>(searchKeys),
                ParseIndexCache = new Dictionary<int, string> { [AmountIndex] = "Amount" }
            }.Build();

            var payload = new DictionaryNoBoxing<string>();
            fill(payload);

            return new Context
            {
                EntityAnalysisModel = Model,
                Snapshot = snapshot,
                EntityAnalysisModelInstanceEntryPayload = new EntityAnalysisModelInstanceEntryPayload
                {
                    Payload = payload,
                    Abstraction = new PooledDictionary<string, double>(),
                    Dictionary = new PooledDictionary<string, double>(),
                    ArchiveKeys = [],
                    EntityAnalysisModelInstanceEntryGuid = Guid.NewGuid(),
                    ReferenceDate = referenceDate ?? Now,
                    InvokeTaskPerformance = new InvokeTaskPerformance()
                },
                Environment = TestDynamicEnvironment.Create(),
                Stopwatch = Stopwatch.StartNew(),
                Log = Log,
                LogSampled = true
            };
        }

        public Context NewAccountContext(string account, double amount, DateTime? date = null)
        {
            return NewContext(p =>
            {
                p.Add("AccountId", account);
                p.Add("Amount", amount);
                p.Add(DateName, date ?? Now);
            }, date);
        }
    }
}
