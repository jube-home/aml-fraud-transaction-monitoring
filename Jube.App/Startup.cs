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

using Jube.BackgroundJobs.PlatformHold;
using Jube.App.Wire.Models;
using Jube.Data.Repository.Models;
using System;
using Jube.RespMessageQueue;
using Jube.Data.Reporting.Check;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using System.Threading;
using System.Threading.Tasks;
using FluentMigrator.Runner;
using FluentMigrator.Runner.Conventions;
using Jube.Data.Schema;
using Jube.DynamicEnvironment;
using Jube.App.Code;
using Jube.App.Code.AskJooby;
using Jube.App.Code.Authorization;
using Jube.App.Code.Authorization.Interfaces;
using Jube.App.Code.Interfaces;
using Jube.App.Code.Models;
using Jube.App.Code.ServiceChange;
using Jube.App.Code.Waf;
using Jube.App.Code.Watcher;
using Jube.App.Endpoints;
using Jube.App.Endpoints.AskJoobyAnalytics;
using Jube.App.Endpoints.Mocks;
using Jube.App.Endpoints.Query;
using Jube.App.Endpoints.Repository;
using Jube.App.Endpoints.VersionHistory;
using Jube.App.Middlewares;
using Jube.App.Middlewares.Extensions;
using Jube.App.Middlewares.Models;
using Jube.App.Wire;
using Jube.AskJooby.Agents;
using Jube.AskJooby.Control;
using Jube.AskJooby.Control.Interfaces;
using Jube.AskJooby.Guidance;
using Jube.AskJooby.Guidance.Interfaces;
using Jube.AskJooby.Observability;
using Jube.AskJooby.Routing.Interfaces;
using Jube.AskJooby.Security;
using Jube.AskJooby.Security.Models;
using Jube.Cache;
using Jube.Cache.Models;
using Jube.Cache.Orchestrator;
using Jube.Cache.Orchestrator.Topology;
using Jube.Cache.Resp.Interfaces;
using Jube.Cache.Observability;
using Jube.Cache.Resp.Callback;
using Jube.Data.Context;
using Jube.Data.Observability;
using Jube.Data.Reporting;
using Jube.Data.Observability.NpgsqlEventCounterBridge;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Dto.Forms;
using Jube.Engine.BackgroundTasks.TaskStarters.Metrics;
using Jube.Engine.BackgroundTasks.TaskStarters.Metrics.OpenTelemetry;
using Jube.Engine.EntityAnalysisModelInvoke.ImplicitAsync;
using Jube.Engine.EntityAnalysisModelInvoke.ImplicitAsync.Interfaces;
using Jube.Engine.Helpers;
using Jube.Engine.Observability;
using Jube.Engine.Observability.RespHighAvailability;
using Jube.App.HttpHeaders;
using Jube.Migrations.Baseline;
using Jube.Migrations.Maintenance;
using Jube.Migrations.Upgrade;
using Jube.ResilientNpgsqlConnection;
using Jube.AskJooby.Tools.OpenCorporates.Interfaces;
using Jube.AskJooby.Tools.WebSearch.Interfaces;
using Jube.AskJooby.Tools.WebSearch.Models;
using Jube.Service.DynamicSql;
using Jube.Service.AskJoobyTurnControl;
using Jube.Service.EnvironmentSettingRefresh;
using Jube.Service.Query.UploadScanProbe;
using Jube.Service.SoakProbe;
using Jube.Service.Repository.AskJoobySetting;
using Jube.AskJooby.Settings;
using Jube.AskJooby.Settings.Interfaces;
using Jube.Service.AskJoobyOpenCorporates;
using Jube.Service.AskJoobyRagChunk;
using Jube.Service.AskJoobyRagChunk.Interfaces;
using Jube.Service.AskJoobyWebSearch;
using Jube.Service.Query.CaseNarrative.Interfaces;
using Jube.Service.Authentication;
using Jube.Service.Observability;
using Jube.Service.UserState;
using Jube.Service.Observability.OtlpDispatchCounters;
using Jube.Service.Query.FormModel;
using Jube.Service.Query.GridModel;
using Jube.Service.Query.ArchiveKeyReindex;
using Jube.Service.Query.AskJoobyBenchmark;
using Jube.Service.Query.FirstResponder;
using Jube.Service.Query.Health;
using Jube.Service.Query.Health.Models;
using Jube.Service.Query.SanctionEntryImport;
using Jube.Service.Query.CaseKeyJournal;
using Jube.Service.Query.CaseSimilarity;
using Jube.Service.Query.Graph;
using Jube.Service.Query.CaseNarrative;
using Jube.Service.Query.ModelDrift;
using Jube.Service.Query.RagCorpusSync;
using Jube.Service.Query.ExhaustiveInstanceDatasetUpload;
using Jube.Service.Query.PreservationOperation;
using Jube.Service.Query.CaseTriage;
using Jube.Service.Query.EntityRiskRating;
using Jube.Service.Query.ModelGovernance;
using Jube.Service.Reactivity;
using Jube.Service.Reactivity.Interfaces;
using Jube.BackgroundJobs;
using Jube.Service.AskJoobyRoutingWarmup;
using Jube.BackgroundJobs.Interfaces;
using Jube.BackgroundJobs.Models;
using Jube.Service.EntityApproval;
using Jube.Service.Process;
using Jube.TaskCancellation;
using Jube.TaskCancellation.Interfaces;
using Jube.TaskCancellation.Models;
using Jube.UploadScan;
using Jube.UploadScan.Interfaces;
using Jube.Validations.EntityAnalysisModelTag;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HostFiltering;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.OpenApi.Models;
using Newtonsoft.Json.Serialization;
using Npgsql;
using OpenTelemetry;
using OpenTelemetry.Exporter;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using RabbitMQ.Client;
using StackExchange.Redis;
using log4net;

namespace Jube.App
{
    public class Startup
    {
        private const int OtlpExporterTimeoutMilliseconds = 5000;
        private const int BatchMaxQueueSize = 2048;
        private const int BatchScheduledDelayMilliseconds = 5000;
        private const int BatchExporterTimeoutMilliseconds = 10000;
        private const int MetricExportIntervalMilliseconds = 60000;

        public void ConfigureServices(IServiceCollection services)
        {
            var dynamicEnvironment = AddSingletonForDynamicEnvironmentAndLogging(services, out var log);
            AddSingletonForUploadScan(services, dynamicEnvironment, log);
            WarnOnReportConnection(dynamicEnvironment, log);
            Engine.CaseEscalation.CaseStatusDispatchRegistry.Current =
                new Service.CaseDispatch.ServiceCaseStatusDispatcher();
            Engine.CaseEscalation.CaseChecklistBypassRegistry.Current =
                new Service.Query.CaseChecklist.ServiceCaseChecklistBypass(dynamicEnvironment, log);
            var cancellationTokenProvider = AddSingletonForCancellationToken(services);
            var taskCoordinator = AddSingletonForTaskCoordinator(services, cancellationTokenProvider, log,
                dynamicEnvironment);
            var contractResolver = AddSingletonForJsonSerializationHelper(services);

            services.AddSingleton(FormModelRegistry.Build(typeof(FormEndpointAttribute).Assembly,
                typeof(EntityAnalysisModelTagDtoValidator).Assembly));
            services.AddSingleton(GridModelRegistry.Build(typeof(GridEndpointAttribute).Assembly));

            ConfigureThreadPool(dynamicEnvironment, log);
            ConfigureObservabilityThresholds(dynamicEnvironment, log);
            ConfigureShutdownBudget(services, dynamicEnvironment, log);
            ValidateConnectionToPostgres(dynamicEnvironment.AppSettings("ConnectionString"), log);
            PlatformHoldBoot.WaitUnlessMigrating(dynamicEnvironment, log);

            SqlSchemaSnapshotCache.DefaultConnectionStringProvider = () =>
                dynamicEnvironment.AppSettings("ReportConnectionString") ??
                dynamicEnvironment.AppSettings("ConnectionString");
            SqlSchemaSnapshotCache.Invalidate();
            ConnectionStringChangeReaction.Attach(dynamicEnvironment, log);

            var callbacks = AddSingletonForCallbacks(services);
            var watcherStreamRegistry = AddSingletonForWatcherStreamRegistry(services, log);
            var serviceChangeStreamRegistry = AddSingletonForServiceChangeStreamRegistry(services, log);

            var cacheService = AddSingletonForCacheService(services, callbacks,
                int.Parse(dynamicEnvironment.AppSettings("CallbackTimeout") ?? "1000"),
                taskCoordinator, dynamicEnvironment, log, watcherStreamRegistry, cancellationTokenProvider);

            var respMessageQueueConnection =
                AddSingletonForRespMessageQueueConnection(services, cacheService, dynamicEnvironment, log);

            AddSingletonForTokensCache(services, log, dynamicEnvironment, cacheService, taskCoordinator);

            var rabbitMqConnection = AddSingletonForRabbitMqConnection(services, dynamicEnvironment, log);
            var implicitAsyncInvocationTracker = AddSingletonForImplicitAsyncInvocationTracker(services, log,
                taskCoordinator.BackgroundJobs);

            var openTelemetryExcludeCache =
                AddSingletonForOpenTelemetryExcludeCache(services, log, dynamicEnvironment, taskCoordinator);

            var logCounterRuleCache = AddSingletonForLogCounterRuleCache(services, log, dynamicEnvironment,
                taskCoordinator, openTelemetryExcludeCache);

            var svirfdHost = AddSingletonForSvirfd(services, dynamicEnvironment, log);

            AddSingletonForEngine(services, dynamicEnvironment, log, rabbitMqConnection, cacheService,
                respMessageQueueConnection, contractResolver,
                taskCoordinator, implicitAsyncInvocationTracker, openTelemetryExcludeCache, logCounterRuleCache,
                svirfdHost);

            AddSingletonForIdentity(services);
            AddSingletonForLoginSourceIpThrottle(services);
            AddSingletonForGlobalHttpRequestSourceIpThrottle(services);
            ConfigureAuthentication(services, dynamicEnvironment, log);
            AddGenericServicesRequired(services, watcherStreamRegistry, serviceChangeStreamRegistry);

            _ = WireOptions.TryParse(dynamicEnvironment.AppSettings("WireSerialisationMode"), out var wireMode);
            _ = WireOptions.TryParseCompression(dynamicEnvironment.AppSettings("WireMessagePackCompression"),
                out var wireCompression);
            var wireGeneratedDecoders = !"False".Equals(dynamicEnvironment.AppSettings("WireGeneratedDecoders"),
                StringComparison.OrdinalIgnoreCase);

            if ("True".Equals(dynamicEnvironment.AppSettings("WireEnvelopeEncryption"),
                    StringComparison.OrdinalIgnoreCase))
            {
                var wireCipher = new WireCipher(dynamicEnvironment.AppSettings("WireEnvelopeEncryptionPrivateKey"),
                    dynamicEnvironment.AppSettings("WireEnvelopeEncryptionPublicKey"));

                services.AddSingleton(wireCipher);
                services.AddSingleton<ICacheWireReplayRepository>(cacheService.CacheWireReplayRepository);
                services.AddSingleton(TimeProvider.System);
                services.AddSingleton(new WireOptions(wireMode, wireCipher.PublicKey, wireCompression,
                    wireGeneratedDecoders));
            }
            else
            {
                services.AddSingleton(new WireOptions(wireMode, compression: wireCompression,
                    generatedDecoders: wireGeneratedDecoders));
            }

            _ = WireOptions.TryParseHttpCompression(dynamicEnvironment.AppSettings("WireHttpCompression"),
                out var wireHttpCompression);
            _ = WireOptions.TryParseHttpCompressionLevel(dynamicEnvironment.AppSettings("WireHttpCompressionLevel"),
                out var wireHttpCompressionLevel);

            if (wireHttpCompression != WireHttpCompressionKind.None)
            {
                services.AddWireHttpCompression(wireHttpCompression, wireHttpCompressionLevel,
                    wireCompression == WireCompression.Lz4);
            }

            AddDataProtection(services, dynamicEnvironment);
            AddSwagger(services);
            AddSingletonForServiceChangeBus(services, dynamicEnvironment, cacheService, serviceChangeStreamRegistry,
                taskCoordinator.BackgroundJobs);
            AddSingletonForAskJoobyAgentGuidanceExchange(services);
            AddSingletonForAskJoobyTurnTracker(services);
            AddSingletonForAskJoobyLiveTurnRegistry(services);
            AddSingletonForAskJoobySettings(services, dynamicEnvironment, log);
            AddSingletonForAskJooby(services, dynamicEnvironment, log);
            AddSingletonForAskJoobyWebSearch(services, dynamicEnvironment, log);
            AddSingletonForAskJoobyOpenCorporates(services, dynamicEnvironment, log);
            Code.ProcessEngine.ProcessFeatureRegistration.AddProcessFeature(services, dynamicEnvironment, log);

            AddOpenTelemetry(services, dynamicEnvironment, cacheService, openTelemetryExcludeCache, log,
                taskCoordinator);

            var openTelemetryMetricCaptureSamplePercentage = double.Parse(
                dynamicEnvironment.AppSettings("OpenTelemetryMetricCaptureSamplePercentage"),
                CultureInfo.InvariantCulture);

            OpenTelemetryMetricCapture.Start(openTelemetryMetricCaptureSamplePercentage, ServiceDiagnostics.Name,
                EngineDiagnostics.Name, DataDiagnostics.Name, CacheDiagnostics.Name, "System.Runtime",
                "System.Net.Http",
                "Microsoft.AspNetCore.Hosting", "Microsoft.AspNetCore.Server.Kestrel",
                "Microsoft.AspNetCore.Authentication", "Microsoft.AspNetCore.Authorization",
                "OpenTelemetry.Instrumentation.Process");

            RespCommandMetricBridge.Start();
            DataDiagnostics.Start();
            NpgsqlEventCounterBridge.Start();

            WafAttackCapture.RegisterBackgroundQueue(taskCoordinator.BackgroundJobs.Queues);
            DynamicEnvironment.Logging.ApplicationLogCapture.RegisterBackgroundQueue(
                taskCoordinator.BackgroundJobs.Queues);

            GetHttpHeadersFromDatabaseAndCreateSingleton(services, dynamicEnvironment, log, taskCoordinator);
            WriteWelcomeMessageToConsole();
        }

