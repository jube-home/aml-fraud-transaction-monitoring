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
using System.Linq;
using FluentAssertions;
using Jube.RespMessageQueue;
using Jube.RespMessageQueue.Models;
using Xunit;

namespace Jube.Test.Audit.Workers.RespMessageQueue
{
    [Trait("Category", "Unit")]
    public sealed class RespMessageQueueKeysAuditTests
    {
        public static TheoryData<RespMessageQueueName> AllNames
        {
            get
            {
                var data = new TheoryData<RespMessageQueueName>();

                foreach (var name in Enum.GetValues<RespMessageQueueName>())
                {
                    data.Add(name);
                }

                return data;
            }
        }

        [Fact]
        public void ATenantOnlyOwnerAndAModelOwnerHaveTheExactDocumentedListKeys()
        {
            var model = Guid.Parse("2abcdef0-1111-2222-3333-444455556666");

            RespMessageQueueKeys.List(new RespMessageQueueOwner(12, null), RespMessageQueueName.Tag).Should()
                .Be("Mq:{12}:Tag");
            RespMessageQueueKeys.List(new RespMessageQueueOwner(1, model), RespMessageQueueName.Archive).Should()
                .Be("Mq:{1:2abcdef0111122223333444455556666}:Archive");
        }

        [Fact]
        public void NoTenantOnlyKeyEverEqualsAModelOwnerKeyForAnyQueueName()
        {
            var tenantOnly = new RespMessageQueueOwner(12, null);
            var modelOwned = new RespMessageQueueOwner(1, Guid.Parse("2abcdef0-1111-2222-3333-444455556666"));

            var tenantKeys = Enum.GetValues<RespMessageQueueName>()
                .Select(n => RespMessageQueueKeys.List(tenantOnly, n))
                .ToList();
            var modelKeys = Enum.GetValues<RespMessageQueueName>().Select(n => RespMessageQueueKeys.List(modelOwned, n))
                .ToList();

            tenantKeys.Intersect(modelKeys).Should().BeEmpty();
            tenantKeys.Concat(modelKeys).Distinct().Count().Should().Be(20);
        }

        [Theory]
        [MemberData(nameof(AllNames))]
        public void TheSameTenantAndModelAreIsolatedFromAnotherTenantAndAnotherModel(RespMessageQueueName name)
        {
            var model = Guid.NewGuid();
            var keys = new HashSet<string>
            {
                RespMessageQueueKeys.List(new RespMessageQueueOwner(9000001, model), name),
                RespMessageQueueKeys.List(new RespMessageQueueOwner(9000002, model), name),
                RespMessageQueueKeys.List(new RespMessageQueueOwner(9000001, Guid.NewGuid()), name)
            };

            keys.Should().HaveCount(3);
            RespMessageQueueKeys.List(new RespMessageQueueOwner(9000001, model), name).Should().Contain("{9000001:");
        }

        [Fact]
        public void AProcessingKeyParsesBackToItsListKeyAndConsumer()
        {
            var listKey = RespMessageQueueKeys.List(new RespMessageQueueOwner(3, Guid.NewGuid()),
                RespMessageQueueName.Case);
            var consumer = Guid.NewGuid();
            var processing = RespMessageQueueKeys.Processing(listKey, consumer, Guid.NewGuid());

            RespMessageQueueKeys.TryParseProcessing(processing, out var parsedList, out var parsedConsumer).Should()
                .BeTrue();

            parsedList.Should().Be(listKey);
            parsedConsumer.Should().Be(consumer);
        }

        [Theory]
        [InlineData("Mq:{3}:Case")]
        [InlineData("Mq:{3}:Case:Processing:nothex:alsonot")]
        [InlineData("Mq:{3}:Case:Processing:00000000000000000000000000000001")]
        public void AMalformedProcessingKeyIsRejected(string key)
        {
            RespMessageQueueKeys.TryParseProcessing(key, out var listKey, out var consumerId).Should().BeFalse();

            listKey.Should().BeEmpty();
            consumerId.Should().Be(Guid.Empty);
        }
    }
}