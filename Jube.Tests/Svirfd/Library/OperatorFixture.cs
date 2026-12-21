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
using System.Net;
using Svirfd;
using Svirfd.Store;

namespace Jube.Test.Svirfd.Library
{
    internal static class OperatorFixture
    {
        public static void Add(SnapshotBuilder b, int octet, long asn, string name, int blocks,
            Func<int, string?> typeOf)
        {
            b.Routes.Add(($"{octet}.0.0.0/8", SnapshotBuilder.Route($"{octet}.0.0.0/8", asn)));
            b.AsnNames[asn] = new AsnInfo(name, "US");
            for (var i = 0; i < blocks; i++)
            {
                var cidr = $"{octet}.{i / 256}.{i % 256}.0/24";
                b.Ptrs.Add((cidr, new PtrInfo($"host-{i}.example.net", typeOf(i), $"{octet}.{i / 256}.{i % 256}.1")));
            }
        }

        public static Snapshot Installed(SnapshotBuilder b)
        {
            var s = b.Build();
            new IndexStore().Set(s);

            return s;
        }

        public static IpResponse Resolve(Snapshot s, string ip)
        {
            return Lookup.Resolve(s, IPAddress.Parse(ip));
        }
    }
}