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

using Jube.BackgroundJobs.PlatformHold;
using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using Jube.AskJooby.Agents;
using Jube.AskJooby.Agents.Basic;
using Jube.AskJooby.Agents.Basic.Models;
using Jube.AskJooby.Agents.Interfaces;
using Jube.AskJooby.Agents.Models;
using Jube.AskJooby.DataCache;
using Jube.AskJooby.DataCache.Interfaces;
using Jube.AskJooby.DataCache.Models;
using Jube.AskJooby.Control.Interfaces;
using Jube.AskJooby.Drift;
using Jube.AskJooby.Drift.Models;
using Jube.AskJooby.Governance;
using Jube.AskJooby.Governance.Models;
using Jube.AskJooby.Health;
using Jube.AskJooby.Health.Models;
using Jube.AskJooby.Guidance.Interfaces;
using Jube.AskJooby.Memory;
using Jube.AskJooby.Observability;
using Jube.AskJooby.Observability.Interfaces;
using Jube.AskJooby.Observability.Models;
using Jube.AskJooby.Delegation;
using Jube.AskJooby.Planning;
using Jube.AskJooby.Prompts;
using Jube.AskJooby.Prompts.Models;
using Jube.AskJooby.Rag;
using Jube.AskJooby.Reasoning;
using Jube.AskJooby.Reasoning.Models;
using Jube.AskJooby.Routing;
using Jube.AskJooby.Routing.Interfaces;
using Jube.AskJooby.Routing.Models;
using Jube.AskJooby.Settings;
using Jube.AskJooby.Security;
using Jube.AskJooby.Security.Interfaces;
using Jube.AskJooby.Security.Models;
using Jube.AskJooby.Tools.Charting.Interfaces;
using Jube.AskJooby.Tools.Delegation.Interfaces;
using Jube.AskJooby.Tools.DemoDataset.Interfaces;
using Jube.AskJooby.Tools.Export.Interfaces;
using Jube.AskJooby.Tools.History.Interfaces;
using Jube.AskJooby.Tools.Memory.Interfaces;
using Jube.AskJooby.Tools.OpenCorporates.Interfaces;
using Jube.AskJooby.Tools.Rag.Interfaces;
using Jube.AskJooby.Tools.ScriptExecution.Interfaces;
using Jube.AskJooby.Tools.SqlQuery.Interfaces;
using Jube.AskJooby.Tools.SystemContext;
using Jube.AskJooby.Tools.WebSearch.Interfaces;
using Jube.AskJooby.Tools.WebSearch.Models;
using Jube.AskJooby.Tools.Workflows.Interfaces;
using Jube.AskJooby.Resume;
using Jube.AskJooby.Resume.Models;
using Jube.AskJooby.Validation;
using Jube.AskJooby.Validation.Models;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Query.GetAskJoobyRecentToolCallsQuery;
using Jube.Data.Query.GetAskJoobyConversationRetrievedDocsQuery;
using Jube.Data.Query.GetAskJoobyRagChunkByHashQuery;
using Jube.Data.Query.GetAskJoobyRagChunkByParentHashQuery;
using Jube.Data.Query.GetAskJoobyStartupStatsQuery;
using Jube.Data.Query.GetAskJoobyWorkflowProgressQuery;
using Jube.Data.Query.ListAskJoobyConversationsQuery;
using Jube.Data.Query.SearchAskJoobyCompactionQuery;
using Jube.Data.Query.SearchAskJoobyConversationHistoryQuery;
using Jube.Data.Query.SearchAskJoobyMemoryQuery;
using Jube.Data.Query.SearchAskJoobyRagChunkQuery;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Dto.AskJoobyConversation;
using Jube.Dto.Query.AskJoobyConversationSearch;
using Jube.Data.Query.SearchAskJoobyConversationsQuery;
using Jube.Service.Query.AskJoobyConversationSearch;
using Jube.Engine.AdvancedAnalytics.RScript;
using Jube.Resources;
using Jube.Service.Agent.AdvancedAnalyticsTools;
using Jube.Service.Agent.AdvancedAnalyticsTools.ModelEvaluation;
using Jube.Service.Agent.FunctionTools;
using Jube.Service.Agent.Models;
using Jube.Service.Agent.PageAgentToolBinder;
using Jube.Service.Repository.AskJoobyPromptAddition;
using Jube.Service.AskJoobyTurnControl;
using Jube.Service.Agent.PageAgentToolBinder.Models;
using Jube.Service.Agent.RuleExtensionTools;
using Jube.Service.AskJoobyCharting;
using Jube.Service.AskJoobyConversation.Models;
using Jube.Service.AskJoobyDataCache;
using Jube.Service.AskJoobyExport;
using Jube.Service.AskJoobyMemory;
using Jube.Service.AskJoobyRagChunk;
using Jube.Service.AskJoobyRagChunk.Interfaces;
using Jube.Service.AskJoobyWorkflow;
using Jube.Service.DemoDataset;
using Jube.Service.DynamicSql;
using Jube.Service.Exceptions.AskJoobyConversation;
using Jube.Service.Observability;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.CrossCutScriptExecution;
using Jube.Service.Security;
using log4net;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Jube.Data.Helpers;

namespace Jube.Service.AskJoobyConversation
{
    using RunContext = RunContext;

    public sealed class AskJoobyConversationService
    {
        private const int ReviseGraceSeconds = 30;
        private const int ValidatorDecidePercent = 60;
        private const int ValidatorMaxIterations = 8;
        private const int SubRunCloseTimeoutSeconds = 5;
        private const int TitleGenerationTimeoutSeconds = 45;
        private const string ValidationNoteMarkerStart = "\uE001ASKJOOBY_VALIDATION_NOTE\uE001";
        private const string ValidationNoteMarkerEnd = "\uE001/ASKJOOBY_VALIDATION_NOTE\uE001";

        private const string UnverifiedNotRefuted =
            "\n\nThis is unverified, not refuted -- it may well be correct. Do not withdraw or "
            + "contradict it on the strength of this note alone; a search that found nothing is the "
            + "docs being silent, which is also exactly what a search that simply missed looks like. "
            + "Confirm it against the docs or the platform before telling anyone it was wrong.";

        private const int RoutingContextTurns = 3;
        private const int RoutingContextTurnLength = 300;
        private const int SuggestionReplyCharacters = 1200;
        private const int CompactionTriggerMessageCount = 60;
        private const int CompactionTriggerCharacterCount = 80000;
        public const int MaximumConversationPageSize = 100;
        public const int MaximumConversationSearchCharacters = 200;

        private static readonly int[] permissions = [AskJoobyPermissions.Access];

        private static readonly string validatorLabel =
            AgentDefinitions.All.TryGetValue("validator", out var validatorDefinition)
            && validatorDefinition.DisplayName is { } validatorName
                ? validatorName
                : "validator";

        private static readonly string[] cannedGreetingTemplates =
        [
            "I'm Jooby. {0} Bites in the Pasture, {1} Trails behind me, {2} Saltlicks laid down, " +
            "{3} specialist Joobriks on call, and {4} Yokes in the harness. What can I help you get sorted?",
            "Jooby here. The Pasture's holding {0} Bites, I've walked {1} Trails, kept {2} Saltlicks, " +
            "{3} Joobriks standing by, and {4} Yokes ready to reach for. What's on your plate?",
            "Right, I'm Jooby -- {0} Bites in the Pasture, {1} Trails trodden, {2} Saltlicks to draw on, " +
            "{3} Joobriks I can call in, {4} Yokes at hand. What are we looking at today?",
            "I'm Jooby, and the numbers are steady: {0} Bites, {1} Trails, {2} Saltlicks, {3} Joobriks " +
            "on call, {4} Yokes to hand. Tell me what's in front of you and we'll get into it.",
            "Jooby speaking. {0} Bites sit in the Pasture, {1} Trails are behind me, {2} facts at the " +
            "Salt Lick, {3} Joobriks ready to be sent, {4} Yokes in reach. What do you need first?",
            "I'm Jooby -- fraud and AML, this platform, no one else. {0} Bites to search, {1} Trails " +
            "walked, {2} Saltlicks kept, {3} Joobriks I can call on, {4} Yokes to hand. What's the " +
            "question?",
            "Jooby, at your service. The Pasture's got {0} Bites, I've covered {1} Trails, {2} Saltlicks " +
            "are on file, {3} Joobriks are mine to send, and {4} Yokes are in the harness. Where do you " +
            "want to start?",
            "I'm Jooby. Quick tally before we start: {0} Bites in the Pasture, {1} Trails behind, {2} at " +
            "the Salt Lick, {3} Joobriks on standby, {4} Yokes ready. What's up?",
            "Jooby here, ready when you are. {0} Bites in the Pasture, {1} Trails to my name, {2} " +
            "Saltlicks kept, {3} Joobriks I can call on, {4} Yokes ready to reach for. What are you " +
            "working on?",
            "I'm Jooby -- this platform's fraud and AML assistant, not anyone standing in for me. {0} " +
            "Bites, {1} Trails, {2} Saltlicks, {3} Joobriks on call, {4} Yokes ready, and counting. What " +
            "brings you in?",
            "Jooby. The Pasture holds {0} Bites, {1} Trails sit behind me, {2} Saltlicks are laid down, " +
            "{3} Joobriks at battalion strength ready to stampede charge whatever this turns out to be, " +
            "and {4} Yokes in the harness. What needs doing?",
            "I'm Jooby, running steady: {0} Bites in the Pasture, {1} Trails walked, {2} Saltlicks kept " +
            "for later, {3} Joobriks standing ready, {4} Yokes in reach. What's first?",
            "Jooby here. {0} Bites ready in the Pasture, {1} Trails behind us, {2} at the Salt Lick, {3} " +
            "Joobriks I can send out, {4} Yokes ready to pull. What do you want to tackle?",
            "I'm Jooby -- {0} Bites in the Pasture, {1} Trails trodden, {2} Saltlicks banked, {3} " +
            "Joobriks on call, {4} Yokes ready when it counts -- and beyond that toolbox, I can run " +
            "real SQL against Jube's own database, parsed and rewritten to what you're allowed to " +
            "see, when that's not enough. What's on your mind?",
            "Right then, I'm Jooby. {0} Bites, {1} Trails, {2} Saltlicks, {3} Joobriks on call, {4} " +
            "Yokes in the harness -- all steady. What do you need looked at?",
            "I'm Jooby -- {0} Bites in the Pasture, {1} Trails trodden, {2} Saltlicks banked, {3} " +
            "Joobriks on call, {4} Yokes ready -- and when none of them quite fits, I can run a " +
            "little R program of my own, in a locked-down box with no reach past it. What's the " +
            "question?"
        ];

        private readonly long agentTokenBudget;
        private readonly AskJoobyAgentGuardRejectionRepository guardRejectionRepository;
        private readonly AskJoobyAgentGuardRuleRepository agentGuardRuleRepository;
        private readonly ILog auditLog;
        private readonly IChartRenderer chartRenderer = new AskJoobyChartRenderer();
        private readonly IChatClient chatClient;
        private readonly string? connectionString;
        private readonly AskJoobyConversationRepository conversationRepository;
        private readonly DbContext dbContext;
        private readonly IDemoDatasetProvider demoDatasets = new AskJoobyDemoDatasetProvider();
        private readonly DynamicEnvironment.DynamicEnvironment? dynamicEnvironment;
        private readonly bool embedAllMessages;
        private readonly IEmbeddingGenerator<string, Embedding<float>>? embeddingGenerator;
        private readonly bool enableSuggestions;
        private readonly bool enableValidation;
        private PromptAdditionSet promptAdditionSet = PromptAdditionSet.Empty;
        private readonly AskJoobyFileRepository fileRepository;
        private readonly IAgentGuidanceExchange? guidanceExchange;
        private readonly IAskJoobyTurnTracker? turnTracker;
        private readonly ILiveTurnRegistry? liveTurnRegistry;
        private readonly SearchAskJoobyConversationHistoryQuery historyQuery;
        private readonly ILog log;
        private readonly ILoggerFactory loggerFactory = new Log4NetLoggerFactory();
        private readonly int maxConcurrentToolCalls;
        private readonly int maxFanOut;
        private readonly int maxSearchesPerTurn;
        private readonly int maxToolResultCharacters;
        private readonly double memoryDecayHalfLifeDays;
        private readonly SearchAskJoobyMemoryQuery memoryQuery;
        private readonly AskJoobyMemoryRepository memoryRepository;
        private readonly AskJoobyMessageRepository messageRepository;
        private readonly AskJoobyModelCallRepository modelCallRepository;
        private readonly AskJoobyEmbeddingCallRepository embeddingCallRepository;
        private readonly AskJoobyRerankCallRepository rerankCallRepository;
        private readonly AskJoobyWebSearchCallRepository webSearchCallRepository;
        private readonly AskJoobyOpenCorporatesCallRepository openCorporatesCallRepository;
        private readonly AskJoobyTurnCostRepository turnCostRepository;
        private readonly PermissionValidation permissionValidation;
        private readonly int promotionBudgetCharacters;
        private readonly int ragCandidateCount;
        private readonly int ragMaxCandidateCharacters;
        private readonly double ragMinScore;
        private readonly SearchAskJoobyRagChunkQuery ragQuery;
        private readonly IRagReranker? ragReranker;
        private readonly int ragTopK;
        private readonly IRepeatedToolLedger repeatedTools = new RepeatedToolLedger();
        private readonly double rerankMinScore;
        private readonly GetAskJoobyConversationRetrievedDocsQuery retrievedDocsQuery;
        private readonly IAgentRoutingLedger? routingLedger;
        private readonly AskJoobyRoutingRepository routingRepository;
        private readonly AskJoobyRunRepository runRepository;
        private readonly Lock serviceBoundToolsGate = new();
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly bool serviceToolsReadOnly;
        private readonly GetAskJoobyStartupStatsQuery statsQuery;
        private readonly IStringLocalizerFactory stringLocalizerFactory;
        private readonly IStringLocalizer strings;
        private readonly float? temperature;
        private readonly int tenantRegistryId;
        private readonly ITokenBudget? tokenBudget;
        private readonly AskJoobyToolCallRepository toolCallRepository;
        private readonly TurnActivityLedger turnActivity;
        private readonly string userName;
        private readonly AskJoobySettingsSnapshot settings;
        private readonly IChatClient validationChatClient;
        private readonly double validationRagMinScore;
        private readonly float? validationTemperature;
        private readonly IWebSearchClient? webSearchClient;
        private readonly int webSearchMaxResults;
        private readonly WebSearchDepth webSearchDepth;
        private readonly WebSearchAnswerMode webSearchAnswerMode;
        private readonly WebSearchRawContentMode webSearchRawContentMode;
        private readonly IOpenCorporatesClient? openCorporatesClient;
        private readonly Svirfd.Interfaces.ISvirfdLookup? svirfdLookup;
        private readonly int openCorporatesMaxResults;
        private IReadOnlyDictionary<string, IReadOnlyList<AgentToolDefinition>>? serviceBoundTools;

        internal ExemplarEmbeddingCache? ExemplarCache { get; set; }

        private AskJoobyConversationService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, ILog log, ILog auditLog, IServiceChangeBus serviceChangeBus,
            IStringLocalizer strings, IChatClient chatClient, IChatClient? validationChatClient,
            IEmbeddingGenerator<string, Embedding<float>>? embeddingGenerator,
            bool enableValidation, int maxToolResultCharacters,
            int maxSearchesPerTurn, bool enableSuggestions,
            bool embedAllMessages,
            int ragTopK, double ragMinScore,
            double validationRagMinScore, float? temperature, float? validationTemperature,
            int maxFanOut, string? connectionString, IStringLocalizerFactory stringLocalizerFactory,
            bool serviceToolsReadOnly, DynamicEnvironment.DynamicEnvironment? dynamicEnvironment,
            AskJoobySettingsSnapshot settings,
            int maxConcurrentToolCalls, IRagReranker? ragReranker, double memoryDecayHalfLifeDays = 30,
            IAgentGuidanceExchange? guidanceExchange = null,
            IAskJoobyTurnTracker? turnTracker = null,
            IAgentRoutingLedger? routingLedger = null,
            IWebSearchClient? webSearchClient = null, int webSearchMaxResults = 5,
            WebSearchDepth webSearchDepth = WebSearchDepth.Advanced,
            WebSearchAnswerMode webSearchAnswerMode = WebSearchAnswerMode.Advanced,
            WebSearchRawContentMode webSearchRawContentMode = WebSearchRawContentMode.Markdown,
            IOpenCorporatesClient? openCorporatesClient = null, int openCorporatesMaxResults = 5,
            Svirfd.Interfaces.ISvirfdLookup? svirfdLookup = null,
            ILiveTurnRegistry? liveTurnRegistry = null)
        {
            this.liveTurnRegistry = liveTurnRegistry;
            this.svirfdLookup = svirfdLookup;
            this.webSearchClient = webSearchClient;
            this.webSearchMaxResults = webSearchMaxResults > 0 ? webSearchMaxResults : 5;
            this.webSearchDepth = webSearchDepth;
            this.webSearchAnswerMode = webSearchAnswerMode;
            this.webSearchRawContentMode = webSearchRawContentMode;
            this.openCorporatesClient = openCorporatesClient;
            this.openCorporatesMaxResults = openCorporatesMaxResults > 0 ? openCorporatesMaxResults : 5;
            this.dbContext = dbContext;
            this.stringLocalizerFactory = stringLocalizerFactory;
            this.serviceToolsReadOnly = serviceToolsReadOnly;
            this.dynamicEnvironment = dynamicEnvironment;

            this.settings = settings;

            var budget = settings.Whole("AskJoobyTurnTokenBudget");
            var cachedWeight = settings.Real("AskJoobyCachedTokenBudgetWeight");

            tokenBudget = budget > 0 ? new TokenBudget(budget, cachedInputWeight: cachedWeight) : null;

            this.ragReranker = ragReranker;

            ragCandidateCount = settings.Int32("AskJoobyRagCandidateCount");
            ragMaxCandidateCharacters = settings.Int32("AskJoobyRagMaxCandidateCharacters");
            promotionBudgetCharacters = settings.Int32("AskJoobyRagPromotionBudgetCharacters");
            rerankMinScore = settings.Real("AskJoobyRerankerMinScore");
            agentTokenBudget = settings.Whole("AskJoobyAgentTokenBudget");

            turnActivity = new TurnActivityLedger(tokenBudget);
            this.maxConcurrentToolCalls = maxConcurrentToolCalls;
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
            this.strings = strings;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            this.chatClient = chatClient;
            this.validationChatClient = validationChatClient ?? chatClient;
            this.embeddingGenerator = embeddingGenerator;
            this.enableValidation = enableValidation;
            this.enableSuggestions = enableSuggestions;
            this.maxToolResultCharacters = maxToolResultCharacters;
            this.maxSearchesPerTurn = maxSearchesPerTurn;
            this.embedAllMessages = embedAllMessages;
            this.ragTopK = ragTopK > 0 ? ragTopK : RagDefaults.TopK;
            this.ragMinScore = ragMinScore;
            this.validationRagMinScore = validationRagMinScore;
            this.temperature = temperature;
            this.validationTemperature = validationTemperature;
            this.maxFanOut = maxFanOut > 0 ? maxFanOut : 8;
            this.connectionString = connectionString;
            this.memoryDecayHalfLifeDays = memoryDecayHalfLifeDays > 0 ? memoryDecayHalfLifeDays : 30;
            this.guidanceExchange = guidanceExchange;
            this.turnTracker = turnTracker;
            this.routingLedger = routingLedger;
            conversationRepository = new AskJoobyConversationRepository(dbContext, tenantRegistryId, userName, true);
            messageRepository = new AskJoobyMessageRepository(dbContext);
            fileRepository = new AskJoobyFileRepository(dbContext, tenantRegistryId, userName, true);
            runRepository = new AskJoobyRunRepository(dbContext);
            routingRepository = new AskJoobyRoutingRepository(dbContext);
            guardRejectionRepository = new AskJoobyAgentGuardRejectionRepository(dbContext);
            agentGuardRuleRepository = new AskJoobyAgentGuardRuleRepository(dbContext);
            toolCallRepository = new AskJoobyToolCallRepository(dbContext);
            modelCallRepository = new AskJoobyModelCallRepository(dbContext);
            embeddingCallRepository = new AskJoobyEmbeddingCallRepository(dbContext);
            rerankCallRepository = new AskJoobyRerankCallRepository(dbContext);
            webSearchCallRepository = new AskJoobyWebSearchCallRepository(dbContext);
            openCorporatesCallRepository = new AskJoobyOpenCorporatesCallRepository(dbContext);
            turnCostRepository = new AskJoobyTurnCostRepository(dbContext);
            ragQuery = new SearchAskJoobyRagChunkQuery(dbContext);
            retrievedDocsQuery = new GetAskJoobyConversationRetrievedDocsQuery(dbContext);
            memoryRepository = new AskJoobyMemoryRepository(dbContext, tenantRegistryId, userName);
            memoryQuery = new SearchAskJoobyMemoryQuery(dbContext, this.memoryDecayHalfLifeDays);
            historyQuery = new SearchAskJoobyConversationHistoryQuery(dbContext);
            statsQuery = new GetAskJoobyStartupStatsQuery(dbContext);
        }

        public static IReadOnlyList<int> RequiredPermissions => permissions;

        private bool WorkerEnableThinking => settings.Flag("AskJoobyEnableThinking");

        private int WorkerThinkingEffort => settings.Int32("AskJoobyThinkingEffort");

        private bool ValidationEnableThinking => settings.Flag("AskJoobyValidationEnableThinking");

        private bool DisableThinkingExplicitly => settings.Flag("AskJoobyThinkingDisableExplicitly");

        private ThinkingDialect ThinkingDialect => ThinkingDialects.Resolve(settings, "AskJoobyThinkingDialect");

        private ThinkingDialect ValidationThinkingDialect =>
            ThinkingDialects.Resolve(settings, "AskJoobyValidationThinkingDialect");

        private int? MaxOutputTokens => settings.Int32("AskJoobyMaxOutputTokens");

        private bool TurnClaimsEnabled => liveTurnRegistry is not null && !string.IsNullOrWhiteSpace(connectionString);

        private int WrapUpSeconds => settings.Int32("AskJoobyWrapUpSeconds");

        private bool ShowPromptCacheShare => settings.Flag("AskJoobyShowPromptCacheShare");

        private bool EnableAskJoobyCostBanner => settings.Flag("EnableAskJoobyCostBanner");

        private bool RecordPromptPrefixHash => settings.Flag("AskJoobyRecordPromptPrefixHash");

        private int AgentIdleTimeoutSeconds => settings.Int32("AskJoobyAgentIdleTimeoutSeconds");

