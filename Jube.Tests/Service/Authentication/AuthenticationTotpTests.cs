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
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Repository;
using Jube.Dto.Authentication;
using Jube.Mfa.Totp;
using Jube.Service.Authentication;
using Jube.Service.Authentication.Models;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using LinqToDB.Data;
using OtpNet;
using Xunit;
using Jube.Data.Repository.Models;
using Jube.Data.Query.ConfirmUserRegistryTotpEnrolmentByNameQuery;
using Jube.Data.Query.GetUserRegistryTotpStateByNameQuery;
using Jube.Data.Query.ResetUserRegistryTotpByIdQuery;
using Jube.Data.Query.UpdateUserRegistryTotpAcceptedStepByNameQuery;
using Jube.Data.Query.UpdateUserRegistryTotpPendingSecretByNameQuery;

namespace Jube.Test.Service.Authentication;

[Trait("Category", "Service")]
[Collection("Database")]
public sealed class AuthenticationTotpTests(DatabaseFixture fx) : AuthenticationTestBase(fx)
{
    private const string EncryptionKey = "a long random test key for totp";

    private static readonly (string Key, string Value)[] totpOn =
    [
        MfaOn, ("MultifactorAuthenticationProvider", "Totp"), ("MfaSecretEncryptionKey", EncryptionKey),
        ("MfaTotpIssuer", "JubeTest"), ("PasswordAttempts", "10")
    ];

    private static readonly (string Key, string Value)[] totpThreeAttempts =
        [.. totpOn.Where(s => s.Key != "PasswordAttempts"), ("PasswordAttempts", "3")];

    private async Task<AuthenticationOutcome> EnrolAsync(TestUser user, string? password, string? enrolmentCode,
        params (string Key, string Value)[]? settings)
    {
        await using var db = Fx.GetDbContext();

        return await Service(db, settings is { Length: > 0 } ? settings : totpOn).BeginTotpEnrolmentAsync(
            new AuthenticationRequestDto
            {
                UserName = user.Name, Password = password, EnrolmentCode = enrolmentCode
            }, Context());
    }

    private async Task<AuthenticationOutcome> ConfirmAsync(TestUser user, string? password, string? code,
        params (string Key, string Value)[]? settings)
    {
        await using var db = Fx.GetDbContext();

        return await Service(db, settings is { Length: > 0 } ? settings : totpOn).ConfirmTotpEnrolmentAsync(
            new TotpEnrolmentConfirmRequestDto { UserName = user.Name, Password = password, Mfa = code }, Context());
    }

    private DateTime IssuedNow => Clock.GetUtcNow().UtcDateTime;

    private DateTime NotBefore => IssuedNow.AddHours(-72);

    private async Task<string> PendingCodeAsync(TestUser user)
    {
        await EnrolAsync(user, user.Password, await IssueEnrolmentCodeAsync(user));
        var state = (await StateAsync(user)).Required();

        return new OtpNet.Totp(TotpSecretProtector.Unprotect(state.ProtectedSecret, EncryptionKey))
            .ComputeTotp(DateTime.UtcNow);
    }

    private async Task<(string? Hash, DateTime? Issued)> OutstandingCodeAsync(TestUser user)
    {
        await using var db = Fx.GetDbContext();
        var row = (await db.QueryToListAsync<OutstandingCode>(
            "SELECT \"TotpEnrolmentCodeHash\" AS \"Hash\", \"TotpEnrolmentCodeIssuedDate\" AS \"Issued\" " +
            "FROM \"UserRegistry\" WHERE \"Id\" = @id", CancellationToken.None,
            new DataParameter("id", user.Id))).Single();

        return (row.Hash, row.Issued);
    }

    private async Task<GetUserRegistryTotpStateByNameQueryDto?> StateAsync(TestUser user)
    {
        await using var db = Fx.GetDbContext();

        return await new GetUserRegistryTotpStateByNameQuery(db).ExecuteAsync(user.Name);
    }

