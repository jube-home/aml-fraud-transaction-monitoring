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

namespace Jube.Dto.Repository.EntityRiskRating
{
    [Description("A proposed manual change to a rating, waiting for a second person.")]
    [MessagePackObject]
    public class EntityRiskRatingRequestDto
    {
        [Description("The request's identifier.")]
        [Key(0)]
        public Guid Guid { get; set; }

        [Description("The key field name.")]
        [Key(1)]
        public string KeyName { get; set; } = string.Empty;

        [Description("The key value.")]
        [Key(2)]
        public string KeyValue { get; set; } = string.Empty;

        [Description("The tier proposed: 1 Low, 2 Medium, 3 High.")]
        [Key(3)]
        public int TierId { get; set; }

        [Description("Always empty for a proposal: the institution's score arrives by import only.")]
        [Key(4)]
        public double? Score { get; set; }

        [Description("The review date proposed, in UTC.")]
        [Key(5)]
        public DateTime? ReviewByDate { get; set; }

        [Description("Why the change is proposed.")]
        [Key(6)]
        public string Reason { get; set; } = string.Empty;

        [Description("The rating version current when it was proposed.")]
        [Key(7)]
        public int BasedOnVersion { get; set; }

        [Description("1 Pending, 2 Approved, 3 Rejected, 4 Retracted.")]
        [Key(8)]
        public int StateId { get; set; }

        [Description("The rating version written on approval.")]
        [Key(9)]
        public int? ResultingVersion { get; set; }

        [Description("Who proposed it.")]
        [Key(10)]
        public string RequestedUser { get; set; } = string.Empty;

        [Description("UTC. When it was proposed.")]
        [Key(11)]
        public DateTime RequestedDate { get; set; }

        [Description("Who decided it.")]
        [Key(12)]
        public string? DecidedUser { get; set; }

        [Description("UTC. When it was decided.")]
        [Key(13)]
        public DateTime? DecidedDate { get; set; }

        [Description("The reason given with the decision.")]
        [Key(14)]
        public string? DecisionNote { get; set; }

        [Description(
            "The tier the evidence suggested when it was proposed: 1 Low, 2 Medium, 3 High. Set by the service.")]
        [Key(15)]
        public int? SuggestedTierId { get; set; }

        [Description("The evidence held about the key when it was proposed. Set by the service.")]
        [Key(16)]
        public EntityRiskRatingEvidenceDto? Evidence { get; set; }
    }
}