        private int MaxIterationsPerRequest => settings.Int32("AskJoobyMaxIterationsPerRequest");

        private int MaxIterationsPerChildRequest => settings.Int32("AskJoobyMaxIterationsPerChildRequest");

        private int MaxSpawnDepth => settings.Int32("AskJoobyMaxSpawnDepth");

        private TurnGovernorOptions GovernorOptions =>
            new(settings.Int32("AskJoobyRootWallClockSeconds"),
                settings.Int32("AskJoobyRootIdleSeconds"),
                settings.Int32("AskJoobyMaxModelCallsPerTurn"),
                settings.Int32("AskJoobyMaxToolCallsPerTurn"),
                settings.Int32("AskJoobyMaxAgentsPerTurn"),
                settings.Int32("AskJoobyMaxHandBacksPerTurn"),
                settings.Int32("AskJoobyTurnSoftLimitPercent") / 100.0,
                settings.Int32("AskJoobyLoopRepeatThreshold"),
                settings.Flag("AskJoobySteerBeforeFirstSpawn"),
                DriftOptionsFactory.From(settings),
                TurnHealthThresholdsFactory.From(settings),
                settings.Int32("AskJoobyMaxSearchesPerTurn"),
                MaxSpawnDepth);

        private int ValidationThinkingEffort => settings.Int32("AskJoobyValidationThinkingEffort");

        private int ValidationWallClockSeconds => settings.Int32("AskJoobyValidationWallClockSeconds");

        private int ReviseMaxIterations => settings.Int32("AskJoobyReviseMaxIterations");

        private int MaxRevisionsPerTurn => settings.Int32("AskJoobyMaxRevisionsPerTurn");

        private bool OnTaskCheck => settings.Flag("AskJoobyOnTaskCheck");

        private bool ResumeEnabled => settings.Flag("AskJoobyResumeEnabled");

        private int ResumeDigestCharacters => settings.Int32("AskJoobyResumeDigestCharacters");

        private double? RagRelevanceFloor => settings.OptionalReal("AskJoobyRelevanceFloor");

