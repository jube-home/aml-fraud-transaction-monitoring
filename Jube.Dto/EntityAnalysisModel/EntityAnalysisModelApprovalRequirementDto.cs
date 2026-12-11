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

namespace Jube.Dto.EntityAnalysisModel
{
    [MessagePackObject]
    public class EntityAnalysisModelApprovalRequirementDto
    {
        [Description("The kind of record the number applies to, as the approval kind id: 1 the model itself, " +
                     "2 list, 3 list value, 4 dictionary, 5 dictionary value, 6 request path, 7 inline script, " +
                     "8 inline function, 9 gateway rule, 10 sanction, 11 abstraction rule, 12 abstraction " +
                     "calculation, 13 TTL counter, 14 HTTP adaptation, 15 exhaustive model, 16 activation rule, " +
                     "17 tag, 18 analytics model, 19 response elevation range, 20 graph recall, 21 velocity " +
                     "recall, 22 override of the whole model, 23 override of one activation rule, 24 release or " +
                     "refusal of a held payment, 25 release hook.")]
        [Key(0)]
        public int EntityApprovalKindId { get; set; }

        [Description("How many different people, other than the person who made the change, must approve a " +
                     "change to a record of this kind before it takes effect, from 0 to 10. 0 means the change " +
                     "is approved as it is saved.")]
        [Key(1)]
        public int RequiredApprovals { get; set; }
    }
}
