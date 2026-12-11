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
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using FluentAssertions;
using Xunit;

namespace Jube.Test.Convention
{
    [Trait("Category", "Unit")]
    public sealed class NoTransactionalConcurrentQueueTests
    {
        private static readonly string[] allowed =
        [
            "Jube.App.Code.CaseNarrativeRefreshQueue.channel",
            "Jube.App.Code.Sse.SseConnectionEntry.Channel",
            "Jube.App.Code.Waf.WafAttackCapture.queue",
            "Jube.Cache.Orchestrator.RespOrchestratorEventCapture.queue",
            "Jube.Cache.RespConnectionEventCapture.queue",
            "Jube.Cache.RespSentinelEventCapture.queue",
            "Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.ConcurrentQueues.ActivationWatcherCountJournal",
            "Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.ConcurrentQueues.BillingResponseElevationJournal",
            "Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.ConcurrentQueues.ResponseElevationEntries",
            "Jube.Engine.Observability.ArchiverWarningCapture.queue",
            "Jube.Engine.Observability.CaseCreationWarningCapture.queue",
            "Jube.Engine.Observability.ModelInvokeWarningCapture.queue"
        ];

        private static readonly Type[] queueTypes =
            [typeof(ConcurrentQueue<>), typeof(Channel<>), typeof(BlockingCollection<>)];

        [Fact]
        public void TransactionalWorkIsNeverHeldInAnInMemoryQueue()
        {
            var assemblies = new[]
            {
                typeof(Jube.Engine.Engine).Assembly, typeof(Jube.Service.Invoke.InvokeService).Assembly,
                typeof(Jube.App.Startup).Assembly, typeof(Jube.Cache.CacheService).Assembly
            };

            var found = assemblies.SelectMany(Types)
                .Where(type => !type.IsDefined(typeof(CompilerGeneratedAttribute), false))
                .SelectMany(type => type.GetFields(BindingFlags.Instance | BindingFlags.Static |
                                                   BindingFlags.Public | BindingFlags.NonPublic |
                                                   BindingFlags.DeclaredOnly)
                    .Where(field => HoldsQueue(field.FieldType))
                    .Select(field => $"{type.FullName}.{MemberName(field)}"))
                .ToList();

            found.Should().BeEquivalentTo(allowed,
                "a transactional queue must be a RespMessageQueue so that it survives the process");
        }

        private static IEnumerable<Type> Types(Assembly assembly)
        {
            return assembly.GetTypes();
        }

        private static string MemberName(FieldInfo field)
        {
            return field.Name.StartsWith('<') ? field.Name[1..field.Name.IndexOf('>')] : field.Name;
        }

        private static bool HoldsQueue(Type type)
        {
            if (type.IsArray)
            {
                return HoldsQueue(type.GetElementType()!);
            }

            for (var current = type; current != null; current = current.BaseType)
            {
                if (current.IsGenericType && queueTypes.Contains(current.GetGenericTypeDefinition()))
                {
                    return true;
                }
            }

            return type.IsGenericType && type.GetGenericArguments().Any(HoldsQueue);
        }
    }
}
