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

using System.Diagnostics.CodeAnalysis;

namespace Svirfd.AddressType
{
    /// <summary>The four things an address's network can read as. The numbers index every four-wide array in this folder.</summary>
    public enum AddressClass
    {
        Residential = 0,
        Mobile = 1,
        Hosting = 2,
        Business = 3
    }

    public static class AddressClasses
    {
        public const int Count = 4;

        public static string Name(AddressClass c)
        {
            return c switch
            {
                AddressClass.Residential => "residential",
                AddressClass.Mobile => "mobile",
                AddressClass.Hosting => "hosting",
                _ => "business"
            };
        }

        /// <summary>
        /// The class a reverse-DNS network type counts as; null for the types that say nothing about who uses the address
        /// (Satellite, Backbone, Exchange, Tor, Unknown) and for no type at all.
        /// </summary>
        public static AddressClass? FromNetworkType(string? networkType)
        {
            return networkType switch
            {
                "Hosting" or "Cdn" => AddressClass.Hosting,
                "Residential" => AddressClass.Residential,
                "Mobile" => AddressClass.Mobile,
                "Education" or "Research" or "Enterprise" or "Government" or "Military" or "Broadcast" => AddressClass
                    .Business,
                _ => null
            };
        }

        public static bool TryParse(string? name, [NotNullWhen(true)] out AddressClass? c)
        {
            c = name switch
            {
                "residential" => AddressClass.Residential,
                "mobile" => AddressClass.Mobile,
                "hosting" => AddressClass.Hosting,
                "business" => AddressClass.Business,
                _ => null
            };
            return c is not null;
        }
    }
}