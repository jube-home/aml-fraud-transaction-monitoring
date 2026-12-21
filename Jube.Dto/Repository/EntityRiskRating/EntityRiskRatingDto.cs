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
    [Description("The risk rating of an entity key, one version of it.")]
    [MessagePackObject]
    public class EntityRiskRatingDto
    {
        [Description("The key field name, for example Account. Required, at most 128 characters.")]
        [Key(0)]
        public string KeyName { get; set; } = string.Empty;

        [Description(
            "The key value exactly as stored against transactions and cases. Required, at most 256 characters.")]
        [Key(1)]
        public string KeyValue { get; set; } = string.Empty;

        [Description("Version number, starting at 1; the highest is current. Ignored on input.")]
        [Key(2)]
        public int Version { get; set; }

        [Description("The tier: 1 Low, 2 Medium, 3 High. Required.")]
        [Key(3)]
        public int TierId { get; set; }

        [Description("The institution's own score, supplied by import only. Ignored on a proposal.")]
        [Key(4)]
        public double? Score { get; set; }

        [Description("Where the rating came from: 1 Imported, 2 Set by hand. Set by the service.")]
        [Key(5)]
        public int SourceId { get; set; }

        [Description("Why the rating was set; required for a rating set by hand, at most 500 characters.")]
        [Key(6)]
        public string? Reason { get; set; }

        [Description("When the rating is next due a review, in UTC. Optional.")]
        [Key(7)]
        public DateTime? ReviewByDate { get; set; }

        [Description("The user who made this version. Set by the service.")]
        [Key(8)]
        public string CreatedUser { get; set; } = string.Empty;

        [Description("When this version was made. Set by the service.")]
        [Key(9)]
        public DateTime CreatedDate { get; set; }

        [Description("On the reviews due list, an open case on the key that the caller may see. Set by the service.")]
        [Key(10)]
        public int? OpenCaseId { get; set; }
    }
}