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
using System.Threading;
using Jube.Dictionary;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload.TasksPerformance;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models.EntityAnalysisModelInlineScript;
using Jube.HttpAdaptationProtocol;
using Jube.Test.Engine.EntityAnalysisModelInvoke.Models;
using Jube.Test.Infrastructure;
using Context = Jube.Engine.EntityAnalysisModelInvoke.Context.Context;
using EntityAnalysisModel = Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel;

namespace Jube.Test.Engine.InlineScriptEvents
{
    public static class InlineScriptEventTestHost
    {
        private const string Header = """
                                      using System;
                                      using System.Threading.Tasks;
                                      using Jube.Data.Repository.Models;
                                      using Jube.Dictionary;
                                      using Jube.Engine.Attributes.Events;
                                      using Jube.Engine.Attributes.Properties;
                                      using Jube.Engine.EntityAnalysisModelInvoke.Context;
                                      using Jube.Engine.EntityAnalysisModelInvoke.Models;
                                      using Jube.Engine.EntityAnalysisModelInvoke.Models.CaseManagement;
                                      using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
                                      using Jube.Engine.InlineScriptEvents;
                                      using Jube.Engine.Interfaces;

                                      """;

        private const string Execute = """

                                           public Task<bool> ExecuteAsync(Context context) { return Task.FromResult(false); }
                                       }
                                       """;

        private static int nextId;

        public static EntityAnalysisModelInlineScript Script(string className, string members)
        {
            var script = InlineScriptTestCompiler.CompileValid(Interlocked.Increment(ref nextId),
                Header + "public class " + className + " : IInlineScript\n{\n" + members + Execute);

            script.Name = className;

            if (script.HookErrors.Count > 0)
            {
                throw new InvalidOperationException(string.Join(" ", script.HookErrors));
            }

            return script;
        }

        public static Context NewContext(IReadOnlyDictionary<string, string>? settings = null,
            params EntityAnalysisModelInlineScript[] scripts)
        {
            var entityAnalysisModel = new EntityAnalysisModel();

            entityAnalysisModel.Snapshot.EntityAnalysisModelInlineScripts.AddRange(scripts);

            return new Context
            {
                EntityAnalysisModel = entityAnalysisModel,
                EntityAnalysisModelInstanceEntryPayload = new EntityAnalysisModelInstanceEntryPayload
                {
                    Payload = new DictionaryNoBoxing<string>(),
                    Activation = new PooledDictionary<string, EntityModelActivationRulePayload>(),
                    TtlCounter = new PooledDictionary<string, double>(),
                    Dictionary = new PooledDictionary<string, double>(),
                    Abstraction = new PooledDictionary<string, double>(),
                    AbstractionCalculation = new PooledDictionary<string, double>(),
                    Sanction = new PooledDictionary<string, double>(),
                    HttpAdaptation = new PooledDictionary<string, Adaptation>(),
                    ExhaustiveAdaptation = new PooledDictionary<string, double>(),
                    ArchiveKeys = [],
                    InvokeTaskPerformance = new InvokeTaskPerformance(),
                    EntityAnalysisModelInstanceEntryGuid = Guid.NewGuid()
                },
                Random = new FixedRandom(0.1),
                Environment = TestDynamicEnvironment.Create(settings),
                Stopwatch = Stopwatch.StartNew(),
                Log = TestLog.NoOp,
                LogSampled = true
            };
        }
    }
}
