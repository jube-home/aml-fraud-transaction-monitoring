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
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Service.Observability;
using Jube.Service.Reactivity;
using Jube.Service.UserState;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using Xunit;

namespace Jube.Test.Service.Authentication;

[Trait("Category", "Service")]
[Collection("Database")]
public sealed class UserStateChangeSignalTests : AuthenticationTestBase, IDisposable
{
    private readonly RecordingUserStateChangeSignal signal = new();

    public UserStateChangeSignalTests(DatabaseFixture fx) : base(fx)
    {
        UserStateChangeSignalRegistry.Current = signal;
    }

    public void Dispose()
    {
        UserStateChangeSignalRegistry.Current = NullUserStateChangeSignal.Instance;
    }

    private static void Write(string area, bool succeeded = true)
    {
        using var scope = OperationScope.Start(area, "Update", "tester", 1, TestLog.NoOp, TestLog.NoOp,
            new NullServiceChangeBus());

        scope.Entity(1);
        scope.Updated();

        if (!succeeded)
        {
            scope.Outcome("error");
        }
    }

    [Fact]
    public async Task ALockoutByFailedPasswordsIsAnnouncedForThatUserAsync()
    {
        var user = await AddUserAsync("SignalLock");

        await LoginAsync(user.Name, "wrong", env: [Attempts(1)]);

        (await ReloadAsync(user)).PasswordLocked.Should().Be(1);
        signal.Changes.Should().Contain(user.Name);
    }

    [Fact]
    public async Task AFailedPasswordThatDoesNotLockIsNotAnnouncedAsync()
    {
        var user = await AddUserAsync("SignalNoLock");

        await LoginAsync(user.Name, "wrong", env: [Attempts(5)]);

        signal.Changes.Should().NotContain(user.Name);
    }

    [Fact]
    public async Task TheAutomaticUnlockOfAnExpiredLockoutIsAnnouncedForThatUserAsync()
    {
        var user = await AddUserAsync("SignalUnlock", u => u.PasswordLocked = 1);

        await using (var db = Fx.GetDbContext())
        {
            await db.UserRegistry.Where(w => w.Id == user.Id)
                .Set(s => s.PasswordLockedDate, DateTime.UtcNow.AddMinutes(-31))
                .UpdateAsync();
        }

        await LoginAsync(user.Name, user.Password, env: [.. LockoutMinutes(30)]);

        (await ReloadAsync(user)).PasswordLocked.Should().Be(0);
        signal.Changes.Should().Contain(user.Name);
    }

    [Theory]
    [InlineData("UserRegistry")]
    [InlineData("RoleRegistry")]
    [InlineData("RoleRegistryPermission")]
    [InlineData("TenantRegistry")]
    [InlineData("UserInTenant")]
    public void AWriteToAnythingThatDecidesWhatAUserMayDoIsAnnouncedForEveryUser(string area)
    {
        Write(area);

        signal.Changes.Should().Equal([null]);
    }

    [Fact]
    public void AWriteElsewhereOrOneThatFailedIsNotAnnounced()
    {
        Write("EntityAnalysisModel");
        Write("UserRegistry", false);

        signal.Changes.Should().BeEmpty();
    }
}
