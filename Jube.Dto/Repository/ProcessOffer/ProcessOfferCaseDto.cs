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

namespace Jube.Dto.Repository.ProcessOffer
{
    [MessagePackObject]
    public class ProcessOfferCaseDto
    {
        [Description("The process key to pass to the start call. Read-only.")]
        [Key(0)]
        public string DefinitionKey { get; set; } = string.Empty;

        [Description("The display name of the process. Read-only.")]
        [Key(1)]
        public string DefinitionName { get; set; } = string.Empty;

        [Description(
            "The guid of the case form the process collects when it is started, or null when the process names none. Read-only.")]
        [Key(2)]
        public Guid? StartFormGuid { get; set; }

        [Description(
            "The id of that case form in the case's workflow, to render and submit it, or null when the process names none or the case's workflow has no such form. Read-only.")]
        [Key(3)]
        public int? StartFormId { get; set; }

        [Description("The display name of that case form. Read-only.")]
        [Key(4)]
        public string? StartFormName { get; set; }

        [Description(
            "How the submitted form fields become process variables, as variable=Field entries separated by a vertical bar, or null when none. Read-only.")]
        [Key(5)]
        public string? StartFormVariables { get; set; }
    }
}