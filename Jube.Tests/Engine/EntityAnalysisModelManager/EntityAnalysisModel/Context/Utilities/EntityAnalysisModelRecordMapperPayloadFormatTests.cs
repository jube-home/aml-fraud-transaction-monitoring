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
using Jube.Dto.Options;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Context.Utilities;
using Jube.Test.Infrastructure;
using Xunit;
using EngineModel = Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel;
using PocoModel = Jube.Data.Poco.EntityAnalysisModel;

namespace Jube.Test.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Context.Utilities
{
    [Trait("Category", "Unit")]
    public sealed class EntityAnalysisModelRecordMapperPayloadFormatTests
    {
        private static PayloadFormat Mapped(byte? stored)
        {
            var record = new PocoModel
            {
                Id = 1, Active = 1, TenantRegistryId = 7, Guid = Guid.NewGuid(), EntryPayloadLocationTypeId = stored
            };
            var model = new EngineModel { Instance = { Id = 1 } };

            EntityAnalysisModelRecordMapper.MapRecordFields(record, model, TestLog.NoOp);

            return model.Flags.PayloadFormat;
        }

        [Theory]
        [InlineData(null, PayloadFormat.Json)]
        [InlineData((byte)0, PayloadFormat.Json)]
        [InlineData((byte)1, PayloadFormat.Json)]
        [InlineData((byte)2, PayloadFormat.Xml)]
        [InlineData((byte)3, PayloadFormat.Json)]
        [InlineData((byte)255, PayloadFormat.Json)]
        public void TheStoredValueMapsToAFormatAndAnythingUnknownIsTreatedAsJson(byte? stored, PayloadFormat expected)
        {
            Mapped(stored).Should().Be(expected);
        }

        [Fact]
        public void RemappingAChangedRecordMovesTheModelFromJsonToXmlAndBack()
        {
            var record = new PocoModel
                { Id = 1, Active = 1, TenantRegistryId = 7, Guid = Guid.NewGuid(), EntryPayloadLocationTypeId = 1 };
            var model = new EngineModel { Instance = { Id = 1 } };

            EntityAnalysisModelRecordMapper.MapRecordFields(record, model, TestLog.NoOp);
            model.Flags.PayloadFormat.Should().Be(PayloadFormat.Json);

            record.EntryPayloadLocationTypeId = 2;
            EntityAnalysisModelRecordMapper.MapRecordFields(record, model, TestLog.NoOp);
            model.Flags.PayloadFormat.Should().Be(PayloadFormat.Xml);

            record.EntryPayloadLocationTypeId = 1;
            EntityAnalysisModelRecordMapper.MapRecordFields(record, model, TestLog.NoOp);
            model.Flags.PayloadFormat.Should().Be(PayloadFormat.Json);
        }

        [Fact]
        public void TheEnumValuesAreTheStoredColumnValues()
        {
            ((byte)PayloadFormat.Json).Should().Be(1);
            ((byte)PayloadFormat.Xml).Should().Be(2);
        }
    }
}