    [Fact]
    public async Task ACorrectPasswordReturnsAnOtpauthLinkAndStoresAnEncryptedPendingSecretAsync()
    {
        var user = await AddUserAsync("TotpFirst");

        var outcome = await EnrolAsync(user, user.Password, await IssueEnrolmentCodeAsync(user));

        outcome.Kind.Should().Be(AuthenticationOutcomeKind.Enrolment);
        var enrolment = outcome.Enrolment.Required();
        enrolment.ProvisioningUri.Should().StartWith("otpauth://totp/JubeTest:");
        enrolment.Secret.Should().NotBeNullOrEmpty();
        Cookies.Issued.Should().BeEmpty("enrolment signs nobody in");

        var state = (await StateAsync(user)).Required();
        state.EnrolledDate.Should().BeNull("set up is pending the first valid code");
        state.ProtectedSecret.Should().NotContain(enrolment.Secret);
        TotpAuthenticator.ToBase32(TotpSecretProtector.Unprotect(state.ProtectedSecret, EncryptionKey))
            .Should().Be(enrolment.Secret);
    }

    [Fact]
    public async Task AWrongPasswordRevealsNothingAndStoresNothingAsync()
    {
        var user = await AddUserAsync("TotpWrong");

        var outcome = await EnrolAsync(user, "not the password", await IssueEnrolmentCodeAsync(user));

        AssertPlainOutcome(outcome, AuthenticationOutcomeKind.Unauthorized);
        (await StateAsync(user)).Required().ProtectedSecret.Should().BeNull();
    }

    [Fact]
    public async Task EnrolmentCountsWrongPasswordsTowardsTheAccountLockoutAsync()
    {
        var user = await AddUserAsync("TotpLock");

        for (var i = 0; i < 4; i++)
        {
            await EnrolAsync(user, "wrong", null, totpThreeAttempts);
        }

        (await ReloadAsync(user)).PasswordLocked.Should().Be(1);
        AssertPlainOutcome(
            await EnrolAsync(user, user.Password, await IssueEnrolmentCodeAsync(user), totpThreeAttempts),
            AuthenticationOutcomeKind.Unauthorized);
    }

    [Fact]
    public async Task ANewEnrolmentCodeBeforeTheFirstCodeReplacesThePendingSecretAsync()
    {
        var user = await AddUserAsync("TotpRetry");

        var first = (await EnrolAsync(user, user.Password, await IssueEnrolmentCodeAsync(user))).Enrolment.Required();
        var second = (await EnrolAsync(user, user.Password, await IssueEnrolmentCodeAsync(user))).Enrolment
            .Required();

        second.Secret.Should().NotBe(first.Secret);
    }

    [Fact]
    public async Task AUserWhoHasProvedTheirAuthenticatorCannotEnrolAgainWithoutAResetAsync()
    {
        var user = await AddUserAsync("TotpDone");
        await EnrolAsync(user, user.Password, await IssueEnrolmentCodeAsync(user));
        await using (var db = Fx.GetDbContext())
        {
            await new ConfirmUserRegistryTotpEnrolmentByNameQuery(db).ExecuteAsync(user.Name, 100, IssuedNow,
                NotBefore);
        }

        var outcome = await EnrolAsync(user, user.Password, null);

        outcome.Kind.Should().Be(AuthenticationOutcomeKind.BadRequestMessage);
        (await StateAsync(user)).Required().EnrolledDate.Should().NotBeNull();
    }

    [Theory]
    [InlineData("MultifactorAuthenticationProvider", "Rsa")]
    [InlineData("EnableMultifactorAuthentication", "False")]
    public async Task EnrolmentIsNotFoundUnlessMfaWithTotpIsOnAsync(string key, string value)
    {
        var user = await AddUserAsync("TotpOff");
        var settings = totpOn.Where(s => s.Key != key).Append((key, value)).ToArray();

        var outcome = await EnrolAsync(user, user.Password, await IssueEnrolmentCodeAsync(user), settings);

        AssertPlainOutcome(outcome, AuthenticationOutcomeKind.NotFound);
        (await StateAsync(user)).Required().ProtectedSecret.Should().BeNull();
    }