        public static Task<AskJoobyConversationService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            IChatClient chatClient, IEmbeddingGenerator<string, Embedding<float>>? embeddingGenerator,
            bool enableValidation = false,
            int maxToolResultCharacters = 6000,
            int maxSearchesPerTurn = 64, bool enableSuggestions = true,
            IChatClient? validationChatClient = null, bool embedAllMessages = false, int ragTopK = RagDefaults.TopK,
            double ragMinScore = 0, double validationRagMinScore = 0, float? temperature = null,
            float? validationTemperature = null, int maxFanOut = 8,
            string? connectionString = null, bool serviceToolsReadOnly = false,
            DynamicEnvironment.DynamicEnvironment? dynamicEnvironment = null,
            int maxConcurrentToolCalls = 4, IRagReranker? ragReranker = null,
            double memoryDecayHalfLifeDays = 30, IAgentGuidanceExchange? guidanceExchange = null,
            IAskJoobyTurnTracker? turnTracker = null,
            IAgentRoutingLedger? routingLedger = null,
            IWebSearchClient? webSearchClient = null, int webSearchMaxResults = 5,
            WebSearchDepth webSearchDepth = WebSearchDepth.Advanced,
            WebSearchAnswerMode webSearchAnswerMode = WebSearchAnswerMode.Advanced,
            WebSearchRawContentMode webSearchRawContentMode = WebSearchRawContentMode.Markdown,
            IOpenCorporatesClient? openCorporatesClient = null, int openCorporatesMaxResults = 5,
            Svirfd.Interfaces.ISvirfdLookup? svirfdLookup = null,
            AskJoobySettingsSnapshot? settings = null, ILiveTurnRegistry? liveTurnRegistry = null,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus, chatClient,
                embeddingGenerator, LogManager.GetLogger("Jube.Audit"), enableValidation,
                maxToolResultCharacters, maxSearchesPerTurn,
                enableSuggestions,
                validationChatClient, embedAllMessages, ragTopK,
                ragMinScore, validationRagMinScore, temperature, validationTemperature, maxFanOut,
                connectionString, serviceToolsReadOnly, dynamicEnvironment, maxConcurrentToolCalls,
                ragReranker, memoryDecayHalfLifeDays, guidanceExchange, turnTracker, routingLedger,
                webSearchClient, webSearchMaxResults, webSearchDepth, webSearchAnswerMode,
                webSearchRawContentMode, openCorporatesClient, openCorporatesMaxResults, svirfdLookup,
                settings, liveTurnRegistry, token);
        }

        internal static async Task<AskJoobyConversationService> CreateAsync(DbContext dbContext, string? userName,
            ILog log, IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            IChatClient chatClient, IEmbeddingGenerator<string, Embedding<float>>? embeddingGenerator, ILog auditLog,
            bool enableValidation = false,
            int maxToolResultCharacters = 6000,
            int maxSearchesPerTurn = 64, bool enableSuggestions = true,
            IChatClient? validationChatClient = null, bool embedAllMessages = false, int ragTopK = RagDefaults.TopK,
            double ragMinScore = 0, double validationRagMinScore = 0, float? temperature = null,
            float? validationTemperature = null, int maxFanOut = 8,
            string? connectionString = null, bool serviceToolsReadOnly = false,
            DynamicEnvironment.DynamicEnvironment? dynamicEnvironment = null,
            int maxConcurrentToolCalls = 4, IRagReranker? ragReranker = null,
            double memoryDecayHalfLifeDays = 30, IAgentGuidanceExchange? guidanceExchange = null,
            IAskJoobyTurnTracker? turnTracker = null,
            IAgentRoutingLedger? routingLedger = null,
            IWebSearchClient? webSearchClient = null, int webSearchMaxResults = 5,
            WebSearchDepth webSearchDepth = WebSearchDepth.Advanced,
            WebSearchAnswerMode webSearchAnswerMode = WebSearchAnswerMode.Advanced,
            WebSearchRawContentMode webSearchRawContentMode = WebSearchRawContentMode.Markdown,
            IOpenCorporatesClient? openCorporatesClient = null, int openCorporatesMaxResults = 5,
            Svirfd.Interfaces.ISvirfdLookup? svirfdLookup = null,
            AskJoobySettingsSnapshot? settings = null, ILiveTurnRegistry? liveTurnRegistry = null,
            CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(AskJoobyConversationResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("AskJoobyConversation.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[AskJoobyConversationResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"AskJoobyConversation.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[AskJoobyConversationResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new AskJoobyConversationService(dbContext, userName, resolvedTenantRegistryId.Value,
                permissionValidation, log, auditLog, serviceChangeBus, strings, chatClient, validationChatClient,
                embeddingGenerator, enableValidation, maxToolResultCharacters,
                maxSearchesPerTurn, enableSuggestions,
                embedAllMessages, ragTopK,
                ragMinScore, validationRagMinScore, temperature, validationTemperature, maxFanOut,
                connectionString, stringLocalizerFactory, serviceToolsReadOnly, dynamicEnvironment,
                settings ?? AskJoobySettingsSnapshot.FromEnvironment(
                    dynamicEnvironment is null ? null : dynamicEnvironment.TryGetExplicit),
                maxConcurrentToolCalls, ragReranker, memoryDecayHalfLifeDays, guidanceExchange, turnTracker,
                routingLedger, webSearchClient, webSearchMaxResults, webSearchDepth, webSearchAnswerMode,
                webSearchRawContentMode, openCorporatesClient, openCorporatesMaxResults, svirfdLookup,
                liveTurnRegistry);
        }

        private IReadOnlyDictionary<string, IReadOnlyList<AgentToolDefinition>> BuildServiceBoundTools(
            CancellationToken token, IToolResultCache? resultCache = null)
        {
            if (serviceBoundTools is not null)
            {
                return serviceBoundTools;
            }

            lock (serviceBoundToolsGate)
            {
                if (serviceBoundTools is not null)
                {
                    return serviceBoundTools;
                }

                var services = new ServiceAgentServiceProvider(log, stringLocalizerFactory, serviceChangeBus,
                    embeddingGenerator, dynamicEnvironment, svirfdLookup);

                var bindingContext = new ServiceAgentBindingContext(dbContext, userName, services,
                    serviceToolsReadOnly, token, connectionString, maxConcurrentToolCalls,
                    resultCache, maxToolResultCharacters, tenantRegistryId);

                var bound = new Dictionary<string, IReadOnlyList<AgentToolDefinition>>();

                foreach (var (agentType, toolNames) in AgentDefinitions.HierarchyToolNames)
                {
                    var tools = PageAgentToolBinder.Bind(bindingContext, toolNames, log);

                    if (tools.Count > 0)
                    {
                        bound[agentType] = tools;
                    }
                }

                var pointerReader = new AdvancedAnalyticsTrainingDataPointerReader(connectionString!, tenantRegistryId,
                    userName, log);

                var pointerWriter = resultCache is not null
                    ? new AdvancedAnalyticsTrainingDataPointerWriter(connectionString!, tenantRegistryId, userName,
                        log, resultCache)
                    : null;

                foreach (var (agentType, toolNames) in AdvancedAnalyticsComputationAgentToolNames.All)
                {
                    var tools = AdvancedAnalyticsAgentToolBinder.BindNames(
                        toolNames, resultCache, maxToolResultCharacters, pointerReader, pointerWriter);

                    if (tools.Count > 0)
                    {
                        bound[agentType] = tools;
                    }
                }

                foreach (var (agentType, toolNames) in AdvancedAnalyticsModelEvaluationAgentToolNames.All)
                {
                    var tools = AdvancedAnalyticsAgentToolBinder.BindNames(
                        toolNames, resultCache, maxToolResultCharacters, pointerReader, pointerWriter);

                    if (tools.Count > 0)
                    {
                        bound[agentType] = tools;
                    }
                }

                foreach (var (agentType, toolNames) in AdvancedAnalyticsTrainingAgentToolNames.All)
                {
                    var tools = AdvancedAnalyticsTrainingToolBinder.Bind(bindingContext, toolNames, log);

                    if (tools.Count > 0)
                    {
                        bound[agentType] = tools;
                    }
                }

                foreach (var (agentType, toolNames) in RuleExtensionAgentToolNames.All)
                {
                    var tools = RuleExtensionToolBinder.Bind(toolNames, resultCache, maxToolResultCharacters);

                    if (tools.Count == 0)
                    {
                        continue;
                    }

                    bound[agentType] = bound.TryGetValue(agentType, out var existing)
                        ? [.. existing, .. tools]
                        : tools;
                }

                foreach (var (agentType, toolNames) in FunctionToolAgentToolNames.All)
                {
                    var tools = FunctionToolBinder.Bind(toolNames, resultCache, maxToolResultCharacters);

                    if (tools.Count > 0)
                    {
                        bound[agentType] = tools;
                    }
                }

                serviceBoundTools = bound;

                return serviceBoundTools;
            }
        }

        [Description("Lists the caller's own AskJooby conversations, most recently active first.")]
        [ServiceOperation("AskJoobyConversationList", OperationKind.Read, Idempotent = true)]
        public async Task<List<AskJoobyConversationDto>> ListConversationsAsync(
            [Description("Optional words to look for in the conversation title or in what was said in it.")]
            string? search,
            [Description("Maximum rows to return.")]
            int take = 50,
            [Description(
                "Return only conversations less recently active than the one with this Id, for paging. 0 for the first page.")]
            int afterId = 0,
            CancellationToken token = default)
        {
            string? cursor = null;

            if (afterId <= 0)
            {
                return (await ListConversationPageAsync(search, take, cursor, token).ConfigureAwait(false)).Rows;
            }

            var after = await conversationRepository.GetByIdAsync(afterId, token).ConfigureAwait(false);

            if (after is null)
            {
                return [];
            }

            cursor = AskJoobyConversationCursor.Format(
                after.UpdatedDate ?? after.CreatedDate ?? DateTime.UnixEpoch, after.Id);

            return (await ListConversationPageAsync(search, take, cursor, token).ConfigureAwait(false)).Rows;
        }

        public async Task<AskJoobyConversationPageDto> ListConversationPageAsync(string? search, int take = 50,
            string? cursor = null, CancellationToken token = default)
        {
            using var op = OperationScope.Start("AskJoobyConversation", "List", userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"AskJoobyConversation.List: entry user={userName}");
            }

            try
            {
                EnsurePermitted("AskJoobyConversation.List");

                var boundedTake = Math.Clamp(take, 1, MaximumConversationPageSize);
                var text = search?.Trim() ?? string.Empty;

                if (text.Length > MaximumConversationSearchCharacters)
                {
                    throw Invalid(nameof(search), "The text to search for is too long.");
                }

                DateTime? beforeDate = null;
                int? beforeId = null;

                if (!string.IsNullOrEmpty(cursor))
                {
                    if (!AskJoobyConversationCursor.TryParse(cursor, out var date, out var id))
                    {
                        throw Invalid(nameof(cursor), "The cursor is not one this list gave out.");
                    }

                    beforeDate = date;
                    beforeId = id;
                }

                var textQuery = AskJoobyConversationSearchText.ToPrefixQuery(text);
                var page = new AskJoobyConversationPageDto();

                if (text.Length > 0 && textQuery.Length == 0)
                {
                    return page;
                }

                var found = await new ListAskJoobyConversationsQuery(dbContext)
                    .ExecuteAsync(tenantRegistryId, userName, textQuery, beforeDate, beforeId, boundedTake + 1, token)
                    .ConfigureAwait(false);

                page.HasMore = found.Count > boundedTake;

                var shown = found.Take(boundedTake).ToList();

                page.Rows = [.. shown.Select(AskJoobyConversationMapper.ToDto)];
                page.NextCursor = page.HasMore
                    ? AskJoobyConversationCursor.Format(shown[^1].ActivityDate, shown[^1].Id)
                    : null;

                op.Rows(page.Rows.Count);

                return page;
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (DtoValidationException)
            {
                op.Outcome("invalid");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"AskJoobyConversation.List: unexpected failure user={userName}", ex);
                throw;
            }
        }

        private static DtoValidationException Invalid(string property, string message)
        {
            return new DtoValidationException(new FluentValidation.Results.ValidationResult(
                [new FluentValidation.Results.ValidationFailure(property, message)]));
        }

        [Description("Starts a new, empty, untitled AskJooby conversation. Not idempotent.")]
        [ServiceOperation("AskJoobyConversationCreate", OperationKind.Write, Idempotent = false)]
        public Task<AskJoobyConversationDto> CreateConversationAsync(CancellationToken token = default)
        {
            return CreateConversationAsync(AskJoobyConversationOrigin.User, token);
        }

        public Task<AskJoobyConversationDto> CreateAutomatedConversationAsync(AskJoobyConversationOrigin origin,
            CancellationToken token = default)
        {
            return CreateConversationAsync(origin, token);
        }

        public async Task<AskJoobyDirectPromptResult> SendDirectPromptAsync(int conversationId, string prompt,
            IReadOnlyList<string> values, bool json, CancellationToken token = default)
        {
            EnsurePermitted("AskJoobyConversation.SendDirectPrompt");

            var conversation = await conversationRepository.GetByIdAsync(conversationId, token)
                                   .ConfigureAwait(false)
                               ?? throw new NotFoundException(strings[AskJoobyConversationResources.NotFound]);

            using var affinity = ModelAffinityScope.Begin(conversation.Guid.ToString());

            using var op = OperationScope.Start("AskJoobyConversation", "SendDirectPrompt", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            await LoadPromptAdditionsAsync(token).ConfigureAwait(false);

            var recorder = new AskJoobyRunRecorder(runRepository, toolCallRepository, modelCallRepository,
                embeddingCallRepository, rerankCallRepository, webSearchCallRepository,
                openCorporatesCallRepository, conversationId, tenantRegistryId, userName, RunStamp,
                new AskJoobyTurnEventRepository(dbContext), promptAdditionSet.Hash);

            var additions = promptAdditionSet.Items
                .Where(a => PromptAdditionScopes.AppliesToAgent(a.Scope, AskJoobyDirectPrompt.AgentType))
                .Select(a => a.Body).ToList();

            var direct = new AskJoobyDirectPrompt(chatClient, recorder, settings, permissionValidation.Landlord,
                await LoadAgentGuardRulesAsync(token).ConfigureAwait(false), additions,
                (finding, cancellation) => guardRejectionRepository.InsertAsync(new AskJoobyAgentGuardRejection
                {
                    AskJoobyConversationId = conversationId,
                    TenantRegistryId = tenantRegistryId,
                    PhaseId = MapGuardPhase(finding.Phase),
                    PipelineName = finding.PipelineName,
                    RuleName = finding.RuleName,
                    Reason = finding.Reason,
                    ActionId = MapGuardAction(finding.Action),
                    CreatedUser = userName
                }, cancellation),
                (role, text, cancellation) => InsertMessageAsync(new AskJoobyMessage
                {
                    AskJoobyConversationId = conversationId, RoleId = (byte)role, Content = text
                }, cancellation), log);

            var result = await direct.SendAsync(prompt, values, json, token).ConfigureAwait(false);

            if (result.RunId is { } runId)
            {
                var title = prompt.Length <= 80 ? prompt : prompt[..80];

                await conversationRepository.UpdateTitleAsync(conversationId, title, token).ConfigureAwait(false);

                var stats = await BuildRunStatsAsync(conversationId, [runId], token).ConfigureAwait(false);

                if (stats.TryGetValue(runId, out var runStats))
                {
                    await PersistTurnCostAsync(runId, runStats, token).ConfigureAwait(false);
                }
            }

            op.Entity(conversationId);
            op.Updated();

            return result;
        }

        private async Task<AskJoobyConversationDto> CreateConversationAsync(AskJoobyConversationOrigin origin,
            CancellationToken token)
        {
            using var op = OperationScope.Start("AskJoobyConversation", "Create", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"AskJoobyConversation.Create: entry user={userName}");
            }

            try
            {
                EnsurePermitted("AskJoobyConversation.Create");

                var saved = await conversationRepository
                    .InsertAsync(new Data.Poco.AskJoobyConversation { OriginId = (byte)origin }, token)
                    .ConfigureAwait(false);

                op.Entity(saved.Id);
                op.Created();

                if (log.IsInfoEnabled)
                {
                    log.Info($"AskJoobyConversation.Create: created Id={saved.Id} origin={origin} user={userName}");
                }

                return AskJoobyConversationMapper.ToDto(saved)!;
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"AskJoobyConversation.Create: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Returns the full transcript of one conversation, oldest first -- every message and every " +
                     "narrated Pasture/Joobrik activity, replayed in the same shape the live stream used.")]
        [ServiceOperation("AskJoobyConversationGetMessages", OperationKind.Read, Idempotent = true)]
        public async Task<List<AskJoobyConversationEntryDto>> GetMessagesAsync(
            [Description("The conversation's Id.")]
            int conversationId,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("AskJoobyConversation", "GetMessages", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"AskJoobyConversation.GetMessages: entry id={conversationId} user={userName}");
            }

            try
            {
                EnsurePermitted("AskJoobyConversation.GetMessages");

                var conversation = await conversationRepository.GetByIdAsync(conversationId, token)
                    .ConfigureAwait(false);

                if (conversation is null)
                {
                    throw new NotFoundException(strings[AskJoobyConversationResources.NotFound]);
                }

                var entries = await messageRepository.ListEntriesByConversationAsync(conversationId, token)
                    .ConfigureAwait(false);

                var runStats = await BuildRunStatsAsync(conversationId,
                    AskJoobyTranscriptEntries.RootRunIds(entries), token).ConfigureAwait(false);

                var attachmentsByMessageId = await BuildAttachmentsByMessageIdAsync(entries, token)
                    .ConfigureAwait(false);

                var dtos = AskJoobyConversationMapper.ToEntryDto(entries, runStats, attachmentsByMessageId);
                op.Entity(conversationId);
                op.Rows(dtos.Count);

                return dtos;
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (NotFoundException)
            {
                op.Outcome("notfound");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);

                log.Error($"AskJoobyConversation.GetMessages: unexpected failure id={conversationId} " +
                          $"user={userName}", ex);

                throw;
            }
        }

        [Description("Returns the figures about one of the caller's own conversations: what started it, when it " +
                     "began and last had a message, its message and run counts, and any case or process " +
                     "instance it belongs to.")]
        [ServiceOperation("AskJoobyConversationGetSummary", OperationKind.Read, Idempotent = true)]
        public async Task<AskJoobyConversationSearchRowDto> GetSummaryAsync(
            [Description("The conversation's Id.")]
            int conversationId,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("AskJoobyConversation", "GetSummary", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            try
            {
                EnsurePermitted("AskJoobyConversation.GetSummary");

                if (await conversationRepository.GetByIdAsync(conversationId, token).ConfigureAwait(false) is null)
                {
                    throw new NotFoundException(strings[AskJoobyConversationResources.NotFound]);
                }

                var rows = await new SearchAskJoobyConversationsQuery(dbContext).ExecuteAsync(
                    new SearchAskJoobyConversationsQueryFilterDto
                    {
                        TenantRegistryId = tenantRegistryId, ConversationId = conversationId, Take = 1
                    }, token).ConfigureAwait(false);

                op.Entity(conversationId);

                return rows.Count == 1
                    ? AskJoobyConversationSearchService.Row(rows[0])
                    : throw new NotFoundException(strings[AskJoobyConversationResources.NotFound]);
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (NotFoundException)
            {
                op.Outcome("notfound");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"AskJoobyConversation.GetSummary: unexpected failure id={conversationId} " +
                          $"user={userName}", ex);
                throw;
            }
        }

        [Description("Returns the same live Pasture/Trails/Salt Lick/Joobriks/Yokes numbers the opening " +
                     "greeting would weave in -- a plain read, no model call, so it works even with no " +
                     "inference backend configured.")]
        [ServiceOperation("AskJoobyConversationGetStartupStats", OperationKind.Read, Idempotent = true)]
        public async Task<GetAskJoobyStartupStatsQueryDto> GetStartupStatsAsync(CancellationToken token = default)
        {
            using var op = OperationScope.Start("AskJoobyConversation", "GetStartupStats", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"AskJoobyConversation.GetStartupStats: entry user={userName}");
            }

            try
            {
                EnsurePermitted("AskJoobyConversation.GetStartupStats");

                var stats = await BuildStartupStatsAsync(token).ConfigureAwait(false);
                op.Entity(tenantRegistryId);

                return stats;
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"AskJoobyConversation.GetStartupStats: unexpected failure user={userName}", ex);
                throw;
            }
        }

        private async Task<GetAskJoobyStartupStatsQueryDto> BuildStartupStatsAsync(CancellationToken token)
        {
            var stats = await statsQuery.ExecuteAsync(tenantRegistryId, userName, token).ConfigureAwait(false);

            stats.Yokes = AgentDefinitions.CountAvailableTools(
                permissionValidation.Validate, !string.IsNullOrWhiteSpace(connectionString),
                permissionValidation.Landlord, BuildServiceBoundTools(token));

            stats.Joobriks =
                AgentDefinitions.CountAvailableJoobriks(permissionValidation.Validate, permissionValidation.Landlord);

            return stats;
        }

        public async Task<string> FlagAnswerAsync(
            [Description("The conversation's Id.")]
            int conversationId,
            [Description("The AskJoobyMessage Id of the Assistant reply being flagged as not what was asked.")]
            int messageId,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("AskJoobyConversation", "FlagAnswer", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            try
            {
                EnsurePermitted("AskJoobyConversation.FlagAnswer");

                var conversation = await conversationRepository.GetByIdAsync(conversationId, token)
                    .ConfigureAwait(false);

                var message = conversation is null
                    ? null
                    : await messageRepository.GetByIdAsync(messageId, conversationId, token).ConfigureAwait(false);

                var root = message is { RoleId: (byte)AskJoobyMessageRole.Assistant, AskJoobyRunId: { } runId }
                    ? await runRepository.GetRootByIdAsync(runId, tenantRegistryId, token).ConfigureAwait(false)
                    : null;

                if (root is null)
                {
                    throw new NotFoundException(strings[AskJoobyConversationResources.NotFound]);
                }

                if (await AskJoobyAnswerFlag.RecordAsync(dbContext, tenantRegistryId, root.Id, messageId, userName,
                        token).ConfigureAwait(false))
                {
                    await WriteHealthFlagsBestEffortAsync(root.Id,
                        root.StopReasonId is { } stop ? (TurnStopReason)stop : null, token).ConfigureAwait(false);
                }

                op.Entity(conversationId);
                op.Updated();

                return strings[AskJoobyConversationResources.AnswerFlagged];
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (NotFoundException)
            {
                op.Outcome("notfound");
                throw;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                op.Error(ex);
                log.Error($"AskJoobyConversation.FlagAnswer: unexpected failure id={conversationId} " +
                          $"messageId={messageId} user={userName}", ex);
                throw;
            }
        }

        public async Task<string> SubmitFeedbackAsync(
            [Description("The conversation's Id.")]
            int conversationId,
            [Description("The AskJoobyMessage Id of the Assistant reply being rated.")]
            int messageId,
            [Description("True for thumbs-up (a correct example), false for thumbs-down (an incorrect one).")]
            bool isPositive,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("AskJoobyConversation", "SubmitFeedback", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"AskJoobyConversation.SubmitFeedback: entry id={conversationId} messageId={messageId} " +
                          $"positive={isPositive} user={userName}");
            }

            try
            {
                EnsurePermitted("AskJoobyConversation.SubmitFeedback");

                var conversation = await conversationRepository.GetByIdAsync(conversationId, token)
                    .ConfigureAwait(false);

                if (conversation is null)
                {
                    throw new NotFoundException(strings[AskJoobyConversationResources.NotFound]);
                }

                var message = await messageRepository.GetByIdAsync(messageId, conversationId, token)
                    .ConfigureAwait(false);

                if (message is null ||
                    message.RoleId != (byte)AskJoobyMessageRole.Assistant)
                {
                    throw new NotFoundException(strings[AskJoobyConversationResources.NotFound]);
                }

                var question = "(original question unavailable)";

                if (message.AskJoobyRunId.HasValue)
                {
                    var run = await runRepository.GetByIdAsync(message.AskJoobyRunId.Value, token)
                        .ConfigureAwait(false);

                    if (run is not null && !string.IsNullOrWhiteSpace(run.Task))
                    {
                        question = run.Task;
                    }
                }

                var content = $"Q: {question}\n\nA: {message.Content}";

                var memoryClient = new AskJoobyMemoryClient(
                    memoryRepository, memoryQuery, tenantRegistryId, userName, embeddingGenerator, conversationId,
                    guardRejectionRepository);

                MemoryEntry saved;

                try
                {
                    saved = await memoryClient.RememberAsync(content, "User", true,
                        isPositive ? (byte)1 : (byte)0, token: token).ConfigureAwait(false);
                }
                catch (ArgumentException ex)
                {
                    throw new DtoValidationException(new FluentValidation.Results.ValidationResult(
                        [new FluentValidation.Results.ValidationFailure("Content", ex.Message)]));
                }

                var example = isPositive ? "a correct example" : "an incorrect example";

                var confirmation = string.Equals(saved.Content, content, StringComparison.Ordinal)
                    ? $"Remembered at the Salt Lick as {example} (your own scope)."
                    : $"Remembered at the Salt Lick as {example} (your own scope, personal data redacted).";

                await messageRepository.InsertAsync(
                    new AskJoobyMessage
                    {
                        AskJoobyConversationId = conversationId, RoleId = null, Content = confirmation,
                        EntryTypeId = AskJoobyMessageRepository.EntryTypeStep
                    }, token).ConfigureAwait(false);

                op.Entity(conversationId);
                op.Updated();

                return confirmation;
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (NotFoundException)
            {
                op.Outcome("notfound");
                throw;
            }
            catch (DtoValidationException)
            {
                op.Outcome("invalid");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);

                log.Error($"AskJoobyConversation.SubmitFeedback: unexpected failure id={conversationId} " +
                          $"messageId={messageId} user={userName}", ex);

                throw;
            }
        }

        [Description("Deletes an AskJooby conversation. Not idempotent.")]
        [ServiceOperation("AskJoobyConversationDelete", OperationKind.Delete, Idempotent = false, Destructive = true)]
        public async Task DeleteConversationAsync(
            [Description("The conversation's Id.")]
            int conversationId,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("AskJoobyConversation", "Delete", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"AskJoobyConversation.Delete: entry id={conversationId} user={userName}");
            }

            try
            {
                EnsurePermitted("AskJoobyConversation.Delete");

                await conversationRepository.DeleteAsync(conversationId, token).ConfigureAwait(false);

                op.Entity(conversationId);
                op.Deleted();

                if (log.IsInfoEnabled)
                {
                    log.Info($"AskJoobyConversation.Delete: deleted id={conversationId} user={userName}");
                }
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (KeyNotFoundException)
            {
                op.Outcome("notfound");
                throw new NotFoundException(strings[AskJoobyConversationResources.NotFound]);
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"AskJoobyConversation.Delete: unexpected failure id={conversationId} user={userName}", ex);
                throw;
            }
        }

        [Description("Sends a message to Jooby in an existing conversation and streams the reply -- reply " +
                     "text, narrated Pasture/Joobrik activity, and (on a conversation's first reply only) an " +
                     "auto-generated title. Not idempotent.")]
        [ServiceOperation("AskJoobyConversationSendMessage", OperationKind.Write, Idempotent = false)]
        public async IAsyncEnumerable<AskJoobyStreamItemDto> SendMessageAsync(
            [Description("The conversation's Id.")]
            int conversationId,
            [Description("The message text to send.")]
            string text,
            [Description("A small JSON object describing the Jube page the caller is currently on, if sent " +
                         "from the floating widget (pageName, state, and optionally a record) -- silently " +
                         "included as context for Jooby, never shown or persisted verbatim.")]
            string? pageContext = null,
            [Description("Ids of at most five files (already uploaded to this conversation via AskJoobyFileUpload) " +
                         "to attach to this message. Text files and the text of a PDF are screened and included; " +
                         "images and the images of a PDF are sent to the model, at most six, unscreened.")]
            int[]? attachmentFileIds = null,
            [Description("The Id of an earlier top level run that stopped before it finished, as given by the " +
                         "Resume item of that reply, when the caller pressed Continue. The run then picks up that " +
                         "run's plan and evidence digest instead of starting cold. Ignored when that run completed, " +
                         "was already continued, or belongs to another conversation.")]
            int? resumeFromRunId = null,
            [Description("The agent type to hand the run to without routing, as a process agent step names it. " +
                         "Ignored when that agent is not available to the caller.")]
            string? pinnedAgentType = null,
            [Description("The Id of an approval already approved in this conversation. The approved change's " +
                         "arguments are added to the message.")]
            string? approvalId = null,
            [EnumeratorCancellation] CancellationToken token = default)
        {
            if (!AskJoobyRateLimiter.TryBegin(tenantRegistryId, userName,
                    AskJoobyRateLimits.From(settings), DateTime.UtcNow, out var slot))
            {
                throw new RateLimitedException(strings[AskJoobyConversationResources.RateLimited]);
            }

            using (slot)
            {
                pinnedAgentType ??= await ApprovalRequesterAsync(conversationId, approvalId, token)
                    .ConfigureAwait(false);

                await foreach (var item in SendMessageCoreAsync(conversationId,
                                       WithApprovedArguments(conversationId, text, approvalId), pageContext,
                                       attachmentFileIds, pinnedAgentType, resumeFromRunId, token)
                                   .ConfigureAwait(false))
                {
                    yield return item;
                }
            }
        }

        private async Task<string?> ApprovalRequesterAsync(int conversationId, string? approvalId,
            CancellationToken token)
        {
            if (string.IsNullOrWhiteSpace(approvalId))
            {
                return null;
            }

            var toolName = ToolApprovalLedger.Shared.ApprovedToolName(approvalId,
                conversationId.ToString(CultureInfo.InvariantCulture), userName, tenantRegistryId);

            if (toolName is null)
            {
                return null;
            }

            var runs = (await runRepository.ListByConversationAsync(conversationId, token).ConfigureAwait(false))
                .ToList();
            var calls = await toolCallRepository.ListByRunIdsAsync([.. runs.Select(run => run.Id)], token)
                .ConfigureAwait(false);

            return ApprovalRequester.AgentFor(toolName,
                calls.Select(call => new RequestedToolCall(call.Id, call.AskJoobyRunId ?? 0, call.ToolName)),
                runs.ToDictionary(run => run.Id, run => run.AgentType));
        }

        private string WithApprovedArguments(int conversationId, string text, string? approvalId)
        {
            if (string.IsNullOrWhiteSpace(approvalId))
            {
                return text;
            }

            var arguments = ToolApprovalLedger.Shared.ApprovedArguments(approvalId,
                conversationId.ToString(CultureInfo.InvariantCulture), userName, tenantRegistryId);

            return arguments is null ? text : $"{text}\n{arguments}";
        }

        private async IAsyncEnumerable<AskJoobyStreamItemDto> SendMessageCoreAsync(
            int conversationId,
            string text,
            string? pageContext = null,
            int[]? attachmentFileIds = null,
            string? pinnedAgentType = null,
            int? resumeFromRunId = null,
            [EnumeratorCancellation] CancellationToken token = default)
        {
            EnsurePermitted("AskJoobyConversation.SendMessage");

            var conversation = await conversationRepository.GetByIdAsync(conversationId, token)
                .ConfigureAwait(false);

            if (conversation is null)
            {
                throw new NotFoundException(strings[AskJoobyConversationResources.NotFound]);
            }

            if (attachmentFileIds is { Length: > AskJoobyAttachmentLimits.FilesPerMessage })
            {
                throw new DtoValidationException(new FluentValidation.Results.ValidationResult(
                [
                    new FluentValidation.Results.ValidationFailure(nameof(attachmentFileIds),
                        strings[AskJoobyConversationResources.TooManyFiles,
                            AskJoobyAttachmentLimits.FilesPerMessage]) { ErrorCode = "TooManyFiles" }
                ]));
            }

            var agentGuardRules = await LoadAgentGuardRulesAsync(token).ConfigureAwait(false);

            var injectionFinding = await AskJoobyInjectionGuard.CheckAsync(
                    text, permissionValidation.Landlord, agentGuardRules,
                    await LastReplyAsync(conversationId, token).ConfigureAwait(false))
                .ConfigureAwait(false);

            if (injectionFinding is not null)
            {
                await guardRejectionRepository.InsertAsync(new AskJoobyAgentGuardRejection
                {
                    AskJoobyConversationId = conversationId,
                    TenantRegistryId = tenantRegistryId,
                    PhaseId = MapGuardPhase(injectionFinding.Phase),
                    PipelineName = injectionFinding.PipelineName,
                    RuleName = injectionFinding.RuleName,
                    Reason = injectionFinding.Reason,
                    ActionId = MapGuardAction(injectionFinding.Action),
                    CreatedUser = userName
                }, token).ConfigureAwait(false);

                yield return new AskJoobyStreamItemDto
                {
                    Kind = "Guard",
                    Text = $"AgentGuard refused this message before any agent saw it: {injectionFinding.Message}.",
                    Detail = $"Phase: {injectionFinding.Phase}\nPipeline: {injectionFinding.PipelineName}\n" +
                             $"Rule: {injectionFinding.RuleName ?? "(unnamed)"}\nAction: {injectionFinding.Action}\n" +
                             $"Reason: {injectionFinding.Reason ?? "(none given)"}"
                };

                yield break;
            }

            using var affinity = ModelAffinityScope.Begin(conversation.Guid.ToString());

            using var op = OperationScope.Start("AskJoobyConversation", "SendMessage", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            if (log.IsInfoEnabled)
            {
                log.Info($"AskJoobyConversation.SendMessage: entry id={conversationId} user={userName}");
            }

            var conversationKey = conversationId.ToString(CultureInfo.InvariantCulture);
            var locallyBusy = turnTracker?.IsRunning(conversationKey) ?? false;
            var isBusy = locallyBusy;
            AskJoobyTurnSupervisor? supervisor = null;

            if (!locallyBusy && TurnClaimsEnabled)
            {
                supervisor = await AskJoobyTurnSupervisor.TryBeginAsync(connectionString!, liveTurnRegistry!, log,
                    conversationId, tenantRegistryId, userName, settings.Int32("AskJoobyStopPollSeconds"),
                    backgroundJobs: serviceChangeBus.BackgroundJobs, token: token).ConfigureAwait(false);

                isBusy = supervisor is null;
            }

            await using var supervisorScope = supervisor;

            List<AskJoobyMessage> priorMessages = isBusy
                ? []
                : await messageRepository.ListMessagesByConversationAsync(conversationId, token)
                    .ConfigureAwait(false);

            var attachmentContent = isBusy
                ? AskJoobyAttachmentContext.None
                : await BuildAttachmentContextAsync(conversationId, attachmentFileIds, token)
                    .ConfigureAwait(false);

            var userMessage = await InsertMessageAsync(
                new AskJoobyMessage
                {
                    AskJoobyConversationId = conversationId, RoleId = (byte)AskJoobyMessageRole.User, Content = text,
                    IsNudge = isBusy ? true : null
                }, token).ConfigureAwait(false);

            if (attachmentFileIds is { Length: > 0 })
            {
                await fileRepository.AttachToMessageAsync(attachmentFileIds, userMessage.Id, conversationId, token)
                    .ConfigureAwait(false);
            }

            if (isBusy)
            {
                await DeliverGuidanceBestEffortAsync(conversationId, text, locallyBusy, token).ConfigureAwait(false);

                op.Entity(conversationId);
                op.Updated();

                yield break;
            }

            var liveText = text;

            if (attachmentContent.Text.Length > 0)
            {
                liveText = $"{liveText}\n\n{attachmentContent.Text}";
            }

            var parsedPageContext = ParsePageContext(pageContext);

            var effectiveMessages = ConversationWindow.Select(priorMessages);

            var chatHistory = effectiveMessages
                .Select(m => new ChatMessage(MapRole(m.RoleId), m.Content))
                .Append(AskJoobyAttachmentContextBuilder.ToUserMessage(liveText, attachmentContent.Images))
                .ToList();

            var isFirstReply = string.IsNullOrEmpty(conversation.Title);
            var titleTask = isFirstReply ? GenerateAndPersistTitleAsync(conversationId, text) : null;

            using var turnScope = turnTracker?.Begin(conversationKey);

            IRunnableAgent? runnable = null;
            string? routedAgentType = null;
            AgentRoutingDecision? routedDecision = null;
            AskJoobyRunRecorder? recorder = null;
            IIsolatedRunScope? topLevelScope = null;
            var delegationChannel = Channel.CreateUnbounded<AgentStreamItem>();
            await LoadPromptAdditionsAsync(token).ConfigureAwait(false);
            var isolatedRunScopeFactory = BuildIsolatedRunScopeFactory(conversationId);
            var exportSink = new ExportSink();
            var retrievedBiteLedger = new RetrievedBiteLedger(maxSearchesPerTurn);
            var governor = new TurnGovernor(GovernorOptions, turnActivity, tokenBudget, TimeProvider.System);
            Exception? setupFailure = null;
            ResumeContext? resume = null;

            try
            {
                recorder = new AskJoobyRunRecorder(runRepository, toolCallRepository, modelCallRepository,
                    embeddingCallRepository, rerankCallRepository, webSearchCallRepository,
                    openCorporatesCallRepository, conversationId, tenantRegistryId, userName, RunStamp,
                    new AskJoobyTurnEventRepository(dbContext), promptAdditionSet.Hash);

                topLevelScope = isolatedRunScopeFactory is null
                    ? null
                    : await isolatedRunScopeFactory.CreateAsync(token).ConfigureAwait(false);

                var topLevelRecorder = topLevelScope?.Recorder ?? recorder;

                var ragClient = topLevelScope?.Rag ?? new AskJoobyRagClient(ragQuery, embeddingGenerator, ragReranker,
                    new GetAskJoobyRagChunkByHashQuery(dbContext),
                    new GetAskJoobyRagChunkByParentHashQuery(dbContext), ragCandidateCount, rerankMinScore,
                    promotionBudgetCharacters, ragMaxCandidateCharacters,
                    corpusNotice: RagCorpusLoadingNotice.Create(dbContext, stringLocalizerFactory, log));

                var memoryClient = topLevelScope?.Memory ?? new AskJoobyMemoryClient(
                    memoryRepository, memoryQuery, tenantRegistryId, userName, embeddingGenerator, conversationId,
                    guardRejectionRepository);

                var historyClient = topLevelScope?.History ?? new AskJoobyConversationHistoryClient(
                    historyQuery, tenantRegistryId, userName, embeddingGenerator);

                var sqlQueryClient = topLevelScope?.SqlQuery;
                var cacheClient = topLevelScope?.Cache;
                var exportClient = topLevelScope?.Export;
                var workflowProgressClient = topLevelScope?.WorkflowProgress;
                var scriptExecutionClient = topLevelScope?.ScriptExecution;

                resume = ResumeEnabled
                    ? await AskJoobyResumeStore.LoadAsync(dbContext, tenantRegistryId, conversationId,
                        resumeFromRunId, text, token).ConfigureAwait(false)
                    : null;

                var turnAsk = resume?.PriorAsk ?? text;

                if (resume is not null)
                {
                    ResumeSeeding.Seed(turnActivity, resume);
                }

                var runContext = new RunContext(
                    topLevelRecorder, conversationId.ToString(CultureInfo.InvariantCulture), null,
                    permissionValidation.Validate,
                    WorkerEnableThinking, ThinkingEffort: WorkerThinkingEffort,
                    PromptAdditions: promptAdditionSet.Items,
                    AgentGuardRules: agentGuardRules,
                    RagTopK: ragTopK, RagMinScore: ragMinScore, Temperature: temperature,
                    DelegationChannel: delegationChannel.Writer,
                    MaxFanOut: maxFanOut, IsolatedRunScopeFactory: isolatedRunScopeFactory,
                    ExportSink: exportSink,
                    RetrievedBiteLedger: retrievedBiteLedger,
                    IsLandlord: permissionValidation.Landlord,
                    ChartRenderer: chartRenderer,
                    DemoDatasets: demoDatasets,
                    WebSearch: webSearchClient,
                    WebSearchMaxResults: webSearchMaxResults,
                    WebSearchDepth: webSearchDepth,
                    WebSearchAnswerMode: webSearchAnswerMode,
                    WebSearchRawContentMode: webSearchRawContentMode,
                    OpenCorporates: openCorporatesClient,
                    OpenCorporatesMaxResults: openCorporatesMaxResults,
                    WorkflowProgress: workflowProgressClient,
                    AgentIdleTimeoutSeconds: AgentIdleTimeoutSeconds,
                    TokenBudget: tokenBudget, AgentTokenBudget: agentTokenBudget,
                    TurnActivity: turnActivity,
                    RepeatedTools: repeatedTools,
                    GuidanceExchange: guidanceExchange,
                    MaxOutputTokens: MaxOutputTokens,
                    RecordPromptPrefixHash: RecordPromptPrefixHash,
                    DisableThinkingExplicitly: DisableThinkingExplicitly,
                    ThinkingDialect: ThinkingDialect,
                    ServiceBoundTools: BuildServiceBoundTools(token, cacheClient),
                    AutoSnapshot: BuildAutoSnapshot(),
                    ApprovalGate: BuildApprovalGate(conversationId),
                    CompactedHistory: BuildCompactedHistoryClient(conversationId),
                    MaxDepth: MaxSpawnDepth,
                    MaxIterationsPerRequest: MaxIterationsPerRequest,
                    MaxIterationsPerChildRequest: MaxIterationsPerChildRequest,
                    Governor: governor,
                    Planning: PlanningOptionsFactory.From(settings),
                    Delegation: new DelegationPolicy(DelegationOptionsFactory.From(settings)),
                    TurnAsk: turnAsk,
                    RagRelevanceFloor: RagRelevanceFloor,
                    Resume: resume,
                    LoggerFactory: loggerFactory,
                    GuardRejectionLedger: topLevelScope?.GuardRejectionLedger
                                          ?? new AskJoobyPersistedGuardRejectionLedger(
                                              guardRejectionRepository, conversationId, tenantRegistryId, userName),
                    PageContext: parsedPageContext);

                var availableAgents = AgentDefinitions.Available(runContext.HasPermission, runContext.IsLandlord);

                var persistedRouting = new AskJoobyPersistedRoutingLedger(routingRepository,
                    conversationId, tenantRegistryId, userName, text);

                var conversationRouting = await BuildConversationRoutingAsync(conversationId, priorMessages, token)
                    .ConfigureAwait(false);

                var agentType = await AgentRouter
                    .RouteAsync(text, chatClient, embeddingGenerator, availableAgents,
                        BuildRoutingContext(priorMessages), UtilityChatOptions(),
                        routingLedger is null
                            ? persistedRouting
                            : new CompositeAgentRoutingLedger([persistedRouting, routingLedger]),
                        new AskJoobyRoutingContinuityClient(
                            new GetAskJoobyWorkflowProgressQuery(dbContext, conversationId)),
                        conversationRouting, ExemplarCache, pinnedAgentType, token)
                    .ConfigureAwait(false);

                routedAgentType = agentType;
                routedDecision = persistedRouting.Decision;

                if (routedDecision?.Stage == AgentRoutingStage.Continuity || DriftExemptions.IsTrainingAgent(agentType))
                {
                    governor.ExemptFromDrift();
                }

                if (persistedRouting.RoutingId is { } routingId)
                {
                    topLevelRecorder.AttachRouting(routingId);
                }

                runnable = await RunnableFactory
                    .CreateAsync(agentType, chatClient, ragClient, memoryClient, historyClient, text, 0, runContext,
                        sqlQueryClient, cacheClient, exportClient, scriptExecutionClient, token)
                    .ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                if (topLevelScope is not null)
                {
                    await topLevelScope.DisposeAsync().ConfigureAwait(false);
                }

                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                setupFailure = ex;
            }

            if (setupFailure is not null)
            {
                if (topLevelScope is not null)
                {
                    await topLevelScope.DisposeAsync().ConfigureAwait(false);
                }

                op.Error(setupFailure);

                log.Error($"AskJoobyConversation.SendMessage: failed to start id={conversationId} user={userName}",
                    setupFailure);

                yield return new AskJoobyStreamItemDto
                {
                    Kind = "Error", Text = "Jooby hit a snag getting started -- unlucky, try again in a moment."
                };

                yield break;
            }

            await using var topLevelScopeDisposer = topLevelScope;

            if (routedAgentType is not null)
            {
                var routedStep = AgentStreamNarrator.DescribeRoutingAnnouncement(routedAgentType);

                yield return new AskJoobyStreamItemDto
                {
                    Kind = "Handoff", Text = routedStep, Detail = routedDecision is not null
                        ? AgentStreamNarrator.DescribeRoutingDetail(routedAgentType, routedDecision.Stage,
                            routedDecision.Score, routedDecision.DurationMs)
                        : null
                };

                await messageRepository.InsertAsync(
                    new AskJoobyMessage
                    {
                        AskJoobyConversationId = conversationId, RoleId = null, Content = routedStep,
                        EntryTypeId = AskJoobyMessageRepository.EntryTypeHandoff
                    }, token).ConfigureAwait(false);
            }

            if (titleTask is not null)
            {
                var title = await titleTask.ConfigureAwait(false);

                if (!string.IsNullOrWhiteSpace(title))
                {
                    if (string.IsNullOrWhiteSpace(connectionString))
                    {
                        await conversationRepository.UpdateTitleAsync(conversationId, title, token)
                            .ConfigureAwait(false);
                    }

                    yield return new AskJoobyStreamItemDto { Kind = "Title", Text = title };
                }
            }

            var replyBuilder = new ReplyDraft();
            var thinkingBuilder = new ThinkingPassBuffer();
            List<string>? clarificationOptions = null;
            var clarificationAllowFreeText = true;
            var clarificationExclusive = false;

            using var runCancellation = CancellationTokenSource.CreateLinkedTokenSource(token);

            using var liveTurn = liveTurnRegistry?.Register(conversationKey,
                int.Parse(runnable!.RunId, CultureInfo.InvariantCulture), governor,
                guidance => PushGuidanceBestEffort(conversationKey, guidance));

            if (liveTurn is not null)
            {
                supervisor?.Attach(liveTurn);
            }

            var driftWriter = new AskJoobyDriftEventWriter(connectionString, dbContext, log, tenantRegistryId,
                int.Parse(runnable!.RunId, CultureInfo.InvariantCulture), userName);

            if (resume is not null)
            {
                await AskJoobyResumeStore.RecordResumeAsync(dbContext, log, tenantRegistryId,
                    int.Parse(runnable.RunId, CultureInfo.InvariantCulture), resume, resumeFromRunId is null,
                    userName, token).ConfigureAwait(false);
            }

            governor.AttachSink(new TurnEventSink(resume?.PriorAsk ?? text, driftWriter.RecordAsync,
                guidance => PushGuidanceBestEffort(conversationKey, guidance)));

            if (governor.HealthEnabled)
            {
                governor.TryTakeHealthChange(out var openingHealth);

                yield return new AskJoobyStreamItemDto
                {
                    Kind = "Health",
                    Health = AskJoobyTurnHealthMapper.ToDto(openingHealth, governor.PeakHealthLevel,
                        governor.PeakHealthEffort)
                };
            }

            await using var enumerator = MergeDelegatedStreamAsync(runnable, chatHistory, delegationChannel,
                    runCancellation.Token)
                .GetAsyncEnumerator(runCancellation.Token);

            TurnStopReason? stoppedEarly = null;

            while (true)
            {
                AgentStreamItem? item = null;
                Exception? streamFailure = null;

                try
                {
                    var move = await MoveNextGovernedAsync(enumerator, governor, runCancellation, token)
                        .ConfigureAwait(false);

                    if (move == GovernedMove.Ended)
                    {
                        break;
                    }

                    if (move == GovernedMove.StoppedEarly)
                    {
                        stoppedEarly = governor.HardReason;

                        break;
                    }

                    item = enumerator.Current;
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested)
                {
                    op.Outcome("cancelled");

                    await recorder!.RecordStopReasonAsync(runnable.RunId, (int)TurnStopReason.Cancelled,
                        CancellationToken.None).ConfigureAwait(false);

                    await CloseRootRunBestEffortAsync(int.Parse(runnable.RunId, CultureInfo.InvariantCulture),
                            AskJoobyRunStatus.Cancelled, replyBuilder.ToString(), CancellationToken.None)
                        .ConfigureAwait(false);

                    foreach (var pass in thinkingBuilder.CompletedPasses())
                    {
                        await messageRepository.InsertAsync(
                            new AskJoobyMessage
                            {
                                AskJoobyConversationId = conversationId, RoleId = null,
                                Content = pass,
                                EntryTypeId = AskJoobyMessageRepository.EntryTypeThinking
                            }, CancellationToken.None).ConfigureAwait(false);
                    }

                    if (replyBuilder.Length <= 0)
                    {
                        throw;
                    }

                    await messageRepository.InsertAsync(
                        new AskJoobyMessage
                        {
                            AskJoobyConversationId = conversationId, RoleId = (byte)AskJoobyMessageRole.Assistant,
                            Content = replyBuilder.ToString()
                        }, CancellationToken.None).ConfigureAwait(false);

                    await conversationRepository.TouchAsync(conversationId, CancellationToken.None)
                        .ConfigureAwait(false);

                    throw;
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    streamFailure = ex;
                }

                if (streamFailure is not null)
                {
                    op.Error(streamFailure);

                    log.Error(
                        $"AskJoobyConversation.SendMessage: streaming failed id={conversationId} user={userName}",
                        streamFailure);

                    stoppedEarly = TurnStopReason.Error;

                    break;
                }

                if (item!.Kind == AgentStreamItemKind.Error)
                {
                    op.Error(new InvalidOperationException(item.Text));

                    log.Error($"AskJoobyConversation.SendMessage: run reported an error id={conversationId} " +
                              $"user={userName}: {item.Text}");

                    stoppedEarly = TurnStopReason.Error;

                    break;
                }

                // ReSharper disable once SwitchStatementMissingSomeEnumCasesNoDefault, SwitchStatementHandlesSomeKnownEnumValuesWithDefault, SwitchExpressionHandlesSomeKnownEnumValuesWithExceptionInDefault
                switch (item.Kind)
                {
                    case AgentStreamItemKind.Health:
                        if (item.Health is { } liveHealth)
                        {
                            await PersistTurnHealthBestEffortAsync(
                                    int.Parse(runnable.RunId, CultureInfo.InvariantCulture), liveHealth, governor,
                                    token)
                                .ConfigureAwait(false);

                            yield return new AskJoobyStreamItemDto
                            {
                                Kind = "Health",
                                Health = AskJoobyTurnHealthMapper.ToDto(liveHealth, governor.PeakHealthLevel,
                                    governor.PeakHealthEffort)
                            };
                        }

                        continue;
                    case AgentStreamItemKind.Text:
                        replyBuilder.Append(item.Text);

                        yield return new AskJoobyStreamItemDto { Kind = "Text", Text = item.Text };

                        break;
                    case AgentStreamItemKind.Thinking:
                        thinkingBuilder.Append(item.AgentLabel, item.Text);

                        yield return new AskJoobyStreamItemDto
                        {
                            Kind = "Thinking", Text = item.Text, AgentLabel = item.AgentLabel
                        };

                        break;
                    case AgentStreamItemKind.Clarification:
                        clarificationOptions = item.Options is null ? [] : [.. item.Options];
                        clarificationAllowFreeText = item.AllowFreeText;
                        clarificationExclusive = item.Exclusive;

                        replyBuilder.Append(item.Text);

                        if (clarificationOptions.Count == 0)
                        {
                            break;
                        }

                        replyBuilder.Append("\n\n");

                        foreach (var option in clarificationOptions)
                        {
                            replyBuilder.Append($"- {option}\n");
                        }

                        break;
                    default:
                        replyBuilder.Observe(item);

                        var displayText = item.AgentLabel is null ? item.Text : $"[{item.AgentLabel}] {item.Text}";

                        await messageRepository.InsertAsync(
                            new AskJoobyMessage
                            {
                                AskJoobyConversationId = conversationId,
                                RoleId = null,
                                Content = displayText,
                                EntryTypeId = ToEntryType(item.Kind),
                                IconId = (int?)item.Icon,
                                Detail = item.Detail
                            }, token).ConfigureAwait(false);

                        yield return new AskJoobyStreamItemDto
                        {
                            Kind = item.Kind.ToString(), Text = displayText, AgentLabel = item.AgentLabel,
                            Detail = item.Detail, IconId = (int?)item.Icon
                        };

                        break;
                }
            }

            foreach (var pass in thinkingBuilder.CompletedPasses())
            {
                await messageRepository.InsertAsync(
                    new AskJoobyMessage
                    {
                        AskJoobyConversationId = conversationId, RoleId = null,
                        Content = pass,
                        EntryTypeId = AskJoobyMessageRepository.EntryTypeThinking
                    }, token).ConfigureAwait(false);
            }

            var replyText = replyBuilder.ToString();
            var rootRunId = int.Parse(runnable.RunId, CultureInfo.InvariantCulture);

            var streamedLive = clarificationOptions is null && !string.IsNullOrWhiteSpace(replyText);

            var stopReason = stoppedEarly ?? governor.HardReason;
            var wrappedUp = false;

            if (stoppedEarly is null && stopReason == TurnStopReason.UserStopped)
            {
                stopReason = null;
            }

            if (liveTurn is { Forced: true })
            {
                stopReason = TurnStopReason.Cancelled;
            }

            if (clarificationOptions is null && (stoppedEarly is not null || string.IsNullOrWhiteSpace(replyText)))
            {
                var wrapUpText = await WrapUpFromEvidenceAsync(
                        text, replyText, stopReason ?? TurnStopReason.IterationCap, conversationId, rootRunId,
                        WrapUpSeconds, liveTurn?.ForcedToken ?? CancellationToken.None, token)
                    .ConfigureAwait(false);

                var digestUsed = false;

                if (wrapUpText is null && stoppedEarly is not null and not TurnStopReason.Error)
                {
                    wrapUpText = await AskJoobyTurnDigest.BuildAsync(dbContext, rootRunId, token)
                        .ConfigureAwait(false);

                    digestUsed = true;
                }

                if (wrapUpText is not null)
                {
                    await RecordWrapUpEventBestEffortAsync(rootRunId, stopReason ?? TurnStopReason.IterationCap,
                        digestUsed, token).ConfigureAwait(false);

                    stopReason ??= TurnStopReason.IterationCap;
                    wrappedUp = true;

                    if (streamedLive)
                    {
                        var addition = "\n\n" + wrapUpText;

                        yield return new AskJoobyStreamItemDto { Kind = "Text", Text = addition };

                        replyText += addition;
                    }
                    else
                    {
                        replyText = wrapUpText;
                    }
                }
                else if (stoppedEarly == TurnStopReason.Error && string.IsNullOrWhiteSpace(replyText))
                {
                    yield return new AskJoobyStreamItemDto
                    {
                        Kind = "Error", Text = "Jooby hit a snag mid-reply -- unlucky, try again in a moment."
                    };

                    yield break;
                }
            }

            if (liveTurn is { Forced: true })
            {
                stopReason = TurnStopReason.Cancelled;
            }

            if (stoppedEarly is not null and not TurnStopReason.Error)
            {
                await CloseRootRunBestEffortAsync(rootRunId, AskJoobyRunStatus.Completed, replyText, token)
                    .ConfigureAwait(false);
            }

            if (stopReason is { } endedBecause)
            {
                var wrapUpBanner = TurnGovernorMessages.Banner(endedBecause);

                if (log.IsWarnEnabled)
                {
                    log.Warn($"AskJoobyConversation.SendMessage: turn ended early id={conversationId} " +
                             $"user={userName} runId={rootRunId} reason={endedBecause} " +
                             $"modelCalls={governor.ModelCalls} wrappedUp={wrappedUp}");
                }

                yield return new AskJoobyStreamItemDto { Kind = "Step", Text = wrapUpBanner };

                await messageRepository.InsertAsync(
                    new AskJoobyMessage
                    {
                        AskJoobyConversationId = conversationId, RoleId = null, Content = wrapUpBanner,
                        EntryTypeId = AskJoobyMessageRepository.EntryTypeStep
                    }, token).ConfigureAwait(false);
            }

            await recorder!.RecordStopReasonAsync(runnable.RunId,
                    (int)(stopReason ?? TurnStopReason.Completed), token)
                .ConfigureAwait(false);

            await WriteHealthFlagsBestEffortAsync(rootRunId, stopReason, token).ConfigureAwait(false);

            if (governor.HealthEnabled)
            {
                governor.TryTakeHealthChange(out var finalHealth);

                await PersistTurnHealthBestEffortAsync(rootRunId, finalHealth, governor, token).ConfigureAwait(false);

                yield return new AskJoobyStreamItemDto
                {
                    Kind = "Health",
                    Health = AskJoobyTurnHealthMapper.ToDto(finalHealth, governor.PeakHealthLevel,
                        governor.PeakHealthEffort)
                };
            }

            var resumeStored = stopReason is { } endedEarly && endedEarly != TurnStopReason.Completed
                                                            && ResumeEnabled
                                                            && await AskJoobyResumeStore.SaveAsync(dbContext, log,
                                                                    rootRunId, turnActivity, ResumeDigestCharacters,
                                                                    token)
                                                                .ConfigureAwait(false);

            if (string.IsNullOrWhiteSpace(replyText))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"AskJoobyConversation.SendMessage: run completed with no reply text " +
                             $"id={conversationId} user={userName} runId={rootRunId}");
                }

                replyText = strings[AskJoobyConversationResources.EmptyReply];
            }
            else if (enableValidation && !wrappedUp)
            {
                var conversationDocs = await retrievedDocsQuery.ExecuteAsync(conversationId, token)
                    .ConfigureAwait(false);

                var docs = ValidationDocs.Compact(conversationDocs);

                var toolEvidence = await BuildToolEvidenceAsync(conversationId, rootRunId, token)
                    .ConfigureAwait(false);

                var systemContext = SystemContextTool.Describe(parsedPageContext);
                var validationRunId = rootRunId.ToString(CultureInfo.InvariantCulture);

                async Task PersistStepAsync(string stepText,
                    byte entryType = AskJoobyMessageRepository.EntryTypeStep)
                {
                    await messageRepository.InsertAsync(
                        new AskJoobyMessage
                        {
                            AskJoobyConversationId = conversationId, RoleId = null, Content = stepText,
                            EntryTypeId = entryType
                        }, token).ConfigureAwait(false);
                }

                var validationBanner = $"Passing this to {validatorLabel} to check my work.";

                yield return new AskJoobyStreamItemDto
                    { Kind = "Validation", Text = validationBanner, Detail = replyText };

                await messageRepository.InsertAsync(
                    new AskJoobyMessage
                    {
                        AskJoobyConversationId = conversationId, RoleId = null, Content = validationBanner,
                        EntryTypeId = AskJoobyMessageRepository.EntryTypeValidation
                    }, token).ConfigureAwait(false);

                var onTaskCheck = OnTaskCheck;
                var turnPlan = turnActivity.PlanOf(null).Current;
                var planForValidator = OnTaskNote.PlanForValidator(turnPlan);
                var turnQuestion = resume?.PriorAsk ?? text;

                var validateTask = ResponseValidator.BuildTask(turnQuestion, docs, replyText, toolEvidence,
                    systemContext, onTaskCheck, planForValidator,
                    [.. exportSink.Files.Select(file => file.Name)]);

                var validateOutcome = new SubAgentOutcome();

                await foreach (var dto in ForwardSubAgentStreamAsync(
                                   RunValidatorSubAgentStreamingAsync(recorder, validationChatClient, conversationId,
                                       validationRunId, validateTask, validateOutcome, retrievedBiteLedger, token),
                                   conversationId, token).ConfigureAwait(false))
                {
                    yield return dto;
                }

                var (validateOutput, validateError) = (validateOutcome.Result, validateOutcome.Error);
                var validation = validateOutput is null ? null : ResponseValidator.ParseResult(validateOutput);
                var judgedOnTask = validation;

                string outcomeStep;

                if (validation is null)
                {
                    outcomeStep = $"{validatorLabel} never picked up this time -- going with " +
                                  $"the first draft. ({validateError})";
                }
                else if (validation.Approved)
                {
                    outcomeStep = $"{validatorLabel} checked it against the Pasture -- holds up.";
                }
                else if (validation.FailureKind == ValidationFailureKind.Omission)
                {
                    outcomeStep = $"{validatorLabel} found a gap the docs don't cover, noting it...";
                }
                else
                {
                    outcomeStep = $"{validatorLabel} found something to fix, sending it back to the agent " +
                                  "to revise...";
                }

                if (validateOutcome.Hurried && validation is not null)
                {
                    outcomeStep += $" ({validatorLabel} was told to stop searching and decide, to stay in time.)";
                }

                yield return new AskJoobyStreamItemDto
                    { Kind = "Validation", Text = outcomeStep, Detail = validation?.Feedback };

                await PersistStepAsync(outcomeStep, AskJoobyMessageRepository.EntryTypeValidation)
                    .ConfigureAwait(false);

                if (validation is null)
                {
                    replyText = replyText + "\n\n" + ValidationNoteMarkerStart +
                                $"**Not checked.** {validatorLabel} did not finish, so nothing above has been " +
                                "verified." + ValidationNoteMarkerEnd;
                }

                switch (validation)
                {
                    case { Approved: false, FailureKind: ValidationFailureKind.Omission }:
                        replyText = replyText + "\n\n" + ValidationNoteMarkerStart +
                                    "Jadek checked this against the docs and couldn't confirm " +
                                    "everything here. This records what the docs are silent on, not a " +
                                    "finding that anything above is wrong:\n\n" + validation.Feedback! +
                                    UnverifiedNotRefuted + ValidationNoteMarkerEnd;

                        const string omissionStep = "The docs genuinely don't cover part of this -- added a note " +
                                                    "rather than guessing or re-searching the same ground.";

                        yield return new AskJoobyStreamItemDto { Kind = "Step", Text = omissionStep };
                        await PersistStepAsync(omissionStep).ConfigureAwait(false);

                        break;
                    case { Approved: false }:
                        const string reviseHandoffStep = "Handing this over to the agent now...";

                        yield return new AskJoobyStreamItemDto
                            { Kind = "Revision", Text = reviseHandoffStep, Detail = validation.Feedback };

                        await PersistStepAsync(reviseHandoffStep, AskJoobyMessageRepository.EntryTypeRevision)
                            .ConfigureAwait(false);

                        var draft = replyText;
                        var feedback = validation.Feedback!;
                        var revisionsMade = 0;
                        string? revisedText = null;
                        string? reviseError = null;
                        ValidationResult? revisedValidation = null;
                        string? revalidateError = null;
                        var revisionAccepted = false;

                        while (revisionsMade < MaxRevisionsPerTurn)
                        {
                            revisionsMade++;

                            var reviseTask = ResponseReviser.BuildTask(
                                turnQuestion, docs, draft, feedback, toolEvidence);

                            var reviseOutcome = new SubAgentOutcome();

                            await foreach (var dto in ForwardSubAgentStreamAsync(
                                               RunWorkerReviseSubAgentStreamingAsync(recorder, conversationId,
                                                   validationRunId, reviseTask, exportSink, reviseOutcome,
                                                   retrievedBiteLedger, turnQuestion, token),
                                               conversationId, token).ConfigureAwait(false))
                            {
                                yield return dto;
                            }

                            (revisedText, reviseError) = (reviseOutcome.Result, reviseOutcome.Error);
                            revisedValidation = null;
                            revalidateError = null;

                            if (revisedText is null)
                            {
                                break;
                            }

                            var revalidateHandoffStep =
                                $"Handing the revision back to {validatorLabel} for a second check...";

                            yield return new AskJoobyStreamItemDto
                                { Kind = "Revision", Text = revalidateHandoffStep, Detail = revisedText };

                            await PersistStepAsync(revalidateHandoffStep, AskJoobyMessageRepository.EntryTypeRevision)
                                .ConfigureAwait(false);

                            var revalidateTask = ResponseValidator.BuildTask(turnQuestion, docs, revisedText,
                                toolEvidence, systemContext, onTaskCheck, planForValidator,
                                [.. exportSink.Files.Select(file => file.Name)]);

                            var revalidateOutcome = new SubAgentOutcome();

                            await foreach (var dto in ForwardSubAgentStreamAsync(
                                               RunValidatorSubAgentStreamingAsync(recorder, validationChatClient,
                                                   conversationId,
                                                   validationRunId, revalidateTask, revalidateOutcome,
                                                   retrievedBiteLedger, token),
                                               conversationId, token).ConfigureAwait(false))
                            {
                                yield return dto;
                            }

                            var (revalidateOutput, error) = (revalidateOutcome.Result, revalidateOutcome.Error);
                            revalidateError = error;

                            revisedValidation = revalidateOutput is null
                                ? null
                                : ResponseValidator.ParseResult(revalidateOutput);

                            if (revisedValidation is { Approved: true })
                            {
                                revisionAccepted = true;

                                break;
                            }

                            if (revisedValidation is null || revisionsMade >= MaxRevisionsPerTurn)
                            {
                                break;
                            }

                            draft = revisedText;
                            feedback = revisedValidation.Feedback ?? feedback;
                        }

                        string revisionStep;

                        if (revisedText is null)
                        {
                            revisionStep = $"Couldn't get a revised draft -- going with the original. ({reviseError})";
                        }
                        else if (revisionAccepted)
                        {
                            replyText = revisedText;
                            revisionStep = "Revised and re-checked -- solid now.";
                            judgedOnTask = revisedValidation;
                        }
                        else
                        {
                            replyText = revisedText + "\n\n" + ValidationNoteMarkerStart +
                                        "Jadek made a second check against the docs and still " +
                                        "couldn't confirm everything here:\n\n" +
                                        (revisedValidation?.Feedback ?? $"(a second check couldn't be completed: " +
                                            $"{revalidateError})") +
                                        UnverifiedNotRefuted + ValidationNoteMarkerEnd;

                            revisionStep = revisedValidation is null
                                ? $"Revised, but a second check couldn't be completed -- see the note below. " +
                                  $"({revalidateError})"
                                : "Revised, but a second check still couldn't confirm everything -- see the note " +
                                  "below.";

                            judgedOnTask = revisedValidation;
                        }

                        yield return new AskJoobyStreamItemDto { Kind = "Step", Text = revisionStep };
                        await PersistStepAsync(revisionStep).ConfigureAwait(false);

                        break;
                }

                if (onTaskCheck && judgedOnTask is { AddressesAsk: not AskAddressed.Unknown } verdict)
                {
                    await AskJoobyServiceTurnEvent.RecordAsync(dbContext, log, tenantRegistryId, rootRunId,
                        AskJoobyTurnEventKind.OnTaskVerdict, JsonSerializer.Serialize(new
                        {
                            addresses = verdict.AddressesAsk.ToString(),
                            unaddressedSteps = verdict.UnaddressedSteps ?? [],
                            hadPlan = turnPlan is not null
                        }), userName, token).ConfigureAwait(false);

                    if (verdict.AddressesAsk is AskAddressed.Partial or AskAddressed.No)
                    {
                        replyText = replyText + "\n\n" + ValidationNoteMarkerStart +
                                    OnTaskNote.Build(verdict.AddressesAsk,
                                        OnTaskNote.UnaddressedStepTexts(turnPlan, verdict.UnaddressedSteps)) +
                                    ValidationNoteMarkerEnd;

                        var offAskStep = verdict.AddressesAsk == AskAddressed.No
                            ? "The check found this does not address what was asked -- added a note."
                            : "The check found this addresses only part of what was asked -- added a note.";

                        yield return new AskJoobyStreamItemDto { Kind = "Step", Text = offAskStep };
                        await PersistStepAsync(offAskStep).ConfigureAwait(false);

                        await WriteHealthFlagsBestEffortAsync(rootRunId, stopReason, token).ConfigureAwait(false);
                    }
                }
            }

            var conversationFiles = await fileRepository.ListByConversationAsync(conversationId, token)
                .ConfigureAwait(false);
            var unattached = AttachmentClaims.UnattachedFiles(replyText,
                conversationFiles.Select(file => file.Name).Concat(exportSink.Files.Select(file => file.Name)));

            if (unattached.Count > 0)
            {
                replyText = replyText + "\n\n" + ValidationNoteMarkerStart + AttachmentClaims.Note(unattached) +
                            ValidationNoteMarkerEnd;
            }

            var savedMessage = await InsertMessageAsync(
                new AskJoobyMessage
                {
                    AskJoobyConversationId = conversationId, RoleId = (byte)AskJoobyMessageRole.Assistant,
                    Content = replyText,
                    AskJoobyRunId = rootRunId
                }, token).ConfigureAwait(false);

            await conversationRepository.TouchAsync(conversationId, token).ConfigureAwait(false);

            var exportedFiles = exportSink.Files;

            var attachments = exportedFiles.Count == 0
                ? []
                : exportedFiles.Select(f => new AskJoobyMessageAttachmentDto
                {
                    Id = f.Id, Name = f.Name, Kind = nameof(AskJoobyFileKind.Export)
                }).ToList();

            if (exportedFiles.Count > 0)
            {
                await fileRepository.AttachToMessageAsync(
                        [.. exportedFiles.Select(f => f.Id)], savedMessage.Id, token: token)
                    .ConfigureAwait(false);
            }

            yield return new AskJoobyStreamItemDto
            {
                Kind = "Text", Text = replyText, Replace = true, MessageId = savedMessage.Id,
                Attachments = attachments
            };

            if (clarificationOptions is { Count: > 0 })
            {
                yield return new AskJoobyStreamItemDto
                {
                    Kind = "Clarification", Options = clarificationOptions, AllowFreeText = clarificationAllowFreeText,
                    Exclusive = clarificationExclusive
                };
            }

            guidanceExchange?.Release(conversationId.ToString(CultureInfo.InvariantCulture));

            foreach (var approval in ToolApprovalLedger.Shared.Pending(
                         conversationId.ToString(CultureInfo.InvariantCulture), userName,
                         tenantRegistryId))
            {
                yield return new AskJoobyStreamItemDto
                {
                    Kind = "Approval", ApprovalId = approval.Id, AgentLabel = approval.ToolName,
                    Detail = approval.ArgumentsJson,
                    Text = strings[AskJoobyConversationResources.ApprovalSummary, approval.ToolName]
                };
            }

            if (resumeStored)
            {
                yield return new AskJoobyStreamItemDto { Kind = "Resume", ResumeFromRunId = rootRunId };
            }

            var runStats = await BuildRunStatsAsync(conversationId, [rootRunId], token).ConfigureAwait(false);

            if (runStats.TryGetValue(rootRunId, out var replyStats))
            {
                yield return new AskJoobyStreamItemDto
                {
                    Kind = "Stats", InputTokens = replyStats.InputTokens, OutputTokens = replyStats.OutputTokens,
                    CachedInputTokens = replyStats.CachedInputTokens,
                    DurationMs = replyStats.DurationMs,
                    JoobrikCount = replyStats.JoobrikCount,
                    DistinctJoobrikCount = replyStats.DistinctJoobrikCount,
                    TotalCost = replyStats.TotalCost
                };

                await PersistTurnCostAsync(rootRunId, replyStats, token).ConfigureAwait(false);
            }

            if (enableSuggestions && clarificationOptions is null && !string.IsNullOrWhiteSpace(replyText))
            {
                var suggestions = await GenerateSuggestionsAsync(replyText, token).ConfigureAwait(false);

                if (suggestions.Count > 0)
                {
                    yield return new AskJoobyStreamItemDto { Kind = "Suggestions", Suggestions = suggestions };
                }
            }

            op.Entity(conversationId);
            op.Updated();

            await ScheduleCompactionAsync(conversationId, rootRunId, token).ConfigureAwait(false);

            if (log.IsInfoEnabled)
            {
                log.Info($"AskJoobyConversation.SendMessage: completed id={conversationId} user={userName}");
            }
        }

        public async Task<List<AskJoobyPendingApprovalDto>> ListApprovalsAsync(
            [Description("The conversation's Id.")]
            int conversationId,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("AskJoobyConversation", "ListApprovals", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            try
            {
                EnsurePermitted("AskJoobyConversation.ListApprovals");

                var conversation = await conversationRepository.GetByIdAsync(conversationId, token)
                    .ConfigureAwait(false);

                if (conversation is null)
                {
                    throw new NotFoundException(strings[AskJoobyConversationResources.NotFound]);
                }

                await RestoreApprovalsAsync(conversationId, token).ConfigureAwait(false);

                var approvals = ToolApprovalLedger.Shared.Pending(
                        conversationId.ToString(CultureInfo.InvariantCulture), userName,
                        tenantRegistryId)
                    .Select(approval => new AskJoobyPendingApprovalDto
                    {
                        Id = approval.Id,
                        ToolName = approval.ToolName,
                        ArgumentsJson = approval.ArgumentsJson,
                        Summary = strings[AskJoobyConversationResources.ApprovalSummary, approval.ToolName]
                    })
                    .ToList();

                op.Entity(conversationId);
                op.Rows(approvals.Count);

                return approvals;
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (NotFoundException)
            {
                op.Outcome("notfound");
                throw;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                op.Error(ex);
                log.Error($"AskJoobyConversation.ListApprovals: unexpected failure id={conversationId} " +
                          $"user={userName}", ex);
                throw;
            }
        }

        public async Task DecideApprovalAsync(
            [Description("The conversation's Id.")]
            int conversationId,
            [Description("The approval's id, as streamed in the Approval item.")]
            string approvalId,
            [Description("True to approve the change, false to decline it.")]
            bool approve,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("AskJoobyConversation", "DecideApproval", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            try
            {
                EnsurePermitted("AskJoobyConversation.DecideApproval");

                var conversation = await conversationRepository.GetByIdAsync(conversationId, token)
                    .ConfigureAwait(false);

                if (conversation is null)
                {
                    throw new NotFoundException(strings[AskJoobyConversationResources.NotFound]);
                }

                await RestoreApprovalsAsync(conversationId, token).ConfigureAwait(false);

                var result = ToolApprovalLedger.Shared.Decide(approvalId,
                    conversationId.ToString(CultureInfo.InvariantCulture), userName,
                    tenantRegistryId, approve);

                if (result != ToolApprovalDecisionResult.Recorded)
                {
                    op.Outcome("notfound");

                    throw new NotFoundException(strings[AskJoobyConversationResources.ApprovalNotFound]);
                }

                op.Entity(conversationId);
                op.Updated();
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (NotFoundException)
            {
                op.Outcome("notfound");
                throw;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                op.Error(ex);
                log.Error($"AskJoobyConversation.DecideApproval: unexpected failure id={conversationId} " +
                          $"user={userName}", ex);
                throw;
            }
        }

        [Description("Sends a message to Jooby while a run is already running for this conversation -- " +
                     "persisted to the transcript exactly like any other message, with a best-effort, " +
                     "no-guarantee attempt to surface it to the running run before it finishes. Not idempotent.")]
        [ServiceOperation("AskJoobyConversationSendNudge", OperationKind.Write, Idempotent = false)]
        public async Task SendNudgeAsync(
            [Description("The conversation's Id.")]
            int conversationId,
            [Description("The message text to send while Jooby is already replying.")]
            string text,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("AskJoobyConversation", "SendNudge", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            if (log.IsInfoEnabled)
            {
                log.Info($"AskJoobyConversation.SendNudge: entry id={conversationId} user={userName}");
            }

            try
            {
                EnsurePermitted("AskJoobyConversation.SendMessage");

                var conversation = await conversationRepository.GetByIdAsync(conversationId, token)
                    .ConfigureAwait(false);

                if (conversation is null)
                {
                    throw new NotFoundException(strings[AskJoobyConversationResources.NotFound]);
                }

                var agentGuardRules = await LoadAgentGuardRulesAsync(token).ConfigureAwait(false);

                var injectionFinding = await AskJoobyInjectionGuard.CheckAsync(
                        text, permissionValidation.Landlord, agentGuardRules,
                        await LastReplyAsync(conversationId, token).ConfigureAwait(false))
                    .ConfigureAwait(false);

                if (injectionFinding is not null)
                {
                    await guardRejectionRepository.InsertAsync(new AskJoobyAgentGuardRejection
                    {
                        AskJoobyConversationId = conversationId,
                        TenantRegistryId = tenantRegistryId,
                        PhaseId = MapGuardPhase(injectionFinding.Phase),
                        PipelineName = injectionFinding.PipelineName,
                        RuleName = injectionFinding.RuleName,
                        Reason = injectionFinding.Reason,
                        ActionId = MapGuardAction(injectionFinding.Action),
                        CreatedUser = userName
                    }, token).ConfigureAwait(false);

                    op.Outcome("guard-rejected");

                    return;
                }

                await InsertMessageAsync(
                    new AskJoobyMessage
                    {
                        AskJoobyConversationId = conversationId, RoleId = (byte)AskJoobyMessageRole.User,
                        Content = text, IsNudge = true
                    }, token).ConfigureAwait(false);

                await DeliverGuidanceBestEffortAsync(conversationId, text,
                        turnTracker?.IsRunning(conversationId.ToString(CultureInfo.InvariantCulture)) ?? false, token)
                    .ConfigureAwait(false);

                op.Entity(conversationId);
                op.Updated();

                if (log.IsInfoEnabled)
                {
                    log.Info($"AskJoobyConversation.SendNudge: completed id={conversationId} user={userName}");
                }
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (NotFoundException)
            {
                op.Outcome("notfound");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);

                log.Error($"AskJoobyConversation.SendNudge: unexpected failure id={conversationId} " +
                          $"user={userName}", ex);

                throw;
            }
        }

        [Description("Opens a brand-new conversation with Jooby speaking first -- introducing itself and " +
                     "sharing live stats about the Pasture, Trails, Saltlicks, Joobriks, and Yokes. A no-op " +
                     "if the conversation already has any messages. Not idempotent.")]
        [ServiceOperation("AskJoobyConversationStart", OperationKind.Write, Idempotent = false)]
        public async IAsyncEnumerable<AskJoobyStreamItemDto> StartConversationAsync(
            [Description("The conversation's Id.")]
            int conversationId,
            [Description("A small JSON object describing the Jube page the caller is currently on, if " +
                         "opened from the floating widget (pageName, state, and optionally a record) -- " +
                         "silently included as context for Jooby, never shown or persisted verbatim.")]
            string? pageContext,
            [Description("Whether AskJooby has a usable inference backend configured. When false, Jooby " +
                         "opens with a static status message instead of attempting a live reply.")]
            bool hasInferenceBackend,
            [EnumeratorCancellation] CancellationToken token = default)
        {
            IDisposable? slot = null;

            if (hasInferenceBackend && !AskJoobyRateLimiter.TryBegin(tenantRegistryId, userName,
                    AskJoobyRateLimits.From(settings), DateTime.UtcNow, out slot))
            {
                throw new RateLimitedException(strings[AskJoobyConversationResources.RateLimited]);
            }

            using (slot)
            {
                await foreach (var item in StartConversationCoreAsync(conversationId, pageContext, hasInferenceBackend,
                                   token).ConfigureAwait(false))
                {
                    yield return item;
                }
            }
        }

        private async IAsyncEnumerable<AskJoobyStreamItemDto> StartConversationCoreAsync(
            int conversationId,
            string? pageContext,
            bool hasInferenceBackend,
            [EnumeratorCancellation] CancellationToken token = default)
        {
            EnsurePermitted("AskJoobyConversation.Start");

            var conversation = await conversationRepository.GetByIdAsync(conversationId, token)
                .ConfigureAwait(false);

            if (conversation is null)
            {
                throw new NotFoundException(strings[AskJoobyConversationResources.NotFound]);
            }

            using var affinity = ModelAffinityScope.Begin(conversation.Guid.ToString());

            using var op = OperationScope.Start("AskJoobyConversation", "Start", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            var existingEntries = await messageRepository.ListEntriesByConversationAsync(conversationId, token)
                .ConfigureAwait(false);

            if (existingEntries.Count > 0)
            {
                op.Outcome("already-started");
                yield break;
            }

            var stats = await BuildStartupStatsAsync(token).ConfigureAwait(false);

            if (!hasInferenceBackend)
            {
                var fallback = string.Format(strings[AskJoobyConversationResources.NoInferenceBackend],
                    stats.Bites.ToString("N0"), stats.Trails.ToString("N0"), stats.Saltlicks.ToString("N0"),
                    stats.Joobriks.ToString("N0"), stats.Yokes.ToString("N0"));

                await InsertMessageAsync(new AskJoobyMessage
                {
                    AskJoobyConversationId = conversationId, RoleId = (byte)AskJoobyMessageRole.Assistant,
                    Content = fallback
                }, token).ConfigureAwait(false);

                await conversationRepository.TouchAsync(conversationId, token).ConfigureAwait(false);
                yield return new AskJoobyStreamItemDto { Kind = "Text", Text = fallback };

                op.Entity(conversationId);
                op.Updated();
                yield break;
            }

            var parsedPageContext = ParsePageContext(pageContext);

            if (parsedPageContext is null)
            {
                var canned = BuildCannedGreeting(stats);

                await InsertMessageAsync(new AskJoobyMessage
                {
                    AskJoobyConversationId = conversationId, RoleId = (byte)AskJoobyMessageRole.Assistant,
                    Content = canned
                }, token).ConfigureAwait(false);

                await conversationRepository.TouchAsync(conversationId, token).ConfigureAwait(false);
                yield return new AskJoobyStreamItemDto { Kind = "Text", Text = canned };

                op.Entity(conversationId);
                op.Updated();
                yield break;
            }

            var instruction = BuildOpeningInstruction(stats, true);

            using var turnScope = turnTracker?.Begin(conversationId.ToString(CultureInfo.InvariantCulture));

            IRunnableAgent? runnable = null;
            IIsolatedRunScope? topLevelScope = null;
            var delegationChannel = Channel.CreateUnbounded<AgentStreamItem>();
            await LoadPromptAdditionsAsync(token).ConfigureAwait(false);
            var isolatedRunScopeFactory = BuildIsolatedRunScopeFactory(conversationId);
            var exportSink = new ExportSink();
            Exception? setupFailure = null;

            try
            {
                var recorder = new AskJoobyRunRecorder(runRepository, toolCallRepository, modelCallRepository,
                    embeddingCallRepository, rerankCallRepository, webSearchCallRepository,
                    openCorporatesCallRepository, conversationId, tenantRegistryId, userName, RunStamp,
                    new AskJoobyTurnEventRepository(dbContext), promptAdditionSet.Hash);

                topLevelScope = isolatedRunScopeFactory is null
                    ? null
                    : await isolatedRunScopeFactory.CreateAsync(token).ConfigureAwait(false);

                var topLevelRecorder = topLevelScope?.Recorder ?? recorder;

                var ragClient = topLevelScope?.Rag ?? new AskJoobyRagClient(ragQuery, embeddingGenerator, ragReranker,
                    new GetAskJoobyRagChunkByHashQuery(dbContext),
                    new GetAskJoobyRagChunkByParentHashQuery(dbContext), ragCandidateCount, rerankMinScore,
                    promotionBudgetCharacters, ragMaxCandidateCharacters,
                    corpusNotice: RagCorpusLoadingNotice.Create(dbContext, stringLocalizerFactory, log));

                var memoryClient = topLevelScope?.Memory ?? new AskJoobyMemoryClient(
                    memoryRepository, memoryQuery, tenantRegistryId, userName, embeddingGenerator, conversationId,
                    guardRejectionRepository);

                var historyClient = topLevelScope?.History ?? new AskJoobyConversationHistoryClient(
                    historyQuery, tenantRegistryId, userName, embeddingGenerator);

                var sqlQueryClient = topLevelScope?.SqlQuery;
                var cacheClient = topLevelScope?.Cache;
                var exportClient = topLevelScope?.Export;
                var scriptExecutionClient = topLevelScope?.ScriptExecution;

                var runContext = new RunContext(
                    topLevelRecorder, conversationId.ToString(CultureInfo.InvariantCulture), null,
                    permissionValidation.Validate, RagTopK: ragTopK, RagMinScore: ragMinScore,
                    PromptAdditions: promptAdditionSet.Items,
                    AgentGuardRules: await LoadAgentGuardRulesAsync(token),
                    DelegationChannel: delegationChannel.Writer, MaxFanOut: maxFanOut,
                    IsolatedRunScopeFactory: isolatedRunScopeFactory, ExportSink: exportSink,
                    IsLandlord: permissionValidation.Landlord,
                    ChartRenderer: chartRenderer,
                    DemoDatasets: demoDatasets,
                    WebSearch: webSearchClient,
                    WebSearchMaxResults: webSearchMaxResults,
                    WebSearchDepth: webSearchDepth,
                    WebSearchAnswerMode: webSearchAnswerMode,
                    WebSearchRawContentMode: webSearchRawContentMode,
                    OpenCorporates: openCorporatesClient,
                    OpenCorporatesMaxResults: openCorporatesMaxResults,
                    AgentIdleTimeoutSeconds: AgentIdleTimeoutSeconds,
                    TokenBudget: tokenBudget, AgentTokenBudget: agentTokenBudget,
                    TurnActivity: turnActivity,
                    RepeatedTools: repeatedTools,
                    GuidanceExchange: guidanceExchange,
                    MaxOutputTokens: MaxOutputTokens,
                    RecordPromptPrefixHash: RecordPromptPrefixHash,
                    DisableThinkingExplicitly: DisableThinkingExplicitly,
                    ThinkingDialect: ThinkingDialect,
                    ServiceBoundTools: BuildServiceBoundTools(token, cacheClient),
                    AutoSnapshot: BuildAutoSnapshot(),
                    ApprovalGate: BuildApprovalGate(conversationId),
                    CompactedHistory: BuildCompactedHistoryClient(conversationId),
                    MaxDepth: MaxSpawnDepth,
                    MaxIterationsPerRequest: MaxIterationsPerRequest,
                    LoggerFactory: loggerFactory,
                    GuardRejectionLedger: topLevelScope?.GuardRejectionLedger
                                          ?? new AskJoobyPersistedGuardRejectionLedger(
                                              guardRejectionRepository, conversationId, tenantRegistryId, userName),
                    PageContext: parsedPageContext);

                runnable = await RunnableFactory.CreateAsync(
                        "general", chatClient, ragClient, memoryClient, historyClient, instruction, 0, runContext,
                        sqlQueryClient, cacheClient, exportClient, scriptExecutionClient, token)
                    .ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                if (topLevelScope is not null)
                {
                    await topLevelScope.DisposeAsync().ConfigureAwait(false);
                }

                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                setupFailure = ex;
            }

            if (setupFailure is not null)
            {
                if (topLevelScope is not null)
                {
                    await topLevelScope.DisposeAsync().ConfigureAwait(false);
                }

                op.Error(setupFailure);

                log.Error($"AskJoobyConversation.Start: failed to start id={conversationId} user={userName}",
                    setupFailure);

                yield break;
            }

            await using var topLevelScopeDisposer = topLevelScope;
            var replyBuilder = new ReplyDraft();
            var thinkingBuilder = new ThinkingPassBuffer();

            await using var enumerator = MergeDelegatedStreamAsync(
                    runnable!, [new ChatMessage(ChatRole.User, instruction)], delegationChannel, token)
                .GetAsyncEnumerator(token);

            while (true)
            {
                AgentStreamItem? item = null;
                Exception? streamFailure = null;

                try
                {
                    if (!await enumerator.MoveNextAsync().ConfigureAwait(false))
                    {
                        break;
                    }

                    item = enumerator.Current;
                }
                catch (OperationCanceledException)
                {
                    op.Outcome("cancelled");
                    throw;
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    streamFailure = ex;
                }

                if (streamFailure is not null)
                {
                    op.Error(streamFailure);

                    log.Error(
                        $"AskJoobyConversation.Start: streaming failed id={conversationId} user={userName}",
                        streamFailure);

                    yield break;
                }

                if (item!.Kind == AgentStreamItemKind.Error)
                {
                    op.Error(new InvalidOperationException(item.Text));

                    log.Error($"AskJoobyConversation.Start: run reported an error id={conversationId} " +
                              $"user={userName}: {item.Text}");

                    yield break;
                }

                // ReSharper disable once SwitchStatementMissingSomeEnumCasesNoDefault, SwitchStatementHandlesSomeKnownEnumValuesWithDefault, SwitchExpressionHandlesSomeKnownEnumValuesWithExceptionInDefault
                switch (item.Kind)
                {
                    case AgentStreamItemKind.Text:
                        replyBuilder.Append(item.Text);
                        break;
                    case AgentStreamItemKind.Thinking:
                        thinkingBuilder.Append(item.AgentLabel, item.Text);
                        break;
                    default:
                        replyBuilder.Observe(item);

                        var displayText = item.AgentLabel is null ? item.Text : $"[{item.AgentLabel}] {item.Text}";

                        await messageRepository.InsertAsync(
                            new AskJoobyMessage
                            {
                                AskJoobyConversationId = conversationId,
                                RoleId = null,
                                Content = displayText,
                                EntryTypeId = ToEntryType(item.Kind),
                                IconId = (int?)item.Icon,
                                Detail = item.Detail
                            }, token).ConfigureAwait(false);

                        yield return new AskJoobyStreamItemDto
                        {
                            Kind = item.Kind.ToString(), Text = displayText, AgentLabel = item.AgentLabel,
                            Detail = item.Detail, IconId = (int?)item.Icon
                        };

                        continue;
                }

                yield return new AskJoobyStreamItemDto { Kind = item.Kind.ToString(), Text = item.Text };
            }

            foreach (var pass in thinkingBuilder.CompletedPasses())
            {
                await messageRepository.InsertAsync(
                    new AskJoobyMessage
                    {
                        AskJoobyConversationId = conversationId, RoleId = null,
                        Content = pass,
                        EntryTypeId = AskJoobyMessageRepository.EntryTypeThinking
                    }, token).ConfigureAwait(false);
            }

            var replyText = replyBuilder.ToString();
            var rootRunId = int.Parse(runnable!.RunId, CultureInfo.InvariantCulture);
            var wasEmptyReply = string.IsNullOrWhiteSpace(replyText);

            if (wasEmptyReply)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"AskJoobyConversation.Start: run completed with no reply text " +
                             $"id={conversationId} user={userName} runId={rootRunId}");
                }

                replyText = strings[AskJoobyConversationResources.EmptyReply];
            }

            var savedMessage = await InsertMessageAsync(
                new AskJoobyMessage
                {
                    AskJoobyConversationId = conversationId, RoleId = (byte)AskJoobyMessageRole.Assistant,
                    Content = replyText,
                    AskJoobyRunId = rootRunId
                }, token).ConfigureAwait(false);

            if (exportSink.Files.Count > 0)
            {
                await fileRepository.AttachToMessageAsync(
                        [.. exportSink.Files.Select(f => f.Id)], savedMessage.Id, token: token)
                    .ConfigureAwait(false);
            }

            if (wasEmptyReply)
            {
                yield return new AskJoobyStreamItemDto
                {
                    Kind = "Text", Text = replyText, MessageId = savedMessage.Id
                };
            }

            await conversationRepository.TouchAsync(conversationId, token).ConfigureAwait(false);

            var runStats = await BuildRunStatsAsync(conversationId, [rootRunId], token).ConfigureAwait(false);

            if (runStats.TryGetValue(rootRunId, out var replyStats))
            {
                yield return new AskJoobyStreamItemDto
                {
                    Kind = "Stats", InputTokens = replyStats.InputTokens, OutputTokens = replyStats.OutputTokens,
                    CachedInputTokens = replyStats.CachedInputTokens,
                    DurationMs = replyStats.DurationMs,
                    JoobrikCount = replyStats.JoobrikCount,
                    DistinctJoobrikCount = replyStats.DistinctJoobrikCount,
                    TotalCost = replyStats.TotalCost
                };

                await PersistTurnCostAsync(rootRunId, replyStats, token).ConfigureAwait(false);
            }

            op.Entity(conversationId);
            op.Updated();

            if (log.IsInfoEnabled)
            {
                log.Info($"AskJoobyConversation.Start: completed id={conversationId} user={userName}");
            }
        }

        private static async IAsyncEnumerable<AgentStreamItem> StreamSubAgentAsync(
            IRunnableAgent subRunnable, string task, SubAgentOutcome outcome, ILog log, string logContext,
            int subAgentTimeoutSeconds, [EnumeratorCancellation] CancellationToken token)
        {
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(token);
            timeoutCts.CancelAfter(TimeSpan.FromSeconds(subAgentTimeoutSeconds));

            var subChannel = Channel.CreateUnbounded<AgentStreamItem>();
            var replyBuilder = new ReplyDraft();

            var enumerator = MergeDelegatedStreamAsync(
                    subRunnable, [new ChatMessage(ChatRole.User, task)], subChannel, timeoutCts.Token)
                .GetAsyncEnumerator(timeoutCts.Token);

            await using var release = new SubStreamLease(enumerator, outcome, log, logContext);

            while (true)
            {
                AgentStreamItem? item = null;
                Exception? failure = null;

                try
                {
                    var move = enumerator.MoveNextAsync().AsTask();
                    release.Pending = move;

                    if (!await move.WaitAsync(timeoutCts.Token).ConfigureAwait(false))
                    {
                        break;
                    }

                    item = enumerator.Current;
                }
                catch (OperationCanceledException) when (!token.IsCancellationRequested)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn($"{logContext}: timed out after {subAgentTimeoutSeconds}s");
                    }

                    outcome.Error = $"timed out after {subAgentTimeoutSeconds}s";
                    outcome.Abandoned = true;
                    Activity.Current?.SetStatus(ActivityStatusCode.Error, outcome.Error);
                    yield break;
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    failure = ex;
                }

                if (failure is not null)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn($"{logContext}: call failed", failure);
                    }

                    outcome.Error = failure.Message;
                    Activity.Current?.SetStatus(ActivityStatusCode.Error, outcome.Error);
                    yield break;
                }

                // ReSharper disable once SwitchStatementMissingSomeEnumCasesNoDefault, SwitchStatementHandlesSomeKnownEnumValuesWithDefault, SwitchExpressionHandlesSomeKnownEnumValuesWithExceptionInDefault
                switch (item!.Kind)
                {
                    case AgentStreamItemKind.Text:
                        replyBuilder.Append(item.Text);
                        break;
                    case AgentStreamItemKind.Error:
                        if (log.IsWarnEnabled)
                        {
                            log.Warn($"{logContext}: run reported an error: {item.Text}");
                        }

                        outcome.Error = item.Text;
                        Activity.Current?.SetStatus(ActivityStatusCode.Error, outcome.Error);
                        yield break;
                    default:
                        replyBuilder.Observe(item);
                        yield return item;
                        break;
                }
            }

            var result = replyBuilder.ToString();

            if (result.StartsWith(ToolCallAndResultGuardChatClient.ReplyRefusalPrefix, StringComparison.Ordinal))
            {
                outcome.Error = "its reply was blocked by AgentGuard";
                yield break;
            }

            outcome.Result = result;
        }

        private async Task<string?> LastReplyAsync(int conversationId, CancellationToken token)
        {
            var messages = await messageRepository.ListMessagesByConversationAsync(conversationId, token)
                .ConfigureAwait(false);

            return messages.LastOrDefault(message => message.RoleId == (byte)AskJoobyMessageRole.Assistant)?.Content;
        }

        private async IAsyncEnumerable<AgentStreamItem> RunValidatorSubAgentStreamingAsync(
            AskJoobyRunRecorder recorder, IChatClient validationClient, int conversationId, string parentRunId,
            string task, SubAgentOutcome outcome, IRetrievedBiteLedger? retrievedBiteLedger,
            [EnumeratorCancellation] CancellationToken token)
        {
            var isolatedRunScopeFactory = BuildIsolatedRunScopeFactory(conversationId);

            var subScope = isolatedRunScopeFactory is null
                ? null
                : await isolatedRunScopeFactory.CreateAsync(token).ConfigureAwait(false);

            await using var scopeLease = new SubScopeLease(subScope, outcome, log);

            IRunnableAgent subRunnable;

            var (validatorGovernor, validatorActivity) = ReviserGovernance.Create(
                Math.Max(1, ValidationWallClockSeconds * ValidatorDecidePercent / 100), ValidatorMaxIterations,
                tokenBudget, TimeProvider.System);

            try
            {
                var ragClient = subScope?.Rag ?? new AskJoobyRagClient(ragQuery, embeddingGenerator, ragReranker,
                    new GetAskJoobyRagChunkByHashQuery(dbContext),
                    new GetAskJoobyRagChunkByParentHashQuery(dbContext), ragCandidateCount, rerankMinScore,
                    promotionBudgetCharacters, ragMaxCandidateCharacters,
                    corpusNotice: RagCorpusLoadingNotice.Create(dbContext, stringLocalizerFactory, log));

                var memoryClient = subScope?.Memory ?? new AskJoobyMemoryClient(
                    memoryRepository, memoryQuery, tenantRegistryId, userName, embeddingGenerator, conversationId,
                    guardRejectionRepository);

                var historyClient = subScope?.History ?? new AskJoobyConversationHistoryClient(
                    historyQuery, tenantRegistryId, userName, embeddingGenerator);

                var subContext = new RunContext(subScope?.Recorder ?? recorder,
                    conversationId.ToString(CultureInfo.InvariantCulture),
                    parentRunId, permissionValidation.Validate,
                    ValidationEnableThinking, RagTopK: ragTopK,
                    RagMinScore: validationRagMinScore, Temperature: validationTemperature,
                    AgentGuardRules: await LoadAgentGuardRulesAsync(token),
                    ThinkingEffort: ValidationThinkingEffort,
                    IsLandlord: permissionValidation.Landlord,
                    ChartRenderer: chartRenderer,
                    DemoDatasets: demoDatasets,
                    WebSearch: webSearchClient,
                    WebSearchMaxResults: webSearchMaxResults,
                    WebSearchDepth: webSearchDepth,
                    WebSearchAnswerMode: webSearchAnswerMode,
                    WebSearchRawContentMode: webSearchRawContentMode,
                    OpenCorporates: openCorporatesClient,
                    OpenCorporatesMaxResults: openCorporatesMaxResults,
                    AgentIdleTimeoutSeconds: AgentIdleTimeoutSeconds,
                    AllowDelegation: false,
                    TokenBudget: tokenBudget, AgentTokenBudget: agentTokenBudget,
                    RagRelevanceFloor: RagRelevanceFloor,
                    Governor: validatorGovernor,
                    TurnActivity: validatorActivity,
                    RepeatedTools: repeatedTools,
                    GuidanceExchange: guidanceExchange,
                    RetrievedBiteLedger: retrievedBiteLedger,
                    MaxOutputTokens: MaxOutputTokens,
                    RecordPromptPrefixHash: RecordPromptPrefixHash,
                    DisableThinkingExplicitly: DisableThinkingExplicitly,
                    ThinkingDialect: ValidationThinkingDialect,
                    ServiceBoundTools: BuildServiceBoundTools(token),
                    AutoSnapshot: BuildAutoSnapshot(),
                    ApprovalGate: BuildApprovalGate(conversationId),
                    CompactedHistory: BuildCompactedHistoryClient(conversationId),
                    MaxDepth: MaxSpawnDepth,
                    MaxIterationsPerRequest: MaxIterationsPerRequest,
                    LoggerFactory: loggerFactory,
                    GuardRejectionLedger: subScope?.GuardRejectionLedger
                                          ?? new AskJoobyPersistedGuardRejectionLedger(
                                              guardRejectionRepository, conversationId, tenantRegistryId, userName));

                subRunnable = await RunnableFactory.CreateAsync(
                        "validator", validationClient, ragClient, memoryClient, historyClient, task,
                        0, subContext, token: token)
                    .ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"AskJoobyConversation.SendMessage: validator sub-agent setup failed " +
                             $"id={conversationId} user={userName}", ex);
                }

                outcome.Error = ex.Message;
                Activity.Current?.SetStatus(ActivityStatusCode.Error, outcome.Error);
                yield break;
            }

            await foreach (var item in StreamSubAgentAsync(subRunnable, task, outcome, log,
                               $"AskJoobyConversation.SendMessage: validator sub-agent id={conversationId} user={userName}",
                               ValidationWallClockSeconds, token).ConfigureAwait(false))
            {
                yield return item.AgentLabel is null ? item with { AgentLabel = validatorLabel } : item;
            }

            outcome.Hurried = validatorGovernor.HardReason is not null;

            if (outcome.Result is null)
            {
                await CloseSubRunBestEffortAsync(int.Parse(subRunnable.RunId, CultureInfo.InvariantCulture),
                    outcome.Error ?? string.Empty).ConfigureAwait(false);
            }
        }

        private async Task CloseSubRunBestEffortAsync(int runId, string result)
        {
            using var closeCts = new CancellationTokenSource(TimeSpan.FromSeconds(SubRunCloseTimeoutSeconds));

            try
            {
                await runRepository
                    .CloseUnfinishedChildAsync(runId, AskJoobyRunStatus.Failed, result, closeCts.Token)
                    .ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                log.Warn($"AskJoobyConversation: could not close the sub-agent run runId={runId}", ex);
            }
        }

        private async Task<GovernedMove> MoveNextGovernedAsync(
            IAsyncEnumerator<AgentStreamItem> enumerator, TurnGovernor governor,
            CancellationTokenSource runCancellation, CancellationToken userToken)
        {
            var move = enumerator.MoveNextAsync().AsTask();

            var idle = governor.Options.RootIdleSeconds > 0
                ? TimeSpan.FromSeconds(governor.Options.RootIdleSeconds)
                : (TimeSpan?)null;

            var wall = governor.WallClockRemaining;

            var wallIsTheLimit = wall is { } remaining && (idle is null || remaining <= idle.Value);
            var wait = wallIsTheLimit ? wall!.Value : idle ?? Timeout.InfiniteTimeSpan;

            var stopped = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            await using var stopRegistration = governor.UserStopToken.Register(() => stopped.TrySetResult());

            using var delayCancellation = CancellationTokenSource.CreateLinkedTokenSource(userToken);
            var delay = Task.Delay(wait, delayCancellation.Token);
            var finished = await Task.WhenAny(stopped.Task, move, delay).ConfigureAwait(false);

            if (finished == move || (finished != stopped.Task && userToken.IsCancellationRequested))
            {
                await delayCancellation.CancelAsync().ConfigureAwait(false);

                return await move.ConfigureAwait(false) ? GovernedMove.Item : GovernedMove.Ended;
            }

            await delayCancellation.CancelAsync().ConfigureAwait(false);

            if (finished != stopped.Task)
            {
                governor.ForceStop(wallIsTheLimit ? TurnStopReason.WallClock : TurnStopReason.Idle);
            }

            await runCancellation.CancelAsync().ConfigureAwait(false);

            try
            {
                await move.WaitAsync(TimeSpan.FromSeconds(5), CancellationToken.None).ConfigureAwait(false);
            }
            // codeql[cs/empty-catch-block]
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                log.Warn($"AskJoobyConversation.SendMessage: the stopped stream did not end cleanly " +
                         $"user={userName}", ex);
            }

            return GovernedMove.StoppedEarly;
        }

        private async Task CloseRootRunBestEffortAsync(int rootRunId, AskJoobyRunStatus status, string result,
            CancellationToken token)
        {
            try
            {
                await runRepository.CloseUnfinishedRootAsync(rootRunId, status, result, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.Warn($"AskJoobyConversation: could not close the root run runId={rootRunId}", ex);
            }
        }

        private async Task RecordWrapUpEventBestEffortAsync(int rootRunId, TurnStopReason reason, bool digestUsed,
            CancellationToken token)
        {
            try
            {
                await new AskJoobyTurnEventRepository(dbContext).InsertAsync(tenantRegistryId, rootRunId,
                    AskJoobyTurnEventKind.WrapUp,
                    JsonSerializer.Serialize(new { reason = reason.ToString(), digest = digestUsed }), userName,
                    token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.Warn($"AskJoobyConversation: could not record the wrap up event runId={rootRunId}", ex);
            }
        }

        private async Task PersistTurnHealthBestEffortAsync(int rootRunId, TurnHealthReport report,
            TurnGovernor governor, CancellationToken token)
        {
            try
            {
                await runRepository.UpdateTurnHealthAsync(rootRunId, (byte)report.Level, (byte)report.Effort,
                    (byte)governor.PeakHealthLevel, (byte)governor.PeakHealthEffort, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.Warn($"AskJoobyConversation: could not record the turn health runId={rootRunId}", ex);
            }
        }

        private async Task WriteHealthFlagsBestEffortAsync(int rootRunId, TurnStopReason? reason,
            CancellationToken token)
        {
            try
            {
                await AskJoobyTurnHealthWriter.WriteAsync(dbContext, rootRunId, reason, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.Warn($"AskJoobyConversation: could not record the health flags runId={rootRunId}", ex);
            }
        }

        private async Task<string?> WrapUpFromEvidenceAsync(string question, string partialReply, TurnStopReason reason,
            int conversationId, int rootRunId,
            int timeoutSeconds,
            CancellationToken forcedToken, CancellationToken token)
        {
            try
            {
                var conversationDocs = await retrievedDocsQuery.ExecuteAsync(conversationId, token)
                    .ConfigureAwait(false);

                var docs = ValidationDocs.Compact(conversationDocs);

                var toolEvidence = await BuildToolEvidenceAsync(conversationId, rootRunId, token)
                    .ConfigureAwait(false);

                if (string.IsNullOrWhiteSpace(docs) && string.IsNullOrWhiteSpace(toolEvidence)
                                                    && string.IsNullOrWhiteSpace(partialReply))
                {
                    return null;
                }

                var prompt = new StringBuilder();
                prompt.AppendLine("The question that was asked:");
                prompt.AppendLine(question);
                prompt.AppendLine();
                prompt.AppendLine("Documentation retrieved during this turn:");
                prompt.AppendLine(string.IsNullOrWhiteSpace(docs) ? "(none)" : docs);
                prompt.AppendLine();
                prompt.AppendLine("What the tools returned during this turn:");
                prompt.AppendLine(string.IsNullOrWhiteSpace(toolEvidence) ? "(nothing)" : toolEvidence);

                if (!string.IsNullOrWhiteSpace(partialReply))
                {
                    prompt.AppendLine();
                    prompt.AppendLine("The reply written so far, which you may continue from rather than repeat:");
                    prompt.AppendLine(partialReply);
                }

                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token, forcedToken);
                timeout.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));

                var response = await chatClient.GetResponseAsync(
                    [
                        new ChatMessage(ChatRole.System, TurnGovernorMessages.WrapUp(reason)),
                        new ChatMessage(ChatRole.User, prompt.ToString())
                    ],
                    UtilityChatOptions(), timeout.Token).ConfigureAwait(false);

                return string.IsNullOrWhiteSpace(response.Text) ? null : response.Text.Trim();
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                throw;
            }
            catch (OperationCanceledException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"AskJoobyConversation.WrapUpFromEvidence: ran out of time or was forced " +
                             $"id={conversationId} runId={rootRunId}");
                }

                return null;
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                log.Error(
                    $"AskJoobyConversation.WrapUpFromEvidence: failed id={conversationId} runId={rootRunId}", ex);

                return null;
            }
        }

        private async Task LoadPromptAdditionsAsync(CancellationToken token)
        {
            promptAdditionSet = await AskJoobyPromptAdditionLoader.LoadAsync(dbContext, tenantRegistryId, token)
                .ConfigureAwait(false);
        }

        private string RunStamp => promptAdditionSet.FoldInto(settings.Stamp);

        private async Task<IReadOnlyList<AgentGuardRuleSetting>> LoadAgentGuardRulesAsync(CancellationToken token)
        {
            var rows = await agentGuardRuleRepository.GetAllAsync(token).ConfigureAwait(false);

            return
            [
                .. rows
                    .Where(row => row.RuleId is not null)
                    .Select(row => new AgentGuardRuleSetting(row.RuleId!.Value.ToString(), row.Enabled,
                        row.GuidanceText))
            ];
        }

        private ChatOptions? UtilityChatOptions()
        {
            var enabled = settings.Flag("AskJoobyUtilityEnableThinking");

            if (!enabled && !DisableThinkingExplicitly)
            {
                return null;
            }

            return new ChatOptions
            {
                RawRepresentationFactory = ThinkingOptions.Factory(ThinkingDialect, enabled,
                    settings.Int32("AskJoobyUtilityThinkingEffort"), DisableThinkingExplicitly)
            };
        }

        private async IAsyncEnumerable<AgentStreamItem> RunWorkerReviseSubAgentStreamingAsync(
            AskJoobyRunRecorder recorder, int conversationId, string parentRunId, string task,
            IExportSink exportSink, SubAgentOutcome outcome, IRetrievedBiteLedger? retrievedBiteLedger,
            string turnAsk, [EnumeratorCancellation] CancellationToken token)
        {
            var isolatedRunScopeFactory = BuildIsolatedRunScopeFactory(conversationId);

            var subScope = isolatedRunScopeFactory is null
                ? null
                : await isolatedRunScopeFactory.CreateAsync(token).ConfigureAwait(false);

            await using var scopeLease = new SubScopeLease(subScope, outcome, log);

            var ragClient = subScope?.Rag ?? new AskJoobyRagClient(ragQuery, embeddingGenerator, ragReranker,
                new GetAskJoobyRagChunkByHashQuery(dbContext),
                new GetAskJoobyRagChunkByParentHashQuery(dbContext), ragCandidateCount, rerankMinScore,
                promotionBudgetCharacters, ragMaxCandidateCharacters,
                corpusNotice: RagCorpusLoadingNotice.Create(dbContext, stringLocalizerFactory, log));

            var memoryClient = subScope?.Memory ?? new AskJoobyMemoryClient(
                memoryRepository, memoryQuery, tenantRegistryId, userName, embeddingGenerator, conversationId,
                guardRejectionRepository);

            var historyClient = subScope?.History ?? new AskJoobyConversationHistoryClient(
                historyQuery, tenantRegistryId, userName, embeddingGenerator);

            IRunnableAgent subRunnable;

            var (reviseGovernor, reviseActivity) = ReviserGovernance.Create(ValidationWallClockSeconds,
                ReviseMaxIterations, tokenBudget, TimeProvider.System);

            try
            {
                var subContext = new RunContext(subScope?.Recorder ?? recorder,
                    conversationId.ToString(CultureInfo.InvariantCulture),
                    parentRunId, permissionValidation.Validate, RagTopK: ragTopK,
                    RagMinScore: ragMinScore, Temperature: temperature,
                    RagRelevanceFloor: RagRelevanceFloor,
                    AllowDelegation: false,
                    TurnAsk: turnAsk,
                    Governor: reviseGovernor,
                    PromptAdditions: promptAdditionSet.Items,
                    AgentGuardRules: await LoadAgentGuardRulesAsync(token),
                    MaxFanOut: maxFanOut, IsolatedRunScopeFactory: isolatedRunScopeFactory,
                    ExportSink: exportSink, IsLandlord: permissionValidation.Landlord,
                    ChartRenderer: chartRenderer,
                    DemoDatasets: demoDatasets,
                    WebSearch: webSearchClient,
                    WebSearchMaxResults: webSearchMaxResults,
                    WebSearchDepth: webSearchDepth,
                    WebSearchAnswerMode: webSearchAnswerMode,
                    WebSearchRawContentMode: webSearchRawContentMode,
                    OpenCorporates: openCorporatesClient,
                    OpenCorporatesMaxResults: openCorporatesMaxResults,
                    WorkflowProgress: subScope?.WorkflowProgress,
                    AgentIdleTimeoutSeconds: AgentIdleTimeoutSeconds,
                    TokenBudget: tokenBudget, AgentTokenBudget: agentTokenBudget,
                    TurnActivity: reviseActivity,
                    RepeatedTools: repeatedTools,
                    GuidanceExchange: guidanceExchange,
                    RetrievedBiteLedger: retrievedBiteLedger,
                    MaxOutputTokens: MaxOutputTokens,
                    RecordPromptPrefixHash: RecordPromptPrefixHash,
                    DisableThinkingExplicitly: DisableThinkingExplicitly,
                    ThinkingDialect: ThinkingDialect,
                    ServiceBoundTools: BuildServiceBoundTools(token),
                    AutoSnapshot: BuildAutoSnapshot(),
                    ApprovalGate: BuildApprovalGate(conversationId),
                    CompactedHistory: BuildCompactedHistoryClient(conversationId),
                    MaxDepth: MaxSpawnDepth,
                    MaxIterationsPerRequest: ReviseMaxIterations,
                    LoggerFactory: loggerFactory,
                    GuardRejectionLedger: subScope?.GuardRejectionLedger
                                          ?? new AskJoobyPersistedGuardRejectionLedger(
                                              guardRejectionRepository, conversationId, tenantRegistryId, userName));

                subRunnable = await RunnableFactory.CreateAsync(
                        "general", chatClient, ragClient, memoryClient, historyClient, task, 0, subContext,
                        subScope?.SqlQuery, subScope?.Cache, subScope?.Export, subScope?.ScriptExecution, token)
                    .ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"AskJoobyConversation.SendMessage: worker revise sub-agent setup failed " +
                             $"id={conversationId} user={userName}", ex);
                }

                outcome.Error = ex.Message;
                Activity.Current?.SetStatus(ActivityStatusCode.Error, outcome.Error);
                yield break;
            }

            await foreach (var item in StreamSubAgentAsync(subRunnable, task, outcome, log,
                                   "AskJoobyConversation.SendMessage: worker revise sub-agent " +
                                   $"id={conversationId} user={userName}",
                                   ValidationWallClockSeconds + Math.Min(ReviseGraceSeconds,
                                       Math.Max(1, ValidationWallClockSeconds / 2)),
                                   token)
                               .ConfigureAwait(false))
            {
                yield return item;
            }

            if (outcome.Result is null)
            {
                await CloseSubRunBestEffortAsync(int.Parse(subRunnable.RunId, CultureInfo.InvariantCulture),
                    outcome.Error ?? string.Empty).ConfigureAwait(false);
            }
        }

        private async IAsyncEnumerable<AskJoobyStreamItemDto> ForwardSubAgentStreamAsync(
            IAsyncEnumerable<AgentStreamItem> items, int conversationId,
            [EnumeratorCancellation] CancellationToken token)
        {
            var thinkingBuilder = new ThinkingPassBuffer();

            await foreach (var item in items.WithCancellation(token).ConfigureAwait(false))
            {
                if (item.Kind == AgentStreamItemKind.Thinking)
                {
                    thinkingBuilder.Append(item.AgentLabel, item.Text);

                    yield return new AskJoobyStreamItemDto
                    {
                        Kind = "Thinking", Text = item.Text, AgentLabel = item.AgentLabel
                    };

                    continue;
                }

                var displayText = item.AgentLabel is null ? item.Text : $"[{item.AgentLabel}] {item.Text}";

                await messageRepository.InsertAsync(
                    new AskJoobyMessage
                    {
                        AskJoobyConversationId = conversationId, RoleId = null, Content = displayText,
                        EntryTypeId = ToEntryType(item.Kind),
                        IconId = (int?)item.Icon,
                        Detail = item.Detail
                    }, token).ConfigureAwait(false);

                yield return new AskJoobyStreamItemDto
                {
                    Kind = item.Kind.ToString(), Text = displayText, AgentLabel = item.AgentLabel,
                    Detail = item.Detail, IconId = (int?)item.Icon
                };
            }

            foreach (var pass in thinkingBuilder.CompletedPasses())
            {
                await messageRepository.InsertAsync(
                    new AskJoobyMessage
                    {
                        AskJoobyConversationId = conversationId, RoleId = null,
                        Content = pass, EntryTypeId = AskJoobyMessageRepository.EntryTypeThinking
                    }, token).ConfigureAwait(false);
            }
        }

        private static string BuildCannedGreeting(GetAskJoobyStartupStatsQueryDto stats)
        {
            var template = cannedGreetingTemplates[Random.Shared.Next(cannedGreetingTemplates.Length)];

            return string.Format(template, stats.Bites.ToString("N0"), stats.Trails.ToString("N0"),
                stats.Saltlicks.ToString("N0"), stats.Joobriks.ToString("N0"), stats.Yokes.ToString("N0"));
        }

        private static PageContext? ParsePageContext(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return null;
            }

            string? pageName = null;
            string? state = null;
            string? recordSummary = null;
            string? location = null;

            try
            {
                using var document = JsonDocument.Parse(raw);
                var root = document.RootElement;

                if (root.ValueKind == JsonValueKind.Object)
                {
                    if (root.TryGetProperty("pageName", out var pageNameElement) &&
                        pageNameElement.ValueKind == JsonValueKind.String)
                    {
                        pageName = pageNameElement.GetString();
                    }

                    if (root.TryGetProperty("state", out var stateElement) &&
                        stateElement.ValueKind == JsonValueKind.String)
                    {
                        state = stateElement.GetString();
                    }

                    if (root.TryGetProperty("record", out var recordElement) &&
                        recordElement.ValueKind is JsonValueKind.Object or JsonValueKind.Array)
                    {
                        recordSummary = recordElement.GetRawText();
                    }

                    if (root.TryGetProperty("location", out var locationElement) &&
                        locationElement.ValueKind == JsonValueKind.Object)
                    {
                        location = locationElement.GetRawText();
                    }
                }
            }
            catch (JsonException)
            {
                pageName = raw.Trim();
            }

            if (string.IsNullOrWhiteSpace(pageName))
            {
                return null;
            }

            PagePurposeCatalogue.TryGet(pageName, out var entry);

            return new PageContext(pageName, state, entry?.Purpose, entry?.LikelyAsks,
                recordSummary is { Length: > 0 and <= 2000 } ? recordSummary : null,
                location is { Length: > 0 and <= 1000 } ? location : null);
        }

        private static string BuildOpeningInstruction(GetAskJoobyStartupStatsQueryDto stats, bool hasPageContext)
        {
            var instruction =
                "A brand-new conversation has just started -- there is no user message yet, and none is " +
                "coming until you speak first. Introduce yourself as yourself, Jooby, in the first " +
                "person -- never as \"Jooby's assistant\" or \"Jooby's helper\", as if you and Jooby " +
                "were different people. This is a greeting, not a correction, so keep it in your " +
                "professional, measured baseline register -- no gruffness, that's reserved for firmness " +
                "later, not an opener. Weave in these live numbers naturally rather than listing them " +
                $"mechanically: the Pasture holds {stats.Bites:N0} Bites; you've trodden {stats.Trails:N0} " +
                $"Trails in your lifetime; you have {stats.Saltlicks:N0} Saltlicks to draw on; " +
                $"{stats.Joobriks:N0} specialist Joobrik(s) are yours to call on for a Stampede the " +
                $"moment a job needs one; and {stats.Yokes:N0} Yokes -- your actual tools, Pasture " +
                "search through to reading the database directly -- are in the harness right now. " +
                "Joobriks/Yokes are what's available to reach for, not a tally of what you've already " +
                "done, so phrase them that way (\"on call\", \"in the harness\"), never as a usage count " +
                "(\"sent out\", \"called on so far\"). If it fits naturally in a sentence, make clear " +
                "you're not limited to chatting: you reach into this platform's own service layer the " +
                "same way its own screens do, and further -- when that alone doesn't cover it you can " +
                "write and run real SQL against the database directly, parsed and rewritten to what " +
                "the caller is actually allowed to see, and on rare occasions run a small R script of " +
                "your own in a locked-down sandbox when nothing else fits. Lay down what you find at " +
                "the Salt Lick for next time. Keep the whole thing brief -- a couple of sentences, not " +
                "a report -- and end ready to hear what they need.";

            if (hasPageContext)
            {
                instruction = "[Your system instructions above already describe the page the user is " +
                              "currently on -- background for you only, never visible to them. Let it " +
                              "inform your greeting only if it naturally suggests something worth a light " +
                              "touch; never name the page, quote it, or read anything from it aloud, and " +
                              "never let it add so much as a clause to the greeting's length. If nothing " +
                              "about it is worth weaving in, ignore it completely and greet exactly as you " +
                              $"otherwise would.]\n\n{instruction}";
            }

            return instruction;
        }

        private async Task<AskJoobyAttachmentContext> BuildAttachmentContextAsync(
            int conversationId, int[]? attachmentFileIds, CancellationToken token)
        {
            if (attachmentFileIds is null || attachmentFileIds.Length == 0)
            {
                return AskJoobyAttachmentContext.None;
            }

            var sources = new List<AskJoobyAttachmentSource>();

            foreach (var fileId in attachmentFileIds.Distinct())
            {
                var file = await fileRepository.GetByIdAsync(fileId, token).ConfigureAwait(false);

                if (file is null || file.AskJoobyConversationId != conversationId)
                {
                    continue;
                }

                var children = await fileRepository.ListChildrenAsync(file.Id, token).ConfigureAwait(false);

                sources.Add(new AskJoobyAttachmentSource(file, children));
            }

            var agentGuardRules = await LoadAgentGuardRulesAsync(token).ConfigureAwait(false);

            var builder = new AskJoobyAttachmentContextBuilder(
                async (text, cancellation) =>
                {
                    var finding = await AskJoobyInjectionGuard.CheckAsync(text, rules: agentGuardRules)
                        .ConfigureAwait(false);

                    if (finding is null)
                    {
                        return false;
                    }

                    await guardRejectionRepository.InsertAsync(new AskJoobyAgentGuardRejection
                    {
                        AskJoobyConversationId = conversationId,
                        TenantRegistryId = tenantRegistryId,
                        PhaseId = MapGuardPhase(finding.Phase),
                        PipelineName = finding.PipelineName,
                        RuleName = finding.RuleName,
                        Reason = finding.Reason,
                        ActionId = MapGuardAction(finding.Action),
                        CreatedUser = userName
                    }, cancellation).ConfigureAwait(false);

                    return true;
                },
                DescribeLargeAttachmentAsync, maxToolResultCharacters,
                settings.Flag(AskJoobyFileService.ImageSettingKey));

            return await builder.BuildAsync(sources, token).ConfigureAwait(false);
        }

        private async Task<string> DescribeLargeAttachmentAsync(string? name, string text, bool asLines,
            CancellationToken token)
        {
            var label = string.IsNullOrWhiteSpace(name) ? "attachment" : name;

            try
            {
                var cache = new AskJoobyDataCacheClient(
                    new AskJoobyDataCacheRepository(dbContext, tenantRegistryId, userName), null,
                    advancedAnalyticsCache: new AdvancedAnalyticsCachedTableReader(dbContext, tenantRegistryId,
                        userName));

                CachedTable table;
                string shape;

                if (!asLines && DelimitedTextTable.TryParse(text, out var parsed))
                {
                    table = parsed;

                    shape = $"{table.Rows.Count} row(s), {table.Columns.Count} column(s). "
                            + $"Columns: {string.Join(", ", table.Columns.Select(column => column.Name))}.";
                }
                else
                {
                    var lines = text.Split('\n');

                    var rows = lines.Select<string, IReadOnlyDictionary<string, object?>>((line, index) =>
                            new Dictionary<string, object?>
                            {
                                ["Line"] = (double)(index + 1), ["Text"] = line.TrimEnd('\r')
                            })
                        .ToList();

                    table = new CachedTable(
                        [new CachedColumn("Line", "Double"), new CachedColumn("Text", "String")], rows);

                    shape = $"{rows.Count} line(s) of text, not delimited.";
                }

                var pointer = await cache.StoreAsync(table, $"Attachment {label}", token: token)
                    .ConfigureAwait(false);

                return $"[Attached {label}: {text.Length.ToString(CultureInfo.InvariantCulture)} characters, "
                       + $"too large to include here. {shape} data_pointer: \"{pointer}\". Use "
                       + "InspectDataSchema/PreviewDataRows/QueryCachedData with that data_pointer to read "
                       + "and filter it. Do not ask for all of it back -- filter to what answers the "
                       + "question.]";
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                log.Warn($"AskJoobyConversation.Attachment: could not cache '{label}'; including a head "
                         + "excerpt instead.", ex);

                var head = text.Length > 2000 ? text[..2000] : text;

                return $"[Attached {label}: {text.Length.ToString(CultureInfo.InvariantCulture)} characters, "
                       + $"too large to include and could not be cached. First part only:]\n{head}";
            }
        }

        private async Task<string?> GenerateAndPersistTitleAsync(int conversationId, string firstMessage)
        {
            try
            {
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TitleGenerationTimeoutSeconds));

                var prompt = UtilityPrompts.Title(firstMessage);

                var response = await chatClient
                    .GetResponseAsync([new ChatMessage(ChatRole.User, prompt)], UtilityChatOptions(), timeout.Token)
                    .ConfigureAwait(false);

                var title = response.Text.Trim();

                if (string.IsNullOrWhiteSpace(title))
                {
                    return null;
                }

                if (string.IsNullOrWhiteSpace(connectionString))
                {
                    return title;
                }

                await using var scopedDbContext = DataConnectionDbContext
                    .GetResilientDbContextDataConnection(connectionString, log);

                await new AskJoobyConversationRepository(scopedDbContext, tenantRegistryId, userName, true)
                    .UpdateTitleAsync(conversationId, title, CancellationToken.None)
                    .ConfigureAwait(false);

                return title;
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"AskJoobyConversation.SendMessage: title generation failed id={conversationId} " +
                             $"user={userName}", ex);
                }

                return null;
            }
        }

        private static string Tail(string text, int characters)
        {
            return text.Length <= characters
                ? text
                : "[...earlier part of the reply omitted]\n" + text[^characters..];
        }

        private async Task<List<string>> GenerateSuggestionsAsync(string replyText, CancellationToken token)
        {
            try
            {
                var prompt = UtilityPrompts.Suggestions(Tail(replyText, SuggestionReplyCharacters));

                var response = await chatClient
                    .GetResponseAsync([new ChatMessage(ChatRole.User, prompt)], UtilityChatOptions(), token)
                    .ConfigureAwait(false);

                var text = response.Text.Trim();

                if (string.IsNullOrWhiteSpace(text))
                {
                    return [];
                }

                return
                [
                    .. text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                        .Where(line => !string.IsNullOrWhiteSpace(line))
                        .Take(3)
                ];
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("AskJoobyConversation.SendMessage: suggestion generation failed", ex);
                }

                return [];
            }
        }

        private static ChatRole MapRole(byte? role)
        {
            if (role == (byte)AskJoobyMessageRole.User)
            {
                return ChatRole.User;
            }

            return role == (byte)AskJoobyMessageRole.System
                ? ChatRole.System
                : ChatRole.Assistant;
        }

        private static AskJoobyGuardPhase? MapGuardPhase(string? phase)
        {
            return Enum.TryParse<AskJoobyGuardPhase>(phase, true, out var parsed) ? parsed : null;
        }

        private static AskJoobyGuardAction? MapGuardAction(string? action)
        {
            return Enum.TryParse<AskJoobyGuardAction>(action, true, out var parsed) ? parsed : null;
        }

        private async Task<AskJoobyMessage> InsertMessageAsync(
            AskJoobyMessage model, CancellationToken token)
        {
            if (!embedAllMessages)
            {
                return await messageRepository.InsertAsync(model, token).ConfigureAwait(false);
            }

            var embeddingText = await EmbedAsync(model.Content ?? string.Empty, token).ConfigureAwait(false);

            return string.IsNullOrEmpty(embeddingText)
                ? await messageRepository.InsertAsync(model, token).ConfigureAwait(false)
                : await messageRepository.InsertWithEmbeddingAsync(model, embeddingText, token)
                    .ConfigureAwait(false);
        }

        private async Task<string> EmbedAsync(string text, CancellationToken token)
        {
            if (embeddingGenerator is null || string.IsNullOrWhiteSpace(text))
            {
                return string.Empty;
            }

            var embedding = await embeddingGenerator.GenerateAsync(text, cancellationToken: token)
                .ConfigureAwait(false);

            return AskJoobyRagClient.ToPgVectorText(embedding.Vector.Span);
        }

        private async Task DeliverGuidanceBestEffortAsync(int conversationId, string text, bool locallyBusy,
            CancellationToken token)
        {
            var conversationKey = conversationId.ToString(CultureInfo.InvariantCulture);

            try
            {
                if (!locallyBusy && TurnClaimsEnabled
                                 && await AskJoobyTurnSupervisor.IsHeldAsync(connectionString!, log, conversationId,
                                     tenantRegistryId, token).ConfigureAwait(false))
                {
                    await new AskJoobyTurnCommandDispatcher(dbContext, liveTurnRegistry, serviceChangeBus, log,
                            tenantRegistryId, userName)
                        .DispatchAsync(conversationId, null, AskJoobyTurnCommandKind.Steer, text, token)
                        .ConfigureAwait(false);

                    return;
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"AskJoobyConversation: guidance could not be queued for the running turn " +
                             $"id={conversationKey} user={userName}", ex);
                }

                return;
            }

            PushGuidanceBestEffort(conversationKey, text);
        }

        private void PushGuidanceBestEffort(string conversationKey, string text)
        {
            if (guidanceExchange is null)
            {
                return;
            }

            try
            {
                guidanceExchange.Send(conversationKey, text);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"AskJoobyConversation: best-effort guidance push failed id={conversationKey} " +
                             $"user={userName}", ex);
                }
            }
        }

        private async Task ScheduleCompactionAsync(int conversationId, int rootRunId, CancellationToken token)
        {
            if (string.IsNullOrWhiteSpace(connectionString) || embeddingGenerator is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("AskJoobyConversation.Compact: skipped, no connection string or embedding "
                             + $"generator configured id={conversationId} user={userName}");
                }

                return;
            }

            List<AskJoobyMessage> messages;

            try
            {
                messages = await messageRepository.ListMessagesByConversationAsync(conversationId, token)
                    .ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                log.Warn($"AskJoobyConversation.Compact: could not read messages to decide compaction "
                         + $"id={conversationId} user={userName}", ex);

                return;
            }

            var plan = CompactionPlanner.Plan(messages, settings.Int32("AskJoobyCompactionKeepVerbatimMessages"),
                CompactionTriggerMessageCount, CompactionTriggerCharacterCount);

            if (plan is null)
            {
                return;
            }

            var structured = settings.Flag("AskJoobyStructuredSummary");
            var timeoutSeconds = settings.Int32("AskJoobyCompactionTimeoutSeconds");

            _ = Task.Run(async () =>
            {
                using var run = serviceChangeBus.BackgroundJobs.Register("AskJoobyCompaction", oneShot: true).Start();

                await CompactAsync(conversationId, rootRunId, plan, structured, timeoutSeconds, run)
                    .ConfigureAwait(false);
            }, CancellationToken.None);
        }

        private async Task CompactAsync(int conversationId, int rootRunId, CompactionPlan plan, bool structured,
            int timeoutSeconds, BackgroundJobs.BackgroundJobRun run)
        {
            var stopwatch = Stopwatch.StartNew();
            var failure = "Error";

            try
            {
                await using var scopedDbContext = DataConnectionDbContext
                    .GetResilientDbContextDataConnection(connectionString, log);

                string summary;

                using (var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(timeoutSeconds)))
                {
                    try
                    {
                        var response = await chatClient
                            .GetResponseAsync(
                                [
                                    new ChatMessage(ChatRole.User,
                                        CompactionSummary.BuildPrompt(plan.Transcript, structured))
                                ],
                                UtilityChatOptions(), timeout.Token)
                            .ConfigureAwait(false);

                        summary = response.Text.Trim();
                    }
                    catch (OperationCanceledException) when (timeout.IsCancellationRequested)
                    {
                        failure = "Timeout";

                        throw;
                    }
                }

                if (string.IsNullOrWhiteSpace(summary))
                {
                    failure = "EmptySummary";

                    throw new InvalidOperationException("The model returned an empty summary.");
                }

                summary = CompactionSummary.Finish(summary, plan.LastAsk, structured);

                var token = CancellationToken.None;
                var embeddingText = await EmbedAsync(summary, token).ConfigureAwait(false);
                var beforeEmbedding = await EmbedAsync(plan.Transcript, token).ConfigureAwait(false);

                await PlatformHoldGate.WaitWithinRunAsync("AskJoobyCompaction", PlatformHoldShutdown.Stopping)
                    .ConfigureAwait(false);

                await scopedDbContext.BeginTransactionAsync(token).ConfigureAwait(false);

                try
                {
                    var compactMessage = await new AskJoobyMessageRepository(scopedDbContext).InsertWithEmbeddingAsync(
                        new AskJoobyMessage
                        {
                            AskJoobyConversationId = conversationId, RoleId = (byte)AskJoobyMessageRole.System,
                            Content = summary,
                            IsCompact = true, CompactedToAskJoobyMessageId = plan.AnchorMessageId
                        }, embeddingText, token).ConfigureAwait(false);

                    await new AskJoobyCompactionRepository(scopedDbContext, tenantRegistryId, userName)
                        .InsertWithEmbeddingAsync(new AskJoobyCompaction
                        {
                            AskJoobyConversationId = conversationId,
                            AskJoobyMessageId = compactMessage.Id,
                            CompactedToAskJoobyMessageId = plan.AnchorMessageId,
                            MessageCount = plan.MessageCount,
                            BeforeCharacters = plan.Transcript.Length,
                            AfterCharacters = summary.Length,
                            Before = plan.Transcript,
                            After = summary,
                            DurationMs = stopwatch.ElapsedMilliseconds
                        }, beforeEmbedding, token).ConfigureAwait(false);

                    await scopedDbContext.CommitTransactionAsync(token).ConfigureAwait(false);
                }
                catch
                {
                    await scopedDbContext.RollbackTransactionAsync(CancellationToken.None).ConfigureAwait(false);

                    throw;
                }

                if (log.IsInfoEnabled)
                {
                    log.Info($"AskJoobyConversation.Compact: compacted {plan.MessageCount} messages, "
                             + $"{plan.Transcript.Length} characters to {summary.Length}, kept {plan.KeptCount} "
                             + $"verbatim, anchor={plan.AnchorMessageId} id={conversationId} user={userName}");
                }

                await RecordCompactionEventAsync(scopedDbContext, rootRunId, AskJoobyTurnEventKind.Compacted,
                    new
                    {
                        messages = plan.MessageCount,
                        kept = plan.KeptCount,
                        beforeCharacters = plan.Transcript.Length,
                        afterCharacters = summary.Length,
                        structured
                    }).ConfigureAwait(false);

                run.Items(plan.MessageCount);
            }
            catch (OperationCanceledException) when (PlatformHoldShutdown.Stopping.IsCancellationRequested)
            {
                run.Skipped();
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                run.Failed(ex);

                log.Error($"AskJoobyConversation.Compact: compaction failed reason={failure} "
                          + $"messages={plan.MessageCount} timeoutSeconds={timeoutSeconds} "
                          + $"id={conversationId} user={userName}", ex);

                try
                {
                    await using var eventContext = DataConnectionDbContext
                        .GetResilientDbContextDataConnection(connectionString, log);

                    await RecordCompactionEventAsync(eventContext, rootRunId,
                        AskJoobyTurnEventKind.CompactionFailed,
                        new { reason = failure, messages = plan.MessageCount, timeoutSeconds }).ConfigureAwait(false);
                }
                catch (Exception eventFailure) when (eventFailure is not OutOfMemoryException)
                {
                    log.Warn($"AskJoobyConversation.Compact: could not record the failure event runId={rootRunId}",
                        eventFailure);
                }
            }
        }

        private async Task RecordCompactionEventAsync(DbContext eventContext, int rootRunId,
            AskJoobyTurnEventKind kind, object detail)
        {
            try
            {
                await new AskJoobyTurnEventRepository(eventContext).InsertAsync(tenantRegistryId, rootRunId, kind,
                    JsonSerializer.Serialize(detail), userName, CancellationToken.None).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                log.Warn($"AskJoobyConversation.Compact: could not record the compaction event runId={rootRunId}",
                    ex);
            }
        }

        private async Task<ConversationRoutingContext> BuildConversationRoutingAsync(int conversationId,
            List<AskJoobyMessage> priorMessages, CancellationToken token)
        {
            string? lastAgent = null;
            AgentRoutingStage? lastStage = null;

            try
            {
                var lastRouting = (await routingRepository.ListByConversationAsync(conversationId, token)
                    .ConfigureAwait(false)).LastOrDefault();

                lastAgent = lastRouting?.AgentType;
                lastStage = lastRouting?.Stage is { } stageValue ? (AgentRoutingStage)stageValue : null;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.Warn($"AskJoobyConversation: could not read the last routing id={conversationId}", ex);
            }

            var lastReply = priorMessages
                .LastOrDefault(m => m.RoleId == (byte)AskJoobyMessageRole.Assistant && m.IsCompact != true
                    && !string.IsNullOrWhiteSpace(m.Content))?.Content;

            return new ConversationRoutingContext(lastAgent, lastReply, settings.Flag("AskJoobyStickyRouting"),
                settings.Int32("AskJoobyStickyMaxMessageCharacters"),
                settings.Real("AskJoobyStickyEmbeddingFloor"), lastStage, RoutingSafeguard.IsDecline(lastReply));
        }

        private static string? BuildRoutingContext(List<AskJoobyMessage> priorMessages)
        {
            var questions = priorMessages
                .Where(message => message.RoleId == (byte)AskJoobyMessageRole.User)
                .TakeLast(RoutingContextTurns)
                .Select(message => message.Content)
                .Where(content => !string.IsNullOrWhiteSpace(content))
                .Select(content => content!.Length > RoutingContextTurnLength
                    ? content[..RoutingContextTurnLength]
                    : content)
                .ToList();

            return questions.Count == 0 ? null : string.Join("\n", questions.Select(q => $"- {q}"));
        }

        private AskJoobyCompactedHistoryClient BuildCompactedHistoryClient(int conversationId)
        {
            return new AskJoobyCompactedHistoryClient(
                new SearchAskJoobyCompactionQuery(dbContext), tenantRegistryId, userName, conversationId,
                embeddingGenerator);
        }

        private async Task RestoreApprovalsAsync(int conversationId, CancellationToken token)
        {
            var recorded = await new GetAskJoobyRecentToolCallsQuery(dbContext).ExecuteAsync(conversationId,
                tenantRegistryId, userName, DateTime.UtcNow - ToolApprovalLedger.Shared.Lifetime,
                token).ConfigureAwait(false);

            foreach (var approval in ToolApprovalRebuilder.Rebuild(recorded.Select(call => new RecordedToolCall(
                         call.Id, call.ToolName, call.Arguments, call.ResultStart, call.CreatedDate))))
            {
                ToolApprovalLedger.Shared.Restore(conversationId.ToString(CultureInfo.InvariantCulture),
                    userName ?? string.Empty, tenantRegistryId, approval.ToolName, approval.ArgumentsJson,
                    approval.CreatedUtc);
            }
        }

        private ToolApprovalGate? BuildApprovalGate(int conversationId)
        {
            if (!settings.Flag("AskJoobyRequireWriteApproval"))
            {
                return null;
            }

            return new ToolApprovalGate(ToolApprovalLedger.Shared,
                conversationId.ToString(CultureInfo.InvariantCulture), userName, tenantRegistryId);
        }

        private AskJoobyAutoSnapshot? BuildAutoSnapshot()
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                return null;
            }

            return new AskJoobyAutoSnapshot(connectionString, userName, log, stringLocalizerFactory,
                serviceChangeBus);
        }

        private RServerClient? BuildRServerClient()
        {
            if (dynamicEnvironment is null || !settings.Flag("EnableAskJoobyR"))
            {
                return null;
            }

            return RServerClient.FromSettings(dynamicEnvironment.AppSettings);
        }

        private AskJoobyIsolatedRunScopeFactory? BuildIsolatedRunScopeFactory(int conversationId)
        {
            return string.IsNullOrWhiteSpace(connectionString)
                ? null
                : new AskJoobyIsolatedRunScopeFactory(connectionString, log, conversationId, tenantRegistryId,
                    userName, embeddingGenerator, permissionValidation.Validate,
                    memoryDecayHalfLifeDays, ragReranker, ragCandidateCount, rerankMinScore,
                    promotionBudgetCharacters, ragMaxCandidateCharacters, stringLocalizerFactory, serviceChangeBus,
                    BuildRServerClient(), dynamicEnvironment?.AppSettings("ReportConnectionString"), RunStamp,
                    promptAdditionSet.Hash);
        }

        private static async IAsyncEnumerable<AgentStreamItem> MergeDelegatedStreamAsync(
            IRunnableAgent runnable, IReadOnlyList<ChatMessage> chatHistory,
            Channel<AgentStreamItem> channel,
            [EnumeratorCancellation] CancellationToken token)
        {
            var pumpTask = Task.Run(async () =>
            {
                try
                {
                    await foreach (var item in runnable.RunStreamingAsync(chatHistory, token))
                    {
                        await channel.Writer.WriteAsync(item, token).ConfigureAwait(false);
                    }
                }
                // codeql[cs/empty-catch-block]
                catch (OperationCanceledException)
                {
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    await channel.Writer.WriteAsync(
                            new AgentStreamItem(AgentStreamItemKind.Error, ex.Message), CancellationToken.None)
                        .ConfigureAwait(false);
                }
                finally
                {
                    channel.Writer.TryComplete();
                }
            }, token);

            await foreach (var item in channel.Reader.ReadAllAsync(token))
            {
                yield return item;
            }

            await pumpTask.ConfigureAwait(false);
        }

        private static byte ToEntryType(AgentStreamItemKind kind)
        {
            return kind switch
            {
                AgentStreamItemKind.Step => AskJoobyMessageRepository.EntryTypeStep,
                AgentStreamItemKind.Thought => AskJoobyMessageRepository.EntryTypeThought,
                AgentStreamItemKind.Thinking => AskJoobyMessageRepository.EntryTypeThinking,
                AgentStreamItemKind.Delegation => AskJoobyMessageRepository.EntryTypeDelegation,
                AgentStreamItemKind.Handoff => AskJoobyMessageRepository.EntryTypeHandoff,
                AgentStreamItemKind.Plan => AskJoobyMessageRepository.EntryTypePlan,
                _ => AskJoobyMessageRepository.EntryTypeMessage
            };
        }

        private Task PersistTurnCostAsync(int rootRunId, RunStats stats, CancellationToken token)
        {
            if (!EnableAskJoobyCostBanner)
            {
                return Task.CompletedTask;
            }

            return turnCostRepository.InsertAsync(new AskJoobyTurnCost
            {
                AskJoobyRunId = rootRunId,
                InputTokens = stats.InputTokens,
                CachedInputTokens = stats.CachedInputTokens,
                OutputTokens = stats.OutputTokens,
                EmbeddingInputTokens = stats.EmbeddingInputTokens,
                RerankDocumentsCompared = stats.RerankDocumentsCompared,
                JoobrikCount = stats.JoobrikCount,
                DistinctJoobrikCount = stats.DistinctJoobrikCount,
                ChatCost = stats.ChatCost,
                EmbeddingCost = stats.EmbeddingCost,
                RerankCost = stats.RerankCost,
                TotalCost = stats.TotalCost
            }, token);
        }

        private Task<Dictionary<int, RunStats>> BuildRunStatsAsync(int conversationId,
            IReadOnlyCollection<int> rootRunIds, CancellationToken token)
        {
            return AskJoobyTranscriptEntries.BuildRunStatsAsync(dbContext, conversationId, rootRunIds,
                EnableAskJoobyCostBanner, ShowPromptCacheShare, token);
        }

        private static bool TryFindBand(
            IReadOnlyDictionary<byte, IReadOnlyList<AskJoobyEndpointFee>> feesByKind, AskJoobyEndpointKind kind,
            DateTime? callTime, [NotNullWhen(true)] out AskJoobyEndpointFee? band)
        {
            band = null;

            if (callTime is null || !feesByKind.TryGetValue((byte)kind, out var bands))
            {
                return false;
            }

            var time = callTime.Value.TimeOfDay;

            var dayMatches = new Func<AskJoobyEndpointFee, bool>(candidate => callTime.Value.DayOfWeek switch
            {
                DayOfWeek.Monday => candidate.Monday,
                DayOfWeek.Tuesday => candidate.Tuesday,
                DayOfWeek.Wednesday => candidate.Wednesday,
                DayOfWeek.Thursday => candidate.Thursday,
                DayOfWeek.Friday => candidate.Friday,
                DayOfWeek.Saturday => candidate.Saturday,
                DayOfWeek.Sunday => candidate.Sunday,
                _ => false
            });

            foreach (var candidate in bands)
            {
                if (!dayMatches(candidate))
                {
                    continue;
                }

                var inWindow = candidate.StartTimeOfDay <= candidate.EndTimeOfDay
                    ? time >= candidate.StartTimeOfDay && time <= candidate.EndTimeOfDay
                    : time >= candidate.StartTimeOfDay || time <= candidate.EndTimeOfDay;

                if (!inWindow)
                {
                    continue;
                }

                band = candidate;

                return true;
            }

            return false;
        }

        internal static double? PriceModelCalls(
            IReadOnlyCollection<AskJoobyModelCall> calls,
            IReadOnlyDictionary<byte, IReadOnlyList<AskJoobyEndpointFee>> fees)
        {
            double total = 0;

            foreach (var call in calls)
            {
                if (!TryFindBand(fees, AskJoobyEndpointKind.Chat, call.CreatedDate, out var band))
                {
                    return null;
                }

                var cached = call.CachedInputTokens ?? 0;
                var uncached = (call.InputTokens ?? 0) - cached;
                var output = call.OutputTokens ?? 0;

                total += uncached / 1_000_000.0 * band.RateInputPerMillionTokens;

                total += cached / 1_000_000.0 *
                         (band.RateCachedInputPerMillionTokens ?? band.RateInputPerMillionTokens);

                total += output / 1_000_000.0 * (band.RateOutputPerMillionTokens ?? 0);
            }

            return total;
        }

        internal static double? PriceEmbeddingCalls(
            IReadOnlyCollection<AskJoobyEmbeddingCall> calls,
            IReadOnlyDictionary<byte, IReadOnlyList<AskJoobyEndpointFee>> fees)
        {
            double total = 0;

            foreach (var call in calls)
            {
                if (!TryFindBand(fees, AskJoobyEndpointKind.Embedding, call.CreatedDate, out var band))
                {
                    return null;
                }

                total += (call.InputTokens ?? 0) / 1_000_000.0 * band.RateInputPerMillionTokens;
            }

            return total;
        }

        internal static double? PriceRerankCalls(
            IReadOnlyCollection<AskJoobyRerankCall> calls, IReadOnlyDictionary<byte, AskJoobyRerankFee> fees)
        {
            double total = 0;

            foreach (var call in calls)
            {
                if (call.ModelTypeId is not { } modelTypeId || !fees.TryGetValue(modelTypeId, out var fee))
                {
                    return null;
                }

                if (call.TokensCompared is { } tokens && fee.RatePerMillionTokensCompared is { } tokenRate)
                {
                    total += tokens / 1_000_000.0 * tokenRate;
                }
                else if (call.DocumentsCompared is { } documents && fee.RatePerDocumentCompared is { } documentRate)
                {
                    total += documents * documentRate;
                }
                else
                {
                    return null;
                }
            }

            return total;
        }

        internal static List<int> CollectRunTree(int rootId, IReadOnlyDictionary<int, List<int>> childrenByParent)
        {
            var result = new List<int> { rootId };
            var stack = new Stack<int>();
            stack.Push(rootId);

            while (stack.Count > 0)
            {
                var current = stack.Pop();

                if (!childrenByParent.TryGetValue(current, out var children))
                {
                    continue;
                }

                foreach (var child in children)
                {
                    result.Add(child);
                    stack.Push(child);
                }
            }

            return result;
        }

        private async Task<string> BuildToolEvidenceAsync(int conversationId, int rootRunId, CancellationToken token)
        {
            var allRuns = await runRepository.ListByConversationAsync(conversationId, token).ConfigureAwait(false);

            var childrenByParent = allRuns.Where(w => w.ParentAskJoobyRunId.HasValue)
                .GroupBy(g => g.ParentAskJoobyRunId!.Value)
                .ToDictionary(g => g.Key, g => g.Select(s => s.Id).ToList());

            var treeIds = CollectRunTree(rootRunId, childrenByParent);

            var toolCalls = await toolCallRepository.ListByRunIdsAsync(treeIds, token).ConfigureAwait(false);

            var evidence = toolCalls.Select(call =>
                new ToolCallEvidence(call.ToolName, call.Arguments,
                    call.StatusId == (byte)AskJoobyToolCallStatus.Running
                        ? "(was still running when the turn ended, so there is no result)"
                        : call.Result));

            return ToolEvidence.Compact(evidence);
        }

        private async Task<Dictionary<int, List<AskJoobyMessageAttachmentDto>>> BuildAttachmentsByMessageIdAsync(
            List<AskJoobyMessage> entries, CancellationToken token)
        {
            var messageIds = entries.Select(e => e.Id).ToList();
            var files = await fileRepository.ListByMessageIdsAsync(messageIds, token).ConfigureAwait(false);

            return AskJoobyTranscriptEntries.AttachmentsByMessageId(files);
        }

        private void EnsurePermitted(string op)
        {
            if (permissionValidation.ActiveUser && permissionValidation.Validate(permissions))
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"{op}: permission denied user={userName} specs=[{string.Join(",", permissions)}]");
            }

            throw new ForbiddenException(strings[AskJoobyConversationResources.PermissionDenied], permissions);
        }

        private sealed class AskJoobyIsolatedRunScopeFactory(
            string connectionString,
            ILog log,
            int? conversationId,
            int tenantRegistryId,
            string userName,
            IEmbeddingGenerator<string, Embedding<float>>? embeddingGenerator,
            Func<int[], bool> hasPermission,
            double memoryDecayHalfLifeDays = 30,
            IRagReranker? ragReranker = null,
            int ragCandidateCount = 0,
            double rerankMinScore = 0,
            int promotionBudgetCharacters = 0,
            int ragMaxCandidateCharacters = 9000,
            IStringLocalizerFactory? stringLocalizerFactory = null,
            IServiceChangeBus? serviceChangeBus = null,
            RServerClient? rServer = null,
            string? reportConnectionString = null,
            string? settingsStamp = null,
            string? promptAdditionsHash = null) : IIsolatedRunScopeFactory
        {
            public async Task<IIsolatedRunScope> CreateAsync(CancellationToken token = default)
            {
                var scopedDbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                    connectionString, log);

                try
                {
                    return await BuildAsync(scopedDbContext, token).ConfigureAwait(false);
                }
                catch
                {
                    await scopedDbContext.DisposeAsync().ConfigureAwait(false);

                    throw;
                }
            }

            private async Task<IIsolatedRunScope> BuildAsync(DbContext scopedDbContext, CancellationToken token)
            {
                var scopedGuardRejectionRepository = new AskJoobyAgentGuardRejectionRepository(scopedDbContext);

                var ragClient = new AskJoobyRagClient(
                    new SearchAskJoobyRagChunkQuery(scopedDbContext), embeddingGenerator, ragReranker,
                    new GetAskJoobyRagChunkByHashQuery(scopedDbContext),
                    new GetAskJoobyRagChunkByParentHashQuery(scopedDbContext), ragCandidateCount, rerankMinScore,
                    promotionBudgetCharacters, ragMaxCandidateCharacters,
                    corpusNotice: RagCorpusLoadingNotice.Create(scopedDbContext, stringLocalizerFactory, log));

                var memoryClient = new AskJoobyMemoryClient(
                    new AskJoobyMemoryRepository(scopedDbContext, tenantRegistryId, userName),
                    new SearchAskJoobyMemoryQuery(scopedDbContext, memoryDecayHalfLifeDays), tenantRegistryId,
                    userName, embeddingGenerator, conversationId, scopedGuardRejectionRepository);

                var historyClient = new AskJoobyConversationHistoryClient(
                    new SearchAskJoobyConversationHistoryQuery(scopedDbContext), tenantRegistryId, userName,
                    embeddingGenerator);

                var recorder = new AskJoobyRunRecorder(
                    new AskJoobyRunRepository(scopedDbContext), new AskJoobyToolCallRepository(scopedDbContext),
                    new AskJoobyModelCallRepository(scopedDbContext),
                    new AskJoobyEmbeddingCallRepository(scopedDbContext),
                    new AskJoobyRerankCallRepository(scopedDbContext),
                    new AskJoobyWebSearchCallRepository(scopedDbContext),
                    new AskJoobyOpenCorporatesCallRepository(scopedDbContext), conversationId, tenantRegistryId,
                    userName, settingsStamp, new AskJoobyTurnEventRepository(scopedDbContext), promptAdditionsHash);

                var sqlQueryClient = new AskJoobySqlQueryClient(
                    connectionString, scopedDbContext, log, userName, hasPermission, conversationId,
                    reportConnectionString, true);

                var cacheClient = new AskJoobyDataCacheClient(
                    new AskJoobyDataCacheRepository(scopedDbContext, tenantRegistryId, userName), conversationId,
                    advancedAnalyticsCache: new AdvancedAnalyticsCachedTableReader(scopedDbContext, tenantRegistryId,
                        userName));

                var exportClient = new AskJoobyFileExportClient(
                    new AskJoobyFileRepository(scopedDbContext, tenantRegistryId, userName), conversationId);

                var workflowProgressClient = conversationId is { } scopedConversationId
                    ? new AskJoobyWorkflowProgressClient(
                        new GetAskJoobyWorkflowProgressQuery(scopedDbContext, scopedConversationId),
                        new AskJoobyWorkflowStepRepository(scopedDbContext, tenantRegistryId, userName),
                        scopedConversationId)
                    : null;

                var guardRejectionLedger = new AskJoobyPersistedGuardRejectionLedger(
                    scopedGuardRejectionRepository, conversationId, tenantRegistryId, userName);

                if (rServer is null || stringLocalizerFactory is null || serviceChangeBus is null)
                {
                    return new AskJoobyIsolatedRunScope(scopedDbContext, ragClient, memoryClient, historyClient,
                        recorder, sqlQueryClient, cacheClient, exportClient, workflowProgressClient,
                        null, guardRejectionLedger);
                }

                var scriptExecutionService = await ScriptExecutionService.CreateAsync(scopedDbContext, userName,
                        log, stringLocalizerFactory, serviceChangeBus, rServer, cacheClient, token)
                    .ConfigureAwait(false);

                IScriptExecutionClient scriptExecutionClient =
                    new AskJoobyScriptExecutionClient(new ScriptExecutionGateway(scriptExecutionService));

                return new AskJoobyIsolatedRunScope(scopedDbContext, ragClient, memoryClient, historyClient,
                    recorder, sqlQueryClient, cacheClient, exportClient, workflowProgressClient,
                    scriptExecutionClient, guardRejectionLedger);
            }
        }

        private sealed class AskJoobyIsolatedRunScope(
            DbContext dbContext,
            IRagClient rag,
            IMemoryClient memory,
            IConversationHistoryClient history,
            IRunRecorder recorder,
            ISqlQueryClient sqlQuery,
            IToolResultCache cache,
            IFileExportClient export,
            IWorkflowProgressClient? workflowProgress,
            IScriptExecutionClient? scriptExecution,
            IAgentGuardRejectionLedger guardRejectionLedger) : IIsolatedRunScope
        {
            public IRagClient Rag { get; } = rag;
            public IMemoryClient Memory { get; } = memory;
            public IConversationHistoryClient History { get; } = history;
            public IRunRecorder Recorder { get; } = recorder;
            public ISqlQueryClient SqlQuery { get; } = sqlQuery;
            public IToolResultCache Cache { get; } = cache;
            public IFileExportClient Export { get; } = export;
            public IWorkflowProgressClient? WorkflowProgress { get; } = workflowProgress;
            public IScriptExecutionClient? ScriptExecution { get; } = scriptExecution;
            public IAgentGuardRejectionLedger GuardRejectionLedger { get; } = guardRejectionLedger;

            public ValueTask DisposeAsync()
            {
                return dbContext.DisposeAsync();
            }
        }
    }
}