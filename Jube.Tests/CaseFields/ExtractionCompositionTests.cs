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

namespace Jube.Test.CaseFields
{
    using System;
    using System.Collections.Generic;
    using FluentAssertions;
    using Jube.Data.Extraction;
    using Jube.Data.Query.GetCaseFieldCatalogueByEntityAnalysisModelIdQuery.Models;
    using Jube.Data.Query.GetCaseWorkflowXPathByCaseWorkflowIdQuery;
    using Jube.Data.QueryBuilder;
    using Jube.Data.QueryBuilder.Models;
    using Jube.Dto.Options;
    using Jube.Service.Query.CaseKeyJournal;
    using Newtonsoft.Json.Linq;
    using Xunit;

    [Trait("Category", "Unit")]
    public sealed class ExtractionCompositionTests
    {
        private static readonly IReadOnlyDictionary<string, CaseField> fields = ExtractionExpression.ById(
        [
            Field("Account", 1), Field("Amount", 3), Field("When", 4)
        ]);

        private static CaseField Field(string name, int dataTypeId)
        {
            return new CaseField(CaseFieldSourceKind.EntityAnalysisModelRequestXPath, Guid.NewGuid(),
                ExtractionSourceMember.Value, $"Payload.{name}", "Payload", name, dataTypeId, 0, ["payload", name],
                CaseFieldExtraction.Value, false, null);
        }

        [Theory]
        [InlineData(BuilderFieldType.String, "less", false)]
        [InlineData(BuilderFieldType.String, "contains", true)]
        [InlineData(BuilderFieldType.String, "is_null", true)]
        [InlineData(BuilderFieldType.Integer, "between", true)]
        [InlineData(BuilderFieldType.Integer, "is_null", true)]
        [InlineData(BuilderFieldType.DateTime, "in", false)]
        [InlineData(BuilderFieldType.Boolean, "greater", false)]
        [InlineData(BuilderFieldType.String, "not_between", false)]
        public void TheExtractionTargetOffersOnlyTheBasicOperators(BuilderFieldType type, string op, bool allowed)
        {
            BuilderProfile.ExtractionOperators[type].Contains(op).Should().Be(allowed);
        }

        [Theory]
        [InlineData(CompositionKind.Join,
            "{\"inputs\":[{\"id\":\"Payload.Account\"}],\"cases\":[{\"when\":{},\"label\":\"a\"}]}")]
        [InlineData(CompositionKind.Count,
            "{\"inputs\":[{\"id\":\"Payload.Account\"}],\"steps\":[{\"operator\":\"upper\"}]}")]
        [InlineData(CompositionKind.Calculate,
            "{\"inputs\":[{\"id\":\"Payload.Amount\"}],\"steps\":[{\"operator\":\"add\"}]}")]
        [InlineData(CompositionKind.Calculate,
            "{\"inputs\":[{\"id\":\"Payload.Amount\"}],\"steps\":[{\"operator\":\"add\",\"field\":\"Payload.Account\"}]}")]
        [InlineData(CompositionKind.Calculate,
            "{\"inputs\":[{\"id\":\"Payload.Amount\"}],\"steps\":[{\"operator\":\"round\",\"value\":99}]}")]
        [InlineData(CompositionKind.Calculate,
            "{\"inputs\":[{\"id\":\"Payload.Amount\"}],\"steps\":[{\"operator\":\"clamp\",\"value\":[5,1]}]}")]
        [InlineData(CompositionKind.Single, "{}")]
        [InlineData(CompositionKind.FirstPresent, "{\"inputs\":[{\"id\":\"Payload.Account\",\"x\":1}]}")]
        [InlineData(CompositionKind.Join, "{\"inputs\":[{\"id\":\"Payload.Account\"}],\"separator\":\"a\\nb\"}")]
        public void AnUnusableCompositionIsRefused(CompositionKind kind, string json)
        {
            ExtractionCompositionParser.Parse(kind, json, fields).Error.Should().NotBeNull();
        }

        [Fact]
        public void APartThatLeftTheCatalogueIsTreatedAsMissing()
        {
            var json = JObject.Parse("{\"payload\":{\"Account\":\"A1\",\"Amount\":5}}");

            ExtractionExpression.Compose(CompositionKind.Join,
                    "{\"inputs\":[{\"id\":\"Payload.Gone\"},{\"id\":\"Payload.Account\"}]}", fields)
                .Value(json).Should().Be("A1");
            ExtractionExpression.Compose(CompositionKind.Calculate,
                    "{\"inputs\":[{\"id\":\"Payload.Gone\"}],\"steps\":[{\"operator\":\"absolute\"}]}", fields)
                .Value(json).Should().BeNull();
            ExtractionExpression.Compose(CompositionKind.Cases,
                    "{\"cases\":[{\"when\":{\"condition\":\"AND\",\"rules\":[{\"id\":\"Payload.Gone\",\"operator\":\"equal\"," +
                    "\"value\":\"x\"}]},\"label\":\"matched\"}],\"otherwise\":\"no\"}", fields)
                .Value(json).Should().Be("no");
            ExtractionExpression.Compose(CompositionKind.Join, "not json", fields).Value(json).Should().BeNull();
        }

        [Fact]
        public void TheJournalReadsADerivedValueAndNeverDrillsIt()
        {
            var derived = new GetCaseWorkflowXPathByCaseWorkflowIdQueryDto
            {
                Name = "AccountUpper",
                RoleId = 4,
                Expression = ExtractionExpression.Compose(CompositionKind.Join,
                    "{\"inputs\":[{\"id\":\"Payload.Account\"}],\"steps\":[{\"operator\":\"lower\"}]}", fields)
            };

            var keys = JournalTransactionReader.Keys(JObject.Parse("{\"payload\":{\"Account\":\"A1\"}}"), [derived]);

            keys.Should().ContainSingle();
            keys[0].Value.Should().Be("a1");
            keys[0].Drill.Should().BeFalse();
        }
    }
}