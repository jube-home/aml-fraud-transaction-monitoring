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
using System.Threading.Tasks;
using Jube.AskJooby.Control;
using Jube.AskJooby.Guidance;
using Jube.Data.Context;
using Jube.Service.AskJoobyConversation;
using Jube.Service.AskJoobyTurnControl;
using Jube.Service.Reactivity;
using Jube.Service.Reactivity.Interfaces;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Jube.Test.AskJooby.Scenario
{
    public sealed class TurnNode : IAsyncDisposable
    {
        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private readonly DatabaseFixture fx;
        private readonly List<DbContext> contexts = [];
        private readonly IDisposable signal;

        private TurnNode(DatabaseFixture fx, IServiceChangeBus bus, ScriptedModelClient client)
        {
            this.fx = fx;
            Bus = bus;
            Client = client;
            signal = AskJoobyTurnCommandSignal.Attach(bus, Registry);
        }

        public LiveTurnRegistry Registry { get; } = new();
        public AskJoobyTurnTracker Tracker { get; } = new();
        public AgentGuidanceExchange Exchange { get; } = new();
        public IServiceChangeBus Bus { get; }
        public ScriptedModelClient Client { get; }

        public static TurnNode Create(DatabaseFixture fx, ScriptedModelClient client, IServiceChangeBus? bus = null)
        {
            return new TurnNode(fx, bus ?? new NullServiceChangeBus(), client);
        }

        public Task<AskJoobyConversationService> ServiceAsync(string userName,
            IReadOnlyDictionary<string, string> environment)
        {
            var dbContext = fx.GetApplicationDbContext();
            contexts.Add(dbContext);

            return AskJoobyConversationService.CreateAsync(dbContext, userName, TestLog.NoOp, localizers, Bus,
                Client, null, connectionString: fx.ApplicationConnectionString,
                dynamicEnvironment: TestDynamicEnvironment.Create(environment), guidanceExchange: Exchange,
                turnTracker: Tracker, liveTurnRegistry: Registry);
        }

        public Task<AskJoobyTurnControlService> ControlAsync(string userName)
        {
            var dbContext = fx.GetApplicationDbContext();
            contexts.Add(dbContext);

            return AskJoobyTurnControlService.CreateAsync(dbContext, userName, TestLog.NoOp, localizers, Registry,
                Bus);
        }

        public async ValueTask DisposeAsync()
        {
            signal.Dispose();

            foreach (var context in contexts)
            {
                await context.DisposeAsync();
            }
        }
    }
}
