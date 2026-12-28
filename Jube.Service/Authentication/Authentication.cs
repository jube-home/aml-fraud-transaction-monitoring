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

namespace Jube.Service.Authentication
{
    using System.Collections.Concurrent;
    using System.Security.Cryptography;
    using System.Text;
    using System.Text.RegularExpressions;
    using Data.Context;
    using Data.Poco;
    using Data.Query.GetUserTenantEnabledQuery;
    using Data.Repository;
    using Dto.Authentication;
    using Exceptions.Authentication;
    using Interfaces;
    using Jube.Resources;
    using Microsoft.Extensions.Localization;
    using UserState;

    public partial class Authentication(
        DbContext dbContext,
        bool passwordAsymmetricEncryption = false,
        string? passwordAsymmetricEncryptionPrivateKey = null,
        IPasswordHashScheme? passwordHashScheme = null,
        TimeProvider? timeProvider = null,
        IStringLocalizer? localiser = null)
    {
        private readonly IPasswordHashScheme hashScheme = passwordHashScheme ?? new Argon2PasswordHashScheme();
        private readonly TimeProvider clock = timeProvider ?? TimeProvider.System;
        private const int MinLength = 12;
        private const int MaxLength = 128;
        private const int Sha256HexLength = 64;

        private static readonly (Func<string, bool> Test, string Key, object[] Arguments, string Fallback)[] rules =
        [
            (p => p.Length >= MinLength, AuthenticationResources.PasswordMinLength, [MinLength],
                $"At least {MinLength} characters"),
            (p => p.Length <= MaxLength, AuthenticationResources.PasswordMaxLength, [MaxLength],
                $"No more than {MaxLength} characters"),
            (p => p.Any(char.IsUpper), AuthenticationResources.PasswordUppercase, [],
                "At least one uppercase letter"),
            (p => p.Any(char.IsLower), AuthenticationResources.PasswordLowercase, [],
                "At least one lowercase letter"),
            (p => p.Any(char.IsDigit), AuthenticationResources.PasswordDigit, [], "At least one number"),
            (p => p.Any(c => !char.IsLetterOrDigit(c)), AuthenticationResources.PasswordSpecial, [],
                "At least one special character"),
            (p => !RepeatedCharacters().IsMatch(p), AuthenticationResources.PasswordRepeated, [],
                "No character repeated more than twice consecutively"),
            (p => !CommonPasswordPattern().IsMatch(p),
                AuthenticationResources.PasswordCommonPattern, [], "Cannot start with common patterns")
        ];

        public async Task<bool> IsWirePasswordHashAsync(string userName, CancellationToken token = default)
        {
            var userRegistryRepository = new UserRegistryRepository(dbContext);
            var userRegistry = await userRegistryRepository.GetByUserNameAsync(userName, token);

            if (userRegistry == null)
            {
                return true;
            }

            return userRegistry.WirePasswordHash == 1;
        }

        public async Task AuthenticateByNegotiateAsync(string userName, string? localIp,
            string? userAgent, bool mfa, string? remoteIp = null,
            TimeSpan? lockoutWindow = null, bool enablePasswordLockoutReset = true, CancellationToken token = default)
        {
            const int authenticationMethod = 2;

            var userLogin = new UserLogin
            {
                RemoteIp = remoteIp,
                LocalIp = localIp,
                UserAgent = userAgent,
                AuthenticationTypeId = authenticationMethod
            };

            var userRegistryRepository = new UserRegistryRepository(dbContext);
            var userRegistry = await userRegistryRepository.GetByUserNameAsync(userName, token);

            if (userRegistry == null)
            {
                await LogLoginFailedAsync(userLogin, userName, 1, authenticationMethod, token);
                throw new NoUserException();
            }

            if (userRegistry.Active != 1
                || !await new GetUserTenantEnabledQuery(dbContext).ExecuteAsync(userRegistry.RoleRegistryGuid, token))
            {
                await LogLoginFailedAsync(userLogin, userRegistry.Name, 2, authenticationMethod, token);
                throw new NotActiveException();
            }

            await AutoUnlockIfExpiredAsync(userRegistryRepository, userRegistry, enablePasswordLockoutReset,
                lockoutWindow, token);

            if (userRegistry.PasswordLocked == 1)
            {
                await LogLoginFailedAsync(userLogin, userRegistry.Name, 3, authenticationMethod, token);
                throw new PasswordLockedException();
            }

            await LogLoginSuccessAsync(userLogin, userRegistry.Name, authenticationMethod, token);
        }

        private static async Task LockIfAttemptsReachedAsync(UserRegistryRepository userRegistryRepository,
            UserRegistry userRegistry, int lockPasswordAfter, CancellationToken token)
        {
            if (await userRegistryRepository.LockIfAttemptsReachedAsync(userRegistry.Id, lockPasswordAfter, token))
            {
                UserStateChangeSignalRegistry.Current.Changed(userRegistry.Name);
            }
        }

        private static async Task AutoUnlockIfExpiredAsync(UserRegistryRepository userRegistryRepository,
            UserRegistry userRegistry, bool enablePasswordLockoutReset, TimeSpan? lockoutWindow,
            CancellationToken token)
        {
            var window = lockoutWindow ?? TimeSpan.FromMinutes(30);

            if (!enablePasswordLockoutReset || userRegistry.PasswordLocked != 1 || window <= TimeSpan.Zero)
            {
                return;
            }

            if (await userRegistryRepository.AutoUnlockIfExpiredAsync(userRegistry.Id, window, token))
            {
                UserStateChangeSignalRegistry.Current.Changed(userRegistry.Name);
                userRegistry.PasswordLocked = 0;
                userRegistry.FailedPasswordCount = 0;
            }
        }

        public const string DummyPassword = "not-a-real-password-dummy-work-only";
        private const int MfaFailureType = 11;
        private static readonly ConcurrentDictionary<(Type, string), string> dummyHashes = new();

        public async Task AuthenticateByUserNamePasswordAsync(AuthenticationRequestDto authenticationRequestDto,
            string? passwordHashingKey, int lockPasswordAfter = 3,
            bool mfaPending = false, TimeSpan? lockoutWindow = null, bool enablePasswordLockoutReset = true,
            CancellationToken token = default)
        {
            const int authenticationMethod = 1;
            var userRegistryRepository = new UserRegistryRepository(dbContext);

            var userRegistry =
                await userRegistryRepository.GetByUserNameAsync(authenticationRequestDto.UserName, token);

            var userLogin = new UserLogin
            {
                RemoteIp = authenticationRequestDto.RemoteIp,
                LocalIp = authenticationRequestDto.LocalIp,
                UserAgent = authenticationRequestDto.UserAgent
            };

            if (userRegistry == null)
            {
                DoEquivalentHashWork(authenticationRequestDto.Password, passwordHashingKey);
                await LogLoginFailedAsync(userLogin, authenticationRequestDto.UserName ?? "", 1, 1, token);
                throw new NoUserException();
            }

            if (userRegistry.Active != 1
                || !await new GetUserTenantEnabledQuery(dbContext).ExecuteAsync(userRegistry.RoleRegistryGuid, token))
            {
                DoEquivalentHashWork(authenticationRequestDto.Password, passwordHashingKey);
                await LogLoginFailedAsync(userLogin, userRegistry.Name, 2, authenticationMethod, token);
                throw new NotActiveException();
            }

            await AutoUnlockIfExpiredAsync(userRegistryRepository, userRegistry, enablePasswordLockoutReset,
                lockoutWindow, token);

            if (userRegistry.PasswordLocked == 1)
            {
                DoEquivalentHashWork(authenticationRequestDto.Password, passwordHashingKey);
                await LogLoginFailedAsync(userLogin, userRegistry.Name, 3, authenticationMethod, token);
                throw new PasswordLockedException();
            }

            var password = authenticationRequestDto.Password;

            if (string.IsNullOrEmpty(password))
            {
                DoEquivalentHashWork(password, passwordHashingKey);
                await LogLoginFailedAsync(userLogin, userRegistry.Name, 6, authenticationMethod, token);
                throw new PasswordEmptyException();
            }

            var attempt = await userRegistryRepository.ReserveLoginAttemptAsync(userRegistry.Id, token);

            if (attempt == null || attempt > lockPasswordAfter)
            {
                DoEquivalentHashWork(password, passwordHashingKey);
                await LockIfAttemptsReachedAsync(userRegistryRepository, userRegistry, lockPasswordAfter, token);
                await LogLoginFailedAsync(userLogin, userRegistry.Name, 3, authenticationMethod, token);
                throw new PasswordLockedException();
            }

            bool verified;

            try
            {
                if (passwordAsymmetricEncryption && passwordAsymmetricEncryptionPrivateKey != null)
                {
                    password = DecryptPassword(password, passwordAsymmetricEncryptionPrivateKey);
                }

                verified = hashScheme.Verify(userRegistry.Password, password, passwordHashingKey);
            }
            catch (Exception) when (passwordAsymmetricEncryption)
            {
                await LockIfAttemptsReachedAsync(userRegistryRepository, userRegistry, lockPasswordAfter, token);
                await LogLoginFailedAsync(userLogin, userRegistry.Name, 5, authenticationMethod, token);
                throw new BadCredentialsException();
            }

            if (!verified)
            {
                await LockIfAttemptsReachedAsync(userRegistryRepository, userRegistry, lockPasswordAfter, token);

                if (string.IsNullOrEmpty(authenticationRequestDto.NewPassword)
                    && (!userRegistry.PasswordExpiryDate.HasValue || !userRegistry.PasswordCreatedDate.HasValue))
                {
                    await LogLoginFailedAsync(userLogin, userRegistry.Name, 4, authenticationMethod, token);
                    throw new PasswordNewMustChangeException();
                }

                await LogLoginFailedAsync(userLogin, userRegistry.Name, 5, authenticationMethod, token);

                throw new BadCredentialsException();
            }

            try
            {
                if (!string.IsNullOrEmpty(authenticationRequestDto.NewPassword))
                {
                    var newPassword = authenticationRequestDto.NewPassword;

                    if (passwordAsymmetricEncryption && passwordAsymmetricEncryptionPrivateKey != null)
                    {
                        newPassword = DecryptPassword(newPassword, passwordAsymmetricEncryptionPrivateKey);
                    }

                    EnsureNewPasswordStrength(newPassword, userRegistry.WirePasswordHash == 1);

                    var hashedPassword = hashScheme.Hash(newPassword, passwordHashingKey);

                    await userRegistryRepository.SetPasswordAsync(userRegistry.Id, hashedPassword,
                        clock.GetUtcNow().UtcDateTime.AddDays(90), userRegistry.WirePasswordHash == 1, token);
                    UserStateChangeSignalRegistry.Current.Changed(userRegistry.Name);
                }
                else
                {
                    if (!userRegistry.PasswordExpiryDate.HasValue ||
                        !(clock.GetUtcNow().UtcDateTime <= userRegistry.PasswordExpiryDate.Value))
                    {
                        throw new PasswordExpiredException();
                    }
                }
            }
            catch (Exception)
            {
                await userRegistryRepository.ResetFailedPasswordCountAsync(userRegistry.Id, CancellationToken.None);
                throw;
            }

            if (mfaPending)
            {
                return;
            }

            await LogLoginSuccessAsync(userLogin, userRegistry.Name, authenticationMethod, token);
            await userRegistryRepository.ResetFailedPasswordCountAsync(userRegistry.Id, token);
        }

        public async Task<bool> ReserveMfaAttemptAsync(string userName, int lockPasswordAfter,
            CancellationToken token = default)
        {
            var userRegistryRepository = new UserRegistryRepository(dbContext);
            var userRegistry = await userRegistryRepository.GetByUserNameAsync(userName, token);

            if (userRegistry == null)
            {
                return false;
            }

            var attempt = await userRegistryRepository.ReserveLoginAttemptAsync(userRegistry.Id, token);

            if (attempt <= lockPasswordAfter)
            {
                return true;
            }

            await LockIfAttemptsReachedAsync(userRegistryRepository, userRegistry, lockPasswordAfter, token);

            return false;
        }

        public async Task ReleaseAttemptAsync(string userName, CancellationToken token = default)
        {
            var userRegistryRepository = new UserRegistryRepository(dbContext);
            var userRegistry = await userRegistryRepository.GetByUserNameAsync(userName, CancellationToken.None);

            if (userRegistry != null)
            {
                await userRegistryRepository.ReleaseLoginAttemptAsync(userRegistry.Id, CancellationToken.None);
            }
        }

        public async Task RegisterMfaFailureAsync(string userName, string? localIp, string? userAgent,
            int authenticationMethod, int lockPasswordAfter = 3,
            string? remoteIp = null, CancellationToken token = default)
        {
            var userRegistryRepository = new UserRegistryRepository(dbContext);
            var userRegistry = await userRegistryRepository.GetByUserNameAsync(userName, token);
            var userLogin = new UserLogin { RemoteIp = remoteIp, LocalIp = localIp, UserAgent = userAgent };

            if (userRegistry == null)
            {
                await LogLoginFailedAsync(userLogin, userName, 1, authenticationMethod, token);

                return;
            }

            await LockIfAttemptsReachedAsync(userRegistryRepository, userRegistry, lockPasswordAfter, token);
            await LogLoginFailedAsync(userLogin, userRegistry.Name, MfaFailureType, authenticationMethod, token);
        }

        public async Task CompleteMfaSuccessAsync(string userName, string? localIp, string? userAgent,
            int authenticationMethod, bool writeSuccessRecord,
            string? remoteIp = null, CancellationToken token = default)
        {
            var userRegistryRepository = new UserRegistryRepository(dbContext);
            var userRegistry = await userRegistryRepository.GetByUserNameAsync(userName, token);

            if (userRegistry == null)
            {
                return;
            }

            if (writeSuccessRecord)
            {
                await LogLoginSuccessAsync(
                    new UserLogin { RemoteIp = remoteIp, LocalIp = localIp, UserAgent = userAgent },
                    userRegistry.Name, authenticationMethod, token);
            }

            await userRegistryRepository.ResetFailedPasswordCountAsync(userRegistry.Id, token);
        }

        private void DoEquivalentHashWork(string? password, string? passwordHashingKey)
        {
            try
            {
                var candidate = password ?? string.Empty;

                if (passwordAsymmetricEncryption && passwordAsymmetricEncryptionPrivateKey != null
                                                 && candidate.Length > 0)
                {
                    candidate = DecryptPassword(candidate, passwordAsymmetricEncryptionPrivateKey);
                }

                var dummyHash = dummyHashes.GetOrAdd((hashScheme.GetType(), passwordHashingKey ?? string.Empty),
                    _ => hashScheme.Hash(DummyPassword, passwordHashingKey));

                _ = hashScheme.Verify(dummyHash, candidate, passwordHashingKey);
            }
            // ReSharper disable once EmptyGeneralCatchClause
            // codeql[cs/empty-catch-block]
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
            }
        }