        public void Configure(IApplicationBuilder app, IWebHostEnvironment env,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, ILog log)
        {
            var jobsStartedOnceListening =
                ComposeJobsStartedOnceListening(app.ApplicationServices, dynamicEnvironment, log);

            try
            {
                if (dynamicEnvironment.AppSettings("UseForwardedHeaders")
                    .Equals("True", StringComparison.OrdinalIgnoreCase))
                {
                    var startupOptions = new ForwardedHeadersOptions
                    {
                        ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
                    };

                    startupOptions.KnownIPNetworks.Clear();
                    startupOptions.KnownProxies.Clear();

                    app.UseForwardedHeaders(startupOptions);
                }

                if (env.IsDevelopment())
                {
                    app.UseDeveloperExceptionPage();
                }

                app.UseWhen(
                    httpContext =>
                        !httpContext.Request.Path.StartsWithSegments("/api/invoke", StringComparison.OrdinalIgnoreCase),
                    appBuilder => appBuilder.UseExceptionHandler(handler => handler.Run(context =>
                    {
                        context.Response.StatusCode = StatusCodes.Status500InternalServerError;

                        return Task.CompletedTask;
                    }))
                );

                app.UseWhen(
                    httpContext =>
                        !httpContext.Request.Path.StartsWithSegments("/api/invoke", StringComparison.OrdinalIgnoreCase),
                    appBuilder =>
                        appBuilder
                            .UseHsts()
                );

                app.UseWhen(
                    httpContext =>
                        !httpContext.Request.Path.StartsWithSegments("/api/invoke", StringComparison.OrdinalIgnoreCase),
                    appBuilder => appBuilder.UseHttpsRedirection()
                );

                if (WireOptions.TryParseHttpCompression(dynamicEnvironment.AppSettings("WireHttpCompression"),
                        out var httpCompression) && httpCompression != WireHttpCompressionKind.None)
                {
                    app.UseResponseCompression();
                }

                app.UseMiddleware<RequestHardeningMiddleware>();

                app.Use(async (httpContext, next) =>
                {
                    var target = HttpMethods.IsGet(httpContext.Request.Method) ||
                                 HttpMethods.IsHead(httpContext.Request.Method)
                        ? LegacyPageRedirects.Resolve(httpContext.Request.Path, httpContext.Request.Query)
                        : null;

                    if (target == null)
                    {
                        await next(httpContext);

                        return;
                    }

                    httpContext.Response.Redirect(target);
                });

                app.UseRouting();

                app.UseRequestLocalization(RequestLocalisation.Options());

                app.UseMiddleware<VersionConflictMiddleware>();

                app.UseWhen(
                    httpContext =>
                        !httpContext.Request.Path.StartsWithSegments("/api/invoke", StringComparison.OrdinalIgnoreCase),
                    appBuilder => appBuilder.UseMiddleware<PlatformHoldMiddleware>()
                );

                app.UseAuthentication();
                app.UseAuthorization();
                app.UseMiddleware<UnmatchedApiChallengeMiddleware>();

                app.UseWhen(
                    httpContext =>
                        !httpContext.Request.Path.StartsWithSegments("/api/invoke", StringComparison.OrdinalIgnoreCase),
                    appBuilder => appBuilder.UseMiddleware<GlobalHttpRateLimitMiddleware>()
                );

                if ("True".Equals(dynamicEnvironment.AppSettings("WireEnvelopeEncryption"),
                        StringComparison.OrdinalIgnoreCase))
                {
                    app.UseMiddleware<WireEncryptionMiddleware>();
                }

                app.UseMiddleware<MessagePackRequestMiddleware>();
                app.UseMiddleware<EmptyBodyGuardMiddleware>();
                app.UseMiddleware<WafMiddleware>();

                app.UseWhen(
                    httpContext =>
                        !httpContext.Request.Path.StartsWithSegments("/api/invoke", StringComparison.OrdinalIgnoreCase),
                    appBuilder => appBuilder.UseMiddleware<TokenRefreshMiddleware>()
                );

                var lifetime = app.ApplicationServices.GetRequiredService<IHostApplicationLifetime>();

                app.UseWhen(context => context.Request.Path.StartsWithSegments("/api") &&
                                       lifetime.ApplicationStopping.IsCancellationRequested,
                    branch => branch.UseConditionalConnectionCloseWhenStopping());

                app.UseWhen(context => context.Request.Path.StartsWithSegments("/login"), appBuilder =>
                {
                    appBuilder.Use(async (context, next) =>
                    {
                        context.Response.OnStarting(() =>
                        {
                            context.Response.Headers.CacheControl = "no-store";
                            context.Response.Headers["Referrer-Policy"] = "no-referrer";

                            return Task.CompletedTask;
                        });

                        await next.Invoke();
                    });
                });

                app.UseWhen(
                    httpContext =>
                        !httpContext.Request.Path.StartsWithSegments("/api/invoke", StringComparison.OrdinalIgnoreCase),
                    appBuilder => appBuilder.UseStatusCodePages(context =>

                    {
                        var request = context.HttpContext.Request;
                        var response = context.HttpContext.Response;

                        if (response.StatusCode != (int)HttpStatusCode.Unauthorized)
                        {
                            return Task.CompletedTask;
                        }

                        if (!request.Path.StartsWithSegments("/api"))
                        {
                            response.Redirect(
                                $"/login?redirect={Uri.EscapeDataString(request.Path + request.QueryString)}");
                        }

                        return Task.CompletedTask;
                    })
                );

                app.UseWhen(
                    httpContext =>
                        !httpContext.Request.Path.StartsWithSegments("/api/invoke", StringComparison.OrdinalIgnoreCase),
                    appBuilder => appBuilder.UseResponseHttpHeadersMiddleware()
                );

                app.UseWhen(
                    httpContext =>
                        !httpContext.Request.Path.StartsWithSegments("/api/invoke", StringComparison.OrdinalIgnoreCase),
                    appBuilder => appBuilder.RequestTrackingMiddleware()
                );

                app.UseWhen(
                    httpContext =>
                        !httpContext.Request.Path.StartsWithSegments("/api/invoke", StringComparison.OrdinalIgnoreCase),
                    appBuilder => appBuilder.UseMiddleware<ClientBuildAssetMiddleware>()
                );

                app.UseWhen(
                    httpContext =>
                        !httpContext.Request.Path.StartsWithSegments("/api/invoke", StringComparison.OrdinalIgnoreCase),
                    appBuilder => appBuilder.UseMiddleware<ClientPrecompressedAssetMiddleware>()
                );

                app.UseWhen(
                    httpContext =>
                        !httpContext.Request.Path.StartsWithSegments("/api/invoke", StringComparison.OrdinalIgnoreCase),
                    appBuilder => appBuilder.UseStaticFiles(new StaticFileOptions
                    {
                        OnPrepareResponse = staticFileContext =>
                        {
                            staticFileContext.Context.Response.Headers.CacheControl =
                                staticFileContext.Context.Request.Path.StartsWithSegments("/assets",
                                    StringComparison.OrdinalIgnoreCase)
                                    ? "public, max-age=31536000, immutable"
                                    : "no-cache";
                        }
                    })
                );

                app.UseWhen(
                    httpContext => httpContext.Request.Path.StartsWithSegments("/swagger",
                        StringComparison.OrdinalIgnoreCase),
                    appBuilder => appBuilder.UseMiddleware<SwaggerAuthenticationMiddleware>()
                );

                app.UseWhen(
                    httpContext => httpContext.Request.Path.Equals("/swagger/swagger-initializer.js",
                        StringComparison.OrdinalIgnoreCase),
                    appBuilder => appBuilder.Run(context =>
                    {
                        context.Response.StatusCode = StatusCodes.Status404NotFound;

                        return Task.CompletedTask;
                    })
                );

                app.UseWhen(
                    httpContext =>
                        !httpContext.Request.Path.StartsWithSegments("/api/invoke", StringComparison.OrdinalIgnoreCase),
                    appBuilder => appBuilder.UseSwagger()
                );

                app.UseWhen(
                    httpContext =>
                        !httpContext.Request.Path.StartsWithSegments("/api/invoke", StringComparison.OrdinalIgnoreCase),
                    appBuilder => appBuilder.UseSwaggerUI(c =>
                    {
                        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Jube API v1");
                    })
                );

                app.UseEndpoints(endpoints =>
                {
                    endpoints.MapControllers();

                    var wire = endpoints.MapGroup(string.Empty)
                        .AddEndpointFilter<MessagePackResponseFilter>()
                        .RefuseNullBody()
                        .NotFoundForMissingRow()
                        .AllowMessagePack("True".Equals(dynamicEnvironment.AppSettings("WireEnvelopeEncryption"),
                            StringComparison.OrdinalIgnoreCase));
                    wire.MapAntiforgeryTokenEndpoints();
                    wire.MapWireSchemaEndpoints();
                    wire.MapMeEndpoints();
                    wire.MapUserNotificationEndpoints();
                    wire.MapCaseBulkEndpoints();
                    wire.MapSanctionExemptionEndpoints();
                    wire.MapCaseLinkEndpoints();
                    wire.MapCaseAgentRunEndpoints();
                    wire.MapCaseQaReviewEndpoints();
                    wire.MapCaseAnalystAssessmentEndpoints();
                    wire.MapCaseAgentReplayEndpoints();
                    wire.MapEntityRiskRatingEndpoints();
                    wire.MapGraphEntityMatchEndpoints();
                    wire.MapInboundQueueEndpoints();
                    wire.MapCaseReportEndpoints();
                    wire.MapCaseReportProfileEndpoints();
                    wire.MapErasureEndpoints();
                    wire.MapModelGovernanceEndpoints();
                    wire.MapCaseWorkflowRiskSummaryEndpoints();
                    wire.MapEntityAnalysisModelEndpoints();
                    wire.MapEntityAnalysisModelRequestXPathEndpoints();
                    wire.MapEntityAnalysisModelInlineFunctionEndpoints();
                    wire.MapEntityAnalysisModelInlineScriptEndpoints();
                    wire.MapEntityAnalysisModelGatewayRuleEndpoints();
                    wire.MapEntityAnalysisModelSanctionEndpoints();
                    wire.MapEntityAnalysisModelTagEndpoints();
                    wire.MapEntityAnalysisModelResponseElevationRangeEndpoints();
                    wire.MapEntityApprovalEndpoints();
                    wire.MapVersionHistoryEndpoints();
                    wire.MapEntityAnalysisModelStagePerformanceCounterEndpoints();
                    wire.MapEntityAnalysisModelIntegrityEndpoints();
                    wire.MapQueryBuilderEndpoints();
                    wire.MapEntityAnalysisModelEngineStateEndpoints();
                    wire.MapEntityAnalysisModelDependencyGraphEndpoints();
                    wire.MapEntityAnalysisModelDependencyEndpoints();
                    wire.MapEntityAnalysisModelBacktestEndpoints();
                    wire.MapEntityAnalysisModelResponseTimePipelineCounterEndpoints();
                    wire.MapEntityAnalysisModelTaskPerformanceCounterEndpoints();
                    wire.MapApplicationLogEntryEndpoints();
                    wire.MapWafAttackEndpoints();
                    wire.MapDotNetRuntimeMetricEndpoints();
                    wire.MapPostgresMetricEndpoints();
                    wire.MapRespMetricEndpoints();
                    wire.MapRespSlowOperationEndpoints();
                    wire.MapRespConnectionMultiplexerMetricEndpoints();
                    wire.MapPostgresTableStatisticsEndpoints();
                    wire.MapPostgresIndexStatisticsEndpoints();
                    wire.MapPostgresReplicationStatusEndpoints();
                    wire.MapPostgresLogEntryEndpoints();
                    wire.MapContainerLogEntryEndpoints();
                    wire.MapDockerEventEndpoints();
                    wire.MapRespSentinelStatusEndpoints();
                    wire.MapRespSentinelEventEndpoints();
                    wire.MapRespOrchestratorQuorumEndpoints();
                    wire.MapRespOrchestratorStatusEndpoints();
                    wire.MapRespOrchestratorEventEndpoints();
                    wire.MapModelInvokeWarningEndpoints();
                    wire.MapArchiverStagePerformanceCounterEndpoints();
                    wire.MapCaseCreationStagePerformanceCounterEndpoints();
                    wire.MapCaseCreationWarningEndpoints();
                    wire.MapArchiverWarningEndpoints();
                    wire.MapCaptureQueueHealthEndpoints();
                    wire.MapRespConnectionEventEndpoints();
                    wire.MapRespCallCounterEndpoints();
                    wire.MapEtcdMemberStatusEndpoints();
                    wire.MapPatroniMemberStatusEndpoints();
                    wire.MapEtcdClusterEventEndpoints();
                    wire.MapPatroniClusterEventEndpoints();
                    wire.MapDockerContainerMetricEndpoints();
                    wire.MapDockerHostMetricEndpoints();
                    wire.MapHaProxyServerStatusEndpoints();
                    wire.MapFirstResponderInstanceEndpoints();
                    wire.MapAskJoobyModelProfileEndpoints();
                    wire.MapAskJoobyBenchmarkInstanceEndpoints();
                    wire.MapAskJoobyBenchmarkChartEndpoints();
                    wire.MapFirstResponderThresholdEndpoints();
                    wire.MapArchiveKeyReindexEndpoints();
                    wire.MapArchiveKeyStatisticsEndpoints();
                    wire.MapEnvironmentSettingEndpoints();
                    wire.MapPlatformHoldEndpoints();
                    wire.MapDefaultProvisionEndpoints();
                    wire.MapSanctionEntryImportEndpoints();
                    wire.MapHaProxyReachabilityProbeEndpoints();
                    wire.MapOverlayNetworkTaskDriftEndpoints();
                    wire.MapOpenTelemetryMetricEndpoints();
                    wire.MapOpenTelemetryLogCounterEndpoints();
                    wire.MapOpenTelemetryExcludeEndpoints();
                    wire.MapOtlpDispatchCounterEndpoints();
                    wire.MapBackgroundJobPerformanceCounterEndpoints();
                    wire.MapDynamicSqlPerformanceCounterEndpoints();
                    wire.MapBackgroundQueuePerformanceCounterEndpoints();
                    wire.MapRespMessageQueuePerformanceCounterEndpoints();
                    wire.MapCachePayloadRemovalBatchEndpoints();
                    wire.MapCachePayloadLatestRemovalBatchEndpoints();
                    wire.MapCacheTtlCounterEntryRemovalBatchEndpoints();
                    wire.MapLocalCacheInstanceKeyEndpoints();
                    wire.MapLocalCacheInstanceLruEndpoints();
                    wire.MapHashCacheAssemblyInstanceJournalEndpoints();
                    wire.MapVisualisationRegistryDatasourceExecutionLogEndpoints();
                    wire.MapDynamicSqlQueryLogEndpoints();
                    wire.MapUserLoginEndpoints();
                    wire.MapUserLogoutEndpoints();
                    wire.MapActivationWatcherEndpoints();
                    wire.MapWatcherStreamEndpoints();
                    wire.MapServiceChangeStreamEndpoints();
                    wire.MapPostgresActivityEndpoints();
                    wire.MapPostgresStatementStatisticsEndpoints();
                    wire.MapEntityAnalysisModelAbstractionRuleEndpoints();
                    wire.MapEntityAnalysisModelAbstractionCalculationEndpoints();
                    wire.MapEntityAnalysisModelHttpAdaptationEndpoints();
                    wire.MapExhaustiveSearchInstanceEndpoints();
                    wire.MapExhaustiveInstanceDatasetEndpoints();
                    wire.MapAskJoobyAnalyticsInstanceEndpoints();
                    wire.MapAskJoobyAnalyticsModelEndpoints();
                    wire.MapChartsEndpoints();
                    wire.MapEntityAnalysisModelActivationRuleEndpoints();
                    wire.MapEntityAnalysisInlineScriptEndpoints();
                    wire.MapEntityAnalysisModelTtlCounterEndpoints();
                    wire.MapEntityAnalysisModelListEndpoints();
                    wire.MapEntityAnalysisModelListValueEndpoints();
                    wire.MapEntityAnalysisModelDictionaryEndpoints();
                    wire.MapEntityAnalysisModelDictionaryKvpEndpoints();
                    wire.MapEntityAnalysisModelOverrideEndpoints();
                    wire.MapEntityAnalysisModelActivationRuleOverrideEndpoints();
                    wire.MapEntityAnalysisModelReprocessingRuleEndpoints();
                    wire.MapEntityAnalysisModelReprocessingRuleInstanceEndpoints();
                    wire.MapHttpProcessingCounterEndpoints();
                    wire.MapEntityAnalysisAsynchronousQueueBalanceEndpoints();
                    wire.MapEntityAnalysisModelAsynchronousQueueBalanceEndpoints();
                    wire.MapEntityAnalysisModelProcessingCounterEndpoints();
                    wire.MapArchiveEndpoints();
                    wire.MapCaseEndpoints();
                    wire.MapCaseFileEndpoints();
                    wire.MapCaseResearchEndpoints();
                    wire.MapCaseSuppressionEndpoints();
                    wire.MapCaseNoteEndpoints();
                    wire.MapCaseTagEndpoints();
                    wire.MapProcessDefinitionEndpoints();
                    wire.MapProcessInstanceEndpoints();
                    wire.MapProcessHookEndpoints();
                    wire.MapProcessBindingEndpoints();
                    wire.MapModelApprovalProcessEndpoints();
                    wire.MapEntityApprovalProcessEndpoints();
                    wire.MapProcessMapEndpoints();
                    wire.MapProcessDecisionLogEndpoints();
                    wire.MapProcessToolEndpoints();
                    wire.MapProcessTriggerEndpoints();
                    wire.MapProcessDryRunEndpoints();
                    wire.MapProcessBacktestEndpoints();
                    wire.MapProcessOfferEndpoints();
                    wire.MapWorkingCalendarEndpoints();
                    wire.MapAskJoobySettingEndpoints();
                    wire.MapAskJoobyPromptAdditionEndpoints();
                    wire.MapAskJoobyRunMonitorEndpoints();
                    wire.MapAskJoobyConversationSearchEndpoints();
                    wire.MapAskJoobyTurnControlEndpoints();
                    wire.MapProcessSearchEndpoints();
                    wire.MapCaseDecisionRequestEndpoints();
                    wire.MapProcessMonitoringEndpoints();
                    wire.MapProcessTaskEndpoints();
                    wire.MapEntityAnalysisModelGraphRecallEndpoints();
                    wire.MapEntityAnalysisModelSvirfdEndpoints();
                    wire.MapSvirfdEndpoints();
                    wire.MapCaseWorkflowEndpoints();
                    wire.MapCaseWorkflowActionEndpoints();
                    wire.MapCaseWorkflowActionRoleEndpoints();
                    wire.MapCaseWorkflowDisplayEndpoints();
                    wire.MapCaseWorkflowDisplayRoleEndpoints();
                    wire.MapCaseWorkflowFilterEndpoints();
                    wire.MapCaseWorkflowFilterRoleEndpoints();
                    wire.MapCaseWorkflowFormEndpoints();
                    wire.MapCaseWorkflowFormEntryEndpoints();
                    wire.MapCaseWorkflowFormEntryValueEndpoints();
                    wire.MapCaseWorkflowFormRoleEndpoints();
                    wire.MapCaseWorkflowFormValidatorEndpoints();
                    wire.MapCaseWorkflowChecklistEndpoints();
                    wire.MapCaseWorkflowChecklistItemEndpoints();
                    wire.MapEntityAnalysisModelReleaseHookEndpoints();
                    wire.MapPaymentHoldEndpoints();
                    wire.MapCaseHoldEndpoints();
                    wire.MapCaseWorkflowMacroEndpoints();
                    wire.MapCaseWorkflowMacroRoleEndpoints();
                    wire.MapCaseWorkflowPriorityEndpoints();
                    wire.MapCaseWorkflowRoleEndpoints();
                    wire.MapCaseWorkflowStatusEndpoints();
                    wire.MapCaseWorkflowStatusRoleEndpoints();
                    wire.MapCaseWorkflowXPathEndpoints();
                    wire.MapCaseWorkflowXPathRoleEndpoints();
                    wire.MapEntityAnalysisModelRoleEndpoints();
                    wire.MapEntityAnalysisModelSynchronisationScheduleEndpoints();
                    wire.MapExhaustiveSearchInstancePromotedTrialInstanceEndpoints();
                    wire.MapPermissionSpecificationEndpoints();
                    wire.MapRoleRegistryEndpoints();
                    wire.MapRoleRegistryPermissionEndpoints();
                    wire.MapSanctionEntrySourceEndpoints();
                    wire.MapTenantRegistryEndpoints();
                    wire.MapUserInTenantEndpoints();
                    wire.MapUserRegistryEndpoints();
                    wire.MapUserRegistryApiKeyEndpoints();
                    wire.MapVisualisationRegistryEndpoints();
                    wire.MapVisualisationRegistryDatasourceEndpoints();
                    wire.MapVisualisationRegistryDatasourceSeriesEndpoints();
                    wire.MapVisualisationRegistryParameterEndpoints();
                    wire.MapVisualisationRegistryRoleEndpoints();
                    wire.MapGraphRegistryEndpoints();
                    wire.MapGraphRegistryEdgeEndpoints();
                    wire.MapGraphRegistryRoleEndpoints();
                    wire.MapCaseByCaseKeyValueEndpoints();
                    wire.MapCaseByIdEndpoints();
                    wire.MapCaseBySessionCaseSearchCompileEndpoints();
                    wire.MapCaseEventByCaseKeyValueEndpoints();
                    wire.MapCaseJournalEndpoints();
                    wire.MapCaseNoteByCaseKeyValueEndpoints();
                    wire.MapCaseWorkflowFormEntryByCaseKeyValueEndpoints();
                    wire.MapEntityAnalysisModelActivationRuleOverrideQueryEndpoints();
                    wire.MapEntityAnalysisModelSampleEndpoints();
                    wire.MapEntityAnalysisModelInvokeExampleEndpoints();
                    wire.MapEntityAnalysisModelOverrideQueryEndpoints();
                    wire.MapEntityAnalysisModelSynchronisationNodeStatusEntriesEndpoints();
                    wire.MapEntityAnalysisPotentialMultiPartStringNamesEndpoints();
                    wire.MapEntityAnalysisRequestXPathInlineScriptNamesByStringIntegerFloatDataTypeEndpoints();
                    wire.MapEntityAnalysisModelNumericRequestXPathNamesEndpoints();
                    wire.MapExhaustiveSearchInstancePromotedTrialInstanceConfusionEndpoints();
                    wire.MapExhaustiveSearchInstancePromotedTrialInstanceErrorHistogramEndpoints();
                    wire.MapExhaustiveSearchInstancePromotedTrialInstanceLearningCurveEndpoints();
                    wire.MapExhaustiveSearchInstancePromotedTrialInstancePredictedActualEndpoints();
                    wire.MapExhaustiveSearchInstancePromotedTrialInstanceQueryEndpoints();
                    wire.MapExhaustiveSearchInstancePromotionHistoryEndpoints();
                    wire.MapExhaustiveSearchInstancePromotedTrialInstanceRocEndpoints();
                    wire.MapExhaustiveSearchInstancePromotedTrialInstanceVariablePrescriptionEndpoints();
                    wire.MapExhaustiveSearchInstanceTrialInstanceListQueryEndpoints();
                    wire.MapExhaustiveSearchInstanceTrialInstanceVariableEndpoints();
                    wire.MapExhaustiveSearchInstanceTrialInstanceVariableVarianceEndpoints();
                    wire.MapExhaustiveSearchInstanceVariableEndpoints();
                    wire.MapVisualisationRegistryDatasourceCommandExecutionEndpoints();
                    wire.MapTreeChildrenEndpoints();
                    wire.MapSessionCaseJournalEndpoints();
                    wire.MapUserPreferenceEndpoints();
                    wire.MapSessionCaseSearchCompiledSqlEndpoints();
                    wire.MapCaseSearchFilterEndpoints();
                    wire.MapCaseSearchEndpoints();
                    wire.MapCaseSummaryEndpoints();
                    wire.MapCaseSimilarityEndpoints();
                    wire.MapCaseChecklistEndpoints();
                    wire.MapCaseAnalyticsEndpoints();
                    wire.MapCaseKeyJournalEndpoints();
                    wire.MapGraphEndpoints();
                    wire.MapCaseSuppressionCandidatesEndpoints();
                    wire.MapCaseSupervisionEndpoints();
                    wire.MapCaseDiaryEndpoints();
                    wire.MapPreservationEndpoints();
                    wire.MapPreservationSnapshotEndpoints();
                    wire.MapPreservationPackageEndpoints();
                    wire.MapPreservationOperationEndpoints();
                    wire.MapReadyEndpoints();
                    wire.MapHealthEndpoints();
                    wire.MapAuthenticationEndpoints();

                    if (!"False".Equals(dynamicEnvironment.AppSettings("EnableMockEndpoints"),
                            StringComparison.OrdinalIgnoreCase))
                    {
                        wire.MapMockHttpAdaptationEndpoints();
                        wire.MapMockPaymentHoldEndpoints();

                        if ("True".Equals(dynamicEnvironment.AppSettings("EnableMockMfaEndpoint"),
                                StringComparison.OrdinalIgnoreCase))
                        {
                            wire.MapMockRsaMfaEndpoints();
                        }
                    }

                    if ("True".Equals(dynamicEnvironment.AppSettings("EnableSoakProbe"),
                            StringComparison.OrdinalIgnoreCase))
                    {
                        wire.MapSoakProbeEndpoints();
                    }

                    wire.MapInvokeEndpoints();
                    wire.MapCompletionsEndpoints();
                    wire.MapIconsEndpoints();
                    wire.MapParserEndpoints();
                    wire.MapRuleVocabularyEndpoints();
                    wire.MapFormModelEndpoints();
                    wire.MapGridModelEndpoints();
                    wire.MapVisualisationDashboardEndpoints();
                    wire.MapCaseWorkflowDisplayExecutionEndpoints();
                    wire.MapCaseWorkflowMacroExecutionEndpoints();
                    wire.MapAskJoobyConversationEndpoints();
                    wire.MapAskJoobyStreamEndpoints();
                    wire.MapAskJoobyFileEndpoints();
                    wire.MapSessionEndpoints();

                    var wireRegistry = app.ApplicationServices.GetRequiredService<WireTypeRegistry>();

                    wireRegistry.Attach(endpoints.DataSources);

                    var wireWarmupJob = app.ApplicationServices.GetRequiredService<IBackgroundJobRegistry>()
                        .Register("Startup:WireSchemaWarmup", oneShot: true);

                    app.ApplicationServices.GetRequiredService<IHostApplicationLifetime>().ApplicationStarted
                        .Register(() => _ = Task.Run(() =>
                        {
                            wireWarmupJob.Started();
                            using var run = wireWarmupJob.Start();
                            Exception ended = null;

                            try
                            {
                                wireRegistry.GetSchema();
                                run.Items(1);
                            }
                            catch (Exception ex) when (ex is not OutOfMemoryException)
                            {
                                ended = ex;
                                run.Failed(ex);

                                log.Warn(
                                    "Startup: warming the wire schema failed; it will be built on first request instead.",
                                    ex);
                            }
                            finally
                            {
                                wireWarmupJob.Ended(ended, true);
                            }
                        }));
                });

                var webRootFileProvider = app.ApplicationServices
                    .GetRequiredService<IWebHostEnvironment>().WebRootFileProvider;

                async Task ClientShellAsync(HttpContext context)
                {
                    var indexFile = webRootFileProvider.GetFileInfo("index.html");

                    if (!indexFile.Exists)
                    {
                        context.Response.StatusCode = StatusCodes.Status404NotFound;

                        return;
                    }

                    context.Response.ContentType = "text/html; charset=utf-8";
                    context.Response.Headers.CacheControl = "no-cache";

                    var buildId = ClientBuildId.Read(webRootFileProvider);

                    if (ClientAssetStore.IsBuildId(buildId))
                    {
                        context.Response.Cookies.Append(ClientAssetStore.BuildCookieName, buildId,
                            new CookieOptions
                            {
                                Path = "/",
                                HttpOnly = true,
                                SameSite = SameSiteMode.Lax,
                                Secure = context.Request.IsHttps
                            });
                    }

                    await context.Response.SendFileAsync(indexFile);
                }

                app.Use(async (context, next) =>
                {
                    var method = context.Request.Method;

                    if ((HttpMethods.IsGet(method) || HttpMethods.IsHead(method))
                        && !context.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase)
                        && !System.IO.Path.HasExtension(context.Request.Path.Value))
                    {
                        if (ClientShellPath.NamesApi(context.Request.Path.Value)
                            || !ClientRouteTable.Read(webRootFileProvider).Matches(context.Request.Path.Value))
                        {
                            context.Response.StatusCode = StatusCodes.Status404NotFound;

                            return;
                        }

                        await ClientShellAsync(context);

                        return;
                    }

                    await next(context);
                });

                _ = StartEngineInBackgroundAsync(app, log);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                log.Error($"Error in App Configure as {ex}");
            }

