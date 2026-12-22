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
    /// <summary>Which classes may carry a label whose strongest evidence is the operator (its name or its mix): those that agreed with hostnames often enough on held-out blocks.</summary>
    public readonly record struct AddressTypeGate(bool Residential, bool Mobile, bool Hosting, bool Business)
    {
        public static readonly AddressTypeGate Open = new(true, true, true, true);
        public static readonly AddressTypeGate Closed = new(false, false, false, false);

        public bool Allows(AddressClass c)
        {
            return c switch
            {
                AddressClass.Residential => Residential,
                AddressClass.Mobile => Mobile,
                AddressClass.Hosting => Hosting,
                _ => Business
            };
        }
    }
}