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

using Jube.Engine.CaseEscalation.Models;

namespace Jube.Engine.CaseEscalation
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Data.Context;
    using Data.Poco;
    using Data.Query.GetCaseEscalationCandidatesQuery;
    using Data.Query.GetCaseEscalationRulesQuery;
    using log4net;

    public static class CaseEscalationSweep
    {
        public static async Task<CaseEscalationSweepResult> RunAsync(DbContext dbContext, DateTime now, int batchSize,
            ILog log, Func<Case, CaseWorkflowStatus, Task> afterMove = null,
            CancellationToken token = default)
        {
            var sources = await new GetCaseEscalationRulesQuery(dbContext).ExecuteAsync(token);

            var rules = 0;
            var skipped = 0;
            var examined = 0;
            var moved = 0;
            var failed = 0;

            foreach (var rule in sources)
            {
                token.ThrowIfCancellationRequested();

                var source = rule.Source;
                var target = rule.Target;

                if (target == null || (target.Priority < source.Priority) is false)
                {
                    skipped++;
                    log.Warn($"Case Escalation: status {source.Name} (id {source.Id}) has an escalation target that " +
                             "is missing, inactive, in another workflow or not a stronger priority; the rule is skipped.");

                    continue;
                }

                rules++;

                var candidates = await new GetCaseEscalationCandidatesQuery(dbContext)
                    .ExecuteAsync(source, rule.ResolutionTargetMinutes, now, batchSize, token);

                foreach (var candidate in candidates)
                {
                    token.ThrowIfCancellationRequested();
                    examined++;

                    try
                    {
                        var move = new CaseMove(candidate.Id, candidate.CaseWorkflowGuid, candidate.CaseKey,
                            candidate.CaseKeyValue, source.Guid, source.Name, target.Guid, target.Name,
                            source.EscalationReleaseLock == 1);

                        if (!await CaseStatusMover.MoveAsync(dbContext, move, now, token))
                        {
                            continue;
                        }

                        moved++;

                        if (afterMove != null)
                        {
                            await afterMove(candidate, target);
                        }
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        failed++;
                        log.Error($"Case Escalation: could not escalate case id {candidate.Id}: {ex}");
                    }
                }
            }

            return new CaseEscalationSweepResult(rules, skipped, examined, moved, failed);
        }
    }
}