    [Fact]
    public async Task EnrolmentWithNoEncryptionKeyConfiguredFailsAndStoresNothingAsync()
    {
        var user = await AddUserAsync("TotpNoKey");
        var settings = totpOn.Where(s => s.Key != "MfaSecretEncryptionKey").ToArray();

        var code = await IssueEnrolmentCodeAsync(user);
        var act = () => EnrolAsync(user, user.Password, code, settings);

        await act.Should().ThrowAsync<InvalidOperationException>();
        (await StateAsync(user)).Required().ProtectedSecret.Should().BeNull();
    }

    [Fact]
    public async Task TheRepositoryAcceptsAStepOnceAndMarksTheUserEnrolledAsync()
    {
        var user = await AddUserAsync("TotpRepo");
        await using var db = Fx.GetDbContext();

        (await new UpdateUserRegistryTotpAcceptedStepByNameQuery(db)
            .ExecuteAsync(user.Name, 5)).Should().Be(0, "there is no secret yet");
        var code = await IssueEnrolmentCodeAsync(user);
        await new UpdateUserRegistryTotpPendingSecretByNameQuery(db).ExecuteAsync(user.Name, "protected",
            TotpEnrolmentCode.Hash(code)!, NotBefore);

        (await new UpdateUserRegistryTotpAcceptedStepByNameQuery(db)
            .ExecuteAsync(user.Name, 5)).Should().Be(0, "an unconfirmed secret never counts a step");
        (await new ConfirmUserRegistryTotpEnrolmentByNameQuery(db).ExecuteAsync(user.Name, 5, IssuedNow, NotBefore))
            .Should().Be(1);
        (await new ConfirmUserRegistryTotpEnrolmentByNameQuery(db).ExecuteAsync(user.Name, 7, IssuedNow, NotBefore))
            .Should().Be(0, "a confirmed authenticator is never confirmed again");
        (await new UpdateUserRegistryTotpAcceptedStepByNameQuery(db)
            .ExecuteAsync(user.Name, 5)).Should().Be(0, "the same step is never accepted twice");
        (await new UpdateUserRegistryTotpAcceptedStepByNameQuery(db)
            .ExecuteAsync(user.Name, 4)).Should().Be(0, "an earlier step is never accepted");
        (await new UpdateUserRegistryTotpAcceptedStepByNameQuery(db).ExecuteAsync(user.Name, 6)).Should().Be(1);

        var state = (await new GetUserRegistryTotpStateByNameQuery(db).ExecuteAsync(user.Name)).Required();
        state.EnrolledDate.Should().NotBeNull();
        state.LastAcceptedStep.Should().Be(6);
        var another = TotpEnrolmentCode.Generate();
        await db.ExecuteAsync(
            "UPDATE \"UserRegistry\" SET \"TotpEnrolmentCodeHash\" = @hash, \"TotpEnrolmentCodeIssuedDate\" = @issued WHERE \"Id\" = @id",
            new DataParameter("hash", TotpEnrolmentCode.Hash(another)), new DataParameter("issued", IssuedNow),
            new DataParameter("id", user.Id));
        (await new UpdateUserRegistryTotpPendingSecretByNameQuery(db)
            .ExecuteAsync(user.Name, "other", TotpEnrolmentCode.Hash(another)!, NotBefore)).Should()
            .Be(0, "an enrolled user is never overwritten, even by a holder of a code");
    }

    [Fact]
    public async Task ResettingClearsTheSecretSoTheUserCanEnrolAgainAsync()
    {
        var user = await AddUserAsync("TotpReset");
        await using var db = Fx.GetDbContext();
        var first = TotpEnrolmentCode.Generate();
        await new ResetUserRegistryTotpByIdQuery(db).ExecuteAsync(user.Id, TotpEnrolmentCode.Hash(first)!, IssuedNow);
        await new UpdateUserRegistryTotpPendingSecretByNameQuery(db).ExecuteAsync(user.Name, "protected",
            TotpEnrolmentCode.Hash(first)!, NotBefore);
        await new ConfirmUserRegistryTotpEnrolmentByNameQuery(db).ExecuteAsync(user.Name, 9, IssuedNow, NotBefore);

        var second = TotpEnrolmentCode.Generate();

        (await new ResetUserRegistryTotpByIdQuery(db).ExecuteAsync(user.Id, TotpEnrolmentCode.Hash(second)!,
            IssuedNow)).Should().Be(1);

        var state = (await new GetUserRegistryTotpStateByNameQuery(db).ExecuteAsync(user.Name)).Required();
        state.ProtectedSecret.Should().BeNull();
        state.EnrolledDate.Should().BeNull();
        state.LastAcceptedStep.Should().BeNull();
        (await new UpdateUserRegistryTotpPendingSecretByNameQuery(db)
            .ExecuteAsync(user.Name, "fresh", TotpEnrolmentCode.Hash(second)!, NotBefore)).Should().Be(1);
    }

