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

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Data.Query.GetCaseWorkflowXPathByCaseWorkflowIdQuery
{
    using System;
    using Extraction;
    using Helpers;
    using Newtonsoft.Json.Linq;

    public class GetCaseWorkflowXPathByCaseWorkflowIdQueryDto
    {
        public string Name { get; set; }
        public string XPath { get; set; }
        public string Key { get; set; }
        public int DataTypeId { get; set; }
        public byte ProcessingTypeId { get; set; }
        public int SourceKindId { get; set; }
        public Guid SourceGuid { get; set; }
        public int SourceMemberId { get; set; }
        public bool ConditionalRegularExpressionFormatting { get; set; }
        public string ConditionalFormatForeColor { get; set; }
        public string ConditionalFormatBackColor { get; set; }
        public string RegularExpression { get; set; }
        public bool ForeRowColorScope { get; set; }
        public bool BackRowColorScope { get; set; }
        public string BoldLineFormatForeColor { get; set; }
        public string BoldLineFormatBackColor { get; set; }
        public bool BoldLineMatched { get; set; }
        public bool Drill { get; set; }
        public int RoleId { get; set; }
        public bool Segment { get; set; }
        public bool SourceNotNamed { get; set; }
        public ExtractionExpression Expression { get; set; }

        public JToken Select(JObject json)
        {
            return Expression is null ? BoundedJsonPath.Select(json, XPath) : Expression.Evaluate(json);
        }
    }
}