        public async Task ChangePasswordAsync(string? userName, ChangePasswordRequestDto changePasswordRequestDto,
            string? passwordHashingKey, int lockPasswordAfter = 3,
            TimeSpan? lockoutWindow = null, bool enablePasswordLockoutReset = true, string? remoteIp = null,
            string? localIp = null, string? userAgent = null, CancellationToken token = default)
        {
            const int authenticationMethod = 1;
            var userLogin = new UserLogin { RemoteIp = remoteIp, LocalIp = localIp, UserAgent = userAgent };
            var userRegistryRepository = new UserRegistryRepository(dbContext);
            var userRegistry = await userRegistryRepository.GetByUserNameAsync(userName, token);

            var password = changePasswordRequestDto.Password;

            if (userRegistry == null)
            {
                if (string.IsNullOrEmpty(password))
                {
                    throw new PasswordEmptyException();
                }

                DoEquivalentHashWork(password, passwordHashingKey);
                await LogLoginFailedAsync(userLogin, userName ?? "", 1, authenticationMethod, token);
                throw new BadCredentialsException();
            }

            await AutoUnlockIfExpiredAsync(userRegistryRepository, userRegistry, enablePasswordLockoutReset,
                lockoutWindow, token);

            if (userRegistry.PasswordLocked == 1)
            {
                DoEquivalentHashWork(password, passwordHashingKey);
                await LogLoginFailedAsync(userLogin, userRegistry.Name, 3, authenticationMethod, token);
                throw new PasswordLockedException();
            }

            if (string.IsNullOrEmpty(password))
            {
                await LogLoginFailedAsync(userLogin, userRegistry.Name, 6, authenticationMethod, token);
                throw new PasswordEmptyException();
            }

            var attempt = await userRegistryRepository.ReserveLoginAttemptAsync(userRegistry.Id, token);

            if (attempt == null || attempt > lockPasswordAfter)
            {
                DoEquivalentHashWork(password, passwordHashingKey);
                await LockIfAttemptsReachedAsync(userRegistryRepository, userRegistry, lockPasswordAfter, token);
                await LogLoginFailedAsync(userLogin, userRegistry.Name, 3, authenticationMethod, token);
                throw new PasswordLockedException();
            }

            bool verified;

            try
            {
                if (passwordAsymmetricEncryption && passwordAsymmetricEncryptionPrivateKey != null)
                {
                    password = DecryptPassword(password, passwordAsymmetricEncryptionPrivateKey);
                }

                verified = hashScheme.Verify(userRegistry.Password, password, passwordHashingKey);
            }
            catch (Exception) when (passwordAsymmetricEncryption)
            {
                verified = false;
            }

            if (!verified)
            {
                await LockIfAttemptsReachedAsync(userRegistryRepository, userRegistry, lockPasswordAfter, token);
                await LogLoginFailedAsync(userLogin, userRegistry.Name, 5, authenticationMethod, token);
                throw new BadCredentialsException();
            }

            await userRegistryRepository.ResetFailedPasswordCountAsync(userRegistry.Id, token);

            var newPassword = changePasswordRequestDto.NewPassword;

            if (string.IsNullOrEmpty(newPassword))
            {
                var errors = new List<string>
                {
                    Localise(AuthenticationResources.MissingNewPassword, [], "Missing New Password.")
                };

                throw new PasswordStrengthException(errors);
            }

            if (passwordAsymmetricEncryption && passwordAsymmetricEncryptionPrivateKey != null)
            {
                newPassword = DecryptPassword(newPassword, passwordAsymmetricEncryptionPrivateKey);
            }

            EnsureNewPasswordStrength(newPassword, userRegistry.WirePasswordHash == 1);

            var hashedPassword = hashScheme.Hash(newPassword, passwordHashingKey);

            await userRegistryRepository.SetPasswordAsync(userRegistry.Id, hashedPassword,
                clock.GetUtcNow().UtcDateTime.AddDays(90),
                userRegistry.WirePasswordHash == 1, token);
            UserStateChangeSignalRegistry.Current.Changed(userRegistry.Name);

            await LogLoginSuccessAsync(userLogin, userRegistry.Name, authenticationMethod, token);
        }

