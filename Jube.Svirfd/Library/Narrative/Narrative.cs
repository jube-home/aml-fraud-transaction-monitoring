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
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json.Serialization;
using Svirfd.Store;

namespace Svirfd.Narrative
{
    /// <summary>
    /// The narrative for one record: a headline and its groups, in reading order, each a list of paragraphs. Groups the record
    /// holds nothing for are left out. Version changes whenever a sentence or the shape changes, so a consumer can cache by
    /// (prefix, as_of, version).
    /// </summary>
    public sealed record NarrativeDto(string Headline, List<NarrativeGroup> Groups, int Version)
    {
        /// <summary>The paragraphs of one group by its id or title ("location" or "Location"); empty when the record has none.</summary>
        public string[] Group(string name)
        {
            return Groups.FirstOrDefault(g => string.Equals(g.Id, name, StringComparison.OrdinalIgnoreCase))
                ?.Paragraphs ?? [];
        }
    }

    /// <summary>One group of a narrative: a stable lowercase id (identity, network, routing, registry, location, privacy, cloud, observed, density, caveats), its title, and its paragraphs.</summary>
    public sealed record NarrativeGroup(string Id, string Title, string[] Paragraphs);

    /// <summary>
    /// A deterministic explanation of a record, in the shape of Jube's Exhaustive Narrative : facts derived once, a static
    /// rule per group returning paragraphs, a headline on top. Every sentence renders named fields under a named rule and
    /// nothing is invented; what the record does not claim is said out loud. Golden tests hold the text.
    /// </summary>
    public static class Narrative
    {
        public const int
            Version = 4; // 4: the Identity group says when the ASN's domain looks like a customer's; 3: groups are an ordered list of {id, title, paragraphs}; 2: the Density group and its caveats

        /// <summary>
        /// Renders a record to prose: a headline and one list of paragraphs per group, in reading order. Pure: the same record and date always give the same text, which the golden files pin, and the npm port renders identically.
        /// </summary>
        public static NarrativeDto Render(IpResponse r, DateOnly? today = null)
        {
            var f = NarrativeFacts.Build(r, today ?? DateOnly.FromDateTime(DateTime.UtcNow));
            var groups = new List<NarrativeGroup>();
            Add(groups, "Identity", NarrativeRules.Identity(f));
            Add(groups, "Network", NarrativeRules.Network(f));
            Add(groups, "Routing", NarrativeRules.Routing(f));
            Add(groups, "Registry", NarrativeRules.Registry(f));
            Add(groups, "Location", NarrativeRules.Location(f));
            Add(groups, "Privacy", NarrativeRules.Privacy(f));
            Add(groups, "Cloud", NarrativeRules.Cloud(f));
            Add(groups, "Observed", NarrativeRules.Observed(f));
            Add(groups, "Density", NarrativeRules.Density(f));
            Add(groups, "Caveats", NarrativeRules.Caveats(f));
            return new NarrativeDto(NarrativeRules.Headline(f), groups, Version);
        }

        /// <summary>
        /// A group appears only when it has something to say.
        /// </summary>
        private static void Add(List<NarrativeGroup> groups, string title, List<string> paragraphs)
        {
            if (paragraphs.Count > 0)
            {
                groups.Add(new NarrativeGroup(title.ToLowerInvariant(), title, [.. paragraphs]));
            }
        }
    }

