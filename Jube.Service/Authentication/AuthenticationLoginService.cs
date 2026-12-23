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

using System.Globalization;
using Jube.Data.Context;
using Jube.Mfa.Totp;
using Jube.Dto.Authentication;
using Jube.Service.Authentication.Interfaces;
using Jube.Service.Authentication.Models;
using Jube.Service.Exceptions.Authentication;
using Jube.Service.Observability;
using Jube.Resources;
using Jube.Service.Reactivity;
using Jube.Validations.Authentication;
using log4net;
using Microsoft.Extensions.Localization;
using Jube.Data.Query.GetUserRegistryTotpStateByNameQuery;
using Jube.Data.Query.UpdateUserRegistryTotpPendingSecretByNameQuery;
using Jube.Data.Query.ConfirmUserRegistryTotpEnrolmentByNameQuery;

namespace Jube.Service.Authentication
{
    public sealed class AuthenticationLoginService(
        DbContext dbContext,
        DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
        ILog log,
        IAuthenticationCookieIssuer cookieIssuer,
        IMfaVerifier mfaVerifier,
        IStringLocalizer localiser,
        IPasswordHashScheme? passwordHashScheme = null,
        TimeProvider? timeProvider = null,
        ILog? auditLog = null,
        LoginSourceIpThrottle? loginSourceIpThrottle = null)
    {
        private const string Area = "Authentication";
        private const int DefaultEnrolmentCodeLifetimeHours = 72;
        private const string ValidEnrolmentCode = "enrolment-code-valid";
        private readonly ILog auditLog = auditLog ?? LogManager.GetLogger("Jube.Audit");
        private readonly TimeProvider clock = timeProvider ?? TimeProvider.System;

        private readonly LoginSourceIpThrottle loginSourceIpThrottle =
            loginSourceIpThrottle ?? new LoginSourceIpThrottle();

        private readonly Authentication service = new(dbContext,
            dynamicEnvironment.AppSettings("PasswordAsymmetricEncryption")
                .Equals("True", StringComparison.OrdinalIgnoreCase),
            dynamicEnvironment.AppSettings("PasswordAsymmetricEncryptionPrivateKey"),
            passwordHashScheme, timeProvider, localiser);

        private bool OAuth => Setting("OAuthAuthentication");
        private bool Negotiate => Setting("NegotiateAuthentication");
        private bool MfaEnabled => Setting("EnableMultifactorAuthentication");

        private bool TotpProvider => "Totp".Equals(dynamicEnvironment.AppSettings("MultifactorAuthenticationProvider"),
            StringComparison.OrdinalIgnoreCase);

        private bool Setting(string key)
        {
            return dynamicEnvironment.AppSettings(key).Equals("True", StringComparison.OrdinalIgnoreCase);
        }

        public async Task<AuthenticationOutcome> WirePasswordHashAsync(AuthenticationSchemaRequestDto? request,
            NegotiateIdentity identity, CancellationToken token = default)
        {
            using var op = Start("WirePasswordHash", null);

            if (request == null)
            {
                op.Outcome("bad-request");

                return AuthenticationOutcome.BadRequest();
            }

            if (!OAuth && !Negotiate)
            {
                var wire = request.UserName != null
                           && await service.IsWirePasswordHashAsync(request.UserName, token).ConfigureAwait(false);

                return Succeeded(op, AuthenticationOutcome.WireScheme(wire));
            }

            _ = identity;
            op.Outcome("not-found");

            return AuthenticationOutcome.NotFound();
        }

        public async Task<AuthenticationOutcome> ByNegotiateAsync(AuthenticationRequestContext context,
            CancellationToken token = default)
        {
            var identity = context.Identity;
            using var op = Start("ByNegotiate", identity);

            if (OAuth || !Negotiate)
            {
                op.Outcome("not-found");

                return AuthenticationOutcome.NotFound();
            }

            if (!identity.IsAuthenticated)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("ByNegotiate: unauthenticated identity presented, rejecting.");
                }

                op.Outcome("unauthorized");

                return AuthenticationOutcome.Unauthorized();
            }

            var name = identity.Name;

