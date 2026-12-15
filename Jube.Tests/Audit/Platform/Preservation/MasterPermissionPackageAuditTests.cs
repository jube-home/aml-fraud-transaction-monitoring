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
using FluentAssertions;
using Jube.Data.Poco;
using Jube.Preservation.Models;
using Jube.Test.Audit.Platform.Support;
using MessagePack;
using Xunit;

namespace Jube.Test.Audit.Platform.Preservation
{
    [Trait("Category", "Unit")]
    public sealed class MasterPermissionPackageAuditTests
    {
        private static object?[] Grant(Guid parentGuid, Guid roleGuid)
        {
            return
            [
                1, parentGuid, Guid.NewGuid(), DateTime.UtcNow, roleGuid, "ZzTestMaster", (byte)0, null, null, 1, null
            ];
        }

        private static object?[] Shaped<T>(Action<object?[]> fill)
        {
            var slots = MasterShapedMessagePack.Defaults<T>();
            fill(slots);

            return slots;
        }

        [Fact]
        public void AnOldPackageWithTileAndParameterGrantsReadsWithTheSurroundingGrantsInPlaceAndTheChildGrantsDropped()
        {
            var registryGuid = Guid.NewGuid();
            var roleGuid = Guid.NewGuid();
            var modelGuid = Guid.NewGuid();

            var slots = new object?[17];
            slots[8] = new object?[]
            {
                Shaped<VisualisationRegistryRole>(s =>
                {
                    s[1] = registryGuid;
                    s[4] = roleGuid;
                })
            };
            slots[9] = new object?[] { Grant(Guid.NewGuid(), roleGuid), Grant(Guid.NewGuid(), roleGuid) };
            slots[10] = new object?[] { Grant(Guid.NewGuid(), roleGuid) };
            slots[11] = new object?[]
            {
                Shaped<EntityAnalysisModelRole>(s =>
                {
                    s[1] = modelGuid;
                    s[4] = roleGuid;
                })
            };

            var read = MessagePackSerializer.Deserialize<EntityPermission>(MasterShapedMessagePack.Array(slots),
                MasterShapedMessagePack.ReadOptions);

            read.VisualisationRegistryRole.Should().ContainSingle().Which.VisualisationRegistryGuid.Should()
                .Be(registryGuid);
            read.EntityAnalysisModelRole.Should().ContainSingle().Which.EntityAnalysisModelGuid.Should().Be(modelGuid);
            typeof(EntityPermission).GetProperties()
                .Select(p => p.GetCustomAttributes(typeof(KeyAttribute), false).Cast<KeyAttribute>().Single().IntKey)
                .Should().NotContain([9, 10]);
        }

        [Fact]
        public void AnExportCarriesNothingAtTheRetiredTileAndParameterGrantKeys()
        {
            var permission = new EntityPermission
            {
                VisualisationRegistryRole =
                [
                    new VisualisationRegistryRole
                        { VisualisationRegistryGuid = Guid.NewGuid(), RoleRegistryGuid = Guid.NewGuid() }
                ],
                EntityAnalysisModelRole =
                [
                    new EntityAnalysisModelRole
                        { EntityAnalysisModelGuid = Guid.NewGuid(), RoleRegistryGuid = Guid.NewGuid() }
                ]
            };

            var bytes = MessagePackSerializer.Serialize(permission, MasterShapedMessagePack.ReadOptions);
            var slots = MessagePackSerializer.Deserialize<object?[]>(bytes, MasterShapedMessagePack.ReadOptions);

            slots.Length.Should().BeGreaterThan(11);
            slots[8].Should().NotBeNull();
            slots[9].Should().BeNull();
            slots[10].Should().BeNull();
            slots[11].Should().NotBeNull();
        }
    }
}