        private Task<UserLogin> LogLoginFailedAsync(UserLogin userLogin, string createdUser, int failureTypeId,
            int authenticationMethod, CancellationToken token = default)
        {
            var userLoginRepository = new UserLoginRepository(dbContext, createdUser);
            userLogin.Failed = 1;
            userLogin.FailureTypeId = failureTypeId;
            userLogin.AuthenticationTypeId = authenticationMethod;

            return userLoginRepository.InsertAsync(userLogin, token);
        }

        private Task<UserLogin> LogLoginSuccessAsync(UserLogin userLogin, string createdUser, int authenticationMethod,
            CancellationToken token = default)
        {
            var userLoginRepository = new UserLoginRepository(dbContext, createdUser);
            userLogin.Failed = 0;
            userLogin.AuthenticationTypeId = authenticationMethod;

            return userLoginRepository.InsertAsync(userLogin, token);
        }

        [GeneratedRegex(@"(.)\1{2,}")]
        private static partial Regex RepeatedCharacters();

        [GeneratedRegex(@"^(password|123456|qwerty)", RegexOptions.IgnoreCase)]
        private static partial Regex CommonPasswordPattern();

        private static string DecryptPassword(string encryptedPassword, string privateKeyBase64)
        {
            var privateKeyPem = Encoding.UTF8.GetString(Convert.FromBase64String(privateKeyBase64));

            using var rsa = RSA.Create();
            rsa.ImportFromPem(privateKeyPem);

            var encryptedBytes = Convert.FromBase64String(encryptedPassword);
            var decryptedBytes = rsa.Decrypt(encryptedBytes, RSAEncryptionPadding.OaepSHA256);

            return Encoding.UTF8.GetString(decryptedBytes);
        }

        private string Localise(string key, object[] arguments, string fallback)
        {
            return localiser == null ? fallback : localiser[key, arguments].Value;
        }

        public void EnsureNewPasswordStrength(string newPassword, bool wirePasswordHashed)
        {
            if (!wirePasswordHashed || !IsSha256Hex(newPassword))
            {
                ValidatePasswordStrength(newPassword);
            }
        }

        private static bool IsSha256Hex(string value)
        {
            return value.Length == Sha256HexLength && value.All(char.IsAsciiHexDigit);
        }

        private void ValidatePasswordStrength(string password)
        {
            var failures = rules
                .Where(rule => !rule.Test(password))
                .Select(rule => Localise(rule.Key, rule.Arguments, rule.Fallback))
                .ToList();

            if (failures.Count > 0)
            {
                throw new PasswordStrengthException(failures);
            }
        }
    }
}