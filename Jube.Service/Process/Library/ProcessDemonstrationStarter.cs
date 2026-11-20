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

using Jube.Data.Context;
using Jube.Process.Abstractions.Interfaces;
using Jube.Service.Process.Library.Models;
using Jube.Service.Process.Models;
using LinqToDB;
using LinqToDB.Async;
using log4net;

namespace Jube.Service.Process.Library
{
    public sealed class ProcessDemonstrationStarter(
        DbContext dbContext, IProcessEngine engine, IProcessTenantMapper tenantMapper, ILog log)
    {
        public const string StartedBy = "Administrator";

        private static readonly IReadOnlyList<ProcessScenarioStart> demonstrations =
        [
            new("PRC-CLOSE-3", ProcessLibrary.RequestInformationKey, new Dictionary<string, object?>()),
            new("PRC-CLOSE-4", ProcessLibrary.EscalateOnBreachKey, new Dictionary<string, object?>()),
            .. ProcessScenarioCatalogue.Starts
        ];

        public async Task<int> StartAsync(CancellationToken token = default)
        {
            var started = 0;

            foreach (var (caseKeyValue, process, variables) in demonstrations)
            {
                var found = await (from c in dbContext.Case
                                   join w in dbContext.CaseWorkflow on c.CaseWorkflowGuid equals w.Guid
                                   join m in dbContext.EntityAnalysisModel on w.EntityAnalysisModelId equals m.Id
                                   where c.CaseKeyValue == caseKeyValue && m.TenantRegistryId != null
                                         && (w.Deleted == 0 || w.Deleted == null)
                                   select new { c.Id, Tenant = m.TenantRegistryId!.Value })
                    .FirstOrDefaultAsync(token).ConfigureAwait(false);

                if (found is null)
                {
                    continue;
                }

                var businessKey = found.Id.ToString();

                if (await dbContext.ProcessInstance.AnyAsync(w => w.TenantRegistryId == found.Tenant
                                                                  && w.DefinitionKey == process
                                                                  && w.BusinessKey == businessKey
                                                                  && (w.EngineInstanceId != null || w.StateId != 4), token)
                        .ConfigureAwait(false))
                {
                    continue;
                }

                await new ProcessStarter(dbContext, found.Tenant, engine, tenantMapper).StartAsync(
                    new StartProcessCommand(process, businessKey, $"demonstration:{process}:{businessKey}",
                        new Dictionary<string, object?>(variables) { ["caseId"] = businessKey }, StartedBy, null), token)
                    .ConfigureAwait(false);

                log.Info($"ProcessDemonstration: started '{process}' for case {caseKeyValue}.");
                started++;
            }

            return started;
        }
    }
}
