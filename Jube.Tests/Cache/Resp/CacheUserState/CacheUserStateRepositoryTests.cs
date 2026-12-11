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

using System.Threading.Tasks;
using FluentAssertions;
using Jube.Cache.Resp.CacheUserState;
using Jube.Cache.Resp.CacheUserState.Events;
using Jube.Test.Infrastructure;
using StackExchange.Redis;
using Xunit;

namespace Jube.Test.Cache.Resp.CacheUserState
{
    [Trait("Category", "Unit")]
    [Collection("JubeCache")]
    public sealed class CacheUserStateRepositoryTests
    {
        private static CacheUserStateRepository NewRepository()
        {
            return new CacheUserStateRepository(new FakeHybridResilientRespDatabase(), new TestLog());
        }

        [Fact]
        public void AMessageNamingAUserRaisesTheEventWithThatUser()
        {
            var repository = NewRepository();
            UserStateChangedEventArguments? received = null;
            repository.OnUserStateChangedEvent += (_, args) => received = args;

            repository.HandleChangedMessage(new RedisValue("alice"));

            received.Should().NotBeNull();
            received!.UserName.Should().Be("alice");
        }

        [Fact]
        public void AMessageNamingNoUserRaisesTheEventForEveryUser()
        {
            var repository = NewRepository();
            UserStateChangedEventArguments? received = null;
            repository.OnUserStateChangedEvent += (_, args) => received = args;

            repository.HandleChangedMessage(new RedisValue(string.Empty));

            received.Should().NotBeNull();
            received!.UserName.Should().BeNull();
        }

        [Fact]
        public void AMessageWithNoSubscribersDoesNotThrow()
        {
            var act = () => NewRepository().HandleChangedMessage(new RedisValue("alice"));

            act.Should().NotThrow();
        }

        [Fact]
        public async Task PublishingAnnouncesOnTheUserStateChannelAsync()
        {
            var fake = new FakeHybridResilientRespDatabase();
            var repository = new CacheUserStateRepository(fake, new TestLog());

            await repository.PublishChangedAsync("alice");

            fake.PublishedMessages.Should().ContainSingle(p => p.Message == "alice"
                                                               && p.Channel.ToString().StartsWith("UserStateChanged:"));
        }
    }
}