    [Fact]
    public async Task EnrolmentWithNoCodeOrAWrongCodeIsRefusedAndStoresNothingAsync()
    {
        var user = await AddUserAsync("TotpNoCode");

        AssertPlainOutcome(await EnrolAsync(user, user.Password, null), AuthenticationOutcomeKind.Forbidden);
        await IssueEnrolmentCodeAsync(user);
        AssertPlainOutcome(await EnrolAsync(user, user.Password, TotpEnrolmentCode.Generate()),
            AuthenticationOutcomeKind.Forbidden);

        (await StateAsync(user)).Required().ProtectedSecret.Should().BeNull();
    }

    [Fact]
    public async Task AReplacedEnrolmentCodeStopsWorkingAndTheNewOneEnrolsAsync()
    {
        var user = await AddUserAsync("TotpReplaced");
        var first = await IssueEnrolmentCodeAsync(user);
        var second = await IssueEnrolmentCodeAsync(user);

        AssertPlainOutcome(await EnrolAsync(user, user.Password, first), AuthenticationOutcomeKind.Forbidden);

        (await EnrolAsync(user, user.Password, second)).Kind.Should().Be(AuthenticationOutcomeKind.Enrolment);
    }

    [Fact]
    public async Task AnEnrolmentCodeLetsAUserStartAgainUntilTheAuthenticatorIsConfirmedAndNeverAfterwardsAsync()
    {
        var user = await AddUserAsync("TotpOnce");
        var code = await IssueEnrolmentCodeAsync(user);

        var first = (await EnrolAsync(user, user.Password, code)).Enrolment.Required();
        var second = (await EnrolAsync(user, user.Password, code)).Enrolment.Required();

        second.Secret.Should().NotBe(first.Secret, "a user who lost the first screen gets a fresh secret");
        (await OutstandingCodeAsync(user)).Hash.Should().NotBeNull("the code is kept while the set up is pending");

        var secret = Base32Encoding.ToBytes(second.Secret);

        (await ConfirmAsync(user, user.Password, new OtpNet.Totp(secret).ComputeTotp(DateTime.UtcNow))).Kind
            .Should().Be(AuthenticationOutcomeKind.Ok);

        var consumed = await OutstandingCodeAsync(user);
        consumed.Hash.Should().BeNull("confirming the authenticator consumes the code");
        consumed.Issued.Should().BeNull();
        (await EnrolAsync(user, user.Password, code)).Kind.Should().Be(AuthenticationOutcomeKind.BadRequestMessage);

        await using var db = Fx.GetDbContext();
        (await new UpdateUserRegistryTotpPendingSecretByNameQuery(db)
            .ExecuteAsync(user.Name, "other", TotpEnrolmentCode.Hash(code)!, NotBefore)).Should()
            .Be(0, "a consumed code cannot start another enrolment");
    }

    [Fact]
    public async Task ACodeIsAcceptedWhateverTheCaseOrGroupingTheUserTypesAsync()
    {
        var user = await AddUserAsync("TotpTyped");
        var code = await IssueEnrolmentCodeAsync(user);

        var typed = code.Replace("-", " ").ToLowerInvariant();

        (await EnrolAsync(user, user.Password, typed)).Kind.Should().Be(AuthenticationOutcomeKind.Enrolment);
    }