    [JsonSerializable(typeof(NarrativeDto))]
    [JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
    public partial class NarrativeJsonContext : JsonSerializerContext;

    /// <summary>What the rules read: the response plus the handful of values derived from it once.</summary>
    public sealed class NarrativeFacts
    {
        public required IpResponse R { get; init; }
        public required DateOnly Today { get; init; }
        public required string? OrgName { get; init; }
        public required OriginBlock? Primary { get; init; }
        public required MeasuredCity? FastestProbe { get; init; }
        public required bool SampledElsewhere { get; init; }
        public required string? HostCountrySuffix { get; init; }
        public required string? CityCountry { get; init; }
        public required List<(string Source, string Country)> Countries { get; init; }
        public required bool CgnatName { get; init; }

        public string? NetType => R.Connection.NetworkType;
        public bool Mobile => R.Connection.Mobile == true;
        public bool? Hosting => R.Privacy.Hosting;
        public string? RegCountry => R.Registry?.Country;
        public string? Src => R.Location.CitySource;
        public string Conf => R.Location.CityConfidence;
        public string Kind => R.Location.Kind;

        public bool CountryDisagree =>
            Countries.Select(c => c.Country).Distinct(StringComparer.OrdinalIgnoreCase).Count() > 1;

        /// <summary>
        /// Gathers the facts the rules share (organisation name, primary origin, fastest probe, the countries each source names) so every rule reads a named fact instead of digging in the record.
        /// </summary>
        /// <summary>Whether the record's city is the probes' overlap (the nearest probe was too slow to name one), not that probe's city.</summary>
        public static bool FromEstimate(IpResponse r, MeasuredBlock? m) =>
            m is { Estimate: { City: not null } e } && r.City == e.City && Lookup.CityFromEstimate(m.RttMs, e.City) &&
            r.Location.Evidence?.Any(x => x.Source == "datacentre") != true;

        public static NarrativeFacts Build(IpResponse r, DateOnly today)
        {
            var orgName = r.Asn?.Name;
            if (orgName is not null)
            {
                // Registry names sometimes repeat the handle as the first word ("Clouvider Clouvider Limited").
                var w = orgName.Split(' ', 3);
                if (w.Length >= 2 && string.Equals(w[0], w[1], StringComparison.OrdinalIgnoreCase))
                {
                    orgName = string.Join(' ', w.Skip(1));
                }
            }

            var primary = r.Routing?.Origins.MaxBy(origin => origin.Peers);
            var m = r.Location.Measured;
            var fastest = m?.ProbesByRtt.Where(p => p.Rtt > 0).MinBy(p => p.Rtt);
            var countries = new List<(string, string)>();
            if (r.Registry?.Country is { } rc)
            {
                countries.Add(("registry", rc));
            }

            if (r.Asn?.Country is { } ac)
            {
                countries.Add(("asn", ac));
            }

            // A probe's country counts as evidence only when it was near the block (the same ceiling the city rung uses).
            if (fastest is { Country: { } pc, Rtt: < Lookup.MaxMeasuredRttMs })
            {
                countries.Add(("probe", pc));
            }

            if (r.Observed is { Countries.Length: > 0 } o)
            {
                countries.Add(("observed", o.Countries[0].Country));
            }

            var h = r.Hostname;
            var suffix = h?.Split('.').LastOrDefault();
            string? cityCountry = null;
            if (r.Location.CitySource is { } src && src.EndsWith("Feed", StringComparison.Ordinal))
            {
                var hit = r.Lists.FirstOrDefault(l =>
                    l.Region is not null && r.City is not null && l.Region.Contains(r.City, StringComparison.Ordinal));
                cityCountry = hit?.Region?.Split('/')[0];
            }
            else if (Lookup.IsPtrSource(r.Location.CitySource))
            {
                cityCountry =
                    r.Location.Country; // the hostname's place was kept only because it lies in the registry country
            }
            else
            {
                cityCountry = r.Location.CitySource switch
                {
                    "tracerouteMeasured" when FromEstimate(r, m) => m!.Estimate!.Country,
                    "tracerouteMeasured" when m is { ProbesByRtt.Length: > 0 } => m.ProbesByRtt[0].Country,
                    _ when r.Location.Hub is { } hub => hub.Country,
                    { } regionSrc when regionSrc.EndsWith("Region", StringComparison.Ordinal) =>
                        r.Location
                            .Country, // a cloud region's city is in the region's country, which the record already carries
                    _ => cityCountry
                };
            }

            return new NarrativeFacts
            {
                R = r,
                Today = today,
                OrgName = orgName,
                Primary = primary,
                FastestProbe = fastest,
                SampledElsewhere = h is not null && r.HostnameSampledFrom is not null && r.HostnameSampledFrom != r.Ip,
                HostCountrySuffix = suffix is { Length: 2 } ? suffix.ToUpperInvariant() : null,
                CityCountry = cityCountry,
                Countries = countries,
                CgnatName = r.Connection.Shared
            };
        }
    }

    /// <summary>One method per group. The sentences live here and nowhere else, so a change of voice is a change in one file.</summary>
    public static class NarrativeRules
    {
        private static readonly Dictionary<string, string> netKind = new(StringComparer.Ordinal)
        {
            ["mobile"] = "a mobile subscriber pool", ["residential"] = "a residential subscriber pool",
            ["hosting"] = "hosting",
            ["cdn"] = "a content delivery network", ["education"] = "an academic network",
            ["government"] = "a government network",
            ["military"] = "a military network", ["enterprise"] = "a corporate network",
            ["satellite"] = "a satellite access network",
            ["research"] = "a research network", ["backbone"] = "backbone infrastructure",
            ["exchange"] = "an internet exchange",
            ["broadcast"] = "a broadcast network", ["tor"] = "a Tor node"
        };

        private static readonly Dictionary<string, string> rir = new(StringComparer.OrdinalIgnoreCase)
        {
            ["ripencc"] = "RIPE NCC", ["arin"] = "ARIN", ["apnic"] = "APNIC", ["lacnic"] = "LACNIC",
            ["afrinic"] = "AFRINIC"
        };

        private static string ConfWord(string conf)
        {
            return conf switch
            {
                "high" => "with high confidence",
                "medium" => "with moderate confidence",
                "low" => "with low confidence",
                "prior" => "as a prior only",
                _ => ""
            };
        }

        private static string Country(string? cc)
        {
            return CountryNames.Of(cc);
        }

        private static string N(long x)
        {
            return x.ToString("N0", CultureInfo.InvariantCulture);
        }

        /// <summary>How the source of a stated city reads in a sentence.</summary>
        private static string SourceName(string? source)
        {
            return source switch
            {
                "ptrHostname" => "the block's reverse DNS label",
                "ptrLabel" => "the measured place of the block's reverse DNS label",
                "icloudRelayFeed" => "Apple's relay feed",
                "traceroutePrefixHub" => "the routers seen in this prefix",
                "tracerouteAsnHub" => "the operator's routers",
                not null when source.EndsWith("Region", StringComparison.Ordinal) => "the provider's published region",
                not null when source.EndsWith("Feed", StringComparison.Ordinal) => "the operator's published list",
                _ => "another source"
            };
        }

        private static int RadiusBound(double rttMs)
        {
            return Lookup.RadiusKm(rttMs, 25);
        }

        private static string Ms(double x)
        {
            return x.ToString("0.##", CultureInfo.InvariantCulture);
        }

        /// <summary>"8,192 addresses" for an IPv4 prefix; IPv6 is stated by length, since the count means nothing to a reader.</summary>
        public static string PrefixSize(string cidr)
        {
            var slash = cidr.IndexOf('/');
            if (slash < 0 || !int.TryParse(cidr.AsSpan(slash + 1), out var len))
            {
                return cidr;
            }

            if (cidr.Contains(':'))
            {
                return $"a /{len}";
            }

            return N(1L << Math.Clamp(32 - len, 0, 32)) + " addresses";
        }

        /// <summary>Light in fibre covers about 200 km a millisecond one way, so a round trip of r ms bounds the distance at about 100 r km.</summary>
        public static int KmBound(double rttMs)
        {
            return Lookup.RadiusKm(rttMs, 25);
        }

        public static string YearsSince(DateOnly d, DateOnly today)
        {
            var years = (today.DayNumber - d.DayNumber) / 365.25;
            return years < 1 ? "this year" : years < 2 ? "a year ago" : $"{(int)years} years ago";
        }

        public static string Headline(NarrativeFacts f)
        {
            var r = f.R;
            if (r.Bogon)
            {
                return
                    $"{r.Ip} is not a public internet address: it falls in {r.Special ?? "a reserved or private range"}.";
            }

            var who = f.OrgName ?? r.Asn?.Asn ?? "an unrouted range";
            var kind = f.NetType is { } nt && netKind.TryGetValue(nt, out var k) ? k : null;
            if (r.Privacy.Tor == true)
            {
                kind = "a Tor exit";
            }
            else if (r.Privacy.Relay == true)
            {
                kind = r.Privacy.Service == "Cloudflare WARP"
                    ? "a Cloudflare WARP egress"
                    : "an iCloud Private Relay egress";
            }
            else if (r.Privacy.Vpn == true)
            {
                kind = $"a {r.Privacy.Service} VPN exit";
            }
            else if (r.Cloud is not null)
            {
                kind = r.Cloud.Provider.Contains("cloud", StringComparison.OrdinalIgnoreCase)
                    ? $"{r.Cloud.Provider} address space"
                    : $"{r.Cloud.Provider} cloud address space";
            }
            else if (r.Lists.FirstOrDefault(l => l.Category == "satellite") is { } sat)
            {
                kind = $"{sat.Provider} satellite access";
            }

            kind ??= f.Hosting == true ? "hosting" : "network of unstated kind";
            var where = Country(f.CityCountry ?? r.Location.Country ?? f.RegCountry);
            var loc = f.Kind == "anycast"
                ? "served from many places at once"
                : f.Src is "upstreamCountryPrior" or "nameCountryPrior"
                    ? $"most likely in {where}, with {r.City} as an estimate"
                    : f.Src == "dataCentrePrior"
                        ? $"in {where}, most likely at a data centre in {r.City} (a guess)"
                        : f.Src is "countryPrior" or "asnHubFrequencyPrior"
                            ? $"in {where}, with {r.City} as a default"
                            : f.Src == "measuredEstimatePrior"
                                ? $"in {where}, with {r.City} as an estimate from round trips"
                                : r.City is not null && f.Conf is "high" or "medium" or "low"
                                    ? $"in or near {r.City}, {where}"
                                    : $"in {where}, city not claimed";
            return $"{who}: {kind}, {loc}.";
        }

        public static List<string> Identity(NarrativeFacts f)
        {
            var r = f.R;
            var o = new List<string>();
            if (r.Bogon)
            {
                o.Add($"{r.Ip} is not routed on the public internet. " + (r.Special is not null
                    ? $"IANA lists it as {r.Special}."
                    : "It is a private or reserved range, so nothing below applies."));
                return o;
            }

            if (r.Hostname is { } h)
            {
                var kind = f.NetType is { } nt && netKind.TryGetValue(nt, out var k) ? k : null;
                var s = $"The reverse DNS name {h}";
                if (f.SampledElsewhere)
                {
                    s +=
                        $" was sampled from {r.HostnameSampledFrom} in the same routed block, not from this address itself";
                }

                s += kind is not null
                    ? f.SampledElsewhere ? $", and its labels read as {kind}" : $" reads as {kind}"
                    : f.SampledElsewhere
                        ? ", and its labels give no clue to the network's kind"
                        : " gives no clue to the network's kind";
                o.Add(s + ".");
                if (r.Connection.SampleHostnameAt is { } sampledAt)
                {
                    o.Add(
                        $"The name was read from the resolver on {Day(sampledAt)}; operators rename, so it is evidence about that day.");
                }

                if (f is { HostCountrySuffix: { } cc, RegCountry: { } rc } &&
                    !string.Equals(cc, rc, StringComparison.OrdinalIgnoreCase) && cc != "UK")
                {
                    o.Add(
                        $"Its domain ends in .{cc.ToLowerInvariant()} while the registry places the range in {Country(rc)}; the name is the operator's choice and not a location.");
                }

                if (r.Asn is { Domain: { } dom, DomainMatchesOperator: false } asnB)
                {
                    o.Add(
                        $"The domain reported with the network, {dom}, is read from that reverse DNS name and does not resemble the operator's name{(asnB.Name is { } on ? $", {on}" : "")}, so it is probably a customer's and not the operator's own.");
                }

                if (f.CgnatName)
                {
                    o.Add(
                        "The name marks the pool as carrier-grade NAT: many subscribers share this address at the same moment, so anything attached to it, a location or a reputation, applies to all of them at once.");
                }
            }
            else
            {
                o.Add("No reverse DNS name is published for this block, so the hostname says nothing about its use.");
            }

            return o;
        }

        public static List<string> Network(NarrativeFacts f)
        {
            var r = f.R;
            var o = new List<string>();
            if (r.Bogon)
            {
                return o;
            }

            if (r.Asn is null)
            {
                o.Add(
                    "No route for this address is visible at the public collectors, so no operator can be named: the address is allocated but not announced, or is announced only in places the collectors do not see.");
                return o;
            }

            var s = $"It is announced by {r.Asn.Asn}";
            s += f.OrgName is not null ? $", {f.OrgName}" : ", whose registry name is not published";
            if (r.Asn.Country is not null)
            {
                s += $", registered in {Country(r.Asn.Country)}";
            }

            o.Add(s + $", as the prefix {r.Asn.Route} ({PrefixSize(r.Asn.Route)}).");
            if (f is { Mobile: true, NetType: null })
            {
                o.Add(
                    "The operator's registered name marks it as a mobile network. It may run fixed lines as well, so the name alone cannot say that this block is handsets; if it is, the address is at the carrier's packet gateway and a city for it describes the gateway, never the phone.");
            }
            else if (f.Mobile)
            {
                o.Add(
                    "A mobile pool is addressed at the carrier's packet gateway, and carriers run only a few of those nationally, so the handset using it can be anywhere in the carrier's footprint; a city for such an address describes the gateway, never the phone.");
            }
            else if (f.NetType == "satellite")
            {
                o.Add(
                    "A satellite subscriber's address belongs to the operator's ground point of presence, not to the dish: the dish can be hundreds of kilometres away, including offshore, and any city for the address is the point of presence.");
            }
            else if (f.Hosting == true && r.Cloud is null or { Basis: "asn" or "ptr" })
            {
                o.Add(
                    f.R.Location.CitySource is null ||
                    f.R.Location.CitySource.EndsWith("Prior", StringComparison.Ordinal)
                        ? "The name marks it as hosting, so the traffic is a server's, not a person's."
                        : "The name marks it as hosting, so the traffic is a server's, not a person's, and the location is the data centre's.");
            }

            return o;
        }

        public static List<string> Routing(NarrativeFacts f)
        {
            var r = f.R;
            var o = new List<string>();
            if (r.Bogon || r.Routing is null || f.Primary is null)
            {
                return o;
            }

            var p = f.Primary;
            var seen = $"visible to {p.Peers} collector peers";
            var up = p.Upstream is { } u
                ? $", reaching the rest of the internet through {p.UpstreamName ?? "AS" + u}"
                : "";
            if (r.Routing.Moas)
            {
                var others = r.Routing.Origins.Where(x => !ReferenceEquals(x, p))
                    .Select(x => $"{x.Name ?? "AS" + x.Asn} ({x.Peers} peers)");
                o.Add(
                    $"The prefix is announced by more than one origin: {p.Name ?? "AS" + p.Asn} ({seen}) and also {string.Join(", ", others)}. Multiple origins are usually deliberate: a customer announcing with its own and its provider's number, an exchange point, or anycast. Short-lived ones are most often route instability; a hijack is the rare case.");
            }
            else
            {
                o.Add($"The route is {seen}{up}.");
            }

            o.Add(p.Rpki switch
            {
                "valid" =>
                    "A published ROA authorises this origin for the prefix, so the announcement is RPKI-valid: the holder has said in the registry that this network may announce it.",
                "invalid" =>
                    "A ROA covers this prefix but none authorises this origin, so the announcement is RPKI-invalid. The registries built RPKI as protection against misconfiguration more than against attack, and most invalids are a stale or missing ROA after a change of provider; a hijack is the rare case. Networks that filter invalid routes will not carry this one.",
                _ => "No ROA covers this prefix, so RPKI says nothing either way about who may announce it."
            });
            return o;
        }

        public static List<string> Registry(NarrativeFacts f)
        {
            var r = f.R;
            var o = new List<string>();
            if (r.Bogon)
            {
                return o;
            }

            if (r.Registry is null)
            {
                o.Add(
                    "No registry delegation covers this address, which for a public address is unusual and worth checking against the RIR directly.");
                return o;
            }

            var reg = r.Registry;
            var s = $"{(rir.TryGetValue(reg.Rir, out var rn) ? rn : reg.Rir)} records {reg.Range} as {reg.Status}";
            if (reg.Country is not null)
            {
                s += $" to a holder in {Country(reg.Country)}";
            }

            if (reg.Allocated is { } a)
            {
                s += $", {YearsSince(a, f.Today)}";
            }

            o.Add(s + (f.RegCountry is null
                ? ". The registry names no country for it, so the allocation says nothing about where the addresses are used."
                : ". The registries define that country as the holder's, not where the addresses are used, so on its own it is a weak location."));
            if (r.Routing is not null && r.Routing.Prefix != reg.Range)
            {
                o.Add(
                    $"The announced prefix {r.Routing.Prefix} is a part of that allocation, so the operator has carved the block up for routing; the registry country applies to the whole allocation, not to this part in particular.");
            }

            if (!f.CountryDisagree)
            {
                return o;
            }

            var label = new Dictionary<string, string>
            {
                ["registry"] = "the registry allocation", ["asn"] = "the origin network's registration",
                ["probe"] = "the nearest probe", ["observed"] = "traceroutes"
            };
            var parts = f.Countries.Select(c => $"{label[c.Source]} says {Country(c.Country)}");
            o.Add(
                $"The sources do not agree on the country: {string.Join("; ", parts)}. For a global network that is normal, since an allocation to one country is routed wherever the operator has presence; measured evidence, where it exists, is the one to trust.");

            return o;
        }

        public static List<string> Location(NarrativeFacts f)
        {
            var o = LocationCore(f);
            var r = f.R;
            if (r.Location.Evidence?.FirstOrDefault(e => e.Source == "datacentre") is { } dc)
            {
                o.Add($"{dc.Detail}, so the block is placed there.");
            }

            if (r.Location.Corroboration is { } c && r.City is not null)
            {
                o.Add(c.Result == "agrees"
                    ? $"A traceroute that reached this block, with its fastest answer from {c.MeasuredCity} in {Ms(c.RttMs)} ms, agrees: it puts the block {c.DistanceKm} km from {r.City}, within what the two can tell apart, so the confidence is raised a notch."
                    : $"The place first given, {c.StatedCity} ({SourceName(c.StatedSource)}), cannot be right: a traceroute that reached this block answered from {c.MeasuredCity} in {Ms(c.RttMs)} ms, which puts the block within about {RadiusBound(c.RttMs)} km of {c.MeasuredCity} (allowing {Lookup.ProbeSnapKm} km for the probe's own position), and {c.StatedCity} is {c.DistanceKm} km from there. The measured place is used instead.");
            }
            else if (f.Src == "tracerouteMeasured" && r.City is not null &&
                     !NarrativeFacts.FromEstimate(r, r.Location.Measured))
            {
                o.Add(
                    "No other source names a city for this block, so the measurement is the only evidence: a thin basis, stated at the confidence its round trip supports.");
            }

            return o;
        }

        /// <summary>A population in words a person can read: "10.6 million", "450,000".</summary>
        private static string People(long n) =>
            n >= 1_000_000
                ? (n / 1_000_000.0).ToString("0.#", CultureInfo.InvariantCulture) + " million"
                : (Math.Round(n / 10_000.0) * 10_000).ToString("N0", CultureInfo.InvariantCulture);

        private static List<string> LocationCore(NarrativeFacts f)
        {
            var r = f.R;
            var o = new List<string>();
            if (r.Bogon)
            {
                return o;
            }

            var src = f.Src;
            var city = r.City;
            var m = r.Location.Measured;
            var hub = r.Location.Hub;
            var rc = Country(f.RegCountry);
            if (f.Kind == "anycast")
            {
                o.Add(
                    $"Probes far apart each reached this address faster than light could cross the distance between them, so it cannot be in one place: it is anycast, served from many sites at once, and has no single city. The country, {rc}, is only where the allocation's holder is registered.");
                return o;
            }

            if (src == "icloudRelayFeed")
            {
                o.Add(
                    $"Apple publishes this address in its iCloud Private Relay egress feed for {city}. The relay picks an egress from a pool for the user's coarse area, or only for their country and time zone if they chose that, so the person behind it is somewhere in that area and nothing finer can be said.");
                return o;
            }

            if (f.Kind == "satellitePop" && src is not null && src.EndsWith("Feed", StringComparison.Ordinal))
            {
                var provider = r.Lists.FirstOrDefault(l => l.Category == "satellite")?.Provider ?? "The operator";
                o.Add(
                    $"{provider} places this range at its {city} ground point of presence in its self-published geofeed. The dish using the address can be hundreds of kilometres from that point, including offshore, and the feed's city label is itself approximate, so the city is stated {ConfWord(f.Conf)} and the radius is wide.");
                return o;
            }

            if (src is not null && src.EndsWith("Feed", StringComparison.Ordinal) && f.Kind == "vpnExit")
            {
                var vpn = r.Lists.FirstOrDefault(l => l.Category == "vpn")?.Provider ?? "The operator";
                o.Add(
                    $"{vpn} lists this address as one of its VPN servers, in {city}. That is where the exit is, in the operator's own published server list, not where the people using it are; the registry country, {rc}, is the company's. Medium confidence, because it is the operator's word and not a measurement.");
                return o;
            }

            if (src == "cloudflareFeed" && (r.Cloud is not null || r.Privacy.Relay == true))
            {
                o.Add(
                    $"Cloudflare places this range in {city} in its self-published geofeed (the RFC 8805 format operators use to tell geolocation services where their addresses are). Cloudflare announces its ranges from many places, so that is the place it gives the range, at medium confidence, and not proof that the traffic is there; the registry country, {rc}, is the company's.");
                return o;
            }

            if (src is not null && src.EndsWith("Feed", StringComparison.Ordinal) && r.Cloud is not null)
            {
                o.Add(
                    $"{r.Cloud.Provider} places this range in {city} in its self-published geofeed (the RFC 8805 format operators use to tell geolocation services where their addresses are), so the machine is in a data centre there with high confidence; the registry country, {rc}, is the company's, not the machine's.");
                return o;
            }

            if (src is not null && src.EndsWith("Region", StringComparison.Ordinal) && r.Cloud is not null)
            {
                o.Add(
                    $"{r.Cloud.Provider} publishes this range for its {r.Cloud.Region} region, which is {city}; the machine is in a data centre there with high confidence. The registry country, {rc}, is the company's, not the machine's.");
                return o;
            }

            switch (src)
            {
                case "ptrLabel":
                    o.Add(
                        $"The block's reverse DNS carries a site label, the operator's own name for the site serving these addresses. The label is a code no table of places reads, so blocks that carry it were measured: at least two were within a few milliseconds of probes in or near {city}, and they agreed. That is a measurement of the label, not of this block, and it places the serving site, which its users can be some way from; it is kept only because it lies in the registry country, {rc}, and the city is stated {ConfWord(f.Conf)}.");
                    return o;
                case "ptrHostname":
                    o.Add(
                        $"The block's reverse DNS names {city}: the operator's own label for the site serving these addresses, read the way router names are read (an airport code or a city name in the host name) and kept only because it lies in the registry country, {rc}. It is the operator's word, not a measurement, so the city is stated {ConfWord(f.Conf)}.");
                    return o;
            }

            if (m is not null)
            {
                var fastest = f.FastestProbe;
                switch (src)
                {
                    case "tracerouteMeasured" when NarrativeFacts.FromEstimate(r, m):
                        o.Add(
                            $"The nearest of the {m.Probes} probes that reached this block was in {m.City}, with a round trip of {Ms(m.RttMs)} ms, which puts the block within about {KmBound(m.RttMs)} km of {m.City}: too far to name a city from that probe alone, so {m.City} is listed as the nearest probe and is not the block's city. The place shown, {r.City}, is where the round trips of all the probes overlap (see below), stated {ConfWord(f.Conf)}.");
                        if (m.Depth > 0)
                        {
                            o.Add(
                                $"The traces went {m.Depth} hops past the operator's edge before answering, so they reached the block itself rather than its border.");
                        }

                        break;
                    case "tracerouteMeasured":
                        o.Add(
                            $"Traceroutes toward this block from {m.Probes} probes in {(fastest is not null ? Country(fastest.Country) : rc)} reached it. The fastest answer came from {m.City} in {Ms(m.RttMs)} ms, which puts the block within about {KmBound(m.RttMs)} km of {m.City}: light in fibre covers about 100 km per millisecond of round trip, and real paths are slower, so the true distance is usually well inside that bound. The city is stated {ConfWord(f.Conf)} because the probe's own position comes from a vote among commercial geolocation databases, snapped to the nearest data-centre city within 30 km.");
                        if (m.Depth > 0)
                        {
                            o.Add(
                                $"The traces went {m.Depth} hops past the operator's edge before answering, so they reached the block itself rather than its border.");
                        }

                        break;
                    default:
                        switch (f.Kind)
                        {
                            case "measuredUnreachable":
                            {
                                var edges = m.ProbesByRtt.Where(p => p.LastHop is not null).Select(p => p.LastHop!)
                                    .Distinct()
                                    .Order(StringComparer.Ordinal).ToArray();
                                o.Add(
                                    $"Traceroutes toward this block from {m.Probes} probes in {rc} all entered the operator's network and stopped at its edge{(edges.Length > 0 ? $" ({string.Join(", ", edges)})" : "")}; the target did not answer. Nothing was learned about where inside the operator's network the block sits, so no city is claimed.");
                                if (fastest is not null)
                                {
                                    o.Add(
                                        $"The fastest probe to reach that edge was in {fastest.City} at {Ms(fastest.Rtt)} ms, which locates the edge, not the block behind it.");
                                }

                                break;
                            }
                            case "measuredDistant":
                            {
                                o.Add(
                                    $"Traceroutes toward this block from {m.Probes} probes reached it, but the fastest answer, from {fastest?.City ?? m.City}, took {Ms(m.RttMs)} ms. A round trip that long means no probe was near the block, so the probe's city says nothing about where the block is{(r.City is not null && NarrativeFacts.FromEstimate(r, m) ? $"; the place shown, {r.City}, is where the round trips of all the probes overlap (below), an estimate stated {ConfWord(f.Conf)}." : " and no city is claimed from it.")}");
                                break;
                            }
                            case "measuredEdgeOnly":
                            {
                                o.Add(r.City is null
                                    ? $"Traceroutes from {m.Probes} probes got into the operator's network but none reached the block itself, so they place nothing, and no city is claimed."
                                    : $"Traceroutes from {m.Probes} probes got into the operator's network but none reached the block itself, so they place nothing; the city above comes from another source and is stated {ConfWord(f.Conf)}.");
                                break;
                            }
                        }

                        break;
                }

                if (m.Estimate is { } e)
                {
                    o.Add(NarrativeFacts.FromEstimate(r, m)
                        ? $"Drawing each probe's round trip as the farthest the block can be from it, the {e.Probes} discs overlap around {e.City}, within about {e.RadiusKm} km. That is an estimate from distance alone, and it is the place shown because no probe was near enough to name a city."
                        : $"Drawing each probe's round trip as the farthest the block can be from it, the {e.Probes} discs overlap {(e.City is not null ? $"around {e.City}" : "in one area")}, within about {e.RadiusKm} km. That is an estimate from distance alone, stated beside the measured city and not in place of it.");
                    if (e.Cities is { Length: > 0 } biggest)
                    {
                        var names = string.Join(", ",
                            biggest.Take(3).Select(c => $"{c.City} (about {People(c.Population)})"));
                        o.Add(
                            $"The largest {(biggest.Length == 1 ? "city" : "cities")} inside that overlap {(biggest.Length == 1 ? "is" : "are")} {names}. That ranks the places the block can be by how many people live there: where a block of this kind is most likely to be, not where it was found.");
                    }
                }
            }

            if (hub is not null && hub.Source == "ptrHint" && src is "traceroutePrefixHub" or "tracerouteAsnHub")
            {
                var scope = src == "traceroutePrefixHub"
                    ? "The routers inside this very prefix"
                    : "The operator's routers";
                o.Add(
                    $"{scope} carry {hub.City} in their reverse DNS names, the airport code or city name operators use to label a site, and the round trips from every probe that saw them agree with that place. This is PTR inference: the city is the operator's own label, checked against the physics, not a measurement of the block, and it is stated {ConfWord(f.Conf)}.");
            }
            else if (hub is not null && src == "traceroutePrefixHub")
            {
                var pool = f.NetType is "mobile" or "residential"
                    ? ", and for a subscriber pool it is the serving site rather than the subscriber."
                    : ".";
                o.Add(
                    $"Router addresses inside this very prefix answered traceroute probes from {hub.City} at {Ms(hub.RttMs)} ms, so the prefix's infrastructure is in or near {hub.City}; the stated radius of {hub.RadiusKm} km follows from that round trip as a physical limit, unlike a database's accuracy radius, which is a probability circle. That is where the block is served from, {ConfWord(f.Conf)}{pool}");
            }
            else if (hub is not null && src == "tracerouteAsnHub")
            {
                o.Add(
                    $"Traceroutes do not reach this prefix itself, but the operator's infrastructure is concentrated in {hub.City} (seen at {Ms(hub.RttMs)} ms), so that city is the most probable one for anything it announces, {ConfWord(f.Conf)}.");
            }

            switch (f.Kind)
            {
                case "nameCountry":
                {
                    var estimate = src == "nameCountryPrior" && r.City is not null
                        ? $"The city shown, {r.City}, is the most populous in {Country(r.Location.Country)}{(r.AccuracyRadiusKm is { } nk ? $", within about {nk} km" : "")}: an estimate at low confidence, not where this block was measured to be."
                        : "No city is claimed.";
                    o.Add(
                        $"The reverse-DNS names sampled in this block state {Country(r.Location.Country)}, so it is most likely used there; the registry's {rc} is only where the allocation's holder is registered. That is an inference from naming, not a measurement. {estimate}");
                    break;
                }
                case "upstreamCountry":
                {
                    var estimate = src == "upstreamCountryPrior" && r.City is not null
                        ? $"The city shown, {r.City}, is the most populous in {Country(r.Location.Country)}{(r.AccuracyRadiusKm is { } ak ? $", within about {ak} km" : "")}: an estimate at low confidence, not where this block was measured to be."
                        : "No city is claimed.";
                    o.Add(
                        $"This block is announced through {f.Primary?.UpstreamName ?? "its upstream"}, a carrier whose customer networks are almost all in {Country(r.Location.Country)}, so it is most likely used there; the registry's {rc} is only where the allocation's holder is registered. That is an inference from routing, not a measurement. {estimate}");
                    break;
                }
            }

            switch (f.Src)
            {
                case "countryPrior" when r.City is not null:
                {
                    var within = r.AccuracyRadiusKm is { } k ? $", within about {k} km" : "";
                    o.Add(
                        $"Nothing places this block more closely than its country, {Country(r.Location.Country)}, which comes from the registry. The city shown, {r.City}, is the most populous in the country{within}: a default at low confidence, not where this block was measured or stated to be.");
                    break;
                }
                case "dataCentrePrior" when r.City is not null:
                {
                    var within = r.AccuracyRadiusKm is { } k ? $", within about {k} km" : "";
                    o.Add(
                        $"Nothing places this block more closely than its country, {Country(r.Location.Country)}, which comes from the registry. {r.Cloud?.Provider ?? "The provider"} has a data centre at {r.City}, the nearest of its sites in the country to its most populous city, so that is shown as a guess at low confidence{within}: where the provider could well be, not where this block was measured or stated to be.");
                    break;
                }
                case "asnHubFrequencyPrior" when r.City is not null:
                {
                    var within = r.AccuracyRadiusKm is { } k ? $", within about {k} km" : "";
                    o.Add(
                        $"Nothing places this block itself. The operator's infrastructure is spread across several cities and {r.City} holds the largest share of what traceroutes see, so it is shown as a default at low confidence{within}: a statement about the operator, not a finding about this address.");
                    break;
                }
            }

            if (o.Count == 0)
            {
                o.Add(f.RegCountry is null
                    ? "No source places this address below the country level, and no registry delegation names a country for it."
                    : $"No source places this address below the country level, and the country itself, {rc}, is only where the allocation's holder is registered.");
            }

            if (r.Observed is { RegistryContradiction: true, Countries.Length: > 0 } ob)
            {
                o.Add(
                    $"Traceroutes see this prefix's infrastructure in {Country(ob.Countries[0].Country)}, which contradicts the registry's {rc}; the measured country is the one to use.");
            }

            return o;
        }

        public static List<string> Privacy(NarrativeFacts f)
        {
            var r = f.R;
            var o = new List<string>();
            if (r.Bogon)
            {
                return o;
            }

            var p = r.Privacy;
            if (p.Tor == true)
            {
                o.Add(
                    "The Tor Project lists this address as a Tor exit. Traffic from it belongs to Tor users anywhere in the world, so the location describes the exit node, never the user.");
            }
            else if (p.Relay == true)
            {
                o.Add(p.Service == "Cloudflare WARP"
                    ? "Cloudflare's geofeed lists this address as part of its WARP egress pool (one IPv6 /64 per city): the user is a Cloudflare WARP customer whose real address is hidden by design, and the city published for the egress is a region, not a home."
                    : "Apple lists this address as an iCloud Private Relay egress: the user is an Apple customer whose real address is hidden by design, and the city published for the egress is a region, not a home.");
            }
            else if (p.Vpn == true)
            {
                o.Add(
                    $"{p.Service} publishes this address as one of its VPN exits, so the traffic is a VPN customer's and the location is the exit's.");
            }
            else if (p.Vpn == false || p.Tor == false || p.Relay == false)
            {
                var held = p.ListsChecked is { Length: > 0 } lc
                    ? $" ({lc.Length} providers, named in privacy.listsChecked)"
                    : "";
                o.Add(
                    $"It appears on none of the VPN, Tor or relay lists this service holds{held}. That is a no for those lists only: a provider that publishes no list, a private VPN and a residential proxy are all invisible here, so the absence does not prove the address is none of them.");
            }

            var community = r.Lists.Any(l =>
                l.Category == "vpn" && l.Provider.StartsWith("community", StringComparison.OrdinalIgnoreCase));
            if (community && (p.Tor == true || p.Relay == true))
            {
                o.Add(
                    "A community VPN aggregate also lists it, but that aggregate folds Tor and relay ranges in, so it adds nothing to what the operator's own list says.");
            }

            switch (p.Hosting)
            {
                case true:
                    o.Add(
                        "It is hosting: a server address, so a person's traffic from it would be a server acting for them.");
                    break;
                // codeql[cs/constant-condition]
                case null:
                    o.Add("Whether it is hosting cannot be said: no reverse DNS sample and no cloud list covers it.");
                    break;
            }

            o.Add(
                "Residential proxy use is never assessed: no public source can observe it, so the field is null rather than a guess.");
            return o;
        }

        public static List<string> Cloud(NarrativeFacts f)
        {
            var c = f.R.Cloud;
            if (c is null)
            {
                return [];
            }

            switch (c.Basis)
            {
                case "ptr":
                    return
                    [
                        $"The reverse DNS name of this block is under {c.Provider}'s own domain, so it is {c.Provider} address space, but no region or service can be read from that."
                    ];
                case "asn":
                    return
                    [
                        $"{c.Provider}'s network announces {c.Range}, but {c.Provider} publishes no region for this range, so the cloud is known and the region is not."
                    ];
            }

            var s = $"{c.Provider} publishes {c.Range} as its own address space";
            s += c.Region is { Length: > 0 } && c.Region != "GLOBAL"
                ? $" in region {c.Region}"
                : " without naming a region";
            if (c.Service is { Length: > 0 })
            {
                s += $" for its {c.Service} service";
            }

            return [s + "."];
        }

        public static List<string> Observed(NarrativeFacts f)
        {
            var ob = f.R.Observed;
            var o = new List<string>();
            if (ob is null || f.R.Location.Hub is not null)
            {
                return o;
            }

            if (ob.RouterAddresses > 0)
            {
                var cs = ob.Countries.Select(c =>
                    $"{Country(c.Country)} ({c.Routers} {(c.Routers == 1 ? "router" : "routers")}, {Ms(c.MinRtt)} ms)");
                o.Add(
                    $"Traceroutes have passed through {ob.RouterAddresses} router addresses in this prefix, seen from {string.Join(", ", cs)}.");
            }

            if (ob.AsnHubs is not { Length: > 0 })
            {
                return o;
            }

            var hubs = ob.AsnHubs.OrderByDescending(h => h.Weight).Take(3)
                .Select(h => $"{h.City} ({h.Routers} {(h.Routers == 1 ? "router" : "routers")})");
            o.Add($"The operator's network as a whole is seen in {string.Join(", ", hubs)}.");

            return o;
        }

        /// <summary>Ping density: liveness, what the TTLs say, and whether the city above survives the round-trip bound.</summary>
        public static List<string> Density(NarrativeFacts f)
        {
            var r = f.R;
            var d = r.Density;
            var o = new List<string>();
            if (d is null || r.Bogon)
            {
                return o;
            }

            var from = d.Vantage.Location ?? d.Vantage.Site;
            if (d.Answered == 0)
            {
                o.Add(
                    $"Not one of the {d.Sampled} addresses sampled in {d.Prefix} answered a ping from {from}, so the block is dark from outside: unused, or behind a filter that drops echo requests. That says nothing about where it is.");
                return o;
            }

            var reading = d.Reading switch
            {
                "dense" => "a densely populated block",
                "moderate" => "a moderately populated block",
                _ => "a sparsely populated block"
            };
            var bound = d.WithinKm is { } w
                ? $", the fastest in {Ms(d.MinRttMs ?? 0)} ms, which puts the block within about {N(w)} km of {from}"
                : "";
            o.Add(
                $"{d.Answered} of the {d.Sampled} addresses sampled in {d.Prefix} answered a ping from {from}{bound}: {reading}.");
            if (d is { Ttl: { } t, TtlReading: { } tr })
            {
                var parts = new List<string>();
                if (t.T128 > 0)
                {
                    parts.Add($"128 on {t.T128}");
                }

                if (t.T64 > 0)
                {
                    parts.Add($"64 on {t.T64}");
                }

                if (t.T255 > 0)
                {
                    parts.Add($"255 on {t.T255}");
                }

                if (t.Other > 0)
                {
                    parts.Add($"another value on {t.Other}");
                }

                var look = tr switch
                {
                    "windows" => "Windows machines",
                    "unixLike" => "Unix-like hosts or phones",
                    "networkGear" => "network equipment",
                    _ => "a mix"
                };
                o.Add(
                    $"The replies implied an initial TTL of {string.Join(", ", parts)}: 64 is Linux, Android and iOS, 128 is Windows, 255 is network equipment and BSD-derived systems, so the answering hosts look like {look}.");
            }

            if (!(d is { CityConsistent: { } ok, Vantage: { Lat: { } vlat, Lon: { } vlon } } &&
                  r is { City: not null, Location: { Lat: { } clat, Lon: { } clon } }))
            {
                return o;
            }

            var km = (int)Math.Round(Lookup.Haversine(vlat, vlon, clat, clon), MidpointRounding.AwayFromZero);
            o.Add(ok
                ? $"That round trip agrees with {r.City}, which is about {N(km)} km from {from}, inside the bound."
                : $"That round trip cannot be reconciled with {r.City}, which is about {N(km)} km from {from}, beyond what {Ms(d.MinRttMs ?? 0)} ms allows, so the city's confidence has been lowered.");

            return o;
        }

        public static List<string> Caveats(NarrativeFacts f)
        {
            var r = f.R;
            var o = new List<string>();
            if (r.Bogon)
            {
                return o;
            }

            var missing = new List<string>();
            if (r.Hostname is null)
            {
                missing.Add("no reverse DNS sample");
            }

            if (r.Location.Measured is null && r.Location.Hub is null && r.Observed is not { RouterAddresses: > 0 })
            {
                missing.Add("no traceroute toward the block");
            }

            if (r.Density is null)
            {
                missing.Add("no ping sample");
            }

            if (r.Privacy.Hosting is null)
            {
                missing.Add("hosting not assessable");
            }

            if (missing.Count > 0)
            {
                o.Add("Not in evidence: " + string.Join(", ", missing) + ".");
            }

            if (r.Location.Prior is { } prior)
            {
                o.Add(
                    $"Do not display {prior.City} as this address's city; the prior is a default point, not a finding.");
            }
            else if (f.Src is "upstreamCountryPrior" or "nameCountryPrior" or "countryPrior" or "asnHubFrequencyPrior"
                     or "dataCentrePrior" or "measuredEstimatePrior")
            {
                o.Add(
                    $"The city, {r.City}, is an estimate or a default, not a measured or stated location; show it with its low confidence.");
            }

            var a = r.AsOf;
            if (a.Routing is null && a.Registry is null)
            {
                return o;
            }

            var s = $"Evidence dates: routing {Day(a.Routing)}, registry {Day(a.Registry)}";
            if (r.Location.Measured is { } m)
            {
                s += $", measured {Day(m.MeasuredAt)}";
            }

            if (r.Density is { } d)
            {
                s += $", pinged {Day(d.SampledAt)}";
            }

            o.Add(s + ".");

            return o;
        }

        private static string Day(DateTime? d)
        {
            return d is { } v ? v.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : "";
        }
    }
}