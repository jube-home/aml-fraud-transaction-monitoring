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

namespace Svirfd.AddressType
{
    /// <summary>
    /// What the scorer reads for one address, nothing else: the facts, not the snapshot they came from. Own is the class the
    /// block's own reverse-DNS name reads as; Votes and Samples say how many of its samples agreed (0 Samples is an older feed, taken as full agreement).
    /// Mix is the operator's other blocks, this block's own count already taken out. The three names are only for the evidence text.
    /// </summary>
    public readonly record struct AddressTypeFacts(
        AddressClass? Own = null,
        int Votes = 0,
        int Samples = 0,
        bool CloudListed = false,
        bool OperatorListed = false,
        bool CommunityListed = false,
        bool NameHosting = false,
        bool NameMobile = false,
        bool Shared = false,
        OperatorCounts Mix = default,
        string? CloudProvider = null,
        string? ListProvider = null,
        string? Operator = null)
    {
        /// <summary>Any list that carries a weight: a cloud range, a VPN operator or relay, the community aggregate (Tor does not).</summary>
        public bool Listed => CloudListed || OperatorListed || CommunityListed;
    }
}