    [Fact]
    public async Task TheFirstValidCodeConfirmsTheSecretSignsTheUserInAndTheSameCodeIsNotReusableAsync()
    {
        var user = await AddUserAsync("TotpConfirm");
        var code = await PendingCodeAsync(user);

        var outcome = await ConfirmAsync(user, user.Password, code);

        outcome.Kind.Should().Be(AuthenticationOutcomeKind.Ok);
        Cookies.Issued.Should().ContainSingle();
        var state = (await StateAsync(user)).Required();
        state.EnrolledDate.Should().NotBeNull();
        state.LastAcceptedStep.Should().NotBeNull();

        (await ConfirmAsync(user, user.Password, code)).Kind.Should().Be(AuthenticationOutcomeKind.BadRequestMessage);
    }

    [Fact]
    public async Task AWrongCodeLeavesTheSecretUnconfirmedAndSignsNobodyInAsync()
    {
        var user = await AddUserAsync("TotpConfirmWrong");
        var code = await PendingCodeAsync(user);
        var wrong = code == "000000" ? "111111" : "000000";

        var outcome = await ConfirmAsync(user, user.Password, wrong);

        AssertPlainOutcome(outcome, AuthenticationOutcomeKind.Unauthorized);
        Cookies.Issued.Should().BeEmpty();
        (await StateAsync(user)).Required().EnrolledDate.Should().BeNull();
    }

    [Fact]
    public async Task ConfirmingWithAWrongPasswordOrWithNothingPendingIsRefusedAndConfirmsNothingAsync()
    {
        var user = await AddUserAsync("TotpConfirmGuard");
        var code = await PendingCodeAsync(user);

        AssertPlainOutcome(await ConfirmAsync(user, "not the password", code), AuthenticationOutcomeKind.Unauthorized);
        (await StateAsync(user)).Required().EnrolledDate.Should().BeNull();

        var other = await AddUserAsync("TotpConfirmNothing");

        AssertPlainOutcome(await ConfirmAsync(other, other.Password, code), AuthenticationOutcomeKind.Unauthorized);
        (await StateAsync(other)).Required().EnrolledDate.Should().BeNull();
    }

    [Fact]
    public async Task ConfirmIsNotFoundUnlessMfaWithTotpIsOnAsync()
    {
        var user = await AddUserAsync("TotpConfirmOff");
        await using var db = Fx.GetDbContext();

        var outcome = await Service(db, MfaOn).ConfirmTotpEnrolmentAsync(
            new TotpEnrolmentConfirmRequestDto { UserName = user.Name, Password = user.Password, Mfa = "123456" },
            Context());

        AssertPlainOutcome(outcome, AuthenticationOutcomeKind.NotFound);
    }

    [Fact]
    public async Task ConfirmingWithTheCodeOfAnotherUsersPendingSecretIsRefusedAndConfirmsNeitherAsync()
    {
        var alice = await AddUserAsync("TotpAlice");
        var bob = await AddUserAsync("TotpBob");
        var alicesCode = await PendingCodeAsync(alice);
        var bobsCode = await PendingCodeAsync(bob);

        if (alicesCode != bobsCode)
        {
            AssertPlainOutcome(await ConfirmAsync(bob, bob.Password, alicesCode),
                AuthenticationOutcomeKind.Unauthorized);
            AssertPlainOutcome(await ConfirmAsync(alice, alice.Password, bobsCode),
                AuthenticationOutcomeKind.Unauthorized);
        }

        (await StateAsync(alice)).Required().EnrolledDate.Should().BeNull();
        (await StateAsync(bob)).Required().EnrolledDate.Should().BeNull();

        (await ConfirmAsync(bob, bob.Password, bobsCode)).Kind.Should().Be(AuthenticationOutcomeKind.Ok);
        (await StateAsync(alice)).Required().EnrolledDate.Should().BeNull();
    }

    [Fact]
    public async Task ConfirmationAttemptsCountTowardsTheAccountLockoutLikeLoginCodesAsync()
    {
        var user = await AddUserAsync("TotpConfirmLock");
        var code = await PendingCodeAsync(user);
        var wrong = code == "000000" ? "111111" : "000000";

        for (var i = 0; i < 4; i++)
        {
            await ConfirmAsync(user, user.Password, wrong, totpThreeAttempts);
        }

        (await ReloadAsync(user)).PasswordLocked.Should().Be(1);
        AssertPlainOutcome(await ConfirmAsync(user, user.Password, code, totpThreeAttempts),
            AuthenticationOutcomeKind.Unauthorized);
        (await StateAsync(user)).Required().EnrolledDate.Should().BeNull("a locked account confirms nothing");
    }