            try
            {
                if (name != null)
                {
                    if (log.IsInfoEnabled)
                    {
                        log.Info(
                            $"ByNegotiate: resolved identity '{Safe(name)}' from Negotiate, proceeding to AuthenticateByNegotiateAsync.");
                    }

                    await service.AuthenticateByNegotiateAsync(name, context.LocalIp, context.UserAgent, true,
                            context.RemoteIp,
                            ComputeWindow(dynamicEnvironment.AppSettings("PasswordLockoutInterval"),
                                dynamicEnvironment.AppSettings("PasswordLockoutIntervalValue")),
                            dynamicEnvironment.AppSettings("EnablePasswordLockoutReset")
                                .Equals("True", StringComparison.OrdinalIgnoreCase), token)
                        .ConfigureAwait(false);
                }
                else
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn("ByNegotiate: Negotiate authenticated but Identity.Name was null.");
                    }

                    op.Outcome("unauthorized");

                    return AuthenticationOutcome.Unauthorized();
                }
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                log.Error($"ByNegotiate: AuthenticateByNegotiateAsync failed for identity '{Safe(name)}'.", ex);
                op.Outcome("forbidden");

                return AuthenticationOutcome.Forbidden();
            }

            if (!MfaEnabled)
            {
                return Succeeded(op, AuthenticationOutcome.Ok(cookieIssuer.Issue(name)));
            }

            op.Outcome("mfa-required");

            return AuthenticationOutcome.Accepted();
        }

        public async Task<AuthenticationOutcome> ByNegotiateMfaAsync(AuthenticationRequestDto? model,
            AuthenticationRequestContext context, CancellationToken token = default)
        {
            var identity = context.Identity;
            using var op = Start("ByNegotiateMfa", identity);

            if (OAuth || !Negotiate)
            {
                op.Outcome("not-found");

                return AuthenticationOutcome.NotFound();
            }

            if (model == null)
            {
                op.Outcome("bad-request");

                return AuthenticationOutcome.BadRequest();
            }

            model.UserAgent = context.UserAgent;
            model.LocalIp = context.LocalIp;
            model.RemoteIp = context.RemoteIp;

            if (!identity.IsAuthenticated)
            {
                op.Outcome("forbidden");

                return AuthenticationOutcome.Forbidden();
            }

            var name = identity.Name;

            try
            {
                if (name != null)
                {
                    await service.AuthenticateByNegotiateAsync(name, model.LocalIp, model.UserAgent, true,
                            model.RemoteIp,
                            ComputeWindow(dynamicEnvironment.AppSettings("PasswordLockoutInterval"),
                                dynamicEnvironment.AppSettings("PasswordLockoutIntervalValue")),
                            dynamicEnvironment.AppSettings("EnablePasswordLockoutReset")
                                .Equals("True", StringComparison.OrdinalIgnoreCase), token)
                        .ConfigureAwait(false);
                }
                else
                {
                    op.Outcome("unauthorized");

                    return AuthenticationOutcome.Unauthorized();
                }
            }
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                op.Outcome("forbidden");

                return AuthenticationOutcome.Forbidden();
            }

            if (MfaEnabled)
            {
                if (string.IsNullOrEmpty(model.Mfa))
                {
                    op.Outcome("mfa-required");

                    return AuthenticationOutcome.Accepted();
                }

                var attempts = int.Parse(dynamicEnvironment.AppSettings("PasswordAttempts"));

                if (!await service.ReserveMfaAttemptAsync(name, attempts, token).ConfigureAwait(false))
                {
                    op.Outcome("unauthorized");

                    return AuthenticationOutcome.Unauthorized();
                }

                if (!await VerifyMfaAsync(name, name, model.Mfa, token).ConfigureAwait(false))
                {
                    await service.RegisterMfaFailureAsync(name, model.LocalIp, model.UserAgent, 2, attempts,
                        model.RemoteIp, token).ConfigureAwait(false);

                    op.Outcome("unauthorized");

                    return AuthenticationOutcome.Unauthorized();
                }

                await service.CompleteMfaSuccessAsync(name, model.LocalIp, model.UserAgent, 2, false,
                    model.RemoteIp, token).ConfigureAwait(false);
            }

            model.UserName = name;

            return Succeeded(op, AuthenticationOutcome.Ok(cookieIssuer.Issue(name)));
        }

        public async Task<AuthenticationOutcome> ByUserNamePasswordAsync(AuthenticationRequestDto? model,
            AuthenticationRequestContext context, CancellationToken token = default)
        {
            using var op = Start("ByUserNamePassword", null);

            if (OAuth || Negotiate)
            {
                op.Outcome("not-found");

                return AuthenticationOutcome.NotFound();
            }

            var loginIpRateLimitWindow = ComputeWindow(dynamicEnvironment.AppSettings("LoginIpRateLimitInterval"),
                dynamicEnvironment.AppSettings("LoginIpRateLimitIntervalValue"));

            if (loginSourceIpThrottle.IsExceeded(context.RemoteIp,
                    int.Parse(dynamicEnvironment.AppSettings("LoginIpRateLimitAttempts")), loginIpRateLimitWindow,
                    clock))
            {
                op.Outcome("rate-limited");

                return AuthenticationOutcome.Unauthorized();
            }

            if (model == null)
            {
                op.Outcome("bad-request");

                return AuthenticationOutcome.BadRequest();
            }

            var validator = new AuthenticationRequestDtoValidator(dynamicEnvironment, localiser);
            var results = await validator.ValidateAsync(model, token).ConfigureAwait(false);

            if (!results.IsValid)
            {
                op.Outcome("invalid");

                return AuthenticationOutcome.ValidationFailed(results);
            }

            try
            {
                model.UserAgent = context.UserAgent;
                model.LocalIp = context.LocalIp;
                model.RemoteIp = context.RemoteIp;

                await service.AuthenticateByUserNamePasswordAsync(model,
                        dynamicEnvironment.AppSettings("PasswordHashingKey"),
                        int.Parse(dynamicEnvironment.AppSettings("PasswordAttempts")), MfaEnabled,
                        ComputeWindow(dynamicEnvironment.AppSettings("PasswordLockoutInterval"),
                            dynamicEnvironment.AppSettings("PasswordLockoutIntervalValue")),
                        dynamicEnvironment.AppSettings("EnablePasswordLockoutReset")
                            .Equals("True", StringComparison.OrdinalIgnoreCase), token)
                    .ConfigureAwait(false);
            }
            catch (PasswordExpiredException)
            {
                op.Outcome("forbidden");

                return AuthenticationOutcome.Forbidden();
            }
            catch (PasswordNewMustChangeException)
            {
                op.Outcome("forbidden");

                return AuthenticationOutcome.Forbidden();
            }
            catch (PasswordStrengthException ex)
            {
                op.Outcome("password-strength");

                return AuthenticationOutcome.PasswordStrength(ex.Errors);
            }
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                loginSourceIpThrottle.RecordFailedAttempt(context.RemoteIp, loginIpRateLimitWindow, clock);
                op.Outcome("unauthorized");

                return AuthenticationOutcome.Unauthorized();
            }

            var authenticatedUserName = context.Identity.Name ?? model.UserName;

            if (string.IsNullOrEmpty(authenticatedUserName))
            {
                op.Outcome("unauthorized");

                return AuthenticationOutcome.Unauthorized();
            }

            if (!MfaEnabled)
            {
                return Succeeded(op, AuthenticationOutcome.Ok(cookieIssuer.Issue(authenticatedUserName)));
            }

            if (string.IsNullOrEmpty(model.Mfa))
            {
                op.Outcome("mfa-required");

                return AuthenticationOutcome.Accepted();
            }

            if (!await VerifyMfaAsync(authenticatedUserName, model.UserName ?? authenticatedUserName, model.Mfa,
                    token).ConfigureAwait(false))
            {
                await service.RegisterMfaFailureAsync(model.UserName ?? authenticatedUserName, model.LocalIp,
                        model.UserAgent, 1,
                        int.Parse(dynamicEnvironment.AppSettings("PasswordAttempts")), model.RemoteIp, token)
                    .ConfigureAwait(false);

                op.Outcome("unauthorized");

                return AuthenticationOutcome.Unauthorized();
            }

            await service.CompleteMfaSuccessAsync(model.UserName ?? authenticatedUserName, model.LocalIp,
                model.UserAgent, 1, true,
                model.RemoteIp, token).ConfigureAwait(false);

            return Succeeded(op, AuthenticationOutcome.Ok(cookieIssuer.Issue(authenticatedUserName)));
        }

        public async Task<AuthenticationOutcome> BeginTotpEnrolmentAsync(AuthenticationRequestDto? model,
            AuthenticationRequestContext context, CancellationToken token = default)
        {
            using var op = Start("TotpEnrolment", null);

            if (OAuth || Negotiate || !MfaEnabled || !TotpProvider)
            {
                op.Outcome("not-found");

                return AuthenticationOutcome.NotFound();
            }

            var window = ComputeWindow(dynamicEnvironment.AppSettings("LoginIpRateLimitInterval"),
                dynamicEnvironment.AppSettings("LoginIpRateLimitIntervalValue"));

            if (SourceRateLimited(context, window))
            {
                op.Outcome("rate-limited");

                return AuthenticationOutcome.Unauthorized();
            }

            if (model == null || string.IsNullOrWhiteSpace(model.UserName) || string.IsNullOrEmpty(model.Password))
            {
                op.Outcome("bad-request");

                return AuthenticationOutcome.BadRequest();
            }

            var refused = await AuthenticatePasswordForTotpAsync(model, context, window, op, token)
                .ConfigureAwait(false);

            if (refused != null)
            {
                return refused;
            }

            var userName = model.UserName;

            var state = await new GetUserRegistryTotpStateByNameQuery(dbContext).ExecuteAsync(userName, token)
                .ConfigureAwait(false);

            if (state?.EnrolledDate != null)
            {
                op.Outcome("already-enrolled");

                return AuthenticationOutcome.BadRequestMessage(localiser[AuthenticationResources.TotpAlreadySetUp]
                    .Value);
            }

            var codeHash = TotpEnrolmentCode.Hash(model.EnrolmentCode);

            if (codeHash == null)
            {
                loginSourceIpThrottle.RecordFailedAttempt(context.RemoteIp, window, clock);
                op.Outcome("enrolment-code-required");

                return AuthenticationOutcome.Forbidden();
            }

            var secret = TotpAuthenticator.GenerateSecret();

            var stored = await new UpdateUserRegistryTotpPendingSecretByNameQuery(dbContext)
                .ExecuteAsync(userName,
                    TotpSecretProtector.Protect(secret, dynamicEnvironment.AppSettings("MfaSecretEncryptionKey")),
                    codeHash, EnrolmentCodeNotBefore(), token).ConfigureAwait(false);

            if (stored != 0)
            {
                return Succeeded(op, AuthenticationOutcome.TotpEnrolment(new TotpEnrolmentDto
                {
                    ProvisioningUri = TotpAuthenticator.ProvisioningUri(dynamicEnvironment.AppSettings("MfaTotpIssuer"),
                        userName, secret),
                    Secret = TotpAuthenticator.ToBase32(secret)
                }));
            }

            loginSourceIpThrottle.RecordFailedAttempt(context.RemoteIp, window, clock);
            var reason = EnrolmentCodeReason(state);

            if (reason == ValidEnrolmentCode)
            {
                reason = "enrolment-code-mismatch";
            }

            op.Outcome(reason);

            if (log.IsWarnEnabled)
            {
                log.Warn($"TotpEnrolment: refused for '{Safe(userName)}', {reason}.");
            }

            return AuthenticationOutcome.Forbidden();
        }

        public async Task<AuthenticationOutcome> ConfirmTotpEnrolmentAsync(TotpEnrolmentConfirmRequestDto? model,
            AuthenticationRequestContext context, CancellationToken token = default)
        {
            using var op = Start("TotpEnrolmentConfirm", null);

            if (OAuth || Negotiate || !MfaEnabled || !TotpProvider)
            {
                op.Outcome("not-found");

                return AuthenticationOutcome.NotFound();
            }

            var window = ComputeWindow(dynamicEnvironment.AppSettings("LoginIpRateLimitInterval"),
                dynamicEnvironment.AppSettings("LoginIpRateLimitIntervalValue"));

            if (SourceRateLimited(context, window))
            {
                op.Outcome("rate-limited");

                return AuthenticationOutcome.Unauthorized();
            }

            if (model == null)
            {
                op.Outcome("bad-request");

                return AuthenticationOutcome.BadRequest();
            }

            var results = await new TotpEnrolmentConfirmRequestDtoValidator(localiser).ValidateAsync(model, token)
                .ConfigureAwait(false);

            if (!results.IsValid)
            {
                op.Outcome("invalid");

                return AuthenticationOutcome.ValidationFailed(results);
            }

            var request = new AuthenticationRequestDto
            {
                UserName = model.UserName, Password = model.Password, Mfa = model.Mfa
            };

            var refused = await AuthenticatePasswordForTotpAsync(request, context, window, op, token)
                .ConfigureAwait(false);

            if (refused != null)
            {
                return refused;
            }

            var userName = request.UserName!;
            var state = await new GetUserRegistryTotpStateByNameQuery(dbContext).ExecuteAsync(userName, token)
                .ConfigureAwait(false);

            if (state?.EnrolledDate != null)
            {
                op.Outcome("already-enrolled");

                return AuthenticationOutcome.BadRequestMessage(localiser[AuthenticationResources.TotpAlreadySetUp]
                    .Value);
            }

            var reason = await ConfirmPendingSecretAsync(state, userName, request.Mfa, token).ConfigureAwait(false);

            if (reason != null)
            {
                loginSourceIpThrottle.RecordFailedAttempt(context.RemoteIp, window, clock);
                await service.RegisterMfaFailureAsync(userName, context.LocalIp, context.UserAgent, 1,
                        int.Parse(dynamicEnvironment.AppSettings("PasswordAttempts")), context.RemoteIp, token)
                    .ConfigureAwait(false);
                op.Outcome(reason);

                if (log.IsWarnEnabled)
                {
                    log.Warn($"TotpEnrolmentConfirm: refused for '{Safe(userName)}', {reason}.");
                }

                return AuthenticationOutcome.Unauthorized();
            }

            await service.CompleteMfaSuccessAsync(userName, context.LocalIp, context.UserAgent, 1, true,
                context.RemoteIp, token).ConfigureAwait(false);

            return Succeeded(op, AuthenticationOutcome.Ok(cookieIssuer.Issue(userName)));
        }

        private async Task<string?> ConfirmPendingSecretAsync(GetUserRegistryTotpStateByNameQueryDto? state,
            string userName, string? code, CancellationToken token)
        {
            if (state?.ProtectedSecret == null)
            {
                return "no-pending-secret";
            }

            var reason = EnrolmentCodeReason(state);

            if (reason != ValidEnrolmentCode)
            {
                return reason;
            }

            var secret = TotpSecretProtector.Unprotect(state.ProtectedSecret,
                dynamicEnvironment.AppSettings("MfaSecretEncryptionKey"));

            if (!TotpAuthenticator.Verify(secret, code, 0, out var step))
            {
                return "wrong-code";
            }

            var confirmed = await new ConfirmUserRegistryTotpEnrolmentByNameQuery(dbContext)
                .ExecuteAsync(userName, step, clock.GetUtcNow().UtcDateTime, EnrolmentCodeNotBefore(), token)
                .ConfigureAwait(false);

            return confirmed == 1 ? null : "not-confirmed";
        }

        private bool SourceRateLimited(AuthenticationRequestContext context, TimeSpan window)
        {
            return loginSourceIpThrottle.IsExceeded(context.RemoteIp,
                int.Parse(dynamicEnvironment.AppSettings("LoginIpRateLimitAttempts")), window, clock);
        }

        private DateTime EnrolmentCodeNotBefore()
        {
            var parsed = int.TryParse(dynamicEnvironment.AppSettings("MfaTotpEnrolmentCodeLifetimeHours"),
                out var hours) && hours > 0
                ? hours
                : DefaultEnrolmentCodeLifetimeHours;

            return clock.GetUtcNow().UtcDateTime.AddHours(-parsed);
        }

        private string EnrolmentCodeReason(GetUserRegistryTotpStateByNameQueryDto? state)
        {
            if (state is not { HasEnrolmentCode: true })
            {
                return "no-enrolment-code";
            }

            return state.EnrolmentCodeIssuedDate == null || state.EnrolmentCodeIssuedDate < EnrolmentCodeNotBefore()
                ? "enrolment-code-expired"
                : ValidEnrolmentCode;
        }

        private async Task<AuthenticationOutcome?> AuthenticatePasswordForTotpAsync(AuthenticationRequestDto model,
            AuthenticationRequestContext context, TimeSpan window, OperationScope op, CancellationToken token)
        {
            try
            {
                model.UserAgent = context.UserAgent;
                model.LocalIp = context.LocalIp;
                model.RemoteIp = context.RemoteIp;

                await service.AuthenticateByUserNamePasswordAsync(model,
                        dynamicEnvironment.AppSettings("PasswordHashingKey"),
                        int.Parse(dynamicEnvironment.AppSettings("PasswordAttempts")), true,
                        ComputeWindow(dynamicEnvironment.AppSettings("PasswordLockoutInterval"),
                            dynamicEnvironment.AppSettings("PasswordLockoutIntervalValue")),
                        dynamicEnvironment.AppSettings("EnablePasswordLockoutReset")
                            .Equals("True", StringComparison.OrdinalIgnoreCase), token)
                    .ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is PasswordExpiredException or PasswordNewMustChangeException)
            {
                op.Outcome("forbidden");

                return AuthenticationOutcome.Forbidden();
            }
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                loginSourceIpThrottle.RecordFailedAttempt(context.RemoteIp, window, clock);
                op.Outcome("unauthorized");

                return AuthenticationOutcome.Unauthorized();
            }

            return null;
        }

        public async Task<AuthenticationOutcome> ChangePasswordAsync(ChangePasswordRequestDto? model,
            AuthenticationRequestContext context, CancellationToken token = default)
        {
            var identity = context.Identity;
            using var op = Start("ChangePassword", identity);

            if (OAuth || Negotiate)
            {
                op.Outcome("forbidden");

                return AuthenticationOutcome.Forbidden();
            }

            if (model == null)
            {
                op.Outcome("bad-request");

                return AuthenticationOutcome.BadRequest();
            }

            if (identity.Name == null)
            {
                op.Outcome("bad-request");

                return AuthenticationOutcome.BadRequestMessage(
                    localiser[AuthenticationResources.AuthorisedUserNameNull].Value);
            }

            try
            {
                await service.ChangePasswordAsync(identity.Name, model,
                        dynamicEnvironment.AppSettings("PasswordHashingKey"),
                        int.Parse(dynamicEnvironment.AppSettings("PasswordAttempts")),
                        ComputeWindow(dynamicEnvironment.AppSettings("PasswordLockoutInterval"),
                            dynamicEnvironment.AppSettings("PasswordLockoutIntervalValue")),
                        dynamicEnvironment.AppSettings("EnablePasswordLockoutReset")
                            .Equals("True", StringComparison.OrdinalIgnoreCase),
                        context.RemoteIp, context.LocalIp, context.UserAgent, token)
                    .ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is BadCredentialsException or PasswordLockedException)
            {
                op.Outcome("unauthorized");

                return AuthenticationOutcome.Unauthorized();
            }
            catch (PasswordEmptyException)
            {
                op.Outcome("bad-request");

                return AuthenticationOutcome.BadRequest();
            }
            catch (PasswordStrengthException ex)
            {
                op.Outcome("password-strength");

                return AuthenticationOutcome.PasswordStrength(ex.Errors);
            }

            return Succeeded(op, new AuthenticationOutcome(AuthenticationOutcomeKind.Ok));
        }

        private async Task<bool> VerifyMfaAsync(string subject, string counted, string code,
            CancellationToken token)
        {
            try
            {
                return await mfaVerifier.VerifyAsync(subject, code, token).ConfigureAwait(false);
            }
            catch (Exception)
            {
                await service.ReleaseAttemptAsync(counted, CancellationToken.None).ConfigureAwait(false);
                throw;
            }
        }

        private static AuthenticationOutcome Succeeded(OperationScope op, AuthenticationOutcome outcome)
        {
            op.Outcome("ok");

            return outcome;
        }

        private OperationScope Start(string operation, NegotiateIdentity? identity)
        {
            var actor = identity is { IsAuthenticated: true, Name: not null } ? Safe(identity.Name) : null;
            var op = OperationScope.Start(Area, operation, actor, null, auditLog, log, new NullServiceChangeBus());
            op.Outcome("error");

            return op;
        }

        private static string Safe(string? value)
        {
            if (value == null)
            {
                return "(null)";
            }

            return string.Create(value.Length, value, static (span, v) =>
            {
                for (var i = 0; i < v.Length; i++)
                {
                    span[i] = char.IsControl(v[i]) ? '?' : v[i];
                }
            });
        }

        private static TimeSpan ComputeWindow(string interval, string intervalValue)
        {
            var parsedValue =
                double.TryParse(intervalValue, NumberStyles.Float | NumberStyles.AllowThousands,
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
    }
}