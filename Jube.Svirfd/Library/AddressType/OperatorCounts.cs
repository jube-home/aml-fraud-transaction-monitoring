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

using System;

namespace Svirfd.AddressType
{
    /// <summary>How many of an operator's PTR blocks read as each class.</summary>
    public readonly record struct OperatorCounts(int Residential, int Mobile, int Hosting, int Business)
    {
        public int Total => Residential + Mobile + Hosting + Business;

        public int this[AddressClass c] => c switch
        {
            AddressClass.Residential => Residential,
            AddressClass.Mobile => Mobile,
            AddressClass.Hosting => Hosting,
            _ => Business
        };

        /// <summary>The counts with one block of the given class taken out: the block being scored must not vote for itself.</summary>
        public OperatorCounts Without(AddressClass? c)
        {
            return c switch
            {
                AddressClass.Residential => this with { Residential = Math.Max(0, Residential - 1) },
                AddressClass.Mobile => this with { Mobile = Math.Max(0, Mobile - 1) },
                AddressClass.Hosting => this with { Hosting = Math.Max(0, Hosting - 1) },
                AddressClass.Business => this with { Business = Math.Max(0, Business - 1) },
                _ => this
            };
        }
    }
}