            app.ApplicationServices.GetRequiredService<IHostApplicationLifetime>().ApplicationStarted
                .Register(() => StartAll(jobsStartedOnceListening));
        }

        private static void AddSingletonForServiceChangeBus(IServiceCollection services,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, CacheService cacheService,
            ServiceChangeStreamRegistry serviceChangeStreamRegistry, IBackgroundJobRegistry backgroundJobs)
        {
            if (!dynamicEnvironment.AppSettings("EnableServiceChangeStream")
                    .Equals("True", StringComparison.OrdinalIgnoreCase))
            {
                services.AddSingleton<IServiceChangeBus>(new NullServiceChangeBus(backgroundJobs));

                Engine.CaseEscalation.CaseChecklistSlaSweepRegistry.Current =
                    new Service.Query.CaseChecklist.ServiceCaseChecklistSlaSweep(
                        new NullServiceChangeBus(backgroundJobs));

                Engine.ModelSynchronisation.ModelSynchronisationSignalRegistry.Current =
                    new Service.Repository.EntityAnalysisModelSynchronisationSchedule.ServiceModelSynchronisationSignal(
                        new NullServiceChangeBus(backgroundJobs));

                return;
            }

            IServiceChangeBus serviceChangeBus =
                dynamicEnvironment.AppSettings("RespBackplane").Equals("True", StringComparison.OrdinalIgnoreCase)
                    ? new RespServiceChangeBus(cacheService.ConnectionHolder, backgroundJobs)
                    : new InProcessServiceChangeBus(backgroundJobs);

            serviceChangeBus.Subscribe(change =>
            {
                var payload = JsonSerializer.Serialize(change);
                serviceChangeStreamRegistry.Dispatch(change.TenantRegistryId, payload);

                return Task.CompletedTask;
            });

            SqlSchemaSnapshotInvalidation.Attach(serviceChangeBus);

            if (dynamicEnvironment.AppSettings("EnableMigration").Equals("True", StringComparison.OrdinalIgnoreCase)
                && !PlatformHoldGate.IsHeld())
            {
                var announceJob = backgroundJobs.Register("Startup:SchemaSnapshotAnnounce", oneShot: true);
                announceJob.Started();
                var announceRun = announceJob.Start();

                _ = SqlSchemaSnapshotInvalidation.AnnounceAsync(serviceChangeBus, "Migration").ContinueWith(
                    announced =>
                    {
                        if (announced.IsFaulted)
                        {
                            announceRun.Failed(announced.Exception);
                            LogManager.GetLogger(typeof(Startup)).Warn(
                                "Startup: announcing the schema change after migration failed; other nodes may hold a stale schema snapshot until it is invalidated.",
                                announced.Exception);
                        }
                        else
                        {
                            announceRun.Items(1);
                        }

                        announceRun.Dispose();
                        announceJob.Ended(announced.Exception, true);
                    },
                    CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default);
            }

            services.AddSingleton(serviceChangeBus);

            Engine.CaseEscalation.CaseChecklistSlaSweepRegistry.Current =
                new Service.Query.CaseChecklist.ServiceCaseChecklistSlaSweep(serviceChangeBus);

            Engine.ModelSynchronisation.ModelSynchronisationSignalRegistry.Current =
                new Service.Repository.EntityAnalysisModelSynchronisationSchedule.ServiceModelSynchronisationSignal(
                    serviceChangeBus);
        }

        private static void WarnOnReportConnection(DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            ILog log)
        {
            var warning = ReportConnectionAdvice.Warning(ReportConnectionAdvice.Assess(
                dynamicEnvironment.AppSettings("ReportConnectionString"),
                dynamicEnvironment.AppSettings("ConnectionString")));

            if (warning != null && log.IsWarnEnabled)
            {
                log.Warn(warning);
            }
        }

