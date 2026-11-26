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

namespace Jube.Dto.Query.CaseKeyJournal
{
    [Description("One column of the journal.")]
    [MessagePackObject]
    public class CaseKeyJournalColumnDto
    {
        [Description("Key of the column in every row. Lens columns are 'group:name', such as 'abstraction:Volume'.")]
        [Key(0)]
        public string Name { get; set; } = string.Empty;

        [Description("Text to show for the column.")]
        [Key(1)]
        public string Title { get; set; } = string.Empty;

        [Description("number, string, date, boolean or array.")]
        [Key(2)]
        public string Type { get; set; } = "string";

        [Description("What kind of field this is: 1 Measure, 2 Category, 3 Counterparty, 4 Identifier, 5 Time, " +
                     "6 Geography. Configured on the Case Workflow XPath, otherwise inferred from the values.")]
        [Key(3)]
        public int RoleId { get; set; }

        [Description("True when the role was inferred rather than configured.")]
        [Key(4)]
        public bool RoleInferred { get; set; }

        [Description("The lens the column belongs to, or 'base' for the columns every lens carries.")]
        [Key(5)]
        public string Lens { get; set; } = "base";

        [Description("Facet the column comes from: payload, rule, abstraction, calculation, counter, dictionary, " +
                     "exhaustive, advanced, sanction or http.")]
        [Key(6)]
        public string Group { get; set; } = "payload";

        [Description("True when the field can be pivoted to: the journal can be re-run for any value in it.")]
        [Key(7)]
        public bool Drill { get; set; }
    }
}
