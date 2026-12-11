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

using System.Text.RegularExpressions;

namespace Svirfd
{
    /// <summary>
    /// What an operator's registered name says about its business. A network that calls itself a data centre, a host, a colocation
    /// or a VPS provider is a hosting network, whatever its reverse DNS looks like, and the names are the registries' own (the RIPE
    /// asnames file), so no extra source is involved. Words that mean something else as often (net, internet, web, telecom) are left out: on the same sample they added 3, 7 and 2 hosting names and 73, 81 and 2 wrong ones.
    /// The npm port (svirfd-js/src/operatorName.ts) holds the same patterns.
    /// </summary>
    public static partial class OperatorName
    {
        // Substrings, because registry handles run words together (JOESDATACENTER): data centre, hosting (but not ghosting), colocation, web host.
        // Word ends and whole words, so that Colorado is not a colocation: a name ending in host or colo (VIETNAMHOST, zColo), and the words
        // host, vps, hoster, virtual machine(s), dedicated server(s), server(s), server farm. "cloud" joined after a 2,300-name sample: it caught 32 more of the model's hosting names for 2 wrong ones. "host" at the start of a word (HostRoyale, HostPapa, HOSTKEY, Hostwinds) joined on 2026-11-01 after
        // reading the 60 largest names it adds (scripts/hosting-name-candidates.sh): all hosts but Hostmaster, Ukraine's domain registry, which is left out with hostel, hostess, hostage and hostile.
        [GeneratedRegex(
            @"data\s?cent(?:er|re)s?|(?<!g)hosting|colocation|web\s?host|\w{3,}host\b|\bhost\b|\w*colo\b|\b(?:vps|hoster)\b|virtual\s+machines?|dedicated\s+servers?|servers?\b|cloud|\bserver\s?farm\b|\bhost(?!ess|age|el|ile|master)\w*",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
        private static partial Regex Hosting();

        // Satellite operators by the name they register under: Starlink and its parent SpaceX, Viasat, Hughes, OneWeb, Telesat, Iridium,
        // Inmarsat, Globalstar, Intelsat, Eutelsat, SES's O3b, and the words satellite and VSAT, as whole words. Read from the display name
        // only, never the handle (STARLINK-AS is a Russian ISP, VIASAT-AS a Ukrainian TV company); a name that is a broadcaster, a radio or a
        // tracking business is not an access network. Measured on the RIPE names file: 176 matches, 13 excluded by the second pattern.
        [GeneratedRegex(
            @"\b(?:starlink|spacex|space\s+exploration\s+technologies|viasat|hughes\s?net(?:work)?|hughesnet|oneweb|telesat|iridium|inmarsat|globalstar|intelsat|eutelsat|o3b|ses\s+astra|thuraya|yahsat|skylogic|speedcast|kymeta|satcom|vsat|satellites?)\b",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
        private static partial Regex Satellite();

        [GeneratedRegex(
            @"radio|gannett|tracking|broadcast|television|\btv\b|newspaper|tennessean",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
        private static partial Regex NotSatellite();

        /// <summary>True when the operator's display name (without its handle) names a satellite operator.</summary>
        public static bool LooksLikeSatellite(string? displayName)
        {
            return !string.IsNullOrWhiteSpace(displayName) && Satellite().IsMatch(displayName) &&
                   !NotSatellite().IsMatch(displayName);
        }

        // Mobile operators by the name they register under: the word mobile (T-Mobile, Mobile TeleSystems), mobily, movil(es), cellular,
        // celular, GSM and LTE, as whole words, from the display name only. Not "wireless", which is as often a fixed-wireless ISP, and not
        // "mobil" alone (ExxonMobil). A name that is a mobile software, solutions, media or school business is not a carrier. Measured on the
        // RIPE names file: 304 matches, 28 excluded by the second pattern; what remains is carriers and their brands, with some small mobile data businesses.
        [GeneratedRegex(
            @"\b(?:mobile|mobily|movil|moviles|cellular|celular|gsm|lte)\b",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
        private static partial Regex Mobile();

        [GeneratedRegex(
            @"solutions?|school|video|health|technolog|business|software|\bapps?\b|media|marketing|games?|ventures|advertis|payments|computing|devices|entertainment|content|consult|digital|labs?\b|trimble|perfecto|hospital|county|university|college|church",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
        private static partial Regex NotMobile();

        /// <summary>True when the operator's display name (without its handle) names a mobile operator. The operator may run fixed lines as well.</summary>
        public static bool LooksLikeMobile(string? displayName)
        {
            return !string.IsNullOrWhiteSpace(displayName) && Mobile().IsMatch(displayName) &&
                   !NotMobile().IsMatch(displayName);
        }

        /// <summary>True when the registered name or handle names a hosting business.</summary>
        public static bool LooksLikeHosting(string? registeredName)
        {
            return !string.IsNullOrWhiteSpace(registeredName) && Hosting().IsMatch(registeredName);
        }
    }
}