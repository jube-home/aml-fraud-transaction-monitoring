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
using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;

namespace Svirfd.Index
{
    public static class Addr
    {
        /// <summary>Parses "a.b.c.d/len" or "x::/len". Returns the family, numeric network and length.</summary>
        public static bool TryParseCidr(string cidr, out bool isV4, out uint v4, out UInt128 v6, out int len)
        {
            isV4 = false;
            v4 = 0;
            v6 = default;
            len = -1;
            var slash = cidr.IndexOf('/');
            var ipText = slash < 0 ? cidr : cidr[..slash];
            if (!IPAddress.TryParse(ipText, out var ip))
            {
                return false;
            }

            if (slash >= 0 && (!int.TryParse(cidr.AsSpan(slash + 1), out len) || len < 0))
            {
                return false;
            }

            return TryToKey(ip, out isV4, out v4, out v6, ref len);
        }

        public static IPAddress ToAddress(uint v4)
        {
            var bytes = new byte[4];
            BinaryPrimitives.WriteUInt32BigEndian(bytes, v4);
            return new IPAddress(bytes);
        }

        public static IPAddress ToAddress(UInt128 v6)
        {
            var bytes = new byte[16];
            BinaryPrimitives.WriteUInt128BigEndian(bytes, v6);
            return new IPAddress(bytes);
        }

        public static bool TryToKey(IPAddress ip, out bool isV4, out uint v4, out UInt128 v6, ref int len)
        {
            isV4 = false;
            v4 = 0;
            v6 = default;
            if (ip.IsIPv4MappedToIPv6)
            {
                ip = ip.MapToIPv4();
            }

            if (ip.AddressFamily == AddressFamily.InterNetwork)
            {
                isV4 = true;
                v4 = BinaryPrimitives.ReadUInt32BigEndian(ip.GetAddressBytes());
                if (len < 0)
                {
                    len = 32;
                }

                return len <= 32;
            }

            if (ip.AddressFamily != AddressFamily.InterNetworkV6)
            {
                return false;
            }

            v6 = BinaryPrimitives.ReadUInt128BigEndian(ip.GetAddressBytes());
            if (len < 0)
            {
                len = 128;
            }

            return len <= 128;
        }

        public static uint Block24(uint v4)
        {
            return v4 & 0xFFFFFF00u;
        }

        /// <summary>RFC 6890 and friends: addresses that can never appear as public sources.</summary>
        public static bool IsBogon(IPAddress ip)
        {
            if (ip.IsIPv4MappedToIPv6)
            {
                ip = ip.MapToIPv4();
            }

            if (ip.AddressFamily == AddressFamily.InterNetwork)
            {
                var b = ip.GetAddressBytes();
                return b[0] == 0 || b[0] == 10 || b[0] == 127 || b[0] >= 224
                       || (b[0] == 100 && (b[1] & 0xC0) == 64)
                       || (b[0] == 169 && b[1] == 254)
                       || (b[0] == 172 && (b[1] & 0xF0) == 16)
                       || (b[0] == 192 && b[1] == 0 && (b[2] == 0 || b[2] == 2))
                       || (b[0] == 192 && b[1] == 168)
                       || (b[0] == 198 && (b[1] == 18 || b[1] == 19))
                       || (b[0] == 198 && b[1] == 51 && b[2] == 100)
                       || (b[0] == 203 && b[1] == 0 && b[2] == 113);
            }

            if (ip.IsIPv6LinkLocal || ip.IsIPv6SiteLocal || ip.IsIPv6Multicast || ip.IsIPv6UniqueLocal ||
                IPAddress.IPv6Loopback.Equals(ip) || IPAddress.IPv6Any.Equals(ip))
            {
                return true;
            }

            Span<byte> v6 = stackalloc byte[16];
            ip.TryWriteBytes(v6, out _);
            return v6[0] == 0x20 && v6[1] == 0x01 && v6[2] == 0x0d && v6[3] == 0xb8; // 2001:db8::/32
        }
    }
}