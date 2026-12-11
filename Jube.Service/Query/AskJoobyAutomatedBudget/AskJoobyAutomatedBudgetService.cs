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

using Jube.AskJooby.Settings;
using Jube.AskJooby.Settings.Interfaces;
using Jube.Data.Context;
using Jube.Data.Query.GetAskJoobyAutomatedSpendQuery;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Service.Query.AskJoobyAutomatedBudget.Models;

namespace Jube.Service.Query.AskJoobyAutomatedBudget
{
    public sealed class AskJoobyAutomatedBudgetService(DbContext dbContext)
    {
        public const string TokensMeasure = "Tokens";
        public const string CostMeasure = "Cost";

        public static readonly TimeSpan Window = TimeSpan.FromHours(24);

        public static async Task<AskJoobySettingsSnapshot> SnapshotAsync(IAskJoobySettings? settings,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, int tenantRegistryId,
            CancellationToken token = default)
        {
            return settings is null
                ? AskJoobySettingsSnapshot.FromEnvironment(dynamicEnvironment.TryGetExplicit)
                : await settings.SnapshotAsync(tenantRegistryId, token).ConfigureAwait(false);
        }

        public static AskJoobyAutomatedBudgetState Evaluate(GetAskJoobyAutomatedSpendQueryDto spend,
            AskJoobySettingsSnapshot settings)
        {
            var tokens = WeightedTokens(spend, settings.Real("AskJoobyCachedTokenBudgetWeight"));

            var costIsTheMeasure = string.Equals(settings.Text("AskJoobyAutomatedDailyBudgetMeasure")?.Trim(),
                CostMeasure, StringComparison.OrdinalIgnoreCase);

            if (costIsTheMeasure && (spend.CostedTurns > 0 || tokens == 0))
            {
                var costLimit = settings.Real("AskJoobyAutomatedDailyCostBudget");

                return new AskJoobyAutomatedBudgetState(spend.Cost >= costLimit, CostMeasure, spend.Cost, costLimit);
            }

            var tokenLimit = settings.Whole("AskJoobyAutomatedDailyTokenBudget");

            return new AskJoobyAutomatedBudgetState(tokens >= tokenLimit, TokensMeasure, tokens, tokenLimit);
        }

        public static long WeightedTokens(GetAskJoobyAutomatedSpendQueryDto spend, double cachedInputWeight)
        {
            var input = Math.Max(0, spend.InputTokens);
            var output = Math.Max(0, spend.OutputTokens);
            var cached = Math.Clamp(spend.CachedInputTokens, 0, input);
            var weight = cachedInputWeight is > 0 and < 1.0 ? cachedInputWeight : 1.0;

            return input - cached + (long)Math.Round(cached * weight, MidpointRounding.AwayFromZero) + output;
        }

        public async Task<AskJoobyAutomatedBudgetState> CheckAsync(int tenantRegistryId,
            AskJoobyConversationOrigin origin, AskJoobySettingsSnapshot settings, CancellationToken token = default)
        {
            var spend = await new GetAskJoobyAutomatedSpendQuery(dbContext)
                .ExecuteAsync(tenantRegistryId, (byte)origin, DateTime.UtcNow - Window, token).ConfigureAwait(false);

            return Evaluate(spend, settings);
        }

        public async Task<bool> StartedWithinAsync(IEnumerable<string> users, AskJoobyConversationOrigin origin,
            TimeSpan interval, CancellationToken token = default)
        {
            var since = DateTime.UtcNow - interval;

            foreach (var user in users)
            {
                var tenant = await UserInTenantRepository.GetTenantRegistryIdAsync(dbContext, user, token)
                    .ConfigureAwait(false);

                if (tenant is null)
                {
                    continue;
                }

                var last = await new AskJoobyConversationRepository(dbContext, tenant.Value)
                    .GetLastCreatedDateByOriginAsync(origin, token).ConfigureAwait(false);

                if (last >= since)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
