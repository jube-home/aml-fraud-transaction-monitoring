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
using Jube.Data.Context;
using Jube.Mfa.Totp;
using Jube.Service.Authentication.Interfaces;
using Jube.Data.Query.GetUserRegistryTotpStateByNameQuery;
using Jube.Data.Query.UpdateUserRegistryTotpAcceptedStepByNameQuery;
using log4net;

namespace Jube.App.Code
{
    public sealed class TotpMfaVerifier(DynamicEnvironment.DynamicEnvironment dynamicEnvironment, ILog log)
        : IMfaVerifier
    {
        public async Task<bool> VerifyAsync(string userName, string code, CancellationToken token = default)
        {
            try
            {
                await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                    dynamicEnvironment.AppSettings("ConnectionString"), log);

                var state = await new GetUserRegistryTotpStateByNameQuery(dbContext).ExecuteAsync(userName, token)
                    .ConfigureAwait(false);

                if (state?.ProtectedSecret == null)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn($"Totp verification refused for '{Safe(userName)}': no authenticator is set up.");
                    }

                    return false;
                }

                if (state.EnrolledDate == null)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn(
                            $"Totp verification refused for '{Safe(userName)}': the authenticator was never confirmed.");
                    }

                    return false;
                }

                var secret = TotpSecretProtector.Unprotect(state.ProtectedSecret,
                    dynamicEnvironment.AppSettings("MfaSecretEncryptionKey"));

                if (!TotpAuthenticator.Verify(secret, code, state.LastAcceptedStep ?? 0, out var step))
                {
                    return false;
                }

                return await new UpdateUserRegistryTotpAcceptedStepByNameQuery(dbContext)
                    .ExecuteAsync(userName, step, token)
                    .ConfigureAwait(false) == 1;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.Error("Totp verification failed for a user.", ex);

                return false;
            }
        }

        private static string Safe(string value)
        {
            return string.Create(value.Length, value, static (span, v) =>
            {
                for (var i = 0; i < v.Length; i++)
                {
                    span[i] = char.IsControl(v[i]) ? '?' : v[i];
                }
            });
        }
    }
}
