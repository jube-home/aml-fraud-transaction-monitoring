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
    /// How one class's operator-basis labels fared on held-out blocks scored without their hostname. Agreement is with the
    /// operators' own naming of the block, which is a proxy for what the block is used for and not a measurement of it.
    /// Coverage is the share of held-out blocks whose hostname reads as this class that the operator evidence labelled correctly.
    /// </summary>
    public sealed record AgreementRow(
        string Class,
        int Labelled,
        int Agreed,
        double? Agreement,
        int HostnameBlocks,
        double? Coverage,
        bool Open);
}