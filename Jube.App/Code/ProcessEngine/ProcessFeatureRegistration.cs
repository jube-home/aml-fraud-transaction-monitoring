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
using System.Net.Http;
using System.Threading;
using Jube.Process;
using Jube.Process.Abstractions.Interfaces;
using Jube.Process.Exceptions;
using Jube.Process.Fluxnova;
using Jube.Process.Fluxnova.Models;
using Jube.Process.Guard;
using Jube.Data.Helpers;
using Jube.Service.Process;
using Jube.Service.Process.Tools;
using log4net;
using Microsoft.Extensions.DependencyInjection;

namespace Jube.App.Code.ProcessEngine
{
    public static class ProcessFeatureRegistration
    {
        public static void AddProcessFeature(
            IServiceCollection services, DynamicEnvironment.DynamicEnvironment dynamicEnvironment, ILog log)
        {
            if (!"True".Equals(dynamicEnvironment.AppSettings("EnableProcess"), StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var password = dynamicEnvironment.AppSettings("ProcessEnginePassword");

            if (string.IsNullOrWhiteSpace(password))
            {
                throw new ProcessFeatureStartupException(
                    "EnableProcess is True but ProcessEnginePassword is not set.");
            }

            if (!Uri.TryCreate(dynamicEnvironment.AppSettings("ProcessEngineUrl"), UriKind.Absolute, out var baseUri)
                || baseUri.Scheme is not ("http" or "https"))
            {
                throw new ProcessFeatureStartupException(
                    "EnableProcess is True but ProcessEngineUrl is not an absolute http or https address.");
            }

            var timeoutSeconds = int.TryParse(dynamicEnvironment.AppSettings("ProcessEngineTimeoutSeconds"),
                out var parsed) && parsed > 0
                ? parsed
                : 30;

            var guard = new ProcessDefinitionGuard(tools: ProcessToolRegistry.Default);

            ProcessStartupVerifier.Verify(guard);

            var options = new FluxnovaOptions
            {
                BaseUri = baseUri,
                Username = dynamicEnvironment.AppSettings("ProcessEngineUser") ?? "jubesvc",
                Password = password,
                RequestTimeout = TimeSpan.FromSeconds(timeoutSeconds)
            };

            // codeql[cs/local-not-disposed]
            var handler = new SocketsHttpHandler
            {
                AllowAutoRedirect = false,
                UseProxy = false,
                UseCookies = false,
                ConnectTimeout = TimeSpan.FromSeconds(10)
            };

            // codeql[cs/local-not-disposed]
            var client = new FluxnovaClient(new HttpClient(handler) { Timeout = Timeout.InfiniteTimeSpan },
                options, TimeProvider.System);

            var tenants = new ProcessTenantMapper();
            var engine = new FluxnovaProcessEngine(client, tenants);

            services.AddSingleton<IProcessDefinitionGuard>(guard);
            services.AddSingleton<IProcessTenantMapper>(tenants);
            services.AddSingleton<IProcessEngine>(engine);
            services.AddSingleton<IExternalTaskSource>(new FluxnovaExternalTaskSource(client, options));
            services.AddSingleton<ProcessHealthService>();
            services.AddSingleton(new ProcessEngineReadyWait(engine, log));
            ProcessServiceRegistry.Register(engine, tenants, guard);
            services.AddSingleton<ProcessOutboxJobs>();
            services.AddSingleton<ProcessCatalogueJobs>();
            services.AddSingleton<ProcessTaskNotifierJobs>();
            services.AddSingleton<CaseDecisionExpiryJobs>();
            services.AddSingleton<ProcessDecisionLogJobs>();
            ProcessEventEmitter.Enable(true);
            ProcessErasureEngineRegistry.Register(
                new ProcessErasureEngine(engine, tenants));
            services.AddSingleton<ProcessWorkerJobs>();

            if (log.IsInfoEnabled)
            {
                log.Info($"Process: the feature is enabled against {baseUri.GetLeftPart(UriPartial.Authority)}; "
                         + $"the definition guard (version {guard.Version}) passed its start-up self-test.");
            }
        }
    }
}