        private static void AddSingletonForAskJooby(IServiceCollection services,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, ILog log)
        {
            var endpoint = AskJoobyStartupSettings.Read(dynamicEnvironment, "AskJoobyApiEndpoint");
            var apiKey = AskJoobyStartupSettings.Read(dynamicEnvironment, "AskJoobyApiKey");
            var model = AskJoobyStartupSettings.Read(dynamicEnvironment, "AskJoobyModel");
            var embeddingModel = AskJoobyStartupSettings.Read(dynamicEnvironment, "AskJoobyEmbeddingModel");

            if (string.IsNullOrWhiteSpace(endpoint) && string.IsNullOrWhiteSpace(model)
                                                    && string.IsNullOrWhiteSpace(embeddingModel)
                                                    && log.IsWarnEnabled)
            {
                log.Warn("AskJooby: no AskJoobyApiEndpoint/AskJoobyModel/AskJoobyEmbeddingModel " +
                         "configured -- no backend inference engine has been specified for AskJooby. " +
                         "Falling back to a local Ollama OpenAI-compatible default " +
                         "(http://localhost:11434/v1) that this deployment almost certainly does not " +
                         "have. Set these AppSettings to point AskJooby at a real OpenAI-compatible " +
                         "inference endpoint (e.g. OpenRouter, OVHcloud AI Endpoints).");
            }

            if (string.IsNullOrWhiteSpace(endpoint))
            {
                endpoint = AskJoobyEmbeddingEngineResolver.FallbackChatEndpoint;
            }

            if (string.IsNullOrWhiteSpace(model))
            {
                model = AgentFactory.DefaultModel;
            }

            var embeddingEngine = AskJoobyEmbeddingEngineResolver.Resolve(dynamicEnvironment);

            embeddingModel = embeddingEngine.Model;

            var openAiClient = AskJoobyChatClients.BuildOpenAiClient(endpoint, apiKey);

            var mainChatClient = AskJoobyChatClients.BuildChatClient(openAiClient, model);
            services.AddSingleton(mainChatClient);

            var validationModel = AskJoobyStartupSettings.Read(dynamicEnvironment, "AskJoobyValidationModel");

            var (validationEndpoint, validationApiKey) = EmbeddingApiBackendVariables(dynamicEnvironment,
                "AskJoobyValidationApiEndpoint", "AskJoobyValidationApiKey", endpoint, apiKey);

            var validationSharesTheChatBackend =
                SameBackendTest(validationEndpoint, validationApiKey, endpoint, apiKey);

            IChatClient validationChatClient;

            if (validationSharesTheChatBackend
                && (string.IsNullOrWhiteSpace(validationModel)
                    || validationModel.Equals(model, StringComparison.OrdinalIgnoreCase)))
            {
                validationChatClient = mainChatClient;

                services.AddKeyedSingleton(
                    "validation", (sp, _) => sp.GetRequiredService<IChatClient>());
            }
            else
            {
                var validationClient = validationSharesTheChatBackend
                    ? openAiClient
                    : AskJoobyChatClients.BuildOpenAiClient(validationEndpoint, validationApiKey);

                validationChatClient = AskJoobyChatClients.BuildChatClient(validationClient,
                    string.IsNullOrWhiteSpace(validationModel) ? model : validationModel);

                services.AddKeyedSingleton("validation", validationChatClient);
            }

            var analysisEnabled = !"False".Equals(
                AskJoobyStartupSettings.Read(dynamicEnvironment, "AskJoobyEnableAiAnalysis"),
                StringComparison.OrdinalIgnoreCase);

            if (!analysisEnabled)
            {
                services.AddKeyedSingleton(
                    "analysis", (sp, _) => sp.GetRequiredService<IChatClient>());
            }
            else
            {
                var analysisModel = AskJoobyStartupSettings.Read(dynamicEnvironment, "AskJoobyAiAnalysisModel");

                var (analysisEndpoint, analysisApiKey) = EmbeddingApiBackendVariables(dynamicEnvironment,
                    "AskJoobyAiAnalysisApiEndpoint", "AskJoobyAiAnalysisApiKey", endpoint, apiKey);

                var analysisSharesTheChatBackend =
                    SameBackendTest(analysisEndpoint, analysisApiKey, endpoint, apiKey);

                if (analysisSharesTheChatBackend
                    && (string.IsNullOrWhiteSpace(analysisModel)
                        || analysisModel.Equals(model, StringComparison.OrdinalIgnoreCase)))
                {
                    services.AddKeyedSingleton(
                        "analysis", (sp, _) => sp.GetRequiredService<IChatClient>());
                }
                else
                {
                    var analysisClient = analysisSharesTheChatBackend
                        ? openAiClient
                        : AskJoobyChatClients.BuildOpenAiClient(analysisEndpoint, analysisApiKey);

                    var analysisChatClient = AskJoobyChatClients.BuildChatClient(analysisClient,
                        string.IsNullOrWhiteSpace(analysisModel) ? model : analysisModel);

                    services.AddKeyedSingleton("analysis", analysisChatClient);
                }

                WarnOnRouteInEndpoint(log, "AskJoobyAiAnalysisApiEndpoint", analysisEndpoint, "chat/completions");
            }

            var chatInputPromptInjectionMainThreshold = float.TryParse(
                AskJoobyStartupSettings.Read(dynamicEnvironment, "AskJoobyChatInputPromptInjectionMainThreshold"),
                NumberStyles.Float, CultureInfo.InvariantCulture, out var parsedThreshold)
                ? parsedThreshold
                : 0.97f;

            var chatInputTopicBoundaryEnabled = "True".Equals(
                AskJoobyStartupSettings.Read(dynamicEnvironment, "AskJoobyEnableChatInputTopicBoundary"),
                StringComparison.OrdinalIgnoreCase);

            AskJoobyInjectionGuard.Configure(new AskJoobyInjectionGuardSettings(
                validationChatClient, chatInputPromptInjectionMainThreshold, chatInputTopicBoundaryEnabled));

            var (embeddingEndpoint, embeddingApiKey) = (embeddingEngine.Endpoint, embeddingEngine.ApiKey);

            WarnOnInheritedKey(log, "AskJoobyEmbeddingApiKey", "AskJoobyEmbeddingApiEndpoint",
                embeddingEndpoint, embeddingApiKey, endpoint, apiKey);

            WarnOnRouteInEndpoint(log, "AskJoobyApiEndpoint", endpoint, "chat/completions");
            WarnOnRouteInEndpoint(log, "AskJoobyEmbeddingApiEndpoint", embeddingEndpoint, "embeddings");
            WarnOnRouteInEndpoint(log, "AskJoobyValidationApiEndpoint", validationEndpoint, "chat/completions");

            var embeddingClient = SameBackendTest(embeddingEndpoint, embeddingApiKey, endpoint, apiKey)
                ? openAiClient
                : AskJoobyChatClients.BuildOpenAiClient(embeddingEndpoint, embeddingApiKey);

            services.AddSingleton(
                embeddingClient.GetEmbeddingClient(embeddingModel).AsIEmbeddingGenerator());

            var rerankerEndpoint = AskJoobyStartupSettings.Read(dynamicEnvironment, "AskJoobyRerankerApiEndpoint");
            var rerankerModel = AskJoobyStartupSettings.Read(dynamicEnvironment, "AskJoobyRerankerModel");

            if (!string.IsNullOrWhiteSpace(rerankerEndpoint) && !string.IsNullOrWhiteSpace(rerankerModel))
            {
                var rerankerApiKey = AskJoobyStartupSettings.Read(dynamicEnvironment, "AskJoobyRerankerApiKey");

                WarnOnInheritedKey(log, "AskJoobyRerankerApiKey", "AskJoobyRerankerApiEndpoint",
                    rerankerEndpoint, string.IsNullOrWhiteSpace(rerankerApiKey) ? apiKey : rerankerApiKey,
                    endpoint, apiKey);

                services.AddSingleton<IRagReranker>(new BgeReranker(
                    // codeql[cs/local-not-disposed]
                    new HttpClient(), rerankerEndpoint,
                    string.IsNullOrWhiteSpace(rerankerApiKey) ? apiKey : rerankerApiKey,
                    rerankerModel, log));
            }
            else if (log.IsInfoEnabled)
            {
                log.Info("AskJooby: no AskJoobyRerankerApiEndpoint is configured, so retrieval runs in one "
                         + "stage. A cross encoder reranker matters more now that queries are embedded "
                         + "without a task instruction, because it is the stage that reads the query as "
                         + "written against the passage as written.");
            }

            services.AddSingleton<IAgentRoutingLedger,
                LoggingAgentRoutingLedger>();

            services.AddSingleton<RoutingExemplarWarmupJobs>();
            services.AddSingleton<AskJoobyAbandonedTurnSweepJobs>();
        }

        private static void AddSingletonForAskJoobyWebSearch(IServiceCollection services,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, ILog log)
        {
            if (!AskJoobyConversationServiceFactory.Flag(dynamicEnvironment, "EnableWebSearch"))
            {
                return;
            }

            var apiKey = AskJoobyStartupSettings.Read(dynamicEnvironment, "AskJoobyWebSearchApiKey");

            if (string.IsNullOrWhiteSpace(apiKey))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("AskJooby: EnableWebSearch is True but AskJoobyWebSearchApiKey is not set, so "
                             + "the web search tool is not registered.");
                }

