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
    /// The address-type answer in the record: four scores from 0 to 1, a label only when the evidence supports it, and the evidence.
    /// All of it is null when nothing at all was known: null is "unknown", never "no". It describes the network the address sits in,
    /// not the person using it, and says nothing about residential proxies.
    /// </summary>
    public sealed record AddressTypeBlock(
        string? Type,
        string? Basis,
        double? Residential,
        double? Mobile,
        double? Hosting,
        double? Business,
        AddressTypeEvidence[] Evidence,
        string Model);
}