    [Fact]
    public async Task ConfirmationFailuresCountTowardsTheSourceAddressRateLimitAsync()
    {
        var user = await AddUserAsync("TotpConfirmRate");
        var code = await PendingCodeAsync(user);
        var wrong = code == "000000" ? "111111" : "000000";
        var settings = totpOn.Append(("LoginIpRateLimitAttempts", "2")).ToArray();
        await using var db = Fx.GetDbContext();
        var service = ServiceWithThrottle(db, new LoginSourceIpThrottle(), settings);
        var wrongRequest = new TotpEnrolmentConfirmRequestDto { UserName = user.Name, Password = user.Password, Mfa = wrong };

        for (var i = 0; i < 3; i++)
        {
            AssertPlainOutcome(await service.ConfirmTotpEnrolmentAsync(wrongRequest, Context()),
                AuthenticationOutcomeKind.Unauthorized);
        }

        var right = await service.ConfirmTotpEnrolmentAsync(
            new TotpEnrolmentConfirmRequestDto { UserName = user.Name, Password = user.Password, Mfa = code },
            Context());

        AssertPlainOutcome(right, AuthenticationOutcomeKind.Unauthorized);
        (await StateAsync(user)).Required().EnrolledDate.Should().BeNull();
    }

    [Fact]
    public async Task AnExpiredEnrolmentCodeRefusesStartingAndConfirmingAndAnAdministratorResetRecoversAsync()
    {
        var user = await AddUserAsync("TotpExpired");
        var code = await IssueEnrolmentCodeAsync(user);
        var begun = (await EnrolAsync(user, user.Password, code)).Enrolment.Required();
        var secretCode = new OtpNet.Totp(Base32Encoding.ToBytes(begun.Secret)).ComputeTotp(DateTime.UtcNow);

        Clock.Advance(TimeSpan.FromHours(73));

        AssertPlainOutcome(await ConfirmAsync(user, user.Password, secretCode), AuthenticationOutcomeKind.Unauthorized);
        AssertPlainOutcome(await EnrolAsync(user, user.Password, code), AuthenticationOutcomeKind.Forbidden);
        (await StateAsync(user)).Required().EnrolledDate.Should().BeNull();
        Log.Entries.Should().Contain(e => e.Message.Contains("enrolment-code-expired"));

        var renewed = await IssueEnrolmentCodeAsync(user);
        var again = (await EnrolAsync(user, user.Password, renewed)).Enrolment.Required();
        var againCode = new OtpNet.Totp(Base32Encoding.ToBytes(again.Secret)).ComputeTotp(DateTime.UtcNow);

        (await ConfirmAsync(user, user.Password, againCode)).Kind.Should().Be(AuthenticationOutcomeKind.Ok);
    }

    [Fact]
    public async Task TheEnrolmentCodeLifetimeIsASettingAndDefaultsToSeventyTwoHoursAsync()
    {
        var shortLived = await AddUserAsync("TotpShort");
        var shortCode = await IssueEnrolmentCodeAsync(shortLived);
        var settings = totpOn.Append(("MfaTotpEnrolmentCodeLifetimeHours", "1")).ToArray();

        Clock.Advance(TimeSpan.FromMinutes(59));
        (await EnrolAsync(shortLived, shortLived.Password, shortCode, settings)).Kind
            .Should().Be(AuthenticationOutcomeKind.Enrolment);

        Clock.Advance(TimeSpan.FromMinutes(2));
        AssertPlainOutcome(await EnrolAsync(shortLived, shortLived.Password, shortCode, settings),
            AuthenticationOutcomeKind.Forbidden);

        var standard = await AddUserAsync("TotpStandard");
        var standardCode = await IssueEnrolmentCodeAsync(standard);

        Clock.Advance(TimeSpan.FromHours(71));
        (await EnrolAsync(standard, standard.Password, standardCode)).Kind
            .Should().Be(AuthenticationOutcomeKind.Enrolment);

        Clock.Advance(TimeSpan.FromHours(2));
        AssertPlainOutcome(await EnrolAsync(standard, standard.Password, standardCode),
            AuthenticationOutcomeKind.Forbidden);
    }

    [Fact]
    public async Task AMalformedConfirmationIsRejectedWithTheValidationResultAndCountsNoAttemptAsync()
    {
        var user = await AddUserAsync("TotpMalformed");
        await PendingCodeAsync(user);
        var before = (await ReloadAsync(user)).FailedPasswordCount;

        foreach (var mfa in new[] { null, "", "12345", "1234567", "12345a" })
        {
            var outcome = await ConfirmAsync(user, user.Password, mfa);

            outcome.Kind.Should().Be(AuthenticationOutcomeKind.ValidationFailed);
            outcome.Validation.Required().Errors.Should().ContainSingle()
                .Which.PropertyName.Should().Be(nameof(TotpEnrolmentConfirmRequestDto.Mfa));
        }

        (await ConfirmAsync(user, null, "123456")).Kind.Should().Be(AuthenticationOutcomeKind.ValidationFailed);
        (await ReloadAsync(user)).FailedPasswordCount.Should().Be(before);
    }

    [Fact]
    public async Task EveryRefusedConfirmationLooksTheSameOutsideAndLogsItsOwnReasonAsync()
    {
        var pending = await AddUserAsync("TotpReasonPending");
        var none = await AddUserAsync("TotpReasonNone");
        var pendingCode = await PendingCodeAsync(pending);
        var wrong = pendingCode == "000000" ? "111111" : "000000";

        AssertPlainOutcome(await ConfirmAsync(none, none.Password, "123456"), AuthenticationOutcomeKind.Unauthorized);
        AssertPlainOutcome(await ConfirmAsync(pending, pending.Password, wrong), AuthenticationOutcomeKind.Unauthorized);

        Log.Entries.Should().Contain(e => e.Message.Contains(none.Name) && e.Message.Contains("no-pending-secret"));
        Log.Entries.Should().Contain(e => e.Message.Contains(pending.Name) && e.Message.Contains("wrong-code"));
    }

    [Fact]
    public async Task AnAdministratorResetRecoversAUserWhoWasLeftWithAPendingSecretAsync()
    {
        var user = await AddUserAsync("TotpStuck");
        var abandoned = await PendingCodeAsync(user);

        var reset = await IssueEnrolmentCodeAsync(user);

        (await StateAsync(user)).Required().ProtectedSecret.Should().BeNull("a reset clears the abandoned secret");
        AssertPlainOutcome(await ConfirmAsync(user, user.Password, abandoned), AuthenticationOutcomeKind.Unauthorized);

        var begun = (await EnrolAsync(user, user.Password, reset)).Enrolment.Required();
        var code = new OtpNet.Totp(Base32Encoding.ToBytes(begun.Secret)).ComputeTotp(DateTime.UtcNow);

        (await ConfirmAsync(user, user.Password, code)).Kind.Should().Be(AuthenticationOutcomeKind.Ok);
        (await StateAsync(user)).Required().EnrolledDate.Should().NotBeNull();
    }

    [Fact]
    public async Task AnAdministratorResetRecoversAConfirmedUserWhoLostTheirDeviceAsync()
    {
        var user = await AddUserAsync("TotpLost");
        var first = await PendingCodeAsync(user);
        (await ConfirmAsync(user, user.Password, first)).Kind.Should().Be(AuthenticationOutcomeKind.Ok);

        var reset = await IssueEnrolmentCodeAsync(user);

        var state = (await StateAsync(user)).Required();
        state.EnrolledDate.Should().BeNull();
        state.ProtectedSecret.Should().BeNull();
        state.LastAcceptedStep.Should().BeNull();

        var begun = (await EnrolAsync(user, user.Password, reset)).Enrolment.Required();
        var code = new OtpNet.Totp(Base32Encoding.ToBytes(begun.Secret)).ComputeTotp(DateTime.UtcNow);

        (await ConfirmAsync(user, user.Password, code)).Kind.Should().Be(AuthenticationOutcomeKind.Ok);
    }
}
