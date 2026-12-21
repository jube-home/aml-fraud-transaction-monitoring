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
    public class ProcessOfferReplaceDto
    {
        [Description(
            "What the offers attach to: 3 a case workflow status, 4 a case workflow, the default for statuses that offer nothing.")]
        [Key(0)]
        public int EntityKind { get; set; }

        [Description("The guid of the status or case workflow.")]
        [Key(1)]
        public Guid EntityGuid { get; set; }

        [Description(
            "The keys of the approved BPMN processes to offer, in the order to show them. At most 20, no duplicates. An empty list removes every offer.")]
        [Key(2)]
        public List<string> DefinitionKeys { get; set; } = [];
    }
}