                return;
            }

            var providerSetting = AskJoobyStartupSettings.Read(dynamicEnvironment, "AskJoobyWebSearchProvider");

            var provider = Enum.TryParse<WebSearchProviderType>(providerSetting, true, out var parsedProvider)
                ? parsedProvider
                : WebSearchProviderType.Tavily;

            switch (provider)
            {
                case WebSearchProviderType.Tavily:
                    var endpoint = AskJoobyStartupSettings.Read(dynamicEnvironment, "AskJoobyWebSearchApiEndpoint");

                    services.AddSingleton<IWebSearchClient>(
                        new TavilyWebSearchClient(Service.AskJoobyOutbound.AskJoobyOutboundHttpClient.Create(),
                            endpoint, apiKey));

                    break;
                default:
                    if (log.IsWarnEnabled)
                    {
                        log.Warn($"AskJooby: AskJoobyWebSearchProvider '{providerSetting}' is not a known "
                                 + "WebSearchProviderType, so the web search tool is not registered.");
                    }

                    break;
            }
        }

        private static Svirfd.SvirfdHost AddSingletonForSvirfd(IServiceCollection services,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, ILog log)
        {
            var settings = Svirfd.SvirfdSettings.From(dynamicEnvironment.AppSettings);
            var host = new Svirfd.SvirfdHost(settings,
                new HttpClient(new SocketsHttpHandler { AllowAutoRedirect = false })
                    { Timeout = Timeout.InfiniteTimeSpan },
                new Log4NetLogger(log), ResilientHttp.ResilientHttpExecutor.Shared);

            services.AddSingleton(settings);
            services.AddSingleton(host);
            services.AddSingleton<Svirfd.Interfaces.ISvirfdLookup>(host);
            services.AddSingleton<SvirfdStartup>();

            return host;
        }

        private static void AddSingletonForAskJoobyOpenCorporates(IServiceCollection services,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, ILog log)
        {
            if (!AskJoobyConversationServiceFactory.Flag(dynamicEnvironment, "EnableOpenCorporates"))
            {
                return;
            }

            var apiKey = AskJoobyStartupSettings.Read(dynamicEnvironment, "AskJoobyOpenCorporatesApiKey");

            if (string.IsNullOrWhiteSpace(apiKey))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("AskJooby: EnableOpenCorporates is True but AskJoobyOpenCorporatesApiKey is not "
                             + "set, so the OpenCorporates tool is not registered.");
                }

                return;
            }

            var endpoint = AskJoobyStartupSettings.Read(dynamicEnvironment, "AskJoobyOpenCorporatesApiEndpoint");

            services.AddSingleton<IOpenCorporatesClient>(
                new OpenCorporatesClient(Service.AskJoobyOutbound.AskJoobyOutboundHttpClient.Create(), endpoint,
                    apiKey));
        }

        private static (string Endpoint, string ApiKey) EmbeddingApiBackendVariables(
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, string endpointKey, string apiKeyKey,
            string defaultEndpoint, string defaultApiKey)
        {
            var roleEndpoint = AskJoobyStartupSettings.Read(dynamicEnvironment, endpointKey);
            var roleApiKey = AskJoobyStartupSettings.Read(dynamicEnvironment, apiKeyKey);

            return (string.IsNullOrWhiteSpace(roleEndpoint) ? defaultEndpoint : roleEndpoint,
                string.IsNullOrWhiteSpace(roleApiKey) ? defaultApiKey : roleApiKey);
        }

        private static void WarnOnRouteInEndpoint(ILog log, string key, string endpoint, string route)
        {
            var trimmed = endpoint?.TrimEnd('/');

            if (string.IsNullOrWhiteSpace(trimmed)
                || !trimmed.EndsWith("/" + route, StringComparison.OrdinalIgnoreCase)
                || !log.IsWarnEnabled)
            {
                return;
            }

            log.Warn($"AskJooby: {key} is set to {endpoint}, which already carries the /{route} route. These "
                     + $"settings are base addresses and the client appends /{route} itself, so every call "
                     + $"will be sent to {trimmed}/{route} and answered with an HTTP 400 that says nothing "
                     + $"about the doubled path. Set {key} to {trimmed[..^(route.Length + 1)]} instead.");
        }

        private static void WarnOnInheritedKey(ILog log, string apiKeyKey, string endpointKey,
            string roleEndpoint, string roleApiKey, string chatEndpoint, string chatApiKey)
        {
            if (string.Equals(Host(roleEndpoint), Host(chatEndpoint), StringComparison.OrdinalIgnoreCase)
                || !string.Equals(roleApiKey, chatApiKey, StringComparison.Ordinal)
                || !log.IsWarnEnabled)
            {
                return;
            }

            log.Warn($"AskJooby: {endpointKey} is {roleEndpoint}, which is a different provider from the "
                     + $"chat endpoint {chatEndpoint}, but no {apiKeyKey} is set so the chat provider's key "
                     + $"will be sent there. Expect an HTTP 401 on the first call. Set {apiKeyKey} to a "
                     + $"credential for {roleEndpoint}.");
        }

        private static string Host(string endpoint)
        {
            return Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) ? uri.Host : endpoint ?? string.Empty;
        }

        private static bool SameBackendTest(string endpoint, string apiKey, string otherEndpoint, string otherApiKey)
        {
            return string.Equals(endpoint, otherEndpoint, StringComparison.OrdinalIgnoreCase)
                   && string.Equals(apiKey, otherApiKey, StringComparison.Ordinal);
        }

        private static Uri BuildOtlpEndpoint(string backendEndpoint, string path)
        {
            return string.IsNullOrEmpty(backendEndpoint)
                ? null
                : new Uri($"{backendEndpoint.TrimEnd('/')}/{path}");
        }

        private static OtlpExporterOptions BuildOtlpExporterOptions(string backendEndpoint, string path)
        {
            var options = new OtlpExporterOptions
            {
                TimeoutMilliseconds = OtlpExporterTimeoutMilliseconds
            };

            var endpoint = BuildOtlpEndpoint(backendEndpoint, path);

            if (endpoint == null)
            {
                return options;
            }

            options.Protocol = OtlpExportProtocol.HttpProtobuf;
            options.Endpoint = endpoint;

            return options;
        }

        private static void AddOpenTelemetry(IServiceCollection services,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, CacheService cacheService,
            OpenTelemetryExcludeCache openTelemetryExcludeCache, ILog log, TaskCoordinator taskCoordinator)
        {
            if (!dynamicEnvironment.AppSettings("EnableOpenTelemetry")
                    .Equals("True", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var backendEndpoint = dynamicEnvironment.AppSettings("OpenTelemetryBackendEndpoint");

            var dropListener = new OtlpSelfDiagnosticsDropListener();
            services.AddSingleton(dropListener);

            _ = taskCoordinator.RunAsync("OtlpDispatchCounterFlushTask",
                token => FlushOtlpDispatchCountersAsync(dynamicEnvironment, log, taskCoordinator.BackgroundJobs,
                    token));

            var tracingExporter = new DispatchTrackingExporter<Activity>(
                new OtlpTraceExporter(BuildOtlpExporterOptions(backendEndpoint, "v1/traces")), "traces", log);

            // codeql[cs/local-not-disposed]
            var tracingProcessor = new BatchActivityExportProcessor(tracingExporter, BatchMaxQueueSize,
                BatchScheduledDelayMilliseconds, BatchExporterTimeoutMilliseconds);

            var metricExporter = new DispatchTrackingExporter<Metric>(
                new OtlpMetricExporter(BuildOtlpExporterOptions(backendEndpoint, "v1/metrics")), "metrics", log);

            // codeql[cs/local-not-disposed]
            var metricReader = new PeriodicExportingMetricReader(metricExporter, MetricExportIntervalMilliseconds,
                OtlpExporterTimeoutMilliseconds);

            var logExporter = new DispatchTrackingExporter<LogRecord>(
                new OtlpLogExporter(BuildOtlpExporterOptions(backendEndpoint, "v1/logs")), "logs", log);

            // codeql[cs/local-not-disposed]
            var logProcessor = new BatchLogRecordExportProcessor(logExporter, BatchMaxQueueSize,
                BatchScheduledDelayMilliseconds, BatchExporterTimeoutMilliseconds);

            services.AddOpenTelemetry()
                .ConfigureResource(r => r.AddService("Jube.App",
                    serviceVersion: typeof(Startup).Assembly.GetName().Version?.ToString()))
                .WithTracing(t =>
                {
                    t.AddSource(ServiceDiagnostics.Name)
                        .AddSource(EngineDiagnostics.Name)
                        .AddAspNetCoreInstrumentation(o => o.Filter = ctx =>
                            !ctx.Request.Path.StartsWithSegments("/api/invoke", StringComparison.OrdinalIgnoreCase))
                        .AddHttpClientInstrumentation();

                    if (cacheService.ConnectionMultiplexer != null)
                    {
                        t.AddRedisInstrumentation(cacheService.ConnectionMultiplexer);
                    }

                    if (cacheService.SentinelMultiplexer != null)
                    {
                        t.AddRedisInstrumentation(cacheService.SentinelMultiplexer);
                    }

                    t.AddProcessor(tracingProcessor);
                })
                .WithMetrics(m => m
                    .AddMeter(ServiceDiagnostics.Name)
                    .AddMeter(ProcessMetrics.Name)
                    .AddMeter(EngineDiagnostics.Name)
                    .AddMeter(DataDiagnostics.Name)
                    .AddMeter(CacheDiagnostics.Name)
                    .AddMeter(UploadScanDiagnostics.Name)
                    .AddMeter("Microsoft.AspNetCore.Authentication")
                    .AddMeter("Microsoft.AspNetCore.Authorization")
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddRuntimeInstrumentation()
                    .AddProcessInstrumentation()
                    .AddView(instrument => openTelemetryExcludeCache.IsExcluded(instrument.Name)
                        ? MetricStreamConfiguration.Drop
                        : null)
                    .AddReader(metricReader))
                .WithLogging(l => l.AddProcessor(logProcessor));
        }

        private static async Task FlushJobAndSqlCountersAsync(DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            ILog log, IBackgroundJobRegistry backgroundJobs, CancellationToken token)
        {
            const int flushIntervalMilliseconds = 60000;
            var job = backgroundJobs.Register("BackgroundJobAndSqlCounterFlushTask");

            while (!token.IsCancellationRequested)
            {
                // codeql[cs/missed-using-statement]
                BackgroundJobRun run = null;

                try
                {
                    await Task.Delay(flushIntervalMilliseconds, token).ConfigureAwait(false);

                    await PlatformHoldGate.WaitAsync("BackgroundJobAndSqlCounterFlushTask", token)
                        .ConfigureAwait(false);

                    run = job.Start();

                    var instance = Dns.GetHostName();
                    var createdDate = DateTime.UtcNow;

                    await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                        dynamicEnvironment.AppSettings("ConnectionString"), log);

                    await JobAndSqlCounterFlush
                        .FlushBackgroundJobsAsync(dbContext, instance, createdDate, log, backgroundJobs, token)
                        .ConfigureAwait(false);

                    await JobAndSqlCounterFlush.FlushDynamicSqlAsync(dbContext, instance, createdDate, token)
                        .ConfigureAwait(false);

                    await BackgroundQueueFlush.FlushAsync(dbContext, instance, createdDate, log, null,
                            backgroundJobs.Queues,
                            BackgroundQueueFlush.ParseDepthWarnThreshold(
                                dynamicEnvironment.AppSettings("BackgroundQueueDepthWarnThreshold")), token)
                        .ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    run?.Failed(ex);

                    log.Error(
                        $"FlushJobAndSqlCountersAsync: An error flushing background job and dynamic SQL counters has been observed as {ex}.");
                }
                finally
                {
                    run?.Dispose();
                }
            }
        }

        private static async Task FlushOtlpDispatchCountersAsync(
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            ILog log, IBackgroundJobRegistry backgroundJobs, CancellationToken token)
        {
            const int flushIntervalMilliseconds = 60000;
            var job = backgroundJobs.Register("OtlpDispatchCounterFlushTask");

            while (!token.IsCancellationRequested)
            {
                // codeql[cs/missed-using-statement]
                BackgroundJobRun run = null;

                try
                {
                    await Task.Delay(flushIntervalMilliseconds, token).ConfigureAwait(false);

                    await PlatformHoldGate.WaitAsync("OtlpDispatchCounterFlushTask", token).ConfigureAwait(false);

                    run = job.Start();

                    var snapshot = OtlpDispatchCounters.TakeSnapshot();

                    if (snapshot.Count == 0)
                    {
                        run.Skipped();

                        continue;
                    }

                    var instance = Dns.GetHostName();
                    var createdDate = DateTime.UtcNow;

                    var models = snapshot.Select(s => new OtlpDispatchCounter
                    {
                        SignalId = (int)ParseSignal(s.Signal),
                        Count = s.Count,
                        SuccessCount = s.SuccessCount,
                        FailureCount = s.FailureCount,
                        ItemCount = s.ItemCount,
                        DroppedCount = s.DroppedCount,
                        TotalMicroseconds = s.TotalMicroseconds,
                        MinMicroseconds = s.MinMicroseconds,
                        MaxMicroseconds = s.MaxMicroseconds,
                        CreatedDate = createdDate,
                        Instance = instance
                    }).ToList();

                    await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                        dynamicEnvironment.AppSettings("ConnectionString"), log);

                    var repository = new OtlpDispatchCounterRepository(dbContext);
                    await repository.BulkCopyAsync(models, token).ConfigureAwait(false);

                    run.Items(models.Count);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    run?.Failed(ex);

                    log.Error(
                        $"FlushOtlpDispatchCountersAsync: An error flushing OTLP dispatch counters has been observed as {ex}.");
                }
                finally
                {
                    run?.Dispose();
                }
            }
        }

        private static OtlpSignal ParseSignal(string signal)
        {
            return signal switch
            {
                "traces" => OtlpSignal.Traces,
                "metrics" => OtlpSignal.Metrics,
                "logs" => OtlpSignal.Logs,
                _ => OtlpSignal.Unknown
            };
        }

        private static void GetHttpHeadersFromDatabaseAndCreateSingleton(IServiceCollection services,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, ILog log, TaskCoordinator taskCoordinator)
        {
            services.AddSingleton(new HttpHeadersFromDatabase(dynamicEnvironment.AppSettings("ConnectionString"), log,
                taskCoordinator.CancellationToken));
        }

        private static void AddSingletonForTokensCache(IServiceCollection services, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, CacheService cacheService,
            TaskCoordinator taskCoordinator)
        {
            var apiTokensCache = new Service.ApiTokensCache.ApiTokensCache(log, dynamicEnvironment, cacheService);
            _ = taskCoordinator.RunAsync("InstantiateApiTokensCache", _ => apiTokensCache.StartAsync(taskCoordinator));
            services.AddSingleton(apiTokensCache);
            var apiKeyUserStateCache = new ApiKeyUserStateCache(dynamicEnvironment, log, cacheService);
            services.AddSingleton(apiKeyUserStateCache);
            UserStateChangeSignalRegistry.Current = new RespUserStateChangeSignal(apiKeyUserStateCache, cacheService);
        }

        private static (RespOrchestratorRowWriter RowWriter, Task OrchestratorRun) AddSingletonForRespOrchestrator(
            IServiceCollection services, ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            CacheService cacheService, TaskCoordinator taskCoordinator)
        {
            var settings = new RespOrchestratorSettingsSource(dynamicEnvironment.AppSettings,
                token => EtcdPatroniDiscovery.DiscoverEtcdEndpointsAsync(dynamicEnvironment, token), log);

            var orchestrator = new RespOrchestrator(settings.Current, RespOrchestrator.CreateEtcdGateway,
                RespTopologyAdminFactory.CreateAsync, cacheService.ReconfigureAsync,
                new RespOrchestratorSystemClock(), log);

            var rowWriter = new RespOrchestratorRowWriter(() => orchestrator.CurrentQuorum,
                () => orchestrator.CurrentNodeStatus, settings.Current,
                () => dynamicEnvironment.AppSettings("ConnectionString"), log, taskCoordinator.BackgroundJobs);

            _ = taskCoordinator.RunAsync("RespOrchestratorSettings", settings.StartAsync);
            var orchestratorRun = taskCoordinator.RunUntilStoppingAsync("RespOrchestrator", async token =>
            {
                await settings.FirstResolution.WaitAsync(token).ConfigureAwait(false);
                await orchestrator.RunAsync(token).ConfigureAwait(false);
            });

            services.AddSingleton(settings);
            services.AddSingleton(orchestrator);
            services.AddSingleton(rowWriter);

            return (rowWriter, orchestratorRun);
        }

        private static void WaitForWritableRespPrimary(CacheService cacheService,
            ICancellationTokenProvider cancellationTokenProvider, Task orchestratorRun, ILog log)
        {
            var wait = new RespWritablePrimaryWait(
                _ => cacheService.ConnectionMultiplexer.GetDatabase()
                    .StringSetAsync("RespWritablePrimaryProbe", "1", TimeSpan.FromSeconds(60)),
                cacheService.ReconfigureAsync, log);

            wait.WaitUntilWritable(() =>
            {
                cancellationTokenProvider.Cancel();
#pragma warning disable VSTHRD002
                Task.WaitAny([orchestratorRun], TimeSpan.FromSeconds(5));
#pragma warning restore VSTHRD002
            });
        }

        private static TaskCoordinator AddSingletonForTaskCoordinator(IServiceCollection services,
            ICancellationTokenProvider cancellationTokenProvider, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment)
        {
            var backgroundJobs = new BackgroundJobRegistry(new BackgroundJobOptions
            {
                DefaultRunningWarnAfter = TimeSpan.FromMinutes(DynamicEnvironmentNumber.NonNegative(
                    dynamicEnvironment, log, "BackgroundJobRunningWarnMinutes", 10)),
                ErrorSink = log.Error,
                SqlStateReader = exception => (exception as PostgresException)?.SqlState
            });

            services.AddSingleton<IBackgroundJobRegistry>(backgroundJobs);

            var taskCoordinator = new TaskCoordinator(cancellationTokenProvider, log, backgroundJobs);
            services.AddSingleton(taskCoordinator);

            return taskCoordinator;
        }

        private static ICancellationTokenProvider AddSingletonForCancellationToken(IServiceCollection services)
        {
            ICancellationTokenProvider cancellationTokenProvider = new CancellationTokenProvider();
            services.AddSingleton(cancellationTokenProvider);

            return cancellationTokenProvider;
        }

        private static void WriteWelcomeMessageToConsole()
        {
            Console.WriteLine(@"Copyright (C) 2022-present Jube Holdings Limited.");
            Console.WriteLine(@"");
            Console.WriteLine(@"This software is Jube.  Welcome.");
            Console.WriteLine(@"");
            Console.Write(
                @"Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.");
            Console.WriteLine(
                @"Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU General Public License for more details.");
            Console.WriteLine(@"");
            Console.WriteLine(
                @"You should have received a copy of the GNU Affero General Public License along with Jube™. If not, see <https://www.gnu.org/licenses/>.");

            Console.WriteLine(@"");
            Console.WriteLine(
                @"If you are seeing this message it means that database migrations have completed and the database is fully configured with required Tables, Indexes and Constraints.");
            Console.WriteLine(@"");
            Console.WriteLine(
                @"Comprehensive documentation is available via https://www.jube.io/docs/.");
            Console.WriteLine(@"");
            Console.WriteLine(
                @"Use a web browser (e.g. Chrome) to navigate to the user interface via default endpoint https://<ASPNETCORE_URLS Environment Variable>/ (for example https://127.0.0.1:5001/ given ASPNETCORE_URLS=https://127.0.0.1:5001/). The default user name \ password is 'Administrator' \ 'Administrator' but will need to be changed on first use.  Availability of the user interface may be a few moments after this messages as the Kestrel web server starts and endpoint routing is established.");
            Console.WriteLine(@"");
            Console.WriteLine(
                @"The default endpoint for posting example transaction payload is https://<ASPNETCORE_URLS Environment Variable>/api/invoke/EntityAnalysisModel/90c425fd-101a-420b-91d1-cb7a24a969cc/.Example JSON payload is available in the documentation via at https://www.jube.io/docs/Configuration/Models/Models/.");

            Console.WriteLine();
        }

        private static void AddGenericServicesRequired(IServiceCollection services,
            WatcherStreamRegistry watcherStreamRegistry, ServiceChangeStreamRegistry serviceChangeStreamRegistry)
        {
            services.AddHsts(options =>
            {
                options.MaxAge = TimeSpan.FromDays(365);
                options.IncludeSubDomains = true;
            });

            services.AddOptions<HostFilteringOptions>()
                .Configure<DynamicEnvironment.DynamicEnvironment>((options, dynamicEnvironment) =>
                {
                    options.AllowedHosts =
                        AllowedHostList.Parse(dynamicEnvironment.AppSettings(AllowedHostList.SettingName));
                    options.IncludeFailureMessage = false;
                });

            services.AddAuthorization();
            services.AddSingleton<IPermissionValidationReader, PermissionValidationReader>();
            services.AddSingleton<IAuthorizationHandler, PermissionAuthorizationHandler>();
            services.AddAntiforgery(options => { options.HeaderName = CookieSessionRequest.AntiforgeryHeaderName; });
            services.AddLocalization();
            services.AddSingleton<IRevocableConnectionRegistry>(watcherStreamRegistry);
            services.AddSingleton<IRevocableConnectionRegistry>(serviceChangeStreamRegistry);
            services.AddSingleton<ClientAssetStore>();
            services.AddSingleton(provider => new ClientAssetCompressor(
                provider.GetRequiredService<IWebHostEnvironment>(), provider.GetRequiredService<ILog>(),
                WireOptions.TryParseHttpCompression(
                    provider.GetRequiredService<DynamicEnvironment.DynamicEnvironment>()
                        .AppSettings("WireHttpCompression"), out var kind) && kind != WireHttpCompressionKind.None));
            services.AddSingleton<ClientAssetPublisher>();
            services.AddSingleton<RevokedSessionSweeper>();
            services.AddSingleton<DynamicEnvironmentRefreshService>();
            services.AddSingleton<PlatformHoldMonitor>();
            services.AddSingleton<CaseKeyJournalJobs>();
            services.AddSingleton<CaseSimilarityJobs>();
            services.AddSingleton<GraphJobs>();
            services.AddSingleton<ICaseNarrativeAgent, CaseNarrativeAgent>();
            services.AddSingleton<Process.Abstractions.Interfaces.IAgentTurnRunner, AskJoobyAgentTurnRunner>();
            services.AddSingleton<Process.Abstractions.Interfaces.ILlmPromptRunner, AskJoobyLlmPromptRunner>();
            services.AddSingleton<Service.Query.CaseTriage.Interfaces.ICaseTriageReplayAgent, CaseTriageReplayAgent>();
            services.AddSingleton<CaseNarrativeJobs>();
            services.AddSingleton<CaseNarrativeRefreshQueue>();
            services.AddSingleton<CaseNarrativeRefreshJobs>();
            services.AddSingleton<EntityApprovalNoneRequiredJobs>();
            services.AddSingleton<ModelDriftJobs>();
            services.AddSingleton<FirstResponderJobs>();
            services.AddSingleton<AskJoobyBenchmarkJobs>();
            services.AddSingleton<Cryptography.Interfaces.IModelProfileKeyStore>(provider =>
                new Cryptography.ModelProfileKeyStore(() =>
                    provider.GetRequiredService<DynamicEnvironment.DynamicEnvironment>().AppSettings("JWTKey")));
            services.AddSingleton(provider =>
            {
                var dynamicEnvironment = provider.GetRequiredService<DynamicEnvironment.DynamicEnvironment>();
                var log = provider.GetRequiredService<ILog>();
                var connectionString = dynamicEnvironment.AppSettings("ConnectionString");

                return new HealthGate(HealthOptions.From(dynamicEnvironment, log),
                    () => DataConnectionDbContext.GetResilientDbContextDataConnection(connectionString, log), log,
                    provider.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping);
            });
            services.AddSingleton<SanctionEntryImportJobs>();
            services.AddSingleton<UploadScanProbeJobs>();
            services.AddSingleton<SoakProbeRetention>();
            services.AddSingleton<SoakProbeService>();
            services.AddSingleton<ArchiveKeyReindexJobs>();
            services.AddSingleton<RagCorpusSyncJobs>();
            services.AddSingleton<ExhaustiveInstanceDatasetUploadJobs>();
            services.AddSingleton<PreservationOperationJobs>();
            services.AddSingleton<CaseTriageJobs>();
            services.AddSingleton<CaseTriageReplayJobs>();
            services.AddSingleton<EntityRiskReviewJobs>();
            services.AddSingleton<ModelGovernanceReviewJobs>();
            services.AddSingleton<WafRegistry>();
            services.AddSingleton<WafInspector>();
            services.AddSingleton<WafRegistryRefreshService>();
            services.AddSingleton<WafAttackFlushService>();
            services.AddHttpContextAccessor();

            services.AddSingleton<WireTypeRegistry>();

            services.ConfigureHttpJsonOptions(options =>
            {
                options.SerializerOptions.Encoder = JavaScriptEncoder.Create(UnicodeRanges.All);
                options.SerializerOptions.Converters.Add(new UtcDateTimeJsonConverter());
                options.SerializerOptions.Converters.Add(new FiniteDoubleJsonConverter());
                options.SerializerOptions.Converters.Add(new FiniteNullableDoubleJsonConverter());
            });

            services.AddControllers().AddNewtonsoftJson(options =>
            {
                options.SerializerSettings.ContractResolver = new DefaultContractResolver
                {
                    NamingStrategy = new CamelCaseNamingStrategy()
                };

                options.SerializerSettings.DateTimeZoneHandling = Newtonsoft.Json.DateTimeZoneHandling.Utc;
                options.SerializerSettings.Converters.Add(new FiniteDoubleNewtonsoftConverter());
            });

            services.AddMvc();

            services.AddEndpointsApiExplorer();
        }

        private static void AddDataProtection(IServiceCollection services,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment)
        {
            if (!dynamicEnvironment.AppSettings("DataProtectionRespBackplane")
                    .Equals("True", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var respConnection =
                ConnectionMultiplexer.Connect(dynamicEnvironment.AppSettings("RespConnectionString"));

            services.AddDataProtection()
                .PersistKeysToStackExchangeRedis(respConnection, "Jube:DataProtection:Keys")
                .SetApplicationName("Jube");
        }

        private static void AddSingletonForIdentity(IServiceCollection services)
        {
            services.AddTransient<IUserStore<ApplicationUser>, UserStore>();
            services.AddTransient<IRoleStore<ApplicationRole>, RoleStore>();
            services.AddIdentity<ApplicationUser, ApplicationRole>().AddDefaultTokenProviders();
        }

        private static void AddSingletonForLoginSourceIpThrottle(IServiceCollection services)
        {
            services.AddSingleton<LoginSourceIpThrottle>();
        }

        private static void AddSingletonForGlobalHttpRequestSourceIpThrottle(IServiceCollection services)
        {
            services.AddSingleton<GlobalHttpRequestSourceIpThrottle>();
        }

        private static TimeSpan ComputeWindow(string interval, string intervalValue)
        {
            var parsedValue = double.TryParse(intervalValue, NumberStyles.Float | NumberStyles.AllowThousands,
                CultureInfo.InvariantCulture, out var value)
                ? value
                : 60;

            return interval switch
            {
                "s" => TimeSpan.FromSeconds(parsedValue),
                "n" => TimeSpan.FromMinutes(parsedValue),
                "h" => TimeSpan.FromHours(parsedValue),
                _ => TimeSpan.FromDays(parsedValue)
            };
        }

        private static string SchemaId(Type type)
        {
            if (type.IsArray)
            {
                return SchemaId(type.GetElementType()!) + "Array";
            }

            if (!type.IsGenericType)
            {
                return (type.FullName ?? type.Name).Replace('+', '.');
            }

            var definition = type.GetGenericTypeDefinition().FullName ?? type.Name;
            var name = definition[..definition.IndexOf('`')].Replace('+', '.');

            return name + "Of" + string.Join("And", type.GetGenericArguments().Select(SchemaId));
        }

        private static void AddSwagger(IServiceCollection services)
        {
            services.AddSwaggerGen(c =>
            {
                c.SwaggerDoc("v1", new OpenApiInfo
                {
                    Title = "Jube.App.Api",
                    Version = "v1"
                });

                c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Name = "Authorization",
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    In = ParameterLocation.Header,
                    Description = "Enter your JWT token after \"Bearer\", e.g. \"Bearer eyJhbGci...\""
                });

                c.AddSecurityDefinition("ApiKey", new OpenApiSecurityScheme
                {
                    Name = "x-api-key",
                    Type = SecuritySchemeType.ApiKey,
                    In = ParameterLocation.Header,
                    Description =
                        "Enter your API key.  Obtain this by creating an API Key under a user in the application."
                });

                c.CustomSchemaIds(SchemaId);
                c.OperationFilter<AuthorizationHeaderParameterOperationFilter>();
                c.OperationFilter<HttpContextParameterOperationFilter>();
                c.OperationFilter<SortParameterOperationFilter>();
                c.DocumentFilter<CanonicalPathDocumentFilter>();
            });
        }

        private static void ConfigureAuthentication(IServiceCollection services,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, ILog log)
        {
            var jwtValidAudience = dynamicEnvironment.AppSettings("JWTValidAudience");
            var jwtValidIssuer = dynamicEnvironment.AppSettings("JWTValidIssuer");
            var jwtKey = dynamicEnvironment.AppSettings("JWTKey");

            var authBuilder = services.AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme = "Hybrid";
                    options.DefaultChallengeScheme = "Hybrid";
                    options.DefaultScheme = "Hybrid";
                })
                .AddScheme<HybridAuthOptions, HybridAuthHandler>("Hybrid", options =>
                {
                    options.JwtKey = jwtKey;
                    options.JwtValidIssuer = jwtValidIssuer;
                    options.JwtValidAudience = jwtValidAudience;
                });

            if (dynamicEnvironment.AppSettings("NegotiateAuthentication")
                .Equals("True", StringComparison.OrdinalIgnoreCase))
            {
                authBuilder.AddNegotiate();
            }

            if (!dynamicEnvironment.AppSettings("OAuthAuthentication")
                    .Equals("True", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            log.Info("Initializing OpenID Connect / OAuth authentication handlers.");

            authBuilder.AddOpenIdConnect("OAuth", options =>
            {
                options.Authority = dynamicEnvironment.AppSettings("OAuthAuthority");
                options.ClientId = dynamicEnvironment.AppSettings("OAuthClientId");
                options.ClientSecret = dynamicEnvironment.AppSettings("OAuthClientSecret");
                options.ResponseType = OpenIdConnectResponseType.Code;
                options.UsePkce = true;
                options.SaveTokens = false;
                options.GetClaimsFromUserInfoEndpoint = true;
                options.Scope.Add("openid");
                options.Scope.Add("profile");
                options.Scope.Add("email");
                options.CorrelationCookie.Path = "/";
                options.NonceCookie.Path = "/";
                options.CallbackPath = new PathString("/signin-oidc");
                options.CorrelationCookie.SameSite = SameSiteMode.None;
                options.CorrelationCookie.SecurePolicy = CookieSecurePolicy.Always;
                options.NonceCookie.SameSite = SameSiteMode.None;
                options.NonceCookie.SecurePolicy = CookieSecurePolicy.Always;

                if (dynamicEnvironment.AppSettings("OAuthForceGet")
                    .Equals("True", StringComparison.OrdinalIgnoreCase))
                {
                    options.ResponseMode = OpenIdConnectResponseMode.Query;
                    log.Info("OIDC ResponseMode explicitly forced to HTTP GET (Query).");
                }
                else
                {
                    options.ResponseMode = OpenIdConnectResponseMode.FormPost;
                }

                options.Events = new OpenIdConnectEvents
                {
                    OnAuthenticationFailed = async context =>
                    {
                        log.Error($"OIDC Authentication Failed. Error: {context.Exception.Message}",
                            context.Exception);

                        await LogOAuthFailureAsync(dynamicEnvironment, log, null, null,
                            context.HttpContext.Connection.RemoteIpAddress?.ToString(),
                            context.HttpContext.Connection.LocalIpAddress?.ToString(),
                            context.HttpContext.Request.Headers.UserAgent.ToString(),
                            9, context.Exception.Message);
                    },

                    OnRemoteFailure = async context =>
                    {
                        log.Warn($"OIDC Remote Failure encountered. Failure Message: {context.Failure?.Message}");

                        await LogOAuthFailureAsync(dynamicEnvironment, log, null, null,
                            context.HttpContext.Connection.RemoteIpAddress?.ToString(),
                            context.HttpContext.Connection.LocalIpAddress?.ToString(),
                            context.HttpContext.Request.Headers.UserAgent.ToString(),
                            8, context.Failure?.Message);

                        context.Response.Redirect("/login");
                        context.HandleResponse();
                    },

                    OnRedirectToIdentityProvider = context =>
                    {
                        context.ProtocolMessage.Prompt = OAuthPromptSelector.Resolve(
                            dynamicEnvironment.AppSettings("OAuthPrompt"), context.ProtocolMessage.Prompt);

                        log.Debug(
                            $"Redirecting to Entra ID. Redirect URI constructed by app: {context.ProtocolMessage.RedirectUri}");

                        return Task.CompletedTask;
                    },

                    OnTicketReceived = async context =>
                    {
                        log.Info("OAuth Ticket received from identity provider. Commencing claim parsing.");

                        var userName = OAuthUserNameResolver.Resolve(context?.Principal);

                        var oauthRemoteIp = context?.HttpContext.Connection.RemoteIpAddress?.ToString();
                        var oauthLocalIp = context?.HttpContext.Connection.LocalIpAddress?.ToString();
                        var oauthUserAgent = context?.HttpContext.Request.Headers.UserAgent.ToString();

                        if (string.IsNullOrEmpty(userName))
                        {
                            log.Error(
                                "OAuth ticket parsing aborted: No usable identity claim found in Principal payload.");

                            await LogOAuthFailureAsync(dynamicEnvironment, log, null, null, oauthRemoteIp,
                                oauthLocalIp, oauthUserAgent, 7,
                                "No usable identity claim found in principal payload.");

                            context?.Fail("OAuth ticket contained no usable identity claim.");

                            return;
                        }

                        log.Info(
                            $"Parsed username '{userName}' from claims token. Validating user in database registry.");

                        DbContext dbContext;

                        try
                        {
                            dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                                dynamicEnvironment.AppSettings("ConnectionString"), log);
                        }
                        catch (Exception ex) when (ex is not OutOfMemoryException)
                        {
                            log.Error(
                                $"Critical exception establishing database context for '{userName}': {ex.Message}",
                                ex);

                            await LogOAuthFailureAsync(dynamicEnvironment, log, null, userName, oauthRemoteIp,
                                oauthLocalIp, oauthUserAgent, 10, ex.Message);

                            context.Fail("Internal server error validating identity.");

                            return;
                        }

                        try
                        {
                            var userRegistryRepository = new UserRegistryRepository(dbContext);
                            var userRegistry = await userRegistryRepository.GetByUserNameAsync(userName);

                            if (userRegistry == null)
                            {
                                log.Warn(
                                    $"Authentication Denied: User '{userName}' does not exist in Jube database.");

                                await LogOAuthFailureAsync(dynamicEnvironment, log, dbContext, userName,
                                    oauthRemoteIp, oauthLocalIp, oauthUserAgent, 1, null);

                                context.Fail("User does not exist in Jube.");

                                return;
                            }

                            if (userRegistry.Active != 1)
                            {
                                log.Warn(
                                    $"Authentication Denied: User '{userName}' exists but account status is inactive (Active flag: {userRegistry.Active}).");

                                await LogOAuthFailureAsync(dynamicEnvironment, log, dbContext, userName,
                                    oauthRemoteIp, oauthLocalIp, oauthUserAgent, 2, null);

                                context.Fail("User does not exist in Jube.");

                                return;
                            }

                            var userLoginRepository = new UserLoginRepository(dbContext, userName);

                            var userLogin = new UserLogin
                            {
                                RemoteIp = oauthRemoteIp,
                                LocalIp = oauthLocalIp,
                                UserAgent = oauthUserAgent,
                                Failed = 0,
                                AuthenticationTypeId = 3
                            };

                            await userLoginRepository.InsertAsync(userLogin);
                            log.Info($"Login audit trail inserted for user '{userName}' from IP: {oauthRemoteIp}.");

                            var forcedRedirect = dynamicEnvironment.AppSettings("OAuthForceRedirect");
                            string targetRedirectUri;

                            if (!string.IsNullOrWhiteSpace(forcedRedirect))
                            {
                                if (Uri.TryCreate(forcedRedirect, UriKind.Absolute, out var forcedUri))
                                {
                                    targetRedirectUri = forcedUri.ToString();

                                    log.Info(
                                        $"OAuthForceRedirect override active. Redirect target forced to: {targetRedirectUri}");
                                }
                                else
                                {
                                    log.Warn(
                                        $"OAuthForceRedirect value '{forcedRedirect}' is not a valid absolute URI. Ignoring override.");

                                    targetRedirectUri = context.Properties?.RedirectUri ?? "/";
                                }
                            }
                            else
                            {
                                targetRedirectUri = context.Properties?.RedirectUri ?? "/";
                            }

                            log.Info(
                                $"User '{userName}' verified. Target UI path destination: {targetRedirectUri}");

                            AuthenticationCookieIssuer.IssueAuthenticationCookies(context.Response,
                                dynamicEnvironment, userName);

                            var useInterstitial = dynamicEnvironment.AppSettings("OAuthSignInInterstitial")
                                .Equals("True", StringComparison.OrdinalIgnoreCase);

                            if (useInterstitial && OAuthSignInInterstitial.IsSafeTarget(targetRedirectUri))
                            {
                                OAuthSignInInterstitial.Write(context.Response, targetRedirectUri);
                            }
                            else
                            {
                                OAuthSignInInterstitial.ApplyNoCacheHeaders(context.Response);
                                context.Response.Redirect(targetRedirectUri);
                            }

                            context.HandleResponse();
                        }
                        catch (Exception ex) when (ex is not OutOfMemoryException)
                        {
                            log.Error(
                                $"Critical exception during User OIDC Post-Ticket Processing for '{userName}': {ex.Message}",
                                ex);

                            await LogOAuthFailureAsync(dynamicEnvironment, log, dbContext, userName,
                                oauthRemoteIp, oauthLocalIp, oauthUserAgent, 10, ex.Message);

                            context.Fail("Internal server error validating identity.");
                        }
                        finally
                        {
                            try
                            {
                                await dbContext.CloseAsync();
                            }
                            finally
                            {
                                await dbContext.DisposeAsync();
                            }
                        }
                    }
                };
            });
        }

        private static async Task LogOAuthFailureAsync(DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            ILog log, DbContext existingDbContext, string userName, string remoteIp, string localIp,
            string userAgent, int failureTypeId, string failureMessage)
        {
            var dbContext = existingDbContext;
            var ownsDbContext = dbContext == null;

            try
            {
                dbContext ??= DataConnectionDbContext.GetResilientDbContextDataConnection(
                    dynamicEnvironment.AppSettings("ConnectionString"), log);

                var userLoginRepository = new UserLoginRepository(dbContext, userName);

                await userLoginRepository.InsertAsync(new UserLogin
                {
                    RemoteIp = remoteIp,
                    LocalIp = localIp,
                    UserAgent = userAgent,
                    Failed = 1,
                    AuthenticationTypeId = 3,
                    FailureTypeId = failureTypeId,
                    FailureMessage = failureMessage
                });
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                log.Warn($"LogOAuthFailureAsync: unable to record OAuth login failure audit row: {ex.Message}");
            }
            finally
            {
                if (ownsDbContext && dbContext != null)
                {
                    try
                    {
                        await dbContext.CloseAsync();
                    }
                    finally
                    {
                        await dbContext.DisposeAsync();
                    }
                }
            }
        }

        private static void AddSingletonForUploadScan(IServiceCollection services,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, ILog log)
        {
            var uploadScanGate = new UploadScanGate(dynamicEnvironment, log);
            UploadScanGateProvider.Current = uploadScanGate;

            services.AddSingleton<IUploadScanGate>(uploadScanGate);
        }

        private static void AddSingletonForEngine(IServiceCollection services
            , DynamicEnvironment.DynamicEnvironment dynamicEnvironment, ILog log, IConnection rabbitMqConnection,
            CacheService cacheService, RespMessageQueueConnection respMessageQueueConnection,
            JsonSerializationHelper jsonSerializationHelper,
            TaskCoordinator taskCoordinator, IImplicitAsyncInvocationTracker implicitAsyncInvocationTracker,
            OpenTelemetryExcludeCache openTelemetryExcludeCache, LogCounterRuleCache logCounterRuleCache,
            Svirfd.SvirfdHost svirfdHost)
        {
            if (!dynamicEnvironment.AppSettings("EnableEngine")
                    .Equals("True", StringComparison.OrdinalIgnoreCase))
            {
                _ = taskCoordinator.RunAsync("BackgroundJobAndSqlCounterFlushTask",
                    token => FlushJobAndSqlCountersAsync(dynamicEnvironment, log, taskCoordinator.BackgroundJobs,
                        token));

                return;
            }

            var engine = new Engine.Engine(dynamicEnvironment, log, rabbitMqConnection, cacheService,
                respMessageQueueConnection, jsonSerializationHelper, taskCoordinator, implicitAsyncInvocationTracker,
                openTelemetryExcludeCache, logCounterRuleCache, svirfdHost);

            services.AddSingleton(engine);
        }

        private static OpenTelemetryExcludeCache AddSingletonForOpenTelemetryExcludeCache(IServiceCollection services,
            ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment, TaskCoordinator taskCoordinator)
        {
            var openTelemetryExcludeCache =
                new OpenTelemetryExcludeCache(() => dynamicEnvironment.AppSettings("ConnectionString"), log,
                    taskCoordinator.BackgroundJobs);

            try
            {
#pragma warning disable VSTHRD002
                openTelemetryExcludeCache.RefreshAsync(CancellationToken.None).GetAwaiter().GetResult();
#pragma warning restore VSTHRD002
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                log.Error(
                    $"OpenTelemetryExcludeCache: initial load failed, exclusions apply after the first refresh: {ex.Message}");
            }

            _ = taskCoordinator.RunAsync("OpenTelemetryExcludeCacheTask",
                _ => openTelemetryExcludeCache.StartAsync(taskCoordinator.CancellationToken));

            services.AddSingleton(openTelemetryExcludeCache);

            return openTelemetryExcludeCache;
        }

        private static LogCounterRuleCache AddSingletonForLogCounterRuleCache(IServiceCollection services, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, TaskCoordinator taskCoordinator,
            OpenTelemetryExcludeCache openTelemetryExcludeCache)
        {
            var logCounterRuleCache = new LogCounterRuleCache(() => dynamicEnvironment.AppSettings("ConnectionString"),
                log,
                backgroundJobs: taskCoordinator.BackgroundJobs)
            {
                ExcludeCache = openTelemetryExcludeCache
            };

            _ = taskCoordinator.RunAsync("LogCounterRuleCacheTask",
                _ => logCounterRuleCache.StartAsync(taskCoordinator.CancellationToken));

            services.AddSingleton(logCounterRuleCache);

            return logCounterRuleCache;
        }

        private static ImplicitAsyncInvocationTracker AddSingletonForImplicitAsyncInvocationTracker(
            IServiceCollection services, ILog log, IBackgroundJobRegistry backgroundJobs)
        {
            var implicitAsyncInvocationTracker = new ImplicitAsyncInvocationTracker(log, backgroundJobs);
            services.AddSingleton(implicitAsyncInvocationTracker);

            return implicitAsyncInvocationTracker;
        }

        private static IConnection AddSingletonForRabbitMqConnection(IServiceCollection services,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, ILog log)
        {
            IConnection rabbitMqConnection = null;

            if (dynamicEnvironment.AppSettings("AMQP").Equals("True", StringComparison.OrdinalIgnoreCase))
            {
                rabbitMqConnection = ConnectToRabbitMqChannel(services, log, dynamicEnvironment.AppSettings("AMQPUri"),
                    ComputeWindow(dynamicEnvironment.AppSettings("AMQPHeartbeatInterval"),
                        dynamicEnvironment.AppSettings("AMQPHeartbeatIntervalValue")));
            }
            else
            {
                if (log.IsInfoEnabled)
                {
                    log.Info(
                        "Start: No connection to AMQP is being made.  AMQP will be bypassed throughout the application.");
                }
            }

            return rabbitMqConnection;
        }

        private static ConcurrentDictionary<Guid, TaskCompletionSource<Callback>> AddSingletonForCallbacks(
            IServiceCollection services)
        {
            var callbacks = new ConcurrentDictionary<Guid, TaskCompletionSource<Callback>>();
            services.AddSingleton(callbacks);

            return callbacks;
        }

        private static ServiceChangeStreamRegistry AddSingletonForServiceChangeStreamRegistry(
            IServiceCollection services, ILog log)
        {
            var serviceChangeStreamRegistry = new ServiceChangeStreamRegistry(log);
            services.AddSingleton(serviceChangeStreamRegistry);

            return serviceChangeStreamRegistry;
        }

        private static void AddSingletonForAskJoobyAgentGuidanceExchange(IServiceCollection services)
        {
            services.AddSingleton<IAgentGuidanceExchange>(new AgentGuidanceExchange());
        }

        private static void AddSingletonForAskJoobySettings(IServiceCollection services,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, ILog log)
        {
            var environment = new AskJoobySettingEnvironment(dynamicEnvironment);

            services.AddSingleton<IAskJoobySettingEnvironment>(environment);
            var settings = new AskJoobySettings(
                new AskJoobySettingOverrideStore(() => dynamicEnvironment.AppSettings("ConnectionString"), log),
                environment, TimeProvider.System);

            services.AddSingleton<IAskJoobySettings>(settings);

            if (services.LastOrDefault(d => d.ServiceType == typeof(IServiceChangeBus))?.ImplementationInstance
                is IServiceChangeBus serviceChangeBus)
            {
                AskJoobySettingInvalidation.Attach(serviceChangeBus, settings);
            }
        }

        private static void AddSingletonForAskJoobyLiveTurnRegistry(IServiceCollection services)
        {
            var registry = new LiveTurnRegistry();

            services.AddSingleton<ILiveTurnRegistry>(registry);

            if (services.LastOrDefault(d => d.ServiceType == typeof(IServiceChangeBus))?.ImplementationInstance
                is IServiceChangeBus serviceChangeBus)
            {
                AskJoobyTurnCommandSignal.Attach(serviceChangeBus, registry);
            }
        }

        private static void AddSingletonForAskJoobyTurnTracker(IServiceCollection services)
        {
            services.AddSingleton<IAskJoobyTurnTracker>(new AskJoobyTurnTracker());
        }

        private static WatcherStreamRegistry AddSingletonForWatcherStreamRegistry(IServiceCollection services,
            ILog log)
        {
            var watcherStreamRegistry = new WatcherStreamRegistry(log);
            services.AddSingleton(watcherStreamRegistry);

            return watcherStreamRegistry;
        }

        private static CacheService AddSingletonForCacheService(IServiceCollection services,
            ConcurrentDictionary<Guid, TaskCompletionSource<Callback>> callbacks, int callbackTimeout,
            TaskCoordinator taskCoordinator, DynamicEnvironment.DynamicEnvironment dynamicEnvironment, ILog log,
            WatcherStreamRegistry watcherStreamRegistry, ICancellationTokenProvider cancellationTokenProvider)
        {
            var lruJournalMaxAgeInterval = dynamicEnvironment.AppSettings("LruJournalMaxAgeInterval");
            var lruJournalMaxAgeValue = dynamicEnvironment.AppSettings("LruJournalMaxAgeValue");

            if (!double.TryParse(lruJournalMaxAgeValue, NumberStyles.Float | NumberStyles.AllowThousands,
                    CultureInfo.InvariantCulture, out var value))
            {
                value = 1;
            }

            var lruJournalMaxAgeTimeSpan = lruJournalMaxAgeInterval switch
            {
                "n" =>
                    TimeSpan.FromMinutes(value),
                "h" =>
                    TimeSpan.FromHours(value),
                _ => TimeSpan.FromDays(value)
            };

            var activationRuleIdempotency = dynamicEnvironment.AppSettings("ActivationRuleIdempotency")
                .Equals("True", StringComparison.OrdinalIgnoreCase);

            var cacheService =
                ConnectToResp(dynamicEnvironment.AppSettings("RespConnectionString"),
                    () => dynamicEnvironment.AppSettings("ConnectionString"),
                    callbacks,
                    callbackTimeout,
                    dynamicEnvironment.AppSettings("LocalCache").Equals("True", StringComparison.OrdinalIgnoreCase),
                    dynamicEnvironment.AppSettings("LocalCacheFill").Equals("True", StringComparison.OrdinalIgnoreCase),
                    long.Parse(dynamicEnvironment.AppSettings("LocalCacheBytes")),
                    dynamicEnvironment.AppSettings("RespMessagePackCompression")
                        .Equals("True", StringComparison.OrdinalIgnoreCase),
                    dynamicEnvironment.AppSettings("RespStorePayloadCountsAndBytes")
                        .Equals("True", StringComparison.OrdinalIgnoreCase),
                    dynamicEnvironment.AppSettings("RespPublishSubscribeEvents")
                        .Equals("True", StringComparison.OrdinalIgnoreCase),
                    dynamicEnvironment.AppSettings("RespHsetOffloadToPostgres")
                        .Equals("True", StringComparison.OrdinalIgnoreCase),
                    lruJournalMaxAgeTimeSpan,
                    activationRuleIdempotency,
                    log,
                    int.Parse(dynamicEnvironment.AppSettings("RespSentinelConnectTimeout")),
                    int.Parse(dynamicEnvironment.AppSettings("RespSentinelSyncTimeout")),
                    int.Parse(dynamicEnvironment.AppSettings("RespSentinelConnectRetry")),
                    int.Parse(dynamicEnvironment.AppSettings("RespReconnectRetryBaseDelay")),
                    int.Parse(dynamicEnvironment.AppSettings("RespReconnectRetryMaxDelay")),
                    dynamicEnvironment.AppSettings("RespBacklogFailFast")
                        .Equals("True", StringComparison.OrdinalIgnoreCase),
                    () => new RespConnectSettings(
                        int.Parse(dynamicEnvironment.AppSettings("RespSentinelConnectTimeout")),
                        int.Parse(dynamicEnvironment.AppSettings("RespSentinelSyncTimeout")),
                        int.Parse(dynamicEnvironment.AppSettings("RespSentinelConnectRetry")),
                        int.Parse(dynamicEnvironment.AppSettings("RespReconnectRetryBaseDelay")),
                        int.Parse(dynamicEnvironment.AppSettings("RespReconnectRetryMaxDelay")),
                        dynamicEnvironment.AppSettings("RespBacklogFailFast")
                            .Equals("True", StringComparison.OrdinalIgnoreCase)),
                    RespScanPageSize.Read(dynamicEnvironment, log));

            RespConnectionStringChangeReaction.Attach(dynamicEnvironment, cacheService, log);

            ApplicationSchemaStartup.Publish(dynamicEnvironment, log);

            var (rowWriter, orchestratorRun) =
                AddSingletonForRespOrchestrator(services, log, dynamicEnvironment, cacheService, taskCoordinator);

            if ("True".Equals(dynamicEnvironment.AppSettings("EnableRespOrchestrator"),
                    StringComparison.OrdinalIgnoreCase))
            {
                WaitForWritableRespPrimary(cacheService, cancellationTokenProvider, orchestratorRun, log);
            }

            PlatformHoldBoot.MigrateThenWait(dynamicEnvironment,
                () => { RunFluentMigrator(dynamicEnvironment, cacheService, log); }, log);

            ApplicationSchemaStartup.AssertOtherConnections(dynamicEnvironment, log);

            _ = taskCoordinator.RunAsync("RespOrchestratorRowWriterTask", rowWriter.StartAsync);

            taskCoordinator.BackgroundJobs.Register("InstantiateRepositoriesAsync", oneShot: true);

            cacheService.InstantiateRepositoriesTask = taskCoordinator.RunAsync("InstantiateRepositoriesAsync",
                _ => cacheService.StartAsync(taskCoordinator, watcherStreamRegistry.Dispatch));

            services.AddSingleton(cacheService);

            return cacheService;
        }

        private static RespMessageQueueConnection AddSingletonForRespMessageQueueConnection(
            IServiceCollection services, CacheService cacheService,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, ILog log)
        {
            var respMessageQueueConnection =
                RespMessageQueueConnectionFactory.Create(cacheService, dynamicEnvironment, log);

            services.AddSingleton(_ => respMessageQueueConnection);

            return respMessageQueueConnection;
        }

        private static DynamicEnvironment.DynamicEnvironment AddSingletonForDynamicEnvironmentAndLogging(
            IServiceCollection services, out ILog log)
        {
            var dynamicEnvironment = new DynamicEnvironment.DynamicEnvironment();
            log = dynamicEnvironment.Log;

            PoolClearGate.ConfigureShared(TimeSpan.FromMilliseconds(
                int.Parse(dynamicEnvironment.AppSettings("PgPoolClearDebounceMilliseconds"))));

            PgRetryBudget.ConfigureShared(int.Parse(dynamicEnvironment.AppSettings("PgMaxConnectionRetries")));

            services.AddSingleton(log);
            services.AddSingleton(dynamicEnvironment);

            return dynamicEnvironment;
        }

        private static JsonSerializationHelper AddSingletonForJsonSerializationHelper(IServiceCollection services)
        {
            var jsonSerializationHelper = new JsonSerializationHelper();
            services.AddSingleton(jsonSerializationHelper);

            return jsonSerializationHelper;
        }

        private static void ConfigureObservabilityThresholds(DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            ILog log)
        {
            Postgres.SlowStatementSeconds = (int)DynamicEnvironmentNumber.NonNegative(dynamicEnvironment, log,
                "DynamicSqlSlowStatementSeconds", 5);

            AskJoobySqlQueryClient.DefaultMaximumFullScanCost = DynamicEnvironmentNumber.NonNegative(
                dynamicEnvironment, log, "DynamicSqlMaximumFullScanCost", 10000);

            Postgres.JitEnabled = "True".Equals(dynamicEnvironment.AppSettings("DynamicSqlJit"),
                StringComparison.OrdinalIgnoreCase);
        }

        public static ShutdownBudget ShutdownBudgetFor(DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            ILog log)
        {
            return new ShutdownBudget(TimeSpan.FromSeconds(DynamicEnvironmentNumber.NonNegative(dynamicEnvironment, log,
                "ShutdownBudgetSeconds", 45)));
        }

        private static void ConfigureShutdownBudget(IServiceCollection services,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, ILog log)
        {
            var budget = ShutdownBudgetFor(dynamicEnvironment, log);
            services.Configure<HostOptions>(options => options.ShutdownTimeout = budget.Total);
        }

        public static void StartJobsNeededBeforeListening(IServiceProvider services)
        {
            StartAll(ComposeJobsStartedBeforeListening(services,
                services.GetRequiredService<DynamicEnvironment.DynamicEnvironment>(),
                services.GetRequiredService<ILog>()));
        }

        public static IReadOnlyList<Action> ComposeJobsStartedBeforeListening(IServiceProvider services,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, ILog log)
        {
            var taskCoordinator = services.GetRequiredService<TaskCoordinator>();
            var stopping = CancellationTokenSource.CreateLinkedTokenSource(taskCoordinator.CancellationToken,
                services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping).Token;
            var drained = taskCoordinator.CancellationToken;

            return
            [
                BackgroundJob(taskCoordinator, dynamicEnvironment, log, null,
                    "ClientAssetPublisher:Publish",
                    services.GetRequiredService<ClientAssetPublisher>().StartPublishAsync, stopping,
                    services.GetRequiredService<ClientAssetPublisher>().Prepare),

                BackgroundJob(taskCoordinator, dynamicEnvironment, log, null,
                    "ClientAssetPublisher:Compress",
                    services.GetRequiredService<ClientAssetPublisher>().StartCompressAsync, stopping,
                    services.GetRequiredService<ClientAssetPublisher>().Prepare),

                BackgroundJob(taskCoordinator, dynamicEnvironment, log, null,
                    "SvirfdStartup:Start",
                    services.GetRequiredService<SvirfdStartup>().StartAsync, stopping,
                    services.GetRequiredService<SvirfdStartup>().Prepare),

                BackgroundJob(taskCoordinator, dynamicEnvironment, log, "WafEnabled",
                    "WafRegistryRefresh:Refresh",
                    services.GetRequiredService<WafRegistryRefreshService>().StartAsync, stopping),

                BackgroundJob(taskCoordinator, dynamicEnvironment, log, null,
                    "DynamicEnvironmentRefreshService:Refresh",
                    services.GetRequiredService<DynamicEnvironmentRefreshService>().StartAsync, drained),

                BackgroundJob(taskCoordinator, dynamicEnvironment, log, null,
                    "PlatformHoldMonitor:Poll",
                    services.GetRequiredService<PlatformHoldMonitor>().StartAsync, drained)
            ];
        }

        public static IReadOnlyList<Action> ComposeJobsStartedOnceListening(IServiceProvider services,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, ILog log)
        {
            var taskCoordinator = services.GetRequiredService<TaskCoordinator>();
            var stopping = CancellationTokenSource.CreateLinkedTokenSource(taskCoordinator.CancellationToken,
                services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping).Token;
            var drained = taskCoordinator.CancellationToken;

            return
            [
                BackgroundJob(taskCoordinator, dynamicEnvironment, log, "EnableFirstResponder",
                    JobWakeNames.FirstResponder, services.GetRequiredService<FirstResponderJobs>().StartAsync,
                    stopping),

                BackgroundJob(taskCoordinator, dynamicEnvironment, log, "EnableModelBenchmark",
                    JobWakeNames.AskJoobyBenchmark, services.GetRequiredService<AskJoobyBenchmarkJobs>().StartAsync,
                    stopping),

                BackgroundJob(taskCoordinator, dynamicEnvironment, log, "EnableSanctionEntryImportJobs",
                    JobWakeNames.SanctionEntryImport,
                    services.GetRequiredService<SanctionEntryImportJobs>().StartAsync, stopping),

                BackgroundJob(taskCoordinator, dynamicEnvironment, log, null,
                    JobWakeNames.UploadScanProbe,
                    services.GetRequiredService<UploadScanProbeJobs>().StartAsync, stopping),

                BackgroundJob(taskCoordinator, dynamicEnvironment, log, "EnableArchiveKeyReindex",
                    JobWakeNames.ArchiveKeyReindex,
                    services.GetRequiredService<ArchiveKeyReindexJobs>().StartAsync, stopping),

                BackgroundJob(taskCoordinator, dynamicEnvironment, log, "EnableCaseKeyJournalPeers",
                    "CaseKeyJournalJobs:Peers",
                    services.GetRequiredService<CaseKeyJournalJobs>().StartPeersAsync, stopping),

                BackgroundJob(taskCoordinator, dynamicEnvironment, log, "EnableCaseKeyJournalTagJobs",
                    JobWakeNames.CaseKeyJournalTagJobs,
                    services.GetRequiredService<CaseKeyJournalJobs>().StartTagJobsAsync, stopping),

                BackgroundJob(taskCoordinator, dynamicEnvironment, log, "EnableCaseSimilarity",
                    "CaseSimilarityJobs:Sweep",
                    services.GetRequiredService<CaseSimilarityJobs>().StartAsync, stopping,
                    services.GetRequiredService<CaseSimilarityJobs>().Prepare),

                BackgroundJob(taskCoordinator, dynamicEnvironment, log, "EnableGraphArchiveKeyIndex",
                    "GraphJobs:ArchiveKeyIndex",
                    services.GetRequiredService<GraphJobs>().StartArchiveKeyIndexAsync, stopping),

                BackgroundJob(taskCoordinator, dynamicEnvironment, log, "EnableGraphBuild",
                    "GraphJobs:Build",
                    services.GetRequiredService<GraphJobs>().StartBuildAsync, stopping),

                BackgroundJob(taskCoordinator, dynamicEnvironment, log, "EnableGraphBuild",
                    "GraphJobs:BuildQueue",
                    services.GetRequiredService<GraphJobs>().StartBuildQueueAsync, stopping),

                BackgroundJob(taskCoordinator, dynamicEnvironment, log, "EnableGraphHubs",
                    "GraphJobs:Hubs",
                    services.GetRequiredService<GraphJobs>().StartHubsAsync, stopping),

                BackgroundJob(taskCoordinator, dynamicEnvironment, log, "EnableGraphCommunities",
                    "GraphJobs:Communities",
                    services.GetRequiredService<GraphJobs>().StartCommunitiesAsync, stopping),

                BackgroundJob(taskCoordinator, dynamicEnvironment, log, "EnableGraphDistance",
                    "GraphJobs:Distance",
                    services.GetRequiredService<GraphJobs>().StartDistanceAsync, stopping),

                BackgroundJob(taskCoordinator, dynamicEnvironment, log, "EnableGraphPatterns",
                    "GraphJobs:Patterns",
                    services.GetRequiredService<GraphJobs>().StartPatternsAsync, stopping),

                BackgroundJob(taskCoordinator, dynamicEnvironment, log, "EnableGraphEntityResolution",
                    "GraphJobs:EntityResolution",
                    services.GetRequiredService<GraphJobs>().StartEntityResolutionAsync, stopping),

                BackgroundJob(taskCoordinator, dynamicEnvironment, log, "EnableGraphRetention",
                    "GraphJobs:Retention",
                    services.GetRequiredService<GraphJobs>().StartRetentionAsync, stopping),

                BackgroundJob(taskCoordinator, dynamicEnvironment, log, "EnableCaseNarratives",
                    "CaseNarrativeJobs:Narratives",
                    services.GetRequiredService<CaseNarrativeJobs>().StartAsync, stopping),

                BackgroundJob(taskCoordinator, dynamicEnvironment, log, "EnableModelDriftMonitoring",
                    "ModelDriftJobs:Check",
                    services.GetRequiredService<ModelDriftJobs>().StartAsync, stopping),

                BackgroundJob(taskCoordinator, dynamicEnvironment, log, "EnableRagCorpusSync",
                    "RagCorpusSyncJobs:Sync",
                    services.GetRequiredService<RagCorpusSyncJobs>().StartAsync, stopping,
                    services.GetRequiredService<RagCorpusSyncJobs>().Prepare),

                BackgroundJob(taskCoordinator, dynamicEnvironment, log, "EnableExhaustiveInstanceDatasetUploadJobs",
                    JobWakeNames.ExhaustiveInstanceDatasetUpload,
                    services.GetRequiredService<ExhaustiveInstanceDatasetUploadJobs>().StartAsync, stopping),

                BackgroundJob(taskCoordinator, dynamicEnvironment, log, "EnablePreservationOperationJobs",
                    JobWakeNames.PreservationOperation,
                    services.GetRequiredService<PreservationOperationJobs>().StartAsync, stopping),

                BackgroundJob(taskCoordinator, dynamicEnvironment, log, "EnableCaseTriage",
                    "CaseTriageJobs:Triage",
                    services.GetRequiredService<CaseTriageJobs>().StartAsync, stopping),

                BackgroundJob(taskCoordinator, dynamicEnvironment, log, "EnableCaseTriageReplay",
                    JobWakeNames.CaseTriageReplay,
                    services.GetRequiredService<CaseTriageReplayJobs>().StartAsync, stopping),

                BackgroundJob(taskCoordinator, dynamicEnvironment, log, "EnableEntityRiskReview",
                    "EntityRiskReviewJobs:Review",
                    services.GetRequiredService<EntityRiskReviewJobs>().StartAsync, stopping),

                BackgroundJob(taskCoordinator, dynamicEnvironment, log, "EnableModelGovernanceReview",
                    "ModelGovernanceReviewJobs:Review",
                    services.GetRequiredService<ModelGovernanceReviewJobs>().StartAsync, stopping),

                BackgroundJob(taskCoordinator, dynamicEnvironment, log, "EnableAskJooby",
                    "RoutingExemplarWarmup:Warmup",
                    services.GetRequiredService<RoutingExemplarWarmupJobs>().StartAsync, stopping,
                    services.GetRequiredService<RoutingExemplarWarmupJobs>().Prepare),

                BackgroundJob(taskCoordinator, dynamicEnvironment, log, "EnableAskJooby",
                    "AskJoobyAbandonedTurnSweep:Sweep",
                    services.GetRequiredService<AskJoobyAbandonedTurnSweepJobs>().StartAsync, stopping),

                BackgroundJob(taskCoordinator, dynamicEnvironment, log, null,
                    "RevokedSessionSweeper:Sweep",
                    services.GetRequiredService<RevokedSessionSweeper>().StartAsync, stopping,
                    services.GetRequiredService<RevokedSessionSweeper>().Prepare),

                BackgroundJob(taskCoordinator, dynamicEnvironment, log, null,
                    "EntityApprovalNoneRequired:Sweep",
                    services.GetRequiredService<EntityApprovalNoneRequiredJobs>().StartAsync, stopping),

                BackgroundJob(taskCoordinator, dynamicEnvironment, log, null,
                    "CaseNarrativeRefreshJobs:Refresh",
                    services.GetRequiredService<CaseNarrativeRefreshJobs>().StartAsync, stopping),

                BackgroundJob(taskCoordinator, dynamicEnvironment, log, "WafEnabled",
                    "WafAttackFlush:Flush",
                    services.GetRequiredService<WafAttackFlushService>().StartAsync, drained),

                .. ComposeJobsOfTheProcessFeature(services, dynamicEnvironment, log, taskCoordinator, stopping)
            ];
        }

        private static IReadOnlyList<Action> ComposeJobsOfTheProcessFeature(IServiceProvider services,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, ILog log, TaskCoordinator taskCoordinator,
            CancellationToken stopping)
        {
            if (!"True".Equals(dynamicEnvironment.AppSettings("EnableProcess"), StringComparison.OrdinalIgnoreCase))
            {
                return [];
            }

            Action[] engineJobs =
            [
                BackgroundJob(taskCoordinator, dynamicEnvironment, log, "EnableProcess",
                    JobWakeNames.ProcessOutbox,
                    services.GetRequiredService<ProcessOutboxJobs>().StartAsync, stopping),

                BackgroundJob(taskCoordinator, dynamicEnvironment, log, "EnableProcess",
                    "ProcessCatalogue:Reconcile",
                    services.GetRequiredService<ProcessCatalogueJobs>().StartAsync, stopping),

                BackgroundJob(taskCoordinator, dynamicEnvironment, log, "EnableProcess",
                    "ProcessTaskNotifier:Sweep",
                    services.GetRequiredService<ProcessTaskNotifierJobs>().StartAsync, stopping),

                BackgroundJob(taskCoordinator, dynamicEnvironment, log, "EnableProcess",
                    "CaseDecisionExpiry:Sweep",
                    services.GetRequiredService<CaseDecisionExpiryJobs>().StartAsync, stopping),

                BackgroundJob(taskCoordinator, dynamicEnvironment, log, "EnableProcess",
                    "ProcessDecisionLog:Collect",
                    services.GetRequiredService<ProcessDecisionLogJobs>().StartAsync, stopping),

                BackgroundJob(taskCoordinator, dynamicEnvironment, log, "ProcessWorkerEnabled",
                    "ProcessWorker:Poll",
                    services.GetRequiredService<ProcessWorkerJobs>().StartAsync, stopping)
            ];

            var engineReady = services.GetRequiredService<ProcessEngineReadyWait>();

            return
            [
                () =>
                {
                    taskCoordinator.BackgroundJobs.Register("ProcessEngineReadyWait", oneShot: true);

                    _ = taskCoordinator.RunAsync("ProcessEngineReadyWait", async token =>
                    {
                        await engineReady.WaitAsync(token).ConfigureAwait(false);

                        foreach (var start in engineJobs)
                        {
                            start();
                        }
                    }, stopping);
                }
            ];
        }

        public static Action BackgroundJob(TaskCoordinator taskCoordinator,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, ILog log, string enable, string name,
            Func<CancellationToken, Task> start, CancellationToken token, Func<bool> prepare = null)
        {
            return () =>
            {
                try
                {
                    if ((enable == null || "True".Equals(dynamicEnvironment.AppSettings(enable),
                            StringComparison.OrdinalIgnoreCase))
                        && (prepare == null || prepare()))
                    {
                        _ = taskCoordinator.RunAsync(name, start, token);
                    }
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    log.Error($"Startup: the background job {name} could not be started.", ex);
                }
            };
        }

        private static void StartAll(IReadOnlyList<Action> jobs)
        {
            foreach (var start in jobs)
            {
                start();
            }
        }

        private static void ValidateConnectionToPostgres(string connectionString, ILog log)
        {
            const int retryConnectionToPostgres = 10;

            for (var i = 0; i < retryConnectionToPostgres; i++)
            {
                try
                {
                    if (log.IsInfoEnabled)
                    {
                        log.Info("Is attempting a connection validation for Postgres.");
                    }

                    using var connection = new NpgsqlConnection(connectionString);
                    connection.Open();

                    using var command = new NpgsqlCommand("select true", connection);
                    command.ExecuteNonQuery();

                    if (log.IsInfoEnabled)
                    {
                        log.Info("Postgres connection validated.");
                    }

                    return;
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    if (log.IsInfoEnabled)
                    {
                        log.Info($"Could not connect to Postgres after {i} attempts for {ex.Message}.");
                    }

                    Thread.Sleep(6000);
                }
            }

            throw new Exception($"Could not connect to Postgres after {retryConnectionToPostgres}.");
        }

        private static IConnection ConnectToRabbitMqChannel(IServiceCollection services, ILog log,
            string amqpUrl, TimeSpan heartbeat)
        {
            const int retryRabbitMqConnection = 10;

            for (var i = 0; i < retryRabbitMqConnection; i++)
            {
                try
                {
                    if (log.IsInfoEnabled)
                    {
                        log.Info("Start: Is going to make a connection to AMQP Uri " +
                                 amqpUrl + "");
                    }

                    var uri = new Uri(amqpUrl);

                    var rabbitMqConnectionFactory = new ConnectionFactory
                    {
                        Uri = uri,
                        RequestedHeartbeat = heartbeat
                    };

                    var rabbitMqConnection = rabbitMqConnectionFactory.CreateConnection();
                    services.AddSingleton(rabbitMqConnection);

                    if (log.IsInfoEnabled)
                    {
                        log.Info("Start: Has made a connection to AMQP Uri " + amqpUrl + "");
                    }

                    services.AddSingleton(rabbitMqConnection);

                    return rabbitMqConnection;
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    if (log.IsInfoEnabled)
                    {
                        log.Info($"Start: Error making a connection to AMQP Uri after {i} attempts " +
                                 amqpUrl + " with error " + ex);
                    }

                    Thread.Sleep(3000);
                }
            }

            throw new Exception($"Could not connect to RabbitMQ after {retryRabbitMqConnection} attempts.");
        }

        private static CacheService ConnectToResp(string respConnectionString,
            Func<string> postgresConnectionString,
            ConcurrentDictionary<Guid, TaskCompletionSource<Callback>> callbacks,
            int callbackTimeout,
            bool localCache, bool localCacheFill,
            long localCacheBytes,
            bool messagePackCompression,
            bool storePayloadCountsAndBytes,
            bool publishSubscribe, bool hsetOffload,
            TimeSpan maxLruAge,
            bool activationRuleIdempotency,
            ILog log,
            int sentinelConnectTimeoutMilliseconds,
            int sentinelSyncTimeoutMilliseconds,
            int sentinelConnectRetry,
            int reconnectRetryBaseDelayMilliseconds,
            int reconnectRetryMaxDelayMilliseconds,
            bool backlogFailFast,
            Func<RespConnectSettings> connectSettings,
            int scanPageSize)
        {
            const int retryRespConnectionRetry = 10;

            for (var i = 0; i < retryRespConnectionRetry; i++)
            {
                try
                {
                    if (log.IsInfoEnabled)
                    {
                        log.Info("Start: Is going to make a connection to RESP Endpoints string showing " +
                                 "endpoints and port separated by :,  then combined separated by comma " +
                                 "for example localhost:1234,localhost4321.  Value for parsing is " +
                                 respConnectionString + "");
                    }

                    var cacheService = new CacheService(respConnectionString,
                        postgresConnectionString, callbacks,
                        callbackTimeout,
                        localCache, localCacheFill,
                        localCacheBytes, messagePackCompression, storePayloadCountsAndBytes,
                        publishSubscribe, hsetOffload, maxLruAge, activationRuleIdempotency, log,
                        sentinelConnectTimeoutMilliseconds, sentinelSyncTimeoutMilliseconds, sentinelConnectRetry,
                        reconnectRetryBaseDelayMilliseconds, reconnectRetryMaxDelayMilliseconds, backlogFailFast,
                        connectSettings, scanPageSize);

                    if (log.IsInfoEnabled)
                    {
                        log.Info("Connected to Resp.  Returning connection for startup.");
                    }

                    return cacheService;
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    if (log.IsInfoEnabled)
                    {
                        log.Info($"Can't make a connection to RESP after {i} attempt(s) for {ex.Message}.");
                    }

                    Thread.Sleep(1500);
                }
            }

            throw new Exception($"Could not connect to RESP after {retryRespConnectionRetry} attempts.");
        }

        private static async Task StartEngineInBackgroundAsync(IApplicationBuilder app, ILog log)
        {
            var job = app.ApplicationServices.GetRequiredService<IBackgroundJobRegistry>()
                .Register("Startup:EngineStart", oneShot: true);
            job.Started();

            using var run = job.Start();
            Exception ended = null;

            try
            {
                await app.StartEngineAsync().ConfigureAwait(false);

                run.Items(1);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                ended = ex;
                run.Failed(ex);

                log.Error($"Error in App Configure as {ex}");
            }
            finally
            {
                job.Ended(ended, true);
            }
        }

        private static void RunFluentMigrator(DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            CacheService cacheService, ILog log)
        {
            string connectionString;

            if (dynamicEnvironment.AppSettings("MigrationConnectionString") != null)
            {
                connectionString = dynamicEnvironment.AppSettings("MigrationConnectionString");
            }
            else
            {
                connectionString = dynamicEnvironment.AppSettings("ConnectionString");

                if (log.IsWarnEnabled)
                {
                    log.Warn("No MigrationConnectionString Environment Variable available.");
                }
            }

            using var migrationLock = MigrationAdvisoryLock.Acquire(connectionString, log);

            ApplicationSchemaStartup.PrepareForMigration(connectionString,
                dynamicEnvironment.AppSettings("MigrationConnectionString") != null
                    ? "MigrationConnectionString"
                    : "ConnectionString");

            RunUpgradePreflight(connectionString, log);

            using var serviceCollection = new ServiceCollection().AddFluentMigratorCore()
                .AddSingleton<IConventionSet>(new DefaultConventionSet(ApplicationSchema.Name, null))
                .AddSingleton(dynamicEnvironment)
                .AddSingleton(cacheService)
                .AddSingleton(log)
                .ConfigureRunner(rb => rb
                    .AddPostgres11_0()
                    .WithGlobalConnectionString(connectionString)
                    .WithGlobalCommandTimeout(TimeSpan.Zero)
                    .ScanIn(typeof(AddActivationWatcherTableIndex).Assembly).For.Migrations())
                .BuildServiceProvider(false);

            using var scope = serviceCollection.CreateScope();
            var runner = scope.ServiceProvider.GetRequiredService<IMigrationRunner>();
            runner.MigrateUp();

            LogSeedsNotApplied(connectionString, log);

            UnanalysedTableAnalyser.Run(connectionString, log);
        }

        private static void RunUpgradePreflight(string connectionString, ILog log)
        {
#pragma warning disable VSTHRD002
            if (new AppliedMigrationVersionReader(connectionString)
                .HoldsAsync(MigrationVersions.HighestDeclared(), CancellationToken.None).GetAwaiter().GetResult())
            {
                return;
            }

            new UpgradePreflight(new UpgradePreflightProbe(connectionString))
                .EnsureAsync(log, CancellationToken.None).GetAwaiter().GetResult();
#pragma warning restore VSTHRD002
        }

        private static void LogSeedsNotApplied(string connectionString, ILog log)
        {
            try
            {
                using var dbContext = DataConnectionDbContext.GetNgpsqlDbContextDataConnection(connectionString);

                var notApplied = new SeedProvenanceRepository(dbContext)
#pragma warning disable VSTHRD002
                    .GetByTargetIdOrderBySeedKeyAsync(3).GetAwaiter().GetResult();
#pragma warning restore VSTHRD002

                foreach (var seed in notApplied.Where(_ => log.IsWarnEnabled))
                {
                    log.Warn($"Seed {seed.SeedKey} was not applied: {seed.Reason}");
                }
            }
            catch (Exception ex) when (ex is NpgsqlException or InvalidOperationException)
            {
                log.Warn($"The seeds that were not applied could not be listed ({ex.GetType().Name}).");
            }
        }

        private static void ConfigureThreadPool(DynamicEnvironment.DynamicEnvironment dynamicEnvironment, ILog log)
        {
            if (dynamicEnvironment.AppSettings("ThreadPoolManualControl")
                .Equals("True", StringComparison.OrdinalIgnoreCase))
            {
                ThreadPool.SetMinThreads(int.Parse(dynamicEnvironment.AppSettings("MinThreadPoolThreads")),
                    int.Parse(dynamicEnvironment.AppSettings("MinThreadPoolThreads")));

                if (log.IsDebugEnabled)
                {
                    log.Debug(
                        $"Start: Set the min threads to {dynamicEnvironment.AppSettings("MinThreadPoolThreads")} from the configuration file.");
                }

                ThreadPool.SetMaxThreads(int.Parse(dynamicEnvironment.AppSettings("MaxThreadPoolThreads")),
                    int.Parse(dynamicEnvironment.AppSettings("MaxThreadPoolThreads")));

                if (log.IsDebugEnabled)
                {
                    log.Debug(
                        $"Start: Set the max threads to {int.Parse(dynamicEnvironment.AppSettings("MaxThreadPoolThreads"))} from the configuration file.");
                }
            }
            else
            {
                if (log.IsDebugEnabled)
                {
                    log.Debug(
                        "Start: No manual thread pool parameters have been set will configure based on CPU count and certain other estimates.");
                }

                var logicalCores = Environment.ProcessorCount;
                ThreadPool.GetMinThreads(out var currentWorkerThreads, out var currentIoThreads);
                var workerThreads = Math.Max(currentWorkerThreads, logicalCores * 2);
                var ioThreads = Math.Max(currentIoThreads, logicalCores * 4);
                ThreadPool.SetMinThreads(workerThreads, ioThreads);
            }
        }
    }
}