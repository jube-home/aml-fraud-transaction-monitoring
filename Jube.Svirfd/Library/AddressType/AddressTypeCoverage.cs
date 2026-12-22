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
    /// <summary>How many PTR blocks that are routed get a label under the served model, by basis and by class, and how many were withheld by the gate.</summary>
    public sealed record AddressTypeCoverage(
        int PtrBlocks,
        int Routed,
        int Labelled,
        int Listed,
        int Hostname,
        int Operator,
        int Withheld,
        int Residential,
        int Mobile,
        int Hosting,
        int Business);
}