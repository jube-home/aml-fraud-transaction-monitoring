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
using System.Collections.Generic;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.App.Code;
using Jube.Dto.Authentication;
using Jube.Service.Authentication.Models;
using OtpNet;
using Jube.Data.Repository;
using Jube.Mfa.Totp;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Xunit;
using Jube.Data.Repository.Models;
using Jube.Data.Query.GetUserRegistryTotpStateByNameQuery;
using Jube.Data.Query.ConfirmUserRegistryTotpEnrolmentByNameQuery;
using Jube.Data.Query.UpdateUserRegistryTotpPendingSecretByNameQuery;

namespace Jube.Test.Service.Authentication;

[Trait("Category", "Service")]
[Collection("Database")]
public sealed class TotpMfaVerifierTests(DatabaseFixture fx) : AuthenticationTestBase(fx)
{
    private const string EncryptionKey = "a long random test key for the verifier";

    private static readonly (string Key, string Value)[] TotpOn =
    [
        MfaOn, ("MultifactorAuthenticationProvider", "Totp"), ("MfaSecretEncryptionKey", EncryptionKey),
        ("MfaTotpIssuer", "JubeTest"), ("PasswordAttempts", "10")
    ];

    private static TotpMfaVerifier Verifier(string key = EncryptionKey, TestLog? log = null)
    {
        var connection = Environment.GetEnvironmentVariable("JubeTestConnectionString")
                         ?? "Host=localhost;Port=5432;Database=postgres;Username=postgres;Password=x;";

        return new TotpMfaVerifier(TestDynamicEnvironment.Create(new Dictionary<string, string>
        {
            ["ConnectionString"] = connection, ["MfaSecretEncryptionKey"] = key
        }), log ?? TestLog.NoOp);
    }

    private DateTime NotBefore => Clock.GetUtcNow().UtcDateTime.AddHours(-72);

    private async Task<byte[]> PendingAsync(TestUser user)
    {
        var secret = TotpAuthenticator.GenerateSecret();
        await using var db = Fx.GetDbContext();
        var code = await IssueEnrolmentCodeAsync(user);
        await new UpdateUserRegistryTotpPendingSecretByNameQuery(db).ExecuteAsync(user.Name,
            TotpSecretProtector.Protect(secret, EncryptionKey), TotpEnrolmentCode.Hash(code)!, NotBefore);

        return secret;
    }

    private async Task<byte[]> EnrolledAsync(TestUser user)
    {
        var secret = await PendingAsync(user);
        await using var db = Fx.GetDbContext();
        await new ConfirmUserRegistryTotpEnrolmentByNameQuery(db).ExecuteAsync(user.Name, 1, Clock.GetUtcNow().UtcDateTime,
            NotBefore);

        return secret;
    }

    private static string Current(byte[] secret) => new OtpNet.Totp(secret).ComputeTotp(DateTime.UtcNow);

    private async Task<GetUserRegistryTotpStateByNameQueryDto> StateAsync(TestUser user)
    {
        await using var db = Fx.GetDbContext();

        return (await new GetUserRegistryTotpStateByNameQuery(db).ExecuteAsync(user.Name)).Required();
    }

    [Fact]
    public async Task AUserWithNoAuthenticatorCannotPassAsync()
    {
        var user = await AddUserAsync("TvNone");

        (await Verifier().VerifyAsync(user.Name, "123456")).Should().BeFalse();
    }

    [Fact]
    public async Task AValidCodeIsAcceptedOnceForAConfirmedAuthenticatorAndNeverTwiceAsync()
    {
        var user = await AddUserAsync("TvFirst");
        var secret = await EnrolledAsync(user);
        var code = Current(secret);

        (await Verifier().VerifyAsync(user.Name, code)).Should().BeTrue();

        (await StateAsync(user)).LastAcceptedStep.Should().BeGreaterThan(1);

        (await Verifier().VerifyAsync(user.Name, code)).Should().BeFalse("a code is single use");
    }

    [Fact]
    public async Task AnUnconfirmedSecretIsRefusedEvenForTheRightCodeAndStaysUnconfirmedAsync()
    {
        var user = await AddUserAsync("TvPending");
        var secret = await PendingAsync(user);

        (await Verifier().VerifyAsync(user.Name, Current(secret))).Should().BeFalse();

        var state = await StateAsync(user);
        state.EnrolledDate.Should().BeNull();
        state.LastAcceptedStep.Should().BeNull();
    }

