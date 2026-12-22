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
using System.Threading;
using System.Threading.Tasks;
using Jube.AskJooby.Guidance.Interfaces;
using Jube.AskJooby.Routing.Interfaces;
using Jube.AskJooby.Tools.OpenCorporates.Interfaces;
using Jube.AskJooby.Tools.WebSearch.Interfaces;
using Jube.AskJooby.Tools.WebSearch.Models;
using Jube.AskJooby.Settings;
using Jube.AskJooby.Settings.Interfaces;
using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Service.Repository.AskJoobySetting;
using Jube.Service.AskJoobyConversation;
using Jube.Service.AskJoobyRagChunk.Interfaces;
using Jube.Service.Reactivity.Interfaces;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using log4net;

namespace Jube.App.Code.AskJooby
{
    public static class AskJoobyConversationServiceFactory
    {
        public static async Task<AskJoobyConversationService> CreateAsync(DbContext dbContext, string userName,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            IChatClient chatClient, IChatClient validationChatClient,
            IEmbeddingGenerator<string, Embedding<float>> embeddingGenerator,
            IServiceProvider serviceProvider, CancellationToken token, bool forceReadOnly = false,
            bool automated = false)
        {
            var resolved = await ResolveSettingsAsync(dbContext, userName, dynamicEnvironment, serviceProvider, token)
                .ConfigureAwait(false);

            var settings = automated ? resolved.ForAutomatedTurn() : resolved;

            var enableValidation = settings.Flag("AskJoobyEnableValidation");
            var enableReranking = settings.Flag("AskJoobyEnableReranking");
            var maxToolResultCharacters = settings.Int32("AskJoobyMaxToolResultCharacters");
            var maxSearchesPerTurn = settings.Int32("AskJoobyMaxSearchesPerTurn");
            var enableSuggestions = settings.Flag("AskJoobyEnableSuggestions");
            var embedAllMessages = settings.Flag("AskJoobyEmbedAllMessages");
            var ragTopK = settings.Int32("AskJoobyRagTopK");
            var ragMinScore = settings.Real("AskJoobyRagMinScore");
            var validationRagMinScore = settings.Real("AskJoobyValidationRagMinScore");
            var temperature = (float?)settings.OptionalReal("AskJoobyTemperature");
            var validationTemperature = (float?)settings.OptionalReal("AskJoobyValidationTemperature");
            var maxFanOut = settings.Int32("AskJoobyMaxFanOut");
            var memoryDecayHalfLifeDays = settings.Real("AskJoobyMemoryDecayHalfLifeDays");
            var connectionString = dynamicEnvironment.AppSettings("ConnectionString");
            var serviceToolsReadOnly = forceReadOnly || Flag(dynamicEnvironment, "AskJoobyReadOnly");
            var maxConcurrentToolCalls = settings.Int32("AskJoobyMaxConcurrentToolCalls");
            var webSearchMaxResults = settings.Int32("AskJoobyWebSearchMaxResults");

            var webSearchDepth =
                Enum.TryParse<WebSearchDepth>(settings.Text("AskJoobyWebSearchDepth"), true,
                    out var parsedDepth)
                    ? parsedDepth
                    : WebSearchDepth.Advanced;

            var webSearchAnswerMode =
                Enum.TryParse<WebSearchAnswerMode>(settings.Text("AskJoobyWebSearchAnswerMode"),
                    true, out var parsedAnswerMode)
                    ? parsedAnswerMode
                    : WebSearchAnswerMode.Advanced;

            var webSearchRawContentMode =
                Enum.TryParse<WebSearchRawContentMode>(
                    settings.Text("AskJoobyWebSearchRawContentMode"), true,
                    out var parsedRawContentMode)
                    ? parsedRawContentMode
                    : WebSearchRawContentMode.Markdown;

            var openCorporatesMaxResults = settings.Int32("AskJoobyOpenCorporatesMaxResults");

            return await AskJoobyConversationService.CreateAsync(dbContext, userName, log, stringLocalizerFactory,
                    serviceChangeBus, chatClient, embeddingGenerator, enableValidation,
                    maxToolResultCharacters, maxSearchesPerTurn,
                    enableSuggestions,
                    validationChatClient, embedAllMessages, ragTopK, ragMinScore, validationRagMinScore,
                    temperature, validationTemperature, maxFanOut, connectionString,
                    serviceToolsReadOnly, dynamicEnvironment, maxConcurrentToolCalls,
                    enableReranking ? serviceProvider.GetService<IRagReranker>() : null,
                    memoryDecayHalfLifeDays, serviceProvider.GetService<IAgentGuidanceExchange>(),
                    serviceProvider.GetService<IAskJoobyTurnTracker>(),
                    serviceProvider.GetService<IAgentRoutingLedger>(),
                    serviceProvider.GetService<IWebSearchClient>(), webSearchMaxResults, webSearchDepth,
                    webSearchAnswerMode, webSearchRawContentMode,
                    serviceProvider.GetService<IOpenCorporatesClient>(), openCorporatesMaxResults,
                    serviceProvider.GetService<Jube.Svirfd.Interfaces.ISvirfdLookup>(), settings,
                    serviceProvider.GetService<Jube.AskJooby.Control.Interfaces.ILiveTurnRegistry>(), token)
                .ConfigureAwait(false);
        }

        public static bool Flag(DynamicEnvironment.DynamicEnvironment dynamicEnvironment, string key)
        {
            return "True".Equals(Raw(dynamicEnvironment, key), StringComparison.OrdinalIgnoreCase);
        }

        public static bool FlagDefaultTrue(DynamicEnvironment.DynamicEnvironment dynamicEnvironment, string key)
        {
            return !"False".Equals(Raw(dynamicEnvironment, key), StringComparison.OrdinalIgnoreCase);
        }

        private static string Raw(DynamicEnvironment.DynamicEnvironment dynamicEnvironment, string key)
        {
            return AskJoobySettingCatalogue.TryGet(key, out _)
                ? AskJoobyStartupSettings.Read(dynamicEnvironment, key)
                : dynamicEnvironment.AppSettings(key);
        }

        private static async Task<AskJoobySettingsSnapshot> ResolveSettingsAsync(DbContext dbContext, string userName,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IServiceProvider serviceProvider,
            CancellationToken token)
        {
            var resolver = serviceProvider.GetService<IAskJoobySettings>();

            var tenantRegistryId = resolver is null
                ? null
                : await UserInTenantRepository.GetTenantRegistryIdAsync(dbContext, userName, token)
                    .ConfigureAwait(false);

            return resolver is not null && tenantRegistryId is not null
                ? await resolver.SnapshotAsync(tenantRegistryId.Value, token).ConfigureAwait(false)
                : AskJoobySettingsSnapshot.FromEnvironment(dynamicEnvironment.TryGetExplicit);
        }
    }
}