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

using System.Linq;
using FluentAssertions;
using Jube.Data.Poco;
using Jube.Data.Query.GetEntityAnalysisModelNumericRequestXPathNamesQuery;
using Jube.Service.Query.EntityAnalysisModelNumericRequestXPathNames;
using Xunit;

namespace Jube.Test.Service.Query.EntityAnalysisModelNumericRequestXPathNames
{
    [Trait("Category", "Unit")]
    public sealed class EntityAnalysisModelNumericRequestXPathNamesProjectionTests
    {
        private static EntityAnalysisModelRequestXpath Row(string name, int dataTypeId, byte active = 1)
        {
            return new EntityAnalysisModelRequestXpath { Name = name, DataTypeId = dataTypeId, Active = active };
        }

        [Fact]
        public void OnlyActiveIntegerAndFloatFieldsAreListedByName()
        {
            var rows = GetEntityAnalysisModelNumericRequestXPathNamesQuery.Project(
            [
                Row("Rate", 3), Row("Account", 1), Row("Count", 2), Row("Old", 2, 0), Row("Flag", 5)
            ]);

            rows.Select(row => (row.Name, row.DataTypeId)).Should().Equal(("Count", 2), ("Rate", 3));
        }

        [Fact]
        public void TheMapperCarriesTheNameAndTheDataType()
        {
            var dto = EntityAnalysisModelNumericRequestXPathNamesMapper.ToDto(
                new GetEntityAnalysisModelNumericRequestXPathNamesQueryDto { Name = "Amount", DataTypeId = 3 });

            dto.Name.Should().Be("Amount");
            dto.DataTypeId.Should().Be(3);
        }
    }
}
