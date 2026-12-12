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
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Threading;
using Jube.Dto.Options;
using Newtonsoft.Json.Linq;
using System.Threading.Tasks;
using Jube.Engine.EntityAnalysisModelInvoke.Models;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Jube.Engine.EntityAnalysisModelInvoke.Replay;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models;
using Jube.Engine.InlineScriptEvents;
using Jube.TaskCancellation.TaskHelper.Models;
using log4net;
using Jube.Cache.Resp.Models;

namespace Jube.Engine.EntityAnalysisModelInvoke.Context
{
    using EntityAnalysisModel = EntityAnalysisModel;

    public class Context
    {
        internal InlineScriptHookIndex hookIndex;
        internal Dictionary<(string Key, string KeyValue), LastLocation> activationWatcherPreviousLocations;
        public readonly List<Task<TimedTaskResult>> PendingReadTasks = [];
        public readonly List<Task<TimedTaskResult>> PendingWriteTasks = [];
        public long LastLogEntryElapsedMicroseconds;
        public long? StartBytesUsed { get; init; }
        public EntityAnalysisModel EntityAnalysisModel { get; init; }

        public ModelSnapshot Snapshot
        {
            get => field ?? EntityAnalysisModel?.Snapshot;
            init;
        }

        public IReadOnlyDictionary<int, EntityAnalysisModel> AvailableEntityAnalysisModels { get; init; }
        public IReadOnlyDictionary<int, ModelSnapshot> AvailableSnapshots { get; init; }
        public EntityAnalysisModelInstanceEntryPayload EntityAnalysisModelInstanceEntryPayload { get; init; }
        public ReplayOptIn ReplayOptIns { get; init; }
        public ReplayEffects Effects => ReplayEffects.Of(EntityAnalysisModelInstanceEntryPayload, ReplayOptIns);
        public Stopwatch Stopwatch { get; init; }
        public TimeProvider TimeProvider { get; init; } = TimeProvider.System;
        public ILog Log { get; init; }
        public Random Random { get; init; }
        public DynamicEnvironment.DynamicEnvironment Environment { get; init; }
        public bool Async { get; set; }
        public bool FromAsyncInvokeQueue { get; set; }
        public bool ImplicitAsyncTimedOut { get; set; }
        public string RequestHash { get; set; }
        public string IdempotencyKeyHash { get; set; }
        public bool IdempotencyClaimed { get; set; }
        public List<ActivationClaim> ActivationClaims { get; } = [];
        public bool Admitted { get; set; }
        public byte[] ImplicitAsyncTimeoutResponseJson { get; set; }
        public byte[] ImplicitAsyncTimeoutResponseBody { get; set; }
        public long LastResponseTimeElapsedMicroseconds { get; set; }
        public long? LastResponseTimeAllocatedBytes { get; set; }
        public bool LogSampled { get; set; } = true;
        public JObject ResponseJObject { get; set; }
        public byte[] ScriptedResponseBody { get; private set; }
        public string ScriptedResponseContentType { get; private set; }

        public ConcurrentDictionary<string, object> Bag
        {
            get
            {
                if (field != null)
                {
                    return field;
                }

                Interlocked.CompareExchange(ref field, new ConcurrentDictionary<string, object>(), null);

                return field;
            }
        }

        public PayloadFormat ResponseFormat => EntityAnalysisModel?.Flags.PayloadFormat ?? PayloadFormat.Json;

        public void SetResponse(string body, string contentType)
        {
            SetResponse(body == null ? null : Encoding.UTF8.GetBytes(body), contentType);
        }

        public void SetResponse(byte[] body, string contentType)
        {
            ScriptedResponseBody = body;
            ScriptedResponseContentType = contentType;
        }
    }
}