    [Fact]
    public async Task APendingSecretIsRefusedWithTheReasonLoggedOnTheServerAsync()
    {
        var user = await AddUserAsync("TvPendingLog");
        var secret = await PendingAsync(user);
        var log = new TestLog();

        (await Verifier(log: log).VerifyAsync(user.Name, Current(secret))).Should().BeFalse();

        log.Entries.Should().ContainSingle(e => e.Level == "WARN" && e.Message.Contains(user.Name)
                                                 && e.Message.Contains("never confirmed"));
    }

    [Fact]
    public async Task AUserWithNoSecretIsRefusedWithTheReasonLoggedOnTheServerAsync()
    {
        var user = await AddUserAsync("TvNoneLog");
        var log = new TestLog();

        (await Verifier(log: log).VerifyAsync(user.Name, "123456")).Should().BeFalse();

        log.Entries.Should().ContainSingle(e => e.Level == "WARN" && e.Message.Contains(user.Name)
                                                 && e.Message.Contains("no authenticator"));
    }

    [Fact]
    public async Task OrdinaryLoginWithTheCorrectCodeOfAPendingSecretIsRefusedAndDoesNotEnrolAsync()
    {
        var user = await AddUserAsync("TvLoginPending");
        var secret = await PendingAsync(user);
        await using var db = Fx.GetDbContext();

        var outcome = await ServiceWithVerifier(db, Verifier(), TotpOn).ByUserNamePasswordAsync(
            new AuthenticationRequestDto { UserName = user.Name, Password = user.Password, Mfa = Current(secret) },
            Context());

        AssertPlainOutcome(outcome, AuthenticationOutcomeKind.Unauthorized);
        Cookies.Issued.Should().BeEmpty();
        var state = await StateAsync(user);
        state.EnrolledDate.Should().BeNull();
        state.LastAcceptedStep.Should().BeNull();
    }

    [Fact]
    public async Task TheCodeThatConfirmedTheAuthenticatorCannotBeReplayedAtLoginButTheNextOneWorksAsync()
    {
        var user = await AddUserAsync("TvReplay");
        await using var db = Fx.GetDbContext();
        var service = ServiceWithVerifier(db, Verifier(), TotpOn);
        var begun = await service.BeginTotpEnrolmentAsync(new AuthenticationRequestDto
        {
            UserName = user.Name, Password = user.Password, EnrolmentCode = await IssueEnrolmentCodeAsync(user)
        }, Context());
        var secret = Base32Encoding.ToBytes(begun.Enrolment.Required().Secret);
        var code = Current(secret);

        var confirmed = await service.ConfirmTotpEnrolmentAsync(
            new TotpEnrolmentConfirmRequestDto { UserName = user.Name, Password = user.Password, Mfa = code },
            Context());

        confirmed.Kind.Should().Be(AuthenticationOutcomeKind.Ok);
        var issued = Cookies.Issued.Count;

        var replay = await service.ByUserNamePasswordAsync(
            new AuthenticationRequestDto { UserName = user.Name, Password = user.Password, Mfa = code }, Context());

        AssertPlainOutcome(replay, AuthenticationOutcomeKind.Unauthorized);
        Cookies.Issued.Should().HaveCount(issued);

        var next = new OtpNet.Totp(secret).ComputeTotp(DateTime.UtcNow.AddSeconds(30));
        var later = await service.ByUserNamePasswordAsync(
            new AuthenticationRequestDto { UserName = user.Name, Password = user.Password, Mfa = next }, Context());

        later.Kind.Should().Be(AuthenticationOutcomeKind.Ok);
    }

    [Fact]
    public async Task AWrongCodeIsRefusedAndDoesNotCompleteSetUpAsync()
    {
        var user = await AddUserAsync("TvWrong");
        var secret = await PendingAsync(user);
        var wrong = Current(secret) == "000000" ? "111111" : "000000";

        (await Verifier().VerifyAsync(user.Name, wrong)).Should().BeFalse();

        (await StateAsync(user)).EnrolledDate.Should().BeNull();
    }

    [Fact]
    public async Task ACodeForAnotherUsersSecretIsRefusedAsync()
    {
        var alice = await AddUserAsync("TvAlice");
        var bob = await AddUserAsync("TvBob");
        await EnrolledAsync(alice);
        var bobsSecret = await EnrolledAsync(bob);

        (await Verifier().VerifyAsync(alice.Name, Current(bobsSecret))).Should().BeFalse();
    }

    [Fact]
    public async Task AWrongEncryptionKeyFailsClosedWithoutThrowingAsync()
    {
        var user = await AddUserAsync("TvKey");
        var secret = await EnrolledAsync(user);

        (await Verifier("not the key").VerifyAsync(user.Name, Current(secret))).Should().BeFalse();
        (await Verifier("").VerifyAsync(user.Name, Current(secret))).Should().BeFalse();
    }
}
