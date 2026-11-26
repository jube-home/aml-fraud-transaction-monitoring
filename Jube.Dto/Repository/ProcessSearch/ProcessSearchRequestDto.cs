/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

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

namespace Jube.Dto.Repository.ProcessSearch
{
    [MessagePackObject]
    public class ProcessSearchRequestDto
    {
        [Description("running, completed or all. Default all.")]
        [Key(0)]
        public string? State { get; set; }

        [Description("Only this process.")]
        [Key(1)]
        public string? DefinitionKey { get; set; }

        [Description("Only this business key.")]
        [Key(2)]
        public string? BusinessKey { get; set; }

        [Description("Only instances of the case with this case key value.")]
        [Key(3)]
        public string? CaseKeyValue { get; set; }

        [Description("Only instances started by this user.")]
        [Key(4)]
        public string? StartedUser { get; set; }

        [Description("me, any or none.")]
        [Key(5)]
        public string? WaitingOn { get; set; }

        [Description("Only instances at this step.")]
        [Key(6)]
        public string? StepKey { get; set; }

        [Description("True for overdue only, false for not overdue.")]
        [Key(7)]
        public bool? Overdue { get; set; }

        [Description("True for instances with an incident, false for none.")]
        [Key(8)]
        public bool? HasIncident { get; set; }

        [Description("Started at or after.")]
        [Key(9)]
        public DateTime? StartedFrom { get; set; }

        [Description("Started before.")]
        [Key(10)]
        public DateTime? StartedTo { get; set; }

        [Description("Ended at or after.")]
        [Key(11)]
        public DateTime? EndedFrom { get; set; }

        [Description("Ended before.")]
        [Key(12)]
        public DateTime? EndedTo { get; set; }

        [Description("started, age, due or lastChange. Default started.")]
        [Key(13)]
        public string? Sort { get; set; }

        [Description("Descending when true or omitted. For age, descending is oldest first.")]
        [Key(14)]
        public bool? Descending { get; set; }

        [Description("The NextCursor of the previous page.")]
        [Key(15)]
        public string? Cursor { get; set; }

        [Description("Rows per page, 1 to 200. Default 50.")]
        [Key(16)]
        public int? Limit { get; set; }
    }
}
