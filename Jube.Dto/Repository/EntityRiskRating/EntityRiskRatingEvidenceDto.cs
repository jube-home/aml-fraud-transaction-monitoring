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
    [Description(
        "What the platform holds about an entity key and the tier it suggests. A suggestion only: a person proposes a rating and a second person approves it.")]
    [MessagePackObject]
    public class EntityRiskRatingEvidenceDto
    {
        [Description("Closed cases on the key in a status recording an outcome.")]
        [Key(0)]
        public int ClosedCases { get; set; }

        [Description("Of those, the confirmed ones.")]
        [Key(1)]
        public int ConfirmedCases { get; set; }

        [Description("Confirmed cases closed in the last 365 days.")]
        [Key(2)]
        public int ConfirmedWithinYear { get; set; }

        [Description("UTC. When the newest confirmed case was closed.")]
        [Key(3)]
        public DateTime? NewestConfirmedDate { get; set; }

        [Description("Open cases on the key.")]
        [Key(4)]
        public int OpenCases { get; set; }

        [Description(
            "Graph hops from the key to a confirmed case; 0 when the key itself is confirmed, empty when not in a graph or not connected.")]
        [Key(5)]
        public int? DistanceToConfirmed { get; set; }

        [Description("Transactions of the key in the last 365 days that matched a sanctions entry.")]
        [Key(6)]
        public int SanctionMatches { get; set; }

        [Description("Of those, the transactions with a match to an entry that has no approved, unexpired exemption.")]
        [Key(7)]
        public int SanctionMatchesNotExempted { get; set; }

        [Description("The suggested tier: 1 Low, 2 Medium, 3 High; empty when nothing is known about the key.")]
        [Key(8)]
        public int? SuggestedTierId { get; set; }

        [Description(
            "Why that tier: 1 confirmed case within a year, 2 older confirmed case, 3 sanctions match not exempted, 4 within two hops of a confirmed case, 5 closed cases of which none was confirmed.")]
        [Key(9)]
        public List<int> FactorIds { get; set; } = [];

        [Description(
            "When evidence is read for a key, an open case on the key that the caller may see; empty when there is none or the caller may not read cases. Set by the service.")]
        [Key(10)]
        public int? OpenCaseId { get; set; }
    }
}