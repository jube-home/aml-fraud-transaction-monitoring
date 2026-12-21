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

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using FluentAssertions;
using Jube.AskJooby.Agents.Basic;
using Jube.AskJooby.Agents.Basic.Models;
using Jube.AskJooby.Agents.Models;
using Jube.AskJooby.DataCache.Interfaces;
using Jube.AskJooby.Delegation;
using Jube.AskJooby.Security;
using Jube.AskJooby.Security.Models;
using Jube.AskJooby.Tools.Charting.Interfaces;
using Jube.AskJooby.Tools.Compaction.Interfaces;
using Jube.AskJooby.Tools.DemoDataset.Interfaces;
using Jube.AskJooby.Tools.Export.Interfaces;
using Jube.AskJooby.Tools.History.Interfaces;
using Jube.AskJooby.Tools.Memory.Interfaces;
using Jube.AskJooby.Tools.OpenCorporates.Interfaces;
using Jube.AskJooby.Tools.Rag.Interfaces;
using Jube.AskJooby.Tools.ScriptExecution.Interfaces;
using Jube.AskJooby.Tools.SqlQuery.Interfaces;
using Jube.AskJooby.Tools.WebSearch.Interfaces;
using Jube.AskJooby.Tools.Workflows.Interfaces;
using Jube.Service.Agent.AdvancedAnalyticsTools;
using Jube.Service.Agent.FunctionTools;
using Jube.Service.Agent.PageAgentToolBinder;
using Jube.Service.Agent.PageAgentToolBinder.Models;
using Jube.Service.Agent.RuleExtensionTools;
using Jube.Service.Reactivity;
using Jube.Service.Reactivity.Interfaces;
using Jube.Test.Convention.Models;
using Jube.Test.Infrastructure;
using log4net;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.Convention
{
    [Trait("Category", "Convention")]
    public sealed class ToolResultProvenanceConventionTests
    {
        private static readonly string[] screenedTools =
        [
            "SearchWeb", "SearchCompanyByName", "GetCompanyDetails", "SearchBeneficialOwners", "Recall",
            "SearchHistory", "SearchCompactedHistory"
        ];

        private static readonly string[] dataReadingTools =
        [
            "RunSqlQuery", "ExplainSqlQuery", "InspectTableStatistics", "AnalyseQueryHistory",
            "ListQueryableTables", "SchemaTable", "SchemaRelations", "SchemaJoinPath", "InspectDataSchema",
            "PreviewDataRows", "QueryCachedData", "GetDemoDataset", "RunScript"
        ];

        private static List<AgentToolDefinition> AllAgentTools()
        {
            var context = new RunContext(null, null, null, _ => true, ExportSink: new ExportSink(),
                HandBack: new HandBackSignal(), CompactedHistory: NeverCalled<ICompactedHistoryClient>(),
                WebSearch: NeverCalled<IWebSearchClient>(), OpenCorporates: NeverCalled<IOpenCorporatesClient>());

            var args = new AgentToolFactoryArgs(
                NeverCalled<IRagClient>(), NeverCalled<IMemoryClient>(), NeverCalled<IConversationHistoryClient>(),
                NeverCalled<IChatClient>(), 0, context, NeverCalled<ISqlQueryClient>(),
                NeverCalled<IToolResultCache>(), NeverCalled<IFileExportClient>(),
                ChartRenderer: NeverCalled<IChartRenderer>(), DemoDatasets: NeverCalled<IDemoDatasetProvider>(),
                WorkflowProgress: NeverCalled<IWorkflowProgressClient>(),
                ScriptExecution: NeverCalled<IScriptExecutionClient>());

            return
            [
                .. AgentDefinitions.All.SelectMany(pair => pair.Value.ToolsFactory(args with { AgentType = pair.Key }))
            ];
        }

        private static T NeverCalled<T>() where T : class
        {
            return DispatchProxy.Create<T, NeverCalledProxy>();
        }

        private static ServiceProvider BuildServices()
        {
            var services = new ServiceCollection();
            services.AddSingleton<ILog>(TestLog.NoOp);

            services.AddSingleton<IStringLocalizerFactory>(
                new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                    NullLoggerFactory.Instance));

            services.AddSingleton<IServiceChangeBus>(new NullServiceChangeBus());

            return services.BuildServiceProvider();
        }

        [Fact]
        public void EveryToolNameHasOneResultProvenanceAcrossAllAgents()
        {
            AllAgentTools()
                .GroupBy(tool => tool.Function.Name)
                .Where(group => group.Select(tool => tool.ResultProvenance).Distinct().Count() > 1)
                .Select(group => group.Key)
                .Should().BeEmpty();
        }

        [Fact]
        public void TheToolsAgentDefinitionsLeavesScreenedAreExactlyTheListedOnes()
        {
            AllAgentTools()
                .Where(tool => !AgentGuardToolProvenance.SkipsResultScreening(tool.ResultProvenance))
                .Select(tool => tool.Function.Name)
                .Distinct()
                .Should().BeEquivalentTo(screenedTools);
        }

        [Fact]
        public void EveryDataReadingToolIsDeclaredPlatformData()
        {
            var tools = AllAgentTools().Where(tool => dataReadingTools.Contains(tool.Function.Name)).ToList();

            tools.Select(tool => tool.Function.Name).Distinct().Should().BeEquivalentTo(dataReadingTools);
            tools.Should().OnlyContain(tool => tool.ResultProvenance == ToolResultProvenance.PlatformData);
        }

        [Fact]
        public void EveryFunctionToolIsCallerSupplied()
        {
            var functionTools = FunctionToolBinder.Bind(
                [.. FunctionToolAgentToolNames.All.SelectMany(pair => pair.Value).Distinct()]);
            var ruleExtensionTools = RuleExtensionToolBinder.Bind(RuleExtensionAgentToolNames.Tools);

            functionTools.Should().NotBeEmpty()
                .And.OnlyContain(tool => tool.ResultProvenance == ToolResultProvenance.CallerSupplied);
            ruleExtensionTools.Should().NotBeEmpty()
                .And.OnlyContain(tool => tool.ResultProvenance == ToolResultProvenance.CallerSupplied);
        }

        [Fact]
        public void EveryAdvancedAnalyticsToolIsPlatformData()
        {
            var computation = AdvancedAnalyticsAgentToolBinder.ComputationGroups
                .SelectMany(group => AdvancedAnalyticsAgentToolBinder.Bind(group))
                .ToList();

            var context = new ServiceAgentBindingContext(null!, "user", BuildServices(), false,
                CancellationToken.None);

            var training = AdvancedAnalyticsTrainingToolBinder.Bind(context,
            [
                .. AdvancedAnalyticsTrainingAgentToolNames.All.SelectMany(pair => pair.Value).Distinct()
            ], TestLog.NoOp);

            computation.Should().NotBeEmpty()
                .And.OnlyContain(tool => tool.ResultProvenance == ToolResultProvenance.PlatformData);
            training.Should().NotBeEmpty()
                .And.OnlyContain(tool => tool.ResultProvenance == ToolResultProvenance.PlatformData);
        }

        [Fact]
        public void EveryCatalogueToolIsPlatformData()
        {
            var context = new ServiceAgentBindingContext(null!, "user", null!, false, CancellationToken.None);
            var tools = new List<AgentToolDefinition>();

            foreach (var name in new[] { "EntityAnalysisModelTagList", "EntityAnalysisModelTagCreate" })
            {
                PageAgentToolBinder.AddBound(context, tools, name,
                    AIFunctionFactory.Create(() => string.Empty, name));
            }

            tools.Should().HaveCount(2)
                .And.OnlyContain(tool => tool.ResultProvenance == ToolResultProvenance.PlatformData);
        }
    }
}
