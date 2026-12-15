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
using FluentAssertions;
using Jube.Data.Poco;
using Jube.Preservation.Models;
using Jube.Test.Audit.Platform.Support;
using Xunit;

namespace Jube.Test.Audit.Platform.Preservation
{
    [Trait("Category", "Unit")]
    public sealed class MasterEnvelopeReadAuditTests
    {
        [Fact]
        public void AMasterFormatPackageWithAShortPasswordIsReadWithItsPayloadIntactAndNoOptions()
        {
            var guid = Guid.NewGuid();
            var payload = new Payload
            {
                EntityAnalysisModel = [new EntityAnalysisModel { Id = 7, Name = "ZzTestMasterEnvelope" }]
            };

            var plain = MasterShapedMessagePack.Array(1, null, guid, payload);
            var package = MasterPackage.Envelope("short", MasterPackage.Salt, plain);

            var library = new Jube.Preservation.Preservation(null!, "ZzTest");

            var wrapper = library.ReadPackage(package,
                new ImportOptions { Password = "short", LegacySalt = MasterPackage.Salt });

            wrapper.Guid.Should().Be(guid);
            wrapper.Payload!.EntityAnalysisModel.Should().ContainSingle().Which.Name.Should()
                .Be("ZzTestMasterEnvelope");
            wrapper.Options.Should().BeNull();
            wrapper.TrainingInstances.Should().BeNull();
        }

        [Fact]
        public void AMasterFormatPackageIsRefusedWhenTheSaltDoesNotMatch()
        {
            var plain = MasterShapedMessagePack.Array(1, null, Guid.NewGuid(), new Payload());
            var package = MasterPackage.Envelope("short", MasterPackage.Salt, plain);
            var library = new Jube.Preservation.Preservation(null!, "ZzTest");

            var act = () =>
                library.ReadPackage(package, new ImportOptions { Password = "short", LegacySalt = "other" });

            act.Should().Throw<Jube.Cryptography.Exceptions.InvalidDecryptionException>();
        }
    }
}