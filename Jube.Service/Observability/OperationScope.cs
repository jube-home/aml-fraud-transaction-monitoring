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

using System.Diagnostics;
using System.Runtime.CompilerServices;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Reactivity.Models;
using Jube.Service.UserState;
using log4net;

namespace Jube.Service.Observability
{
    public sealed class OperationScope : IDisposable
    {
        private static readonly HashSet<string> userStateAreas = new(StringComparer.Ordinal)
        {
            "UserRegistry", "RoleRegistry", "RoleRegistryPermission", "TenantRegistry", "UserInTenant"
        };

        private readonly Activity? activity;
        private readonly string actor;
        private readonly string area;
        private readonly ILog audit;
        private readonly ILog log;
        private readonly string operation;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly long startTs;
        private readonly int? tenantId;
        private int? entityId;
        private ServiceChangeKind? kind;
        private string outcome = "ok";
        private int? rowCount;
        private int? subjectId;
        private int? version;

        private OperationScope(string area, string operation, string? actor, int? tenantId, ILog audit, ILog log,
            IServiceChangeBus serviceChangeBus, string callerMember, string callerFilePath, int callerLineNumber)
        {
            this.area = area;
            this.operation = operation;
            this.actor = actor ?? "(anonymous)";
            this.tenantId = tenantId;
            this.audit = audit;
            this.log = log;
            this.serviceChangeBus = serviceChangeBus;
            activity = ServiceDiagnostics.ActivitySource.StartActivity($"{area}.{operation}");
            activity?.SetTag("jube.area", area);
            activity?.SetTag("jube.operation", operation);
            activity?.SetTag("jube.actor", this.actor);

            if (tenantId is { } t)
            {
                activity?.SetTag("jube.tenant.id", t);
            }

            activity?.SetTag("code.function", callerMember);
            activity?.SetTag("code.filepath", callerFilePath);
            activity?.SetTag("code.lineno", callerLineNumber);

            startTs = Stopwatch.GetTimestamp();
        }

        public void Dispose()
        {
            var ms = Stopwatch.GetElapsedTime(startTs).TotalMilliseconds;

            var tags = new TagList
            {
                { "area", area }, { "operation", operation }, { "outcome", outcome }
            };
            ServiceDiagnostics.OperationCount.Add(1, tags);
            ServiceDiagnostics.OperationDuration.Record(ms, tags);

            activity?.SetTag("jube.outcome", outcome);
            activity?.SetTag("jube.duration.ms", ms);

            if (audit.IsInfoEnabled)
            {
                audit.Info(
                    $"area={area} op={operation} actor={actor} tenant={tenantId?.ToString() ?? "-"} " +
                    $"outcome={outcome} ms={ms:F1} " +
                    $"entityId={entityId?.ToString() ?? "-"} rows={rowCount?.ToString() ?? "-"} " +
                    $"version={version?.ToString() ?? "-"} " +
                    $"trace={activity?.TraceId.ToString() ?? "-"} span={activity?.SpanId.ToString() ?? "-"}");
            }

            if (outcome == "ok" && kind != null && userStateAreas.Contains(area))
            {
                UserStateChangeSignalRegistry.Current.Changed(null);
            }

            if (outcome == "ok" && entityId is { } id && kind is { } k)
            {
                ObservedChangePublish.FireAndForget(serviceChangeBus, new ServiceChangeEvent(
                        area, tenantId ?? 0, k, id, version, actor, DateTimeOffset.UtcNow,
                        activity?.TraceId.ToString() ?? "-", subjectId), log, $"{area}.{operation}");
            }

            activity?.Dispose();
        }

        public static OperationScope Start(string area, string operation, string? actor, int? tenantId, ILog audit,
            ILog log, IServiceChangeBus serviceChangeBus,
            [CallerMemberName] string callerMember = "",
            [CallerFilePath] string callerFilePath = "",
            [CallerLineNumber] int callerLineNumber = 0)
        {
            return new OperationScope(area, operation, actor, tenantId, audit, log, serviceChangeBus, callerMember,
                callerFilePath,
                callerLineNumber);
        }

        public void Outcome(string value)
        {
            outcome = value;
        }

        public void Entity(int id)
        {
            entityId = id;
            activity?.SetTag("jube.entity.id", id);
        }

        public void Entity(long id)
        {
            Entity((int)Math.Min(id, int.MaxValue));
        }

        public void Subject(int? id)
        {
            subjectId = id;
        }

        public void Rows(int n)
        {
            rowCount = n;
            activity?.SetTag("jube.row.count", n);
        }

        public void Version(int v)
        {
            version = v;
            activity?.SetTag("jube.version", v);
        }

        public void Error(Exception ex)
        {
            outcome = "error";
            activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
        }

        public void Created()
        {
            kind = ServiceChangeKind.Created;
        }

        public void Updated()
        {
            kind = ServiceChangeKind.Updated;
        }

        public void Deleted()
        {
            kind = ServiceChangeKind.Deleted;
        }
    }
}