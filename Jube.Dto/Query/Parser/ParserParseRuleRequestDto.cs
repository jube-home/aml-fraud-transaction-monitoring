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

using System.ComponentModel;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Query.Parser
{
    [Description("A request to parse and compile a user-authored rule against the fields, lists, dictionaries and " +
                 "other named entities of an Entity Analysis Model.")]
    [MessagePackObject]
    public class ParserParseRuleRequestDto
    {
        [Description(
            "Kind of rule: 1 inline function, 2 gateway rule, 3 abstraction rule, 4 abstraction calculation, " +
            "5 activation rule.")]
        [Key(0)]
        public int RuleParseType { get; set; }

        [Description("The rule source text to parse and compile.")]
        [Key(1)]
        public string? RuleText { get; set; }

        [Description(
            "Id of the Entity Analysis Model the rule is authored against; must belong to the caller's tenant.")]
        [Key(2)]
        public int EntityAnalysisModelId { get; set; }
    }
}