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

namespace Jube.Engine.EntityAnalysisModelInvoke.Context.Extensions
{
    using System;
    using System.Threading.Tasks;
    using Cache.Resp.Interfaces;
    using Models;

    public static class ActivationClaimExtensions
    {
        extension(Context context)
        {
            public async Task<bool> ClaimActivationAsync(
                ICacheActivationIdempotencyRepository repository, Guid activationRuleGuid)
            {
                var claimed = await repository.CheckAndClaimIdempotencyAsync(
                        context.EntityAnalysisModel.Instance.TenantRegistryId,
                        context.EntityAnalysisModel.Instance.Guid,
                        activationRuleGuid,
                        context.EntityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid)
                    .ConfigureAwait(false);

                if (claimed)
                {
                    context.ActivationClaims.Add(new ActivationClaim(repository, activationRuleGuid));
                }

                return claimed;
            }

            public async Task ReleaseActivationClaimsAsync()
            {
                if (context.ActivationClaims.Count == 0)
                {
                    return;
                }

                var claims = context.ActivationClaims.ToArray();
                context.ActivationClaims.Clear();

                foreach (var claim in claims)
                {
                    await claim.Repository.ReleaseAsync(context.EntityAnalysisModel.Instance.TenantRegistryId,
                            context.EntityAnalysisModel.Instance.Guid, claim.ActivationRuleGuid,
                            context.EntityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid)
                        .ConfigureAwait(false);
                }

                context.TraceLog(
                    $"has released {claims.Length} activation claim(s) as the invocation did not complete.");
            }
        }
    }
}