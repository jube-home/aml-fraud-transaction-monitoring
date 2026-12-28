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
using System.Linq;
using System.Net;
using System.Text.Json.Serialization;
using Svirfd.AddressType;
using Svirfd.Index;
using Svirfd.Store;

namespace Svirfd
{
    // IPinfo-shaped response. Fields we cannot source are null rather than guessed; nothing here comes from whois except the ASN name.
    public sealed record AsnBlock(
        string Asn,
        string? Name,
        string? Handle,
        string? Domain,
        string? Country,
        string Route,
        string? Type,
        bool? DomainMatchesOperator = null);

    public sealed record CarrierBlock(string Name, string Asn);

    public sealed record ConnectionBlock(
        string? Type,
        bool? Mobile,
        bool? Hosting,
        string? NetworkType,
        string? SampleHostname,
        bool Shared,
        DateTime? SampleHostnameAt = null,
        bool? Satellite = null);

    public sealed record OriginBlock(
        long Asn,
        string? Name,
        int Peers,
        long? Upstream,
        string? UpstreamName,
        string Rpki,
        bool Streaming);

    /// <summary>How a data centre was chosen from several probes: how many probes bound the block and how many of the provider's sites fit all of them.</summary>
    internal sealed record SnapFit(int Probes, int Fitting);

    /// <summary>
    /// The cloud behind the address: the range a provider publishes (Basis "list", with its region and service), or, where it publishes no
    /// range for this block, the provider whose network announces it (Basis "asn") or whose domain the block's reverse-DNS name is
    /// under (Basis "ptr"); neither names a region, and the range is the announced prefix.
    /// </summary>
    public sealed record CloudBlock(
        string Provider,
        string? Region,
        string? Service,
        string Range,
        string Basis = "list");

    public sealed record ListHit(string Provider, string Category, string Range, string? Region, string? Service);

    public sealed record RoutingBlock(
        string Prefix,
        OriginBlock[] Origins,
        bool Moas,
        DateTime FirstSeen,
        DateTime LastSeen);

    public sealed record RegistryBlock(string Rir, string Status, string? Country, string Range, DateOnly? Allocated);

    public sealed record PrivacyBlock(
        bool? Vpn,
        bool? Proxy,
        bool? Tor,
        bool? Relay,
        bool? Hosting,
        string? Service,
        string[]? ListsChecked = null);

    public sealed record ObservedBlock(
        string Prefix,
        ObservedCountry[] Countries,
        int RouterAddresses,
        int Probes,
        bool Anycast,
        string? RegistryCountry,
        bool RegistryContradiction,
        HubInfo[]? AsnHubs);

    public sealed record HubBlock(
        string City,
        string? Country,
        double Lat,
        double Lon,
        int RadiusKm,
        double RttMs,
        string Source);

    public sealed record MeasuredBlock(
        string Prefix,
        string? City,
        double RttMs,
        int Probes,
        bool TargetAnswered,
        bool EdgeOnly,
        int Depth,
        string Method,
        MeasuredCity[] ProbesByRtt,
        DateTime MeasuredAt,
        EstimateBlock? Estimate = null);

    /// <summary>The overlap of the probes' distance discs: an estimate from distance alone, beside the measured city, with the radius that makes it honest.</summary>
    public sealed record EstimateBlock(
        string? City,
        string? Country,
        double Lat,
        double Lon,
        int RadiusKm,
        int Probes,
        EstimateCity[]? Cities = null);

    /// <summary>The initial TTLs the replies implied, by operating-system family: 64 Linux, Android and iOS; 128 Windows; 255 network gear and BSD.</summary>
    public sealed record TtlMix(int T64, int T128, int T255, int Other);

    public sealed record VantageBlock(string Site, string? Location, double? Lat, double? Lon);

    /// <summary>
    /// Ping density of the block from one fixed vantage: how many sampled addresses answered, what their TTLs say about the
    /// hosts, and the distance the fastest round trip allows. Aggregates only: which addresses answered is never kept.
    /// CityConsistent is whether the city stated above lies within that distance; null when nothing can be checked.
    /// </summary>
    public sealed record DensityBlock(
        string Prefix,
        int Sampled,
        int Answered,
        double Fraction,
        string Reading,
        TtlMix? Ttl,
        string? TtlReading,
        double? MinRttMs,
        double? MedianRttMs,
        int? WithinKm,
        VantageBlock Vantage,
        bool? CityConsistent,
        DateTime SampledAt);

    public sealed record LocationBlock(
        string? Country,
        string? City,
        string? CitySource,
        string CityConfidence,
        double? Lat,
        double? Lon,
        HubBlock? Hub,
        MeasuredBlock? Measured,
        string Kind,
        bool PtrInference,
        PriorBlock? Prior = null,
        CorroborationBlock? Corroboration = null,
        EvidenceItem[]? Evidence = null,
        SnapBlock? Snap = null)
    {
        /// <summary>The ladder as it was walked (see <see cref="DecisionStep"/>). An init property, not a positional parameter: new members are added this way so the positional constructor never changes shape.</summary>
        public DecisionStep[]? Decision { get; init; }
    }

    /// <summary>
    /// One rung of the city ladder as it was walked for this record: which source, what became of it and why, in one line. Outcomes:
    /// <c>chose</c> (this rung set the city), <c>corroborates</c> (a measurement that agreed with the city a rung above chose),
    /// <c>replaced</c> (this rung chose a city the measurement then proved impossible), <c>ruledOut</c> (the rung had data that a rule
    /// set aside, the note says which), <c>nothing</c> (no data for this block), <c>notNeeded</c> (a rung above had already chosen).
    /// The ladder the record page draws, so what it shows is the decision and not a reconstruction of it.
    /// </summary>
    public sealed record DecisionStep(string Rung, string Outcome, string Note);

    /// <summary>
    /// The data centres a block was snapped to: the provider's sites within 3,000 km of the one chosen, and for each whether every probe's
    /// round trip allows it. What the site map draws; null when the city is not a data centre.
    /// </summary>
    public sealed record SnapBlock(string Provider, string Site, int Probes, int Fitting, SnapSite[] Sites);

    public sealed record SnapSite(string Site, string Country, double Lat, double Lon, bool Fits);

    /// <summary>One thing the location rests on, in the order of weight: where it comes from and what it says.</summary>
    public sealed record EvidenceItem(string Source, string Detail);

    /// <summary>
    /// What a traceroute that reached the block says about a city another source chose: it agrees when the two places are within each
    /// other's radius (the confidence goes up a notch), and replaces it when they are not: the round trip bounds how far the block can be
    /// from the probe, so a stated city outside that bound, whatever its own radius, cannot be right. The stated city and its source are kept.
    /// </summary>
    public sealed record CorroborationBlock(
        string Source,
        string Result,
        int DistanceKm,
        string? MeasuredCity,
        double RttMs,
        string? StatedCity = null,
        string? StatedSource = null);

    /// <summary>
    /// A default point for a consumer that needs one when nothing places the address: never the city, never a claim. Basis
    /// names where it comes from (the most populous city of the registry country, or the city holding most of the operator's
    /// hop-weighted infrastructure) and RadiusKm how far the true place may be from it; null when unknown.
    /// </summary>
    public sealed record PriorBlock(string Basis, string City, string? Country, double Lat, double Lon, int? RadiusKm);

    public sealed record AsOfBlock(DateTime? Routing, DateTime? Registry, DateTime IndexLoaded);

    /// <summary>The node that answered: a datacentre code and its location, from Api:Site and Api:Location. One value per region behind the anycast address.</summary>
    public sealed record ServedFromBlock(string Site, string? Location);

    public sealed record IpResponse(
        string Ip,
        string? Hostname,
        string? City,
        string? Region,
        string? Country,
        string? Loc,
        string? HostnameSampledFrom,
        LocationBlock Location,
        string? Org,
        AsnBlock? Asn,
        CarrierBlock? Carrier,
        ConnectionBlock Connection,
        int? AccuracyRadiusKm,
        RegistryBlock? Registry,
        RoutingBlock? Routing,
        PrivacyBlock Privacy,
        CloudBlock? Cloud,
        ListHit[] Lists,
        ObservedBlock? Observed,
        bool Bogon,
        string? Special,
        AsOfBlock AsOf)
    {
        public ServedFromBlock? ServedFrom { get; init; }

        /// <summary>The IANA time zone of the located place (id, basis); null when the country has several zones and no place is known, or for anycast.</summary>
        public TimezoneBlock? Timezone { get; init; }

        /// <summary>Ping density of the block, when the pipeline has sampled it; null until then.</summary>
        public DensityBlock? Density { get; init; }

        /// <summary>The deterministic narrative, present only when asked for (?Narrative =1 or the packages' Narrate). Never stored anywhere: it is rendered from the record.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public Narrative.NarrativeDto? Narrative { get; init; }

        /// <summary>The id of this request, a GUID the service made when it arrived (also the X-Request-Id header). Quote it to support. Absent in a record the packages resolve locally.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? RequestId { get; init; }

        /// <summary>Which sources the record rests on and where their terms are. Set by the service, never by a local lookup, and absent from the JSON when null.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public AttributionBlock? Attribution { get; init; }

        /// <summary>
        /// What kind of network the address sits in (residential, mobile, hosting, business) from the address alone: four scores, a label
        /// only when the evidence supports it, and the evidence. Last in the record, and null for a bogon, a special-use or an unrouted address.
        /// It describes the network, not the person, and is not residential proxy detection.
        /// </summary>
        public AddressTypeBlock? AddressType { get; init; }
    }

    /// <summary>What a record says about where its data comes from: the credit, the ids of the sources it rests on (the ids /sources lists), and the page that has their terms.</summary>
    public sealed record AttributionBlock(string Credit, string[] Sources, string Url);

    [JsonSerializable(typeof(IpResponse))]
    [JsonSerializable(typeof(Narrative.NarrativeDto))]
    [JsonSerializable(typeof(ObservedCountry[]))]
    [JsonSerializable(typeof(HubInfo[]))]
    [JsonSerializable(typeof(MeasuredCity[]))]
    [JsonSerializable(typeof(object))]
    [JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never, WriteIndented = false)]
    public partial class ApiJsonContext : JsonSerializerContext;

    public static class Lookup
    {
        /// <summary>
        /// The slowest fastest-round-trip at which a traceroute that reached a block may still name the fastest probe's city: 20 ms is
        /// about 1,000 km of fibre there and back. From there up no probe was near the block. The pipeline's follow-up round
        /// (Measure:DistantRttMs) uses the same figure to look again from probes in other continents.
        /// </summary>
        public const double MaxMeasuredRttMs = 20;

        /// <summary>Hubs of one operator within this many km of its top hub count as the same concentration (Newark and New York City, not Warsaw and Kraków).</summary>
        public const double AsnHubClusterKm = 100;

        /// <summary>The share of a country's listed city population the default point's radius must cover.</summary>
        public const double DefaultReachShare = 0.8;

        /// <summary>
        /// The distance from a point within which <see cref="DefaultReachShare"/> of the population of the given cities lie (all of them
        /// when none has a population): the reach of a country-only answer, without letting one far-flung city set it.
        /// </summary>
        public static double PopulationReach(double lat, double lon,
            IEnumerable<(double Lat, double Lon, long Population)> cities)
        {
            var byDistance = cities.Select(c => (Km: Haversine(lat, lon, c.Lat, c.Lon), c.Population))
                .OrderBy(c => c.Km).ToArray();
            var total = byDistance.Sum(c => (double)Math.Max(0, c.Population));
            if (byDistance.Length == 0)
            {
                return 0;
            }

            if (total <= 0)
            {
                return byDistance[^1].Km;
            }

            var running = 0d;
            foreach (var c in byDistance)
            {
                running += Math.Max(0, c.Population);
                if (running >= total * DefaultReachShare)
                {
                    return c.Km;
                }
            }

            return byDistance[^1].Km;
        }

        /// <summary>
        /// One address in, one record out, from memory only. The method reads top to bottom as the order of evidence:
        /// 1. the covering route, registry delegation and hostname sample, then the observed (traceroute) and measured tables;
        /// 2. the hub, the single reading of where this operator's infrastructure is;
        /// 3. the operator-published lists, which give the privacy block and some cities;
        /// 4. the city ladder (see the comment where it starts), strongest evidence first, first rung that applies wins;
        /// 5. the prior, a labelled default point offered only when nothing placed the address, never in the city field;
        /// 6. the kind, the accuracy radius and the ping-density check that can lower a city's confidence;
        /// 7. assembly of the record.
        /// Nothing here awaits, writes or locks: a Snapshot is immutable, so concurrent lookups need no coordination.
        /// </summary>
        public static IpResponse Resolve(Snapshot s, IPAddress ip)
        {
            var len = -1;
            Addr.TryToKey(ip, out var isV4, out var k4, out var k6, ref len);
            var ipText = ip.IsIPv4MappedToIPv6 ? ip.MapToIPv4().ToString() : ip.ToString();
            var bogon = Addr.IsBogon(ip);

            RouteInfo? route = null;
            DelegationInfo? delegation = null;
            PtrInfo? ptr = null;
            if (isV4)
            {
                if (s.Routes4.TryLookup(k4, out var r, out _))
                {
                    route = r;
                }

                if (s.Delegations4.TryLookup(k4, out var d, out _))
                {
                    delegation = d;
                }

                if (s.Ptr4.TryLookup(k4, out var h, out _))
                {
                    ptr = h;
                }
            }
            else
            {
                if (s.Routes6.TryLookup(k6, out var r, out _))
                {
                    route = r;
                }

                if (s.Delegations6.TryLookup(k6, out var d, out _))
                {
                    delegation = d;
                }

                if (s.Ptr6.TryLookup(k6, out var h, out _))
                {
                    ptr = h;
                }
            }

            var hostname = ptr?.HostName;
            var asnType = ptr?.NetworkType switch
            {
                "Hosting" or "Cdn" => "hosting",
                "Residential" or "Mobile" or "Satellite" => "isp",
                "Education" or "Research" => "education",
                "Enterprise" or "Government" or "Military" or "Broadcast" => "business",
                _ => null
            };

            AsnBlock? asnBlock = null;
            RoutingBlock? routing = null;
            string? org = null;
            var nameHosting = false;
            var nameSatellite = false;
            var nameMobile = false;
            // The origin with most peers, read once: every rung below asks about it.
            var primary = route?.Origins.MaxBy(o => o.Peers);
            if (route is not null && primary is not null)
            {
                var name = s.AsnNames.GetValueOrDefault(primary.Asn);
                // The operator's registered name, read only where the block's own hostnames said nothing about its kind.
                nameHosting = ptr?.NetworkType is null or "Unknown" && OperatorName.LooksLikeHosting(name?.Name);
                asnType ??= nameHosting ? "hosting" : null;
                var (handle, display) = SplitName(name?.Name);
                nameSatellite = OperatorName.LooksLikeSatellite(display);
                nameMobile = !nameHosting && ptr?.NetworkType is null or "Unknown" &&
                             OperatorName.LooksLikeMobile(display);
                asnType ??= nameMobile ? "isp" : null;
                var asnDomain = RegistrableDomain(hostname);
                asnBlock = new AsnBlock($"AS{primary.Asn}", display, handle, asnDomain, name?.Country,
                    route.Prefix, asnType,
                    asnDomain is null ? null : DomainResemblesOperator(asnDomain, display, handle));
                org = display is null ? $"AS{primary.Asn}" : $"AS{primary.Asn} {display}";
                routing = new RoutingBlock(route.Prefix,
                    [
                        .. route.Origins.Select(o => new OriginBlock(o.Asn,
                            SplitName(s.AsnNames.GetValueOrDefault(o.Asn)?.Name).Name, o.Peers, o.Upstream,
                            o.Upstream is { } u ? SplitName(s.AsnNames.GetValueOrDefault(u)?.Name).Name : null,
                            Rpki(s, route.Prefix, o.Asn), o.Streaming))
                    ],
                    route.Origins.Length > 1, route.FirstSeen, route.LastSeen);
            }

            var registry = delegation is null
                ? null
                : new RegistryBlock(delegation.Registry, delegation.Status, delegation.Country, delegation.Range,
                    delegation.Allocated is { } a ? DateOnly.FromDateTime(a) : null);

            ObservedBlock? observed = null;
            var obs = isV4 switch
            {
                true when s.Observed4.TryLookup(k4, out var o4, out _) => o4,
                false when s.Observed6.TryLookup(k6, out var o6, out _) => o6,
                _ => null
            };

            // The observed record of a covering prefix is evidence about its own announcer, not about this address's operator: a
            // transit provider's aggregate (Cogent's 38.0.0.0/8) holds its own routers, in many places, and would otherwise hand
            // its anycast verdict and hub to every customer /24 inside. Kept only when the route that owns the observed prefix
            // shares an origin with this address's route (when that route is gone from the table there is nothing to compare, and it stays).
            if (obs is not null && route is not null && obs.Prefix != route.Prefix)
            {
                var owner = (isV4
                        ? s.Routes4.Covering(k4).Select(c => c.Value)
                        : s.Routes6.Covering(k6).Select(c => c.Value))
                    .FirstOrDefault(c => c.Prefix == obs.Prefix);
                if (owner is not null && !owner.Origins.Any(o => route.Origins.Any(r => r.Asn == o.Asn)))
                {
                    obs = null;
                }
            }

            ObservedAsnInfo? obsAsn = null;
            if (route is not null)
            {
                s.ObservedAsns.TryGetValue(primary!.Asn, out obsAsn);
            }

            if (obs is not null || obsAsn is not null)
            {
                observed = new ObservedBlock(obs?.Prefix ?? route!.Prefix, obs?.Countries ?? [], obs?.HopAddresses ?? 0,
                    obs?.Probes ?? 0, obs?.Anycast ?? false,
                    obs?.RegistryCountry, obs?.Contradiction ?? false, obsAsn?.Hubs);
            }

            // Location: never a user's city. A hub is where this prefix's (or, failing that, this origin AS's) infrastructure is seen
            // at low RTT from traceroute probes, with a radius; otherwise only the registry country.
            var measured = isV4 && s.Measured4.TryLookup(k4, out var mi, out _) ? mi : null;
            HubBlock? hub = null;
            // A hosting operator runs sites in several countries, and its routers are mostly seen wherever the probes are densest: that hub
            // says where one of its sites is, not where this block is. Its operator-level hub never moves a block out of the registry's
            // country (HOSTKEY, Dutch registry, was served as Reykjavík from its Icelandic routers while the block sits in Amsterdam).
            // The prefix-level hub (routers inside this very prefix) is unaffected, and so is a hub inside the registry country.
            var hostingOperator = ptr?.NetworkType is "Hosting" or "Cdn" || nameHosting;
            // A listed provider (DataCentreAsns.csv) is global: a router of its seen in one city says nothing about where one of its
            // customers' blocks is. Its routers place a block only when their own names did; otherwise only a measurement of the block,
            // or a published region, can.
            var providerAsn = route is not null && DataCentres.ProviderOfAsn.ContainsKey(primary!.Asn);
            if (obs?.Hub is { } ph)
            {
                hub = new HubBlock(ph.City, ph.Country, ph.Lat, ph.Lon, obs.HubRadiusKm ?? 50, ph.MinRtt,
                    obs.HubNamed || ph.Named ? "ptrHint" : "traceroutePrefix");
            }
            else if (obsAsn is { Hubs.Length: > 0 } && (!providerAsn || obsAsn.Hubs.Any(x => x.Named)))
            {
                // An ASN-level hub is only meaningful when the network's access infrastructure is concentrated: the top city and the
                // cities within AsnHubClusterKm of it must hold at least two thirds of the hop-weighted observations, or it is
                // the only city. A national ISP seen in ten cities gets no hub, and neither does a global host seen in Mumbai and
                // Campinas (Hostinger's block routed through an Indonesian upstream was served as Mumbai from a 59/41 split).
                var h = obsAsn.Hubs.OrderByDescending(x => x.Weight).ThenByDescending(x => x.Routers).First();
                var total = obsAsn.Hubs.Sum(x => x.Weight);
                var cluster = obsAsn.Hubs.Where(x => Haversine(h.Lat, h.Lon, x.Lat, x.Lon) <= AsnHubClusterKm)
                    .Sum(x => x.Weight);
                // A hub that the block's own measurement contradicts is not used: a probe in the hub's city took 20 ms or more to reach this
                // block, so it is not beside the routers that placed the hub (Hostinger's Indonesian-routed block, Vilnius at 178 ms).
                var concentrated = obsAsn.Hubs.Length == 1 || (total > 0 && cluster * 3 >= total * 2);
                var contradicted = !h.Named && Contradicts(h.Lat, h.Lon, RadiusKm(h.MinRtt, 50), measured);
                if (concentrated && !contradicted && !HubDisputed(h.Country) && !HubAbroadForHosting(h.Country))
                {
                    hub = new HubBlock(h.City, h.Country, h.Lat, h.Lon, h.Named ? 25 : RadiusKm(h.MinRtt, 50),
                        h.MinRtt, h.Named ? "ptrHint" : "tracerouteAsn");
                }
            }

            // Operator-published lists covering this address, most specific first.
            var hits = (isV4
                ? s.Lists4.Covering(k4).SelectMany(x => x.Value)
                : s.Lists6.Covering(k6).SelectMany(x => x.Value)).ToArray();
            var lists = hits.Select(h => new ListHit(h.Provider, h.Category, h.Cidr, h.Region, h.Service)).ToArray();

            var originAnycast = route is not null && AnycastSources.IsAnycast(primary!.Asn, route.Prefix, hits) ||
                                route is null && AnycastSources.IsAnycast(null, null, hits);
            var kind = obs?.Anycast == true || originAnycast ? "anycast"
                : hub is not null ? ptr?.NetworkType == "Mobile" ? "mobileBreakoutHub" : "infrastructureHub"
                : obsAsn is { Hubs.Length: > 1 } ? "asnMultiHub"
                : "registryCountry";

            var cloudHit = hits.FirstOrDefault(h => h.Category == "cloud");
            var cloud = cloudHit is null
                ? route is not null && DataCentres.ProviderOfAsn.TryGetValue(primary!.Asn, out var announcedBy)
                    ? new CloudBlock(announcedBy, null, null, route.Prefix, "asn")
                    : route is not null && CloudHostnames.ProviderOf(ptr?.HostName) is { } namedBy
                        ? new CloudBlock(namedBy, null, null, route.Prefix, "ptr")
                        : null
                : new CloudBlock(cloudHit.Provider, cloudHit.Region, cloudHit.Service, cloudHit.Cidr);
            var special = hits.FirstOrDefault(h => h.Category == "special")?.Service;
            var isTor = hits.Any(h => h.Category == "tor");
            var isRelay = hits.Any(h => h.Category == "relay");
            // Operator lists are authoritative; the community aggregate also contains relay and CDN ranges, so it counts only when no
            // operator list already explains the address.
            var vpnHits = hits.Where(h =>
                h.Category == "vpn" && (!h.Provider.StartsWith("community", StringComparison.OrdinalIgnoreCase) ||
                                        !(isRelay || isTor))).ToArray();
            // Lists are global and complete for what they cover, so once loaded a miss means "no". Hosting also needs the
            // prefix's hostname sample; without it a miss stays unknown.
            var listsLoaded = s.Lists4.Count > 0 || s.Lists6.Count > 0;
            // A classified sample answers the question either way; a sample the classifier could not read answers nothing.
            var hosting = cloudHit is not null || ptr?.NetworkType is "Hosting" or "Cdn"
                ? true
                : ptr?.NetworkType is not null and not "Unknown"
                    ? false
                    : nameHosting
                        ? true
                        : (bool?)null;
            // Residential proxy detection is not derivable from open data, so proxy stays null rather than guessed.
            var privacy = new PrivacyBlock(vpnHits.Length > 0 ? true : listsLoaded ? false : null,
                null,
                isTor ? true : listsLoaded ? false : null,
                isRelay ? true : listsLoaded ? false : null,
                hosting,
                isTor ? "Tor" :
                isRelay ? hits.First(h => h.Category == "relay").Provider :
                vpnHits.Length > 0 ? string.Join(", ", vpnHits.Select(v => v.Provider).Distinct()) : null,
                listsLoaded ? s.ListProviders : null);

            // THE CITY LADDER. Strongest evidence first; the first rung that applies sets the city, its source and its
            // confidence, and the rest are skipped. A rung that cannot be proved from public data is simply absent.
            //   1. iCloud Private Relay feed        Apple publishes a city per egress.                          high
            //   2. Operator geofeed                 DigitalOcean, Linode, Starlink's ground point.               high / medium
            //   3. Cloud provider region file       the machine is in that region's data centre.                 high
            //   4. Anycast                          served from many places: no city at all.                     none
            //   5. The operator's site label        the block's own reverse DNS names a place (ptrHostname).     medium (2+ samples) / low
            //   6. A traceroute that REACHED it     the target answered; the fastest probe's city. Last resort:  from the round trip
            //                                       it fills a gap, and where anything above it chose the city
            //                                       it only corroborates or contradicts, moving the confidence.
            //   7. Prefix hub                       where this prefix's routers are seen within 5 ms.            medium / low
            //   8. ASN hub                          where the operator's infrastructure concentrates.            medium / low
            // Then the labelled defaults, always low: the country the names or the carrier point to, the provider's data centre, the
            // operator's most-seen hub, the overlap of a distant measurement's round trips (measuredEstimatePrior), the registry
            // country's biggest city. The city is null only for anycast and where every default is contradicted by the block's own
            // measurement and no estimate exists.
            string? city = null, citySource = null, cityConfidence = "none";
            double? lat = null, lon = null;
            // A provider with a list of data centres (DataCentres.csv): named by the cloud list that covers the address, or failing
            // that by the origin AS. A traceroute that reaches its block is snapped to the nearest of its facilities in the bound.
            var hostProvider = cloudHit?.Provider is { } hp &&
                               DataCentres.Sites.Any(d =>
                                   string.Equals(d.Provider, hp, StringComparison.OrdinalIgnoreCase))
                ? hp
                : route is not null && DataCentres.ProviderOfAsn.TryGetValue(primary!.Asn, out var asnProvider)
                    ? asnProvider
                    : cloud is { Basis: "ptr" } && DataCentres.Sites.Any(d =>
                        string.Equals(d.Provider, cloud.Provider, StringComparison.OrdinalIgnoreCase))
                        ? cloud.Provider
                        : null;
            DataCentre? snappedTo = null;
            SnapFit? snapFit = null;
            var fromEstimate = false; // the city is the probes' overlap, not the nearest probe's city
            var isAnycast = obs?.Anycast == true || originAnycast;
            var relayHit = hits.FirstOrDefault(h => h.Category == "relay" && !string.IsNullOrEmpty(h.Region));
            // Operator-published geofeeds (RFC 8805): DigitalOcean's and Linode's name the data centre; Starlink's names the ground
            // point of presence, which the dish can be far from, so that one is medium confidence and a satellitePop kind. A VPN
            // operator's server list names the city each server is in: the exit's own place, not its users', medium confidence, a
            // vpnExit kind.
            var geoListHit = hits.FirstOrDefault(h =>
                (h is { Category: "cloud", Provider: "DigitalOcean" or "Linode" or "Vultr" or "Cloudflare" } ||
                 h.Category is "satellite" or "vpn") &&
                !string.IsNullOrEmpty(h.Region));
            string? cityCountry = null;
            if (relayHit is not null && relayHit.Region!.Split('/') is [_, _, { Length: > 0 }, ..] rp)
            {
                city = rp[2];
                cityCountry = rp[0].Length > 0 ? rp[0] : null;
                // Apple publishes a city per egress; Cloudflare's WARP /64s are the place its geofeed gives the range, from a network
                // announced from many places, so medium.
                var warpRelay = relayHit.Provider == "Cloudflare WARP";
                citySource = warpRelay ? "cloudflareFeed" : "icloudRelayFeed";
                cityConfidence = warpRelay ? "medium" : "high";
            }
            else if (geoListHit is not null && geoListHit.Region!.Split('/') is [_, _, { Length: > 0 }, ..] gp)
            {
                city = gp[2];
                cityCountry = gp[0].Length > 0 ? gp[0] : null;
                citySource = CamelToken(geoListHit.Provider) + "Feed";
                // Cloudflare's ranges are announced from many places: its geofeed is the place it gives the range, not proof of where the traffic is.
                cityConfidence = geoListHit.Category is "satellite" or "vpn" || geoListHit.Provider == "Cloudflare"
                    ? "medium"
                    : "high";
            }
            else if (cloudHit?.Region is { } reg && !AnycastSources.IsAnycastService(cloudHit.Service) &&
                     CloudRegions.Map.TryGetValue(reg, out var cr))
            {
                // A CloudFront or Front Door range carries a region name too, but it is served from everywhere: anycast below, not a city.
                city = cr.City;
                cityCountry = cr.Country;
                lat = cr.Lat;
                lon = cr.Lon;
                citySource = CamelToken(cloudHit.Provider) + "Region";
                cityConfidence =
                    CloudRegions.CoarseKm.ContainsKey(reg) ? "medium" : "high"; // a state or country is not a city
            }
            else if (isAnycast)
            {
                // Anycast is served from many places at once; any single city would be a lie. Country stays the registry's.
                citySource = "anycast";
                cityConfidence = "none";
            }
            else if (ptr is { City: not null })
            {
                // The operator's own label for the block: its reverse DNS names a place, read the way router names are read and
                // kept only because it lies in the registry country. The operator's word, so it outranks a measurement, which then
                // corroborates it or not; medium at best.
                city = ptr.City;
                cityCountry = ptr.CityCountry;
                lat = ptr.Lat;
                lon = ptr.Lon;
                // Two ways to that place, told apart: the name itself spells it (ptrHostname), or the name's site label is a code no table
                // reads and blocks carrying it were measured there (ptrLabel): a measurement of the label, not of this block.
                citySource = ptr.CityKind == "label" ? "ptrLabel" : "ptrHostname";
                cityConfidence =
                    ptr.NamedSamples >= 2
                        ? "medium"
                        : "low"; // one sample is one operator label; two agreeing are a pattern
            }
            else if (measured is { City: not null, Responding: true, RttMs: < MaxMeasuredRttMs })
            {
                // A traceroute that reached this very block (the target answered): the fastest such probe's city. Under 3 ms is the
                // same metro; under 10 ms the same region; from MaxMeasuredRttMs up no probe was near the block, and its city says
                // nothing about where the block is (a Lithuanian probe's 179 ms to a Jakarta server named Vilnius). A trace that got inside the operator's network but not to the block
                // says where a router is, not where the block is, and places nothing here.
                city = measured.City;
                cityCountry = measured.Country;
                lat = measured.Lat;
                lon = measured.Lon;
                citySource =
                    measured.Method +
                    "Measured"; // tracerouteMeasured today; IsMeasuredSource is what every later test asks
                cityConfidence = measured.RttMs < 3 ? "high" : measured.RttMs < 10 ? "medium" : "low";
                if (measured.Method == "traceroute" && cityConfidence == "high")
                {
                    cityConfidence = "medium"; // probe cities are database-voted there
                }

                if (SnapTo(hostProvider, measured, out var fit1) is { } dc)
                {
                    snapFit = fit1;
                    snappedTo = dc;
                    city = dc.Site;
                    cityCountry = dc.Country;
                    lat = dc.Lat;
                    lon = dc.Lon;
                }
                else if (CityFromEstimate(measured.RttMs, measured.Estimate?.City) &&
                         measured.Estimate is { Country: not null } est1)
                {
                    city = est1.City;
                    cityCountry = est1.Country;
                    lat = est1.Lat;
                    lon = est1.Lon;
                    cityConfidence = "low"; // a region hundreds of kilometres across, named by its biggest grid city
                    fromEstimate = true;
                }
            }
            else if (obs?.Hub is { } ph2)
            {
                city = ph2.City;
                cityCountry = ph2.Country;
                lat = ph2.Lat;
                lon = ph2.Lon;
                citySource = "traceroutePrefixHub";
                // A hub says where the prefix's routers are. For a /24 that is the block; for a national ISP's /14 it is one
                // of many sites, so the city is only a low-confidence reading for any particular address. The round trip the
                // hub rests on counts the same way as a measured city's: 10 ms or more is a region, not a city.
                cityConfidence = WidePrefix(obs.Prefix) || ph2.MinRtt >= 10 ? "low" : "medium";
            }
            else if (hub is { Source: "tracerouteAsn" or "ptrHint" })
            {
                // The origin network's access infrastructure is concentrated in one city, so that city is the most probable one;
                // a hub the routers' own names placed (ptrHint) is the same reading with a tighter radius.
                city = hub.City;
                cityCountry = hub.Country;
                lat = hub.Lat;
                lon = hub.Lon;
                citySource = "tracerouteAsnHub";
                // An operator-level reading: where its routers are, not where this block is. Medium only when the routers' own names
                // placed it and the round trip was short; an unnamed one is low.
                cityConfidence = hub is { Source: "ptrHint", RttMs: < 10 } ? "medium" : "low";
            }

            // A feed or relay list names a city without coordinates: take the grid's for it, so the measurement below can corroborate or
            // contradict it, the density check applies and the record carries loc (until 2026-11-08 a geofeed city had none of the three).
            if (lat is null && city is not null && cityCountry is { Length: > 0 } &&
                s.CityCoords.TryGetValue(CityKey(cityCountry, city), out var feedCoords))
            {
                (lat, lon) = (feedCoords.Lat, feedCoords.Lon);
            }

            // Corroboration. A traceroute that reached the block is the last resort for the city, and evidence whenever another source
            // chose one. If the two places overlap within their radii it agrees (confidence up a notch). If they do not, the round trip
            // has proved the stated city impossible (it bounds how far the block can be from the probe): the measurement replaces it,
            // and the stated city and its source stay on the record.
            CorroborationBlock? corroboration = null;
            var replacedStated = false;
            if (city is not null && lat is { } clat0 && lon is { } clon0 && citySource is not null &&
                !IsMeasuredSource(citySource)
                && measured is
                    { City: not null, Responding: true, Lat: { } mlat, Lon: { } mlon, RttMs: < MaxMeasuredRttMs })
            {
                var between = Haversine(clat0, clon0, mlat, mlon);
                var statedKm = StatedRadiusKm(citySource, cloudHit?.Region, geoListHit?.Category, obs, hub);
                // Every probe that reached the block bounds it, not only the fastest: the stated place must lie inside all their discs
                // (widened by the stated place's own radius), so a probe elsewhere can prove a stated city impossible that the nearest allows.
                var bounding = Trilateration.Bounds(measured);
                var agrees = bounding.Count > 0
                    ? Trilateration.Excess(clat0, clon0, bounding, statedKm) <= 0
                    : between <= statedKm + RadiusKm(measured.RttMs, 25) + ProbeSnapKm;
                var stated = new { City = city, Source = citySource };
                if (agrees)
                {
                    // A probe agreeing with a stated place raises it a notch, but never above what the source can mean: a coarse region
                    // (a state or a country) and a reverse-DNS label stay medium at most.
                    var cap = IsPtrSource(citySource) || (cloudHit?.Region is { } coarse &&
                                                          CloudRegions.CoarseKm.ContainsKey(coarse) &&
                                                          citySource.EndsWith("Region", StringComparison.Ordinal))
                        ? "medium"
                        : "high";
                    cityConfidence = Lowest(Raised(cityConfidence), cap);
                    corroboration = new CorroborationBlock("traceroute", "agrees", (int)Math.Round(between),
                        measured.City,
                        Round2(measured.RttMs), stated.City, stated.Source);
                }
                else
                {
                    corroboration = new CorroborationBlock("traceroute", "replaces", (int)Math.Round(between),
                        measured.City,
                        Round2(measured.RttMs), stated.City, stated.Source);
                    city = measured.City;
                    cityCountry = measured.Country;
                    lat = measured.Lat;
                    lon = measured.Lon;
                    citySource =
                        measured.Method +
                        "Measured"; // tracerouteMeasured today; IsMeasuredSource is what every later test asks
                    cityConfidence = measured.RttMs < 3 ? "high" : measured.RttMs < 10 ? "medium" : "low";
                    if (measured.Method == "traceroute" && cityConfidence == "high")
                    {
                        cityConfidence = "medium"; // probe cities are database-voted there
                    }

                    if (SnapTo(hostProvider, measured, out var fit2) is { } dc2)
                    {
                        snapFit = fit2;
                        snappedTo = dc2;
                        city = dc2.Site;
                        cityCountry = dc2.Country;
                        lat = dc2.Lat;
                        lon = dc2.Lon;
                    }
                    else if (CityFromEstimate(measured.RttMs, measured.Estimate?.City) &&
                             measured.Estimate is { Country: not null } est2)
                    {
                        city = est2.City;
                        cityCountry = est2.Country;
                        lat = est2.Lat;
                        lon = est2.Lon;
                        cityConfidence = "low";
                        fromEstimate = true;
                    }

                    replacedStated = true;
                }
            }

            // The carrier this block is announced through, when it serves a single country other than the registry's: the block is
            // most likely used there (Hostinger's 31.97.48.0/22, registered in Lithuania, is announced through INDO Internet). Only a
            // country, only where nothing placed a city, and measured evidence that contradicts the registry comes first.
            // The country the block's own reverse-DNS names state about themselves (a ".dk" label, an institution's ".edu", an operator whose
            // addresses are all in one country), when it is not the registry's. The operator's own word about the block, so it outranks the carrier's
            // country; like it, only a country, only where nothing placed a city, and measured evidence that contradicts the registry comes first.
            // Only on access networks: a subscriber-facing name ("dynamic.orange.es") is in the country its customers are. A hosting company's or backbone's domain
            // says where the company is registered, not where the block is (hostkey.ru has blocks in the Netherlands, m247.ro in Manchester).
            var nameCountry = ptr?.NetworkType is "Residential" or "Mobile" ? ptr.NameCountry : null;
            var nameApplies = city is null && citySource is null && nameCountry is not null &&
                              !SameCountry(nameCountry, delegation?.Country) &&
                              obs is not { Contradiction: true, Countries.Length: > 0 };
            var upstreamCountry = UpstreamCountry(s, route, delegation);
            // The carrier's country yields the same way the operator hub does: when the registry and the block's own names agree on a country, a carrier that serves
            // another one does not move the record (a South Tyrol operator announced through an Italian carrier is still Austrian).
            var namesAgreeWithRegistry = ptr?.NameCountry is { } agreed && delegation?.Country is { } agreedRegistry &&
                                         SameCountry(agreed, agreedRegistry);
            var upstreamApplies = !nameApplies && !namesAgreeWithRegistry && city is null && citySource is null &&
                                  upstreamCountry is not null &&
                                  obs is not { Contradiction: true, Countries.Length: > 0 };

            // Where the names point to a country, that country's most populous city is offered as the city, an estimate and said to be one:
            // source nameCountryPrior, low confidence, the radius that reaches the country's other big cities.
            int? nameRadius = null;
            if (nameApplies && s.CountryPrior.TryGetValue(nameCountry!.ToUpperInvariant(), out var nc))
            {
                city = nc.City;
                cityCountry = nc.Country;
                lat = nc.Lat;
                lon = nc.Lon;
                citySource = "nameCountryPrior";
                cityConfidence = "low";
                nameRadius = nc.RadiusKm > 0 ? nc.RadiusKm : null;
            }

            // Where the carrier points to a country, that country's most populous city is offered as the city, an estimate and said
            // to be one: source upstreamCountryPrior, low confidence, the radius that reaches the country's other big cities. It is
            // the best guess the evidence supports, not a measurement, and everything that places a city properly outranks it.
            int? upstreamRadius = null;
            if (upstreamApplies && s.CountryPrior.TryGetValue(upstreamCountry!, out var upc))
            {
                city = upc.City;
                cityCountry = upc.Country;
                lat = upc.Lat;
                lon = upc.Lon;
                citySource = "upstreamCountryPrior";
                cityConfidence = "low";
                upstreamRadius = upc.RadiusKm > 0 ? upc.RadiusKm : null;
            }

            // The last rung. Nothing above placed the address, so a location is still ventured, labelled for what it is: where a
            // dispersed network concentrates (the operator's most-seen hub), or failing that the most populous city of the country the
            // evidence gives. Low confidence, the radius that reaches the country's other big cities, and the evidence listed beside it.
            int? defaultRadius = null;
            var defaultCountry = obs is { Contradiction: true, Countries.Length: > 0 }
                ? obs.Countries[0].Country
                : nameApplies
                    ? nameCountry!.ToUpperInvariant()
                    : upstreamApplies
                        ? upstreamCountry
                        : delegation?.Country;
            CityInfo? anchor = null;
            DataCentre? guess = null;
            // The operator's most-seen hub and how far its other hubs reach from it, for the default below.
            var topHub = obsAsn is { Hubs.Length: > 0 }
                ? obsAsn.Hubs.OrderByDescending(x => x.Weight).ThenByDescending(x => x.Routers).ThenBy(x => x.MinRtt)
                    .First()
                : null;
            var topReach = topHub is null ? 0 : obsAsn!.Hubs.Max(x => Haversine(topHub.Lat, topHub.Lon, x.Lat, x.Lon));
            var defaultsWalked = city is null && citySource is null;
            if (defaultsWalked)
            {
                if (hostProvider is not null && defaultCountry is not null &&
                    s.CountryPrior.TryGetValue(defaultCountry, out var anchored))
                {
                    anchor = anchored;
                    // Measured but too far to claim a city: the probes still rule facilities out. Of the provider's sites in the country, those
                    // every probe allows, nearest the region they overlap; with no probes (or none fitting), nearest the biggest city.
                    var bounding = Trilateration.Bounds(measured);
                    if (bounding.Count >= 2 && DataCentres.Locate(hostProvider, bounding, measured?.Estimate?.Lat,
                            measured?.Estimate?.Lon,
                            defaultCountry) is { } fitted)
                    {
                        guess = fitted.Site;
                        snapFit = new SnapFit(bounding.Count, fitted.Fitting);
                    }
                    else
                    {
                        guess = DataCentres.NearestIn(hostProvider, defaultCountry, anchored.Lat, anchored.Lon);
                    }
                }

                if (guess is not null && anchor is not null && (snapFit is not null || !Contradicts(guess.Lat,
                        guess.Lon,
                        anchor.RadiusKm, measured)))
                {
                    // A block known to be a listed provider's, with nothing to say which of its sites: the provider's own facility in the
                    // country, nearest the country's biggest city, offered as a guess and labelled one.
                    snappedTo = guess;
                    city = guess.Site;
                    cityCountry = guess.Country;
                    lat = guess.Lat;
                    lon = guess.Lon;
                    citySource = "dataCentrePrior";
                    cityConfidence = "low";
                    defaultRadius = anchor.RadiusKm > 0 ? anchor.RadiusKm : null;
                }
                else if (topHub is not null && !providerAsn && !HubDisputed(topHub.Country) &&
                         !HubAbroadForHosting(topHub.Country) &&
                         topReach <= Trilateration.MaxUsefulRadiusKm &&
                         !Contradicts(topHub.Lat, topHub.Lon, Math.Max(topHub.Named ? 25 : 50, topReach), measured))
                {
                    city = topHub.City;
                    cityCountry = topHub.Country;
                    lat = topHub.Lat;
                    lon = topHub.Lon;
                    citySource = "asnHubFrequencyPrior";
                    cityConfidence = "low";
                    defaultRadius = Math.Max(topHub.Named ? 25 : 50, (int)Math.Ceiling(topReach));
                }
                else if (measured is
                         {
                             Responding: true, Estimate: { City: not null, Country: not null } est3,
                             RttMs: >= MaxMeasuredRttMs
                         })
                {
                    // Reached, but no probe within 20 ms, and nothing above offered a place the round trips allow (the operator's hub
                    // was contradicted or absent): the overlap of every reached probe's disc (Trilateration, at most 3,000 km across),
                    // named by the grid city nearest its centre, is where this block can be. An estimate from distance alone, said to
                    // be one and never more than low, in place of no city at all; it outranks the country's biggest city because it is
                    // this block's own measurement, and it is below the hub default because a hub says where the operator's access
                    // infrastructure is. Hostinger's Indonesian-routed Lithuanian block reads Jakarta (within 857 km) instead of nothing.
                    city = est3.City;
                    cityCountry = est3.Country;
                    lat = est3.Lat;
                    lon = est3.Lon;
                    citySource = "measuredEstimatePrior";
                    cityConfidence = "low";
                    defaultRadius = est3.RadiusKm;
                    fromEstimate = true;
                }
                else if (defaultCountry is not null && s.CountryPrior.TryGetValue(defaultCountry, out var cp) &&
                         !Contradicts(cp.Lat, cp.Lon, cp.RadiusKm, measured))
                {
                    city = cp.City;
                    cityCountry = cp.Country;
                    lat = cp.Lat;
                    lon = cp.Lon;
                    citySource = "countryPrior";
                    cityConfidence = "low";
                    defaultRadius = cp.RadiusKm > 0 ? cp.RadiusKm : null;
                }
            }

            PriorBlock? priorBlock = null; // kept in the contract; the default is now the city, labelled by its source

            var measuredBlock = measured is null
                ? null
                : new MeasuredBlock(measured.Prefix, measured.City, Round2(measured.RttMs), measured.Probes,
                    measured.Responding, measured.EdgeOnly, measured.Depth, measured.Method, measured.Cities,
                    measured.MeasuredAt,
                    measured.Estimate is { } est
                        ? new EstimateBlock(est.City, est.Country, Math.Round(est.Lat, 4), Math.Round(est.Lon, 4),
                            est.RadiusKm, est.Probes, est.Cities)
                        : null);
            if (measured is not null && hub is null && (citySource is null || IsMeasuredSource(citySource) ||
                                                        citySource.EndsWith("Prior", StringComparison.Ordinal)))
            {
                kind = measured is { EdgeOnly: true, City: null } ? "measuredUnreachable" :
                    !measured.Responding ? "measuredEdgeOnly" : // inside the operator's network, short of the block
                    measured.RttMs >= MaxMeasuredRttMs ? "measuredDistant" : // reached, but no probe was near it
                    ptr?.NetworkType == "Mobile" ? "mobileBreakoutMeasured" : "measured";
            }

            if (city is not null && !IsMeasuredSource(citySource) &&
                citySource?.EndsWith("Prior", StringComparison.Ordinal) != true &&
                (ptr?.NetworkType == "Satellite" || citySource == "starlinkFeed" ||
                 geoListHit?.Category == "satellite"))
            {
                kind = "satellitePop"; // the city is the ground point of presence; the dish can be far from it
            }

            if (city is not null && citySource is not null && citySource.EndsWith("Feed", StringComparison.Ordinal) &&
                geoListHit?.Category == "vpn")
            {
                kind = "vpnExit"; // the city is where the VPN operator says the server is; its users can be anywhere
            }

            if (IsPtrSource(citySource) &&
                kind is "registryCountry" or "asnMultiHub" or "measuredUnreachable" or "measuredEdgeOnly"
                    or "measuredDistant" or "measured"
                    or "mobileBreakoutMeasured")
            {
                kind = "ptrSite"; // the operator's naming places the block at a site; nothing measured reached it
            }

            if (replacedStated)
            {
                kind = ptr?.NetworkType == "Mobile"
                    ? "mobileBreakoutMeasured"
                    : "measured"; // the measurement now stands for the city
            }

            if (nameApplies && kind is "registryCountry" or "asnMultiHub" or "measuredDistant")
            {
                kind = "nameCountry"; // the block's own names state a country other than the registry's: a naming inference, no city
            }
            else if (upstreamApplies && kind is "registryCountry" or "asnMultiHub" or "measuredDistant")
            {
                kind = "upstreamCountry"; // routed through a carrier of one other country: a routing inference, no city
            }

            // The country is whatever placed the city when something did (a feed, a measurement, a hub), else the traceroute
            // country when it contradicts the registry, else the registry's. The RIRs define their country field as the
            // holder's, not where the addresses are used, so it is the fallback and never overrides evidence.
            var locatedCountry = cityCountry
                                 ?? (obs is { Contradiction: true, Countries.Length: > 0 }
                                     ? obs.Countries[0].Country
                                     : null)
                                 ?? (nameApplies ? nameCountry!.ToUpperInvariant() : null)
                                 ?? (upstreamApplies ? upstreamCountry : null)
                                 ?? delegation?.Country;
            // PTR inference: the city rests on what operators wrote in their routers' reverse DNS names (an airport code or a city
            // name), checked against the probes' round trips. Flagged so a consumer can treat it apart from a measured city.
            var ptrInference = IsPtrSource(citySource) ||
                               (hub?.Source == "ptrHint" && citySource is "traceroutePrefixHub" or "tracerouteAsnHub");
            var evidence = BuildEvidence(delegation, asnBlock, s, route, upstreamApplies ? upstreamCountry : null, city,
                citySource,
                cloudHit, geoListHit, measured, corroboration, snappedTo, snapFit, fromEstimate,
                nameApplies ? nameCountry!.ToUpperInvariant() : null, relayHit);
            var decision = BuildDecision(city, citySource, relayHit, geoListHit, hits, cloudHit, isAnycast, ptr,
                measured, obs, obsAsn, providerAsn,
                hostProvider, delegation, s, nameCountry, upstreamCountry, namesAgreeWithRegistry, defaultCountry,
                defaultsWalked, anchor, guess, topHub, topReach, snappedTo, snapFit, fromEstimate, corroboration,
                HubDisputed, HubAbroadForHosting);
            var location = new LocationBlock(locatedCountry, city, citySource, cityConfidence, lat, lon, hub,
                measuredBlock, kind, ptrInference, priorBlock, corroboration, evidence,
                SnapBlockOf(snappedTo, measured)) { Decision = decision };
            var locText = lat is null
                ? null
                : string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{lat:F4},{lon:F4}");

            // The zone follows the located place: its coordinates when the ladder gave them, else the grid's coordinates for the named city.
            // Anycast is served from everywhere, so the registry's country says nothing about the zone.
            double? zoneLat = lat, zoneLon = lon;
            if (zoneLat is null && city is not null && locatedCountry is not null &&
                s.CityCoords.TryGetValue(CityKey(locatedCountry, city), out var cc))
            {
                (zoneLat, zoneLon) = (cc.Lat, cc.Lon);
            }

            var timezone = kind == "anycast" ? null : TimeZones.Resolve(locatedCountry, zoneLat, zoneLon);

            var carrier = ptr?.NetworkType == "Mobile" && asnBlock is not null
                ? new CarrierBlock(asnBlock.Name ?? asnBlock.Asn, asnBlock.Asn)
                : null;
            // Carrier-grade NAT named in the reverse DNS: many subscribers share the address at once (RFC 6888, RFC 6269).
            var shared = IsSharedName(hostname);
            var connection = new ConnectionBlock(asnType,
                ptr?.NetworkType is null or "Unknown" ? nameMobile ? true : null : ptr.NetworkType == "Mobile", hosting,
                CamelToken(ptr?.NetworkType), hostname, shared, ptr?.SampledAt,
                ptr?.NetworkType == "Satellite" || nameSatellite || citySource == "starlinkFeed" ||
                geoListHit?.Category == "satellite"
                    ? true
                    : null);
            // The address-type block: from the facts above only. Nothing is claimed for an address that is not a routed, public one.
            AddressTypeBlock? addressType = null;
            if (route is not null && !bogon && special is null)
            {
                var model = s.AddressType ?? AddressTypeModel.Empty;
                var own = AddressClasses.FromNetworkType(ptr?.NetworkType);
                var signals = ListSignals.Of(hits);
                addressType = model.Score(new AddressTypeFacts(own, ptr?.TypeVotes ?? 0, ptr?.TypeSamples ?? 0,
                    signals.Cloud, signals.Operator,
                    signals.Community, nameHosting, nameMobile, shared, model.Mix.Of(primary!.Asn).Without(own),
                    signals.CloudProvider, signals.OperatorProvider,
                    asnBlock is null ? null : asnBlock.Asn + (asnBlock.Name is null ? "" : " " + asnBlock.Name)));
            }

            var radius = citySource switch
            {
                "icloudRelayFeed" or "digitalOceanFeed" or "linodeFeed" or "vultrFeed" or "cloudflareFeed" => 50,
                "starlinkFeed" => 100, // the feed's city is the point of presence, labelled approximately
                not null when citySource.EndsWith("Feed", StringComparison.Ordinal) &&
                              kind == "satellitePop" => 100, // any other satellite operator's feed
                not null when citySource.EndsWith("Feed", StringComparison.Ordinal) &&
                              kind == "vpnExit" => 50, // a VPN operator's server city
                not null when citySource.EndsWith("Region", StringComparison.Ordinal) =>
                    cloudHit?.Region is { } rg && CloudRegions.CoarseKm.TryGetValue(rg, out var coarseKm)
                        ? coarseKm
                        : 50,
                // The round-trip bound plus the 30 km within which the traceroute provider snaps a probe to a data-centre city.
                _ when IsMeasuredSource(citySource) => measured is null
                    ? null
                    : fromEstimate && measured.Estimate is { } estR
                        ? estR.RadiusKm
                        : RadiusKm(measured.RttMs, 25) + ProbeSnapKm,
                "ptrHostname" => 50, // a site label names a city, not a street
                "ptrLabel" => 100, // blocks of the label were within 5 ms of probes that agreed to 100 km: a site and what it serves, not a city centre
                "traceroutePrefixHub" => obs?.HubRadiusKm ?? 50,
                "tracerouteAsnHub" => hub?.RadiusKm,
                "upstreamCountryPrior" => upstreamRadius,
                "nameCountryPrior" => nameRadius,
                "asnHubFrequencyPrior" or "countryPrior" or "dataCentrePrior" or "measuredEstimatePrior" =>
                    defaultRadius,
                _ => null
            };

            // Ping density from a fixed vantage: a liveness reading, a TTL reading, and a physical check on the city above. A city
            // farther from the vantage than the fastest round trip allows cannot be right, so its confidence drops a notch.
            DensityBlock? density = null;
            if (!isV4 || !s.Density4.TryLookup(k4, out var di, out _))
            {
                return new IpResponse(ipText, hostname, city, null, locatedCountry, locText, ptr?.SampledFrom,
                        location, org, asnBlock, carrier, connection, radius, registry, routing,
                        privacy, cloud, lists, observed, bogon || special is not null, special,
                        new AsOfBlock(s.RoutingAsOf, s.RegistryAsOf, s.LoadedAt))
                    { Density = density, Timezone = timezone, AddressType = addressType };
            }

            s.Vantages.TryGetValue(di.Vantage, out var vantage);
            bool? consistent = null;
            var within = di.MinRttMs is { } mr ? RadiusKm(mr) + ProbeSnapKm : (int?)null;
            if (within is { } w && vantage is not null && lat is { } clat && lon is { } clon &&
                cityConfidence is not "prior" and not "none")
            {
                consistent = Haversine(vantage.Lat, vantage.Lon, clat, clon) <= w;
                if (consistent == false)
                {
                    cityConfidence = cityConfidence == "high" ? "medium" : "low";
                    location = location with { CityConfidence = cityConfidence };
                }
            }

            density = new DensityBlock(di.Prefix, di.Sampled, di.Answered,
                di.Sampled == 0
                    ? 0
                    : Math.Round((double)di.Answered / di.Sampled, 2, MidpointRounding.AwayFromZero),
                DensityReading(di.Sampled, di.Answered),
                di.Ttl64 is null
                    ? null
                    : new TtlMix(di.Ttl64.Value, di.Ttl128 ?? 0, di.Ttl255 ?? 0, di.TtlOther ?? 0),
                TtlReading(di), di.MinRttMs is { } m0 ? Math.Round(m0, 2, MidpointRounding.AwayFromZero) : null,
                di.MedianRttMs is { } m1 ? Math.Round(m1, 2, MidpointRounding.AwayFromZero) : null,
                within, new VantageBlock(di.Vantage, vantage?.Location, vantage?.Lat, vantage?.Lon), consistent,
                di.SampledAt);

            return new IpResponse(ipText, hostname, city, null, locatedCountry, locText, ptr?.SampledFrom,
                    location, org, asnBlock, carrier, connection, radius, registry, routing,
                    privacy, cloud, lists, observed, bogon || special is not null, special,
                    new AsOfBlock(s.RoutingAsOf, s.RegistryAsOf, s.LoadedAt))
                { Density = density, Timezone = timezone, AddressType = addressType };

            // An operator-level hub is distrusted when two independent signals put the block in another country: the registry's, and the country the block's
            // own reverse names state (a country domain). A Taiwanese operator whose routers are seen beside a probe in the Philippines is still in Taiwan.
            bool HubDisputed(string? hubCountry) =>
                hubCountry is not null && delegation?.Country is { } regCountry &&
                ptr?.NameCountry is { } namedCountry &&
                SameCountry(namedCountry, regCountry) && !SameCountry(hubCountry, regCountry);

            bool HubAbroadForHosting(string? hubCountry) => hostingOperator && hubCountry is not null &&
                                                            delegation?.Country is { } rc0 &&
                                                            !SameCountry(hubCountry, rc0);
        }

        /// <summary>True when the reverse-DNS name marks carrier-grade NAT (a "cgnat", "cgn" or "nat" label): many subscribers share the address at once (RFC 6888, RFC 6269).</summary>
        public static bool IsSharedName(string? hostname)
        {
            return hostname is not null &&
                   hostname.ToLowerInvariant().Split('.').Any(l => l is "cgnat" or "nat" or "cgn");
        }

        /// <summary>True when the city rests on the block's own reverse DNS: a place the name spells (ptrHostname) or one its site label was measured at (ptrLabel).</summary>
        public static bool IsPtrSource(string? citySource) => citySource is "ptrHostname" or "ptrLabel";

        /// <summary>A city source that is a measurement of the block itself (tracerouteMeasured today: the method name plus "Measured"), as one test instead of a string every rule repeats.</summary>
        public static bool IsMeasuredSource(string? citySource) =>
            citySource is not null && citySource.EndsWith("Measured", StringComparison.Ordinal);

        /// <summary>A round trip to two decimals, halves away from zero: what the TypeScript port's Math.round(x * 100) / 100 gives, so a 12.625 ms probe reads 12.63 in both (banker's rounding said 12.62 here).</summary>
        public static double Round2(double x) => Math.Round(x, 2, MidpointRounding.AwayFromZero);

        /// <summary>Key of <see cref="Snapshot.CityCoords"/>.</summary>
        public static string CityKey(string country, string city)
        {
            return country.ToUpperInvariant() + "|" + city.ToLowerInvariant();
        }

        /// <summary>dark: nothing answered; sparse: under a quarter; moderate: under three fifths; dense: the rest.</summary>
        public static string DensityReading(int sampled, int answered)
        {
            return answered == 0 ? "dark" :
                answered * 4 < sampled ? "sparse" :
                answered * 5 < sampled * 3 ? "moderate" : "dense";
        }

        /// <summary>
        /// What the replies' TTLs say about the hosts, once at least four answered: windows (128) or unixLike (64, which is also
        /// Android and iOS) or networkGear (255) when seven in ten agree, otherwise mixed. Null when the TTL was not seen.
        /// </summary>
        public static string? TtlReading(DensityInfo d)
        {
            if (d.Ttl64 is null || d.Answered < 4)
            {
                return null;
            }

            var total = d.Ttl64.Value + (d.Ttl128 ?? 0) + (d.Ttl255 ?? 0) + (d.TtlOther ?? 0);
            if (total == 0)
            {
                return null;
            }

            if (d.Ttl128 * 10 >= total * 7)
            {
                return "windows";
            }

            if (d.Ttl64 * 10 >= total * 7)
            {
                return "unixLike";
            }

            return d.Ttl255 * 10 >= total * 7 ? "networkGear" : "mixed";
        }

        /// <summary>Great-circle distance in km.</summary>
        public static double Haversine(double lat1, double lon1, double lat2, double lon2)
        {
            const double r = 6371;
            var dLat = (lat2 - lat1) * Math.PI / 180;
            var dLon = (lon2 - lon1) * Math.PI / 180;
            var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) + Math.Cos(lat1 * Math.PI / 180) *
                Math.Cos(lat2 * Math.PI / 180) * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
            return 2 * r * Math.Asin(Math.Min(1, Math.Sqrt(a)));
        }

        /// <summary>
        /// Enumerated values on the wire are camelCase like the keys: "DigitalOcean" becomes digitalOcean, "Google Cloud" googleCloud,
        /// "AWS" aws, "Mobile" mobile. Null stays null.
        /// </summary>
        public static string? CamelToken(string? s)
        {
            if (string.IsNullOrEmpty(s))
            {
                return s;
            }

            var words = s.Split([' ', '-', '_'], StringSplitOptions.RemoveEmptyEntries);
            var sb = new System.Text.StringBuilder();
            for (var i = 0; i < words.Length; i++)
            {
                var w = words[i];
                if (i == 0)
                {
                    sb.Append(w.All(char.IsUpper) ? w.ToLowerInvariant() : char.ToLowerInvariant(w[0]) + w[1..]);
                }
                else
                {
                    sb.Append(char.ToUpperInvariant(w[0])).Append(w[1..]);
                }
            }

            return sb.ToString();
        }

        /// <summary>Wider than a /18 (IPv4) or a /40 (IPv6): too many addresses for one site to speak for.</summary>
        public static bool WidePrefix(string cidr)
        {
            return Addr.TryParseCidr(cidr, out var v4, out _, out _, out var len) && (v4 ? len < 18 : len < 40);
        }

        /// <summary>
        /// The distance a round trip allows: light in fibre covers about 100 km per millisecond, rounded first so 0.83 ms is 83 km
        /// and not the float's 84, with a floor for the surfaces that never claim less (a hub's radius, a measured city).
        /// </summary>
        public static int RadiusKm(double rttMs, int floorKm = 0)
        {
            return Math.Max(floorKm, (int)Math.Ceiling(Math.Round(rttMs * 100, 6)));
        }

        /// <summary>
        /// True when a measurement of the block contradicts it being at a place: the fastest probe that reached it lies within the place's
        /// radius (and the probe snap) and still took <see cref="MaxMeasuredRttMs"/> or more, which a block beside that probe would not.
        /// The same 20 ms the measurement needs to name a city at all; a routing detour (a carrier in another country) is how the rest happen.
        /// </summary>
        private static bool Contradicts(double lat, double lon, double radiusKm, MeasuredInfo? m)
        {
            return m is { Responding: true, Lat: { } plat, Lon: { } plon, RttMs: >= MaxMeasuredRttMs } &&
                   Haversine(lat, lon, plat, plon) <= radiusKm + ProbeSnapKm;
        }

        /// <summary>
        /// The provider's facility for a measured block: the one every probe's round trip allows, nearest the trilaterated estimate, when
        /// two or more probes bound the block; otherwise the nearest facility to the fastest probe inside its round trip, as before.
        /// </summary>
        private static DataCentre? SnapTo(string? provider, MeasuredInfo measured, out SnapFit? fit)
        {
            fit = null;
            var probes = Trilateration.Bounds(measured);
            if (probes.Count < 2 ||
                DataCentres.Locate(provider, probes, measured.Estimate?.Lat, measured.Estimate?.Lon) is not { } located)
            {
                return measured is { Lat: { } la, Lon: { } lo }
                    ? DataCentres.Nearest(provider, la, lo, RadiusKm(measured.RttMs, 25) + ProbeSnapKm)
                    : null;
            }

            fit = new SnapFit(probes.Count, located.Fitting);
            return located.Site;
        }

        private static SnapBlock? SnapBlockOf(DataCentre? chosen, MeasuredInfo? measured)
        {
            if (chosen is null)
            {
                return null;
            }

            var probes = Trilateration.Bounds(measured);
            var sites = DataCentres.Sites
                .Where(d => string.Equals(d.Provider, chosen.Provider, StringComparison.OrdinalIgnoreCase) &&
                            Haversine(chosen.Lat, chosen.Lon, d.Lat, d.Lon) <= 3000)
                .Select(d => new SnapSite(d.Site, d.Country, d.Lat, d.Lon,
                    probes.Count > 0 && Trilateration.Excess(d.Lat, d.Lon, probes) <= 0))
                .OrderBy(d => d.Site, StringComparer.Ordinal).ToArray();
            return new SnapBlock(chosen.Provider, chosen.Site, probes.Count, sites.Count(d => d.Fits), sites);
        }

        /// <summary>The traceroute provider places a probe by a vote among geolocation databases and snaps the city to a data-centre city within 30 km.</summary>
        public const int ProbeSnapKm = 30;

        /// <summary>
        /// From this round trip up the nearest probe's city is too coarse to name the block's (5 ms is about 500 km): the city shown is
        /// the one the probes' discs overlap around, and the probe's city stays on the record as the nearest probe.
        /// </summary>
        public const double MaxProbeCityRttMs = 5;

        /// <summary>Territories the registries list as countries of their own, with the state they belong to: a ".fr" name on a Martinique block moves nothing.</summary>
        private static readonly Dictionary<string, string> sovereign = new(StringComparer.OrdinalIgnoreCase)
        {
            ["MQ"] = "FR", ["GP"] = "FR", ["RE"] = "FR", ["GF"] = "FR", ["YT"] = "FR", ["PM"] = "FR", ["PF"] = "FR",
            ["NC"] = "FR", ["WF"] = "FR", ["BL"] = "FR", ["MF"] = "FR",
            ["PR"] = "US", ["GU"] = "US", ["VI"] = "US", ["AS"] = "US", ["MP"] = "US",
            ["AW"] = "NL", ["CW"] = "NL", ["SX"] = "NL", ["BQ"] = "NL", ["GL"] = "DK", ["FO"] = "DK", ["AX"] = "FI",
            ["SJ"] = "NO", ["BV"] = "NO"
        };

        /// <summary>The same country, or one of them a territory of the other.</summary>
        internal static bool SameCountry(string? a, string? b)
        {
            if (a is null || b is null)
            {
                return false;
            }

            return string.Equals(a, b, StringComparison.OrdinalIgnoreCase) ||
                   (sovereign.TryGetValue(b, out var sb) && string.Equals(sb, a, StringComparison.OrdinalIgnoreCase)) ||
                   (sovereign.TryGetValue(a, out var sa) && string.Equals(sa, b, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>Whether a measured block's headline city is the overlap's, not the nearest probe's.</summary>
        public static bool CityFromEstimate(double rttMs, string? estimateCity) =>
            estimateCity is not null && rttMs >= MaxProbeCityRttMs;

        /// <summary>The rung of the ladder a city source belongs to (the names <see cref="DecisionStep.Rung"/> uses).</summary>
        public static string? RungOf(string? citySource)
        {
            return citySource switch
            {
                null => null,
                "icloudRelayFeed" => "relayFeed",
                "anycast" => "anycast",
                "ptrHostname" or "ptrLabel" => "siteLabel",
                _ when citySource.EndsWith("Measured", StringComparison.Ordinal) => "measured",
                "traceroutePrefixHub" => "prefixHub",
                "tracerouteAsnHub" => "asnHub",
                "nameCountryPrior" => "nameCountry",
                "upstreamCountryPrior" => "carrierCountry",
                "dataCentrePrior" => "dataCentre",
                "asnHubFrequencyPrior" => "asnHubDefault",
                "measuredEstimatePrior" => "measuredEstimate",
                "countryPrior" => "countryDefault",
                _ when citySource.EndsWith("Feed", StringComparison.Ordinal) => "geofeed",
                _ when citySource.EndsWith("Region", StringComparison.Ordinal) => "cloudRegion",
                _ => null
            };
        }

        /// <summary>
        /// The ladder as data: every rung in the order Resolve tries them, with what it had for this block and why it did or did not choose.
        /// Pure over the same values the ladder read, so the two cannot disagree.
        /// </summary>
        private static DecisionStep[] BuildDecision(string? city, string? citySource, ListEntry? relayHit,
            ListEntry? geoListHit, ListEntry[] hits,
            ListEntry? cloudHit, bool isAnycast, PtrInfo? ptr, MeasuredInfo? measured, ObservedInfo? obs,
            ObservedAsnInfo? obsAsn, bool providerAsn,
            string? hostProvider, DelegationInfo? delegation, Snapshot s, string? nameCountry,
            string? upstreamCountry, bool namesAgreeWithRegistry, string? defaultCountry, bool defaultsWalked,
            CityInfo? anchor, DataCentre? guess,
            HubInfo? topHub, double topReach, DataCentre? snappedTo, SnapFit? snapFit, bool fromEstimate,
            CorroborationBlock? corroboration,
            Func<string?, bool> hubDisputed, Func<string?, bool> hubAbroadForHosting)
        {
            var steps = new List<DecisionStep>(14);
            // Which rung chose. A relay list that carries a city is the first rung, whatever name its source carries (Cloudflare WARP's is cloudflareFeed).
            var relayCity = relayHit?.Region!.Split('/') is [_, _, { Length: > 0 } rp, ..] ? rp : null;
            // The relay list is the first rung whatever name its source carries (WARP's is cloudflareFeed); when the measurement replaced the
            // stated city, the measured rung chose and the stated rung is marked replaced.
            var replaced = corroboration is { Result: "replaces" }
                ? relayCity is not null ? "relayFeed" : RungOf(corroboration.StatedSource)
                : null;
            var chosen = replaced is not null ? "measured" :
                city is null && citySource != "anycast" ? null :
                relayCity is not null ? "relayFeed" : RungOf(citySource);
            var seen = false;
            var rtt = measured is null ? 0 : Round2(measured.RttMs);
            // 1. The relay list.
            var relayAny = hits.FirstOrDefault(h => h.Category == "relay");
            Rung("relayFeed", relayCity is not null,
                relayAny is not null && relayCity is null
                    ? $"{relayAny.Provider}'s list covers the range but names no city"
                    : null,
                relayCity is not null
                    ? $"{relayHit!.Provider} publishes {relayCity} for this range"
                    : "no relay list covers the address");

            // 2. Operator geofeeds, satellite and VPN lists.
            var geoAny = hits.FirstOrDefault(h =>
                h is { Category: "cloud", Provider: "DigitalOcean" or "Linode" or "Vultr" or "Cloudflare" } or
                    { Category: "satellite" or "vpn" });
            var geoCity = geoListHit?.Region!.Split('/') is [_, _, { Length: > 0 } gp, ..] ? gp : null;
            Rung("geofeed", geoCity is not null,
                geoAny is not null && geoCity is null
                    ? $"{geoAny.Provider}'s list covers the range but gives no city"
                    : null,
                geoCity is not null
                    ? $"{geoListHit!.Provider}'s list places the address in {geoCity}"
                    : "no operator list with a place covers the address");

            // 3. The cloud region table.
            var regionKnown = cloudHit?.Region is { } reg0 && CloudRegions.Map.ContainsKey(reg0);
            var anycastService = cloudHit is not null && AnycastSources.IsAnycastService(cloudHit.Service);
            Rung("cloudRegion", regionKnown && !anycastService,
                cloudHit is null
                    ? null
                    : anycastService
                        ? $"{cloudHit.Provider} serves {cloudHit.Service} from everywhere: its region names no city"
                        : string.IsNullOrEmpty(cloudHit.Region)
                            ? $"{cloudHit.Provider} publishes the range without a region"
                            : !regionKnown
                                ? $"{cloudHit.Provider} region {cloudHit.Region} is not in the region table"
                                : null,
                regionKnown
                    ? $"{cloudHit!.Provider} region {cloudHit.Region} is {CloudRegions.Map[cloudHit.Region!].City}"
                    : "no cloud range file covers the address");

            // 4. Anycast.
            Rung("anycast", isAnycast, null,
                isAnycast ? "served from many places at once: no single city" : "not anycast");

            // 5. The block's own site label.
            Rung("siteLabel", ptr?.City is not null, null,
                ptr?.City is not null
                    ? $"the block's reverse DNS {(ptr.CityKind == "label" ? "label was measured at" : "names")} {ptr.City} ({ptr.NamedSamples} {(ptr.NamedSamples == 1 ? "sample" : "samples")})"
                    : ptr?.HostName is not null
                        ? "the reverse DNS name states no place"
                        : "no reverse DNS sample");

            // 6. A traceroute that reached the block. Its outcome is about the measurement itself, wherever the city came from.
            switch (measured)
            {
                case null:
                    Rung("measured", false, null, "no traceroute reached the block");
                    break;
                case { EdgeOnly: true, City: null }:
                    Rung("measured", false, "traces stopped at the operator's edge", "");
                    break;
                case { Responding: false }:
                    Rung("measured", false, "traces got into the operator's network but not to the block", "");
                    break;
                case { RttMs: >= MaxMeasuredRttMs }:
                    Rung("measured", false,
                        $"the nearest probe, in {measured.City}, took {rtt} ms: too far to name its city", "");
                    break;
                case not null when corroboration is { Result: "agrees" }:
                    steps.Add(new DecisionStep("measured", "corroborates",
                        $"a probe in {corroboration.MeasuredCity} reached the block in {corroboration.RttMs} ms, {corroboration.DistanceKm} km from {corroboration.StatedCity}: it agrees"));
                    break;
                default:
                    Rung("measured", true, null,
                        corroboration is { Result: "replaces" }
                            ? $"a probe in {corroboration.MeasuredCity} reached the block in {corroboration.RttMs} ms, {corroboration.DistanceKm} km from {corroboration.StatedCity}, which the round trips rule out"
                            : snappedTo is not null && IsMeasuredSource(citySource)
                                ? $"a probe in {measured.City} reached the block in {rtt} ms; snapped to {snappedTo.Provider}'s {snappedTo.Site}"
                                : fromEstimate && IsMeasuredSource(citySource)
                                    ? $"the nearest probe, in {measured.City}, took {rtt} ms; the city is the overlap of the probes' round trips"
                                    : $"a probe in {measured.City} reached the block in {rtt} ms");
                    break;
            }

            // 7. Routers inside this very prefix.
            Rung("prefixHub", obs?.Hub is not null, null,
                obs?.Hub is { } ph ? $"routers inside this prefix were seen in {ph.City}"
                : obs is not null ? "routers of this prefix were seen but no hub formed"
                : "no routers of this prefix were seen");

            // 8. The operator's hub, with the same tests the ladder applied, in the same order.
            if (obsAsn is { Hubs.Length: > 0 })
            {
                var h = obsAsn.Hubs.OrderByDescending(x => x.Weight).ThenByDescending(x => x.Routers).First();
                var total = obsAsn.Hubs.Sum(x => x.Weight);
                var cluster = obsAsn.Hubs.Where(x => Haversine(h.Lat, h.Lon, x.Lat, x.Lon) <= AsnHubClusterKm)
                    .Sum(x => x.Weight);
                var concentrated = obsAsn.Hubs.Length == 1 || (total > 0 && cluster * 3 >= total * 2);
                var hubRadius = RadiusKm(h.MinRtt, 50);
                var reason = providerAsn && !obsAsn.Hubs.Any(x => x.Named)
                    ? $"{hostProvider ?? "the operator"} is a listed global provider: where its routers are seen says nothing about a customer block"
                    : !concentrated
                        ? $"the operator's routers are spread over {obsAsn.Hubs.Length} cities and {h.City} holds under two thirds of them: no single hub"
                        : !h.Named && Contradicts(h.Lat, h.Lon, hubRadius, measured)
                            ? Ruled(hubRadius, h.City)
                            : hubDisputed(h.Country)
                                ? $"the registry and the block's own names both say {delegation?.Country}; the routers are in {h.Country}"
                                : hubAbroadForHosting(h.Country)
                                    ? $"a hosting operator's routers in {h.City} ({h.Country}) say where one of its sites is, not where a block registered in {delegation?.Country} is"
                                    : null;
                Rung("asnHub", reason is null, reason, $"the operator's routers are mostly seen in {h.City}");
            }
            else
            {
                Rung("asnHub", false, null, "the operator's routers were not seen");
            }

            // 9. The country the block's own names state.
            var rawName = ptr?.NameCountry;
            if (rawName is null)
            {
                Rung("nameCountry", false, null, ptr is null ? "no reverse DNS sample" : "the names state no country");
            }
            else if (nameCountry is null)
            {
                Rung("nameCountry", false,
                    $"the names state {rawName} but the network is not an access network: a company's domain says where the company is",
                    "");
            }
            else if (SameCountry(nameCountry, delegation?.Country))
            {
                // codeql[cs/constant-condition]
                Rung("nameCountry", false, null, $"the names state the registry's own country, {delegation?.Country}");
            }
            else if (obs is { Contradiction: true, Countries.Length: > 0 })
            {
                Rung("nameCountry", false,
                    $"the traceroute puts the block in {obs.Countries[0].Country}, which outranks the names", "");
            }
            else
            {
                var nc = s.CountryPrior.GetValueOrDefault(nameCountry.ToUpperInvariant());
                Rung("nameCountry", nc is not null,
                    nc is null ? $"no city grid for {nameCountry.ToUpperInvariant()}" : null,
                    $"the names state {nameCountry.ToUpperInvariant()}; its biggest city, {nc?.City}, is offered as an estimate");
            }

            // 10. The single-country carrier.
            if (upstreamCountry is null)
            {
                Rung("carrierCountry", false, null, "no single-country carrier announces the block");
            }
            else if (namesAgreeWithRegistry)
            {
                Rung("carrierCountry", false,
                    $"the registry and the block's names agree on {delegation?.Country}; the carrier's country does not move it",
                    "");
            }
            else if (obs is { Contradiction: true, Countries.Length: > 0 })
            {
                Rung("carrierCountry", false,
                    $"the traceroute puts the block in {obs.Countries[0].Country}, which outranks the carrier", "");
            }
            else
            {
                var uc = s.CountryPrior.GetValueOrDefault(upstreamCountry);
                Rung("carrierCountry", uc is not null, uc is null ? $"no city grid for {upstreamCountry}" : null,
                    $"announced through a carrier whose customers are almost all in {upstreamCountry}; its biggest city, {uc?.City}, is offered as an estimate");
            }

            // 11. A listed provider's facility.
            if (hostProvider is null)
            {
                Rung("dataCentre", false, null, "not a listed provider's block");
            }
            else if (defaultCountry is null)
            {
                Rung("dataCentre", false, null, "no country to look for a facility in");
            }
            else if (!defaultsWalked)
            {
                Rung("dataCentre", true, null, $"{hostProvider}'s block: a facility guess was not needed");
            }
            else if (guess is null)
            {
                Rung("dataCentre", false, null, $"{hostProvider} has no listed site in {defaultCountry}");
            }
            else
            {
                var contradicted = snapFit is null && anchor is not null &&
                                   Contradicts(guess.Lat, guess.Lon, anchor.RadiusKm, measured);
                Rung("dataCentre", !contradicted, contradicted ? Ruled(anchor!.RadiusKm, guess.Site) : null,
                    snapFit is not null
                        ? $"{hostProvider}'s {guess.Site}: {snapFit.Fitting} of its sites {(snapFit.Fitting == 1 ? "fits" : "fit")} every probe's round trip"
                        : $"{hostProvider}'s site nearest {anchor?.City}: {guess.Site}");
            }

            // 12. The operator's most-seen hub as a default.
            if (topHub is null)
            {
                Rung("asnHubDefault", false, null, "the operator's routers were not seen");
            }
            else
            {
                var defRadius = Math.Max(topHub.Named ? 25 : 50, topReach);
                var reason = providerAsn
                    ? $"{hostProvider ?? "the operator"} is a listed global provider: its most-seen hub says nothing about a customer block"
                    : hubDisputed(topHub.Country)
                        ? $"the registry and the block's own names both say {delegation?.Country}; the routers are in {topHub.Country}"
                        : hubAbroadForHosting(topHub.Country)
                            ? $"a hosting operator's routers in {topHub.City} ({topHub.Country}) say where one of its sites is, not where a block registered in {delegation?.Country} is"
                            : topReach > Trilateration.MaxUsefulRadiusKm
                                ? $"the operator's hubs span {Math.Round(topReach).ToString("N0", System.Globalization.CultureInfo.InvariantCulture)} km: a global network, so its most-seen hub is no default for this block"
                                : Contradicts(topHub.Lat, topHub.Lon, defRadius, measured)
                                    ? Ruled(defRadius, topHub.City)
                                    : null;
                Rung("asnHubDefault", reason is null, reason,
                    $"{topHub.City} holds the largest share of where the operator's routers are seen");
            }

            // 13. The overlap of a distant measurement's round trips.
            if (measured is null)
            {
                Rung("measuredEstimate", false, null, "no traceroute reached the block");
            }
            else if (!measured.Responding)
            {
                Rung("measuredEstimate", false, null, "no probe reached the block, so there is no overlap to draw");
            }
            else if (measured.Estimate is null)
            {
                Rung("measuredEstimate", false, null, "the probes' round trips give no usable overlap");
            }
            else if (measured.Estimate.City is null)
            {
                Rung("measuredEstimate", false, null, "the overlap has no city near its centre");
            }
            else if (measured.RttMs < MaxMeasuredRttMs)
            {
                Rung("measuredEstimate", true, null,
                    $"the overlap around {measured.Estimate.City}, within {measured.Estimate.RadiusKm} km, backs the measured city");
            }
            else
            {
                Rung("measuredEstimate", true, null,
                    $"the round trips of {measured.Estimate.Probes} probes overlap around {measured.Estimate.City}, within {measured.Estimate.RadiusKm} km");
            }

            // 14. The country's biggest city.
            if (defaultCountry is null)
            {
                Rung("countryDefault", false, null, "no registry country");
            }
            else if (!s.CountryPrior.TryGetValue(defaultCountry, out var cp))
            {
                Rung("countryDefault", false, null, $"no city grid for {defaultCountry}");
            }
            else
            {
                var contradicted = Contradicts(cp.Lat, cp.Lon, cp.RadiusKm, measured);
                Rung("countryDefault", !contradicted, contradicted ? Ruled(cp.RadiusKm, cp.City) : null,
                    $"{cp.City} is the most populous city of {defaultCountry}");
            }

            return [.. steps];

            string Ruled(double radiusKm, string place) =>
                $"the nearest probe, in {measured!.City}, took {rtt} ms and lies within {Math.Round(radiusKm + ProbeSnapKm)} km of {place}: the block is not there";

            // One rung: has = the rung had something that could have placed the block; ruledOut = it had data a rule set aside, with the reason.
            void Rung(string name, bool has, string? ruledOut, string note)
            {
                string outcome;
                if (name == chosen)
                {
                    outcome = "chose";
                }
                else if (name == replaced)
                {
                    outcome = "replaced";
                }
                else if (!has && ruledOut is null)
                {
                    outcome = "nothing";
                }
                else if (seen && name != "measured")
                {
                    outcome = "notNeeded"; // a rung above had chosen; what this one had is still worth a line
                }
                else
                {
                    outcome = ruledOut is not null ? "ruledOut" : "notNeeded";
                }

                steps.Add(new DecisionStep(name, outcome,
                    outcome == "ruledOut" || note.Length == 0 ? ruledOut ?? note : note));
                if (name == chosen)
                {
                    seen = true;
                }
            }
        }

        /// <summary>
        /// What the location rests on, as short statements in the order of weight: the registry and the origin's registration, the carrier
        /// when it moved the country, the source that chose the city, and what a traceroute made of it.
        /// </summary>
        private static EvidenceItem[] BuildEvidence(DelegationInfo? delegation, AsnBlock? asn, Snapshot s,
            RouteInfo? route,
            string? carrierCountry, string? city, string? citySource, ListEntry? cloudHit, ListEntry? geoListHit,
            MeasuredInfo? measured,
            CorroborationBlock? corroboration, DataCentre? snappedTo, SnapFit? snapFit, bool fromEstimate = false,
            string? nameCountry = null, ListEntry? relayHit = null)
        {
            var o = new List<EvidenceItem>();
            if (delegation is not null)
            {
                o.Add(new EvidenceItem("registry",
                    $"{delegation.Registry} lists {delegation.Range} for a holder in {delegation.Country ?? "an unnamed country"}"));
            }

            if (asn?.Country is { } ac)
            {
                o.Add(new EvidenceItem("asn", $"{asn.Asn} is registered in {ac}"));
            }

            if (carrierCountry is not null && route is not null)
            {
                var up = route.Origins.MaxBy(x => x.Peers)?.Upstream;
                var upName = up is { } u
                    ? SplitName(s.AsnNames.GetValueOrDefault(u)?.Name).Name ?? $"AS{u}"
                    : "its upstream";
                o.Add(new EvidenceItem("carrier",
                    $"announced through {upName}, whose customer networks are almost all in {carrierCountry}"));
            }

            if (nameCountry is not null)
            {
                o.Add(new EvidenceItem("name",
                    $"the block's reverse-DNS names state {nameCountry}, where the registry lists {delegation?.Country ?? "no country"}"));
            }

            if (city is not null && citySource is not null)
            {
                var region = cloudHit?.Region;
                var detail = citySource switch
                {
                    "icloudRelayFeed" => $"Apple's iCloud Private Relay list places the range in {city}",
                    _ when IsMeasuredSource(citySource) => measured is null
                        ? $"a traceroute placed the block in {city}"
                        : fromEstimate && measured.Estimate is { } estE
                            ? $"the round trips of {estE.Probes} probes overlap around {city}, within {estE.RadiusKm} km; the nearest probe, in {measured.City}, took {Round2(measured.RttMs)} ms"
                            : $"a probe in {measured.City} reached the block in {Round2(measured.RttMs)} ms",
                    "traceroutePrefixHub" => $"routers inside this prefix were seen in {city}",
                    "tracerouteAsnHub" => $"the operator's routers were mostly seen in {city}",
                    "ptrHostname" => $"the block's reverse DNS names {city}",
                    "ptrLabel" =>
                        $"the block's reverse DNS carries a site label, and blocks carrying that label were measured at {city}",
                    "upstreamCountryPrior" =>
                        $"{city} is the most populous city of the carrier's country: a default, not a finding",
                    "nameCountryPrior" =>
                        $"{city} is the most populous city of the country the block's names state: a default, not a finding",
                    "asnHubFrequencyPrior" =>
                        $"{city} is where most of the operator's routers were seen: a default, not a finding",
                    "countryPrior" => $"{city} is the most populous city of the country: a default, not a finding",
                    "dataCentrePrior" =>
                        $"{snappedTo?.Provider} has a data centre at {city}, the nearest of its sites in the country to its most populous city: a guess, not a finding",
                    "measuredEstimatePrior" => measured?.Estimate is { } estP
                        ? $"the round trips of {estP.Probes} probes overlap around {city}, within {estP.RadiusKm} km; the nearest probe, in {measured.City}, took {Round2(measured.RttMs)} ms, too far to name a city: an estimate from distance alone, not a finding"
                        : $"the probes' round trips overlap around {city}: an estimate from distance alone, not a finding",
                    _ when citySource.EndsWith("Region", StringComparison.Ordinal) =>
                        $"{cloudHit?.Provider} publishes the range for {region}, {city}",
                    _ when citySource.EndsWith("Feed", StringComparison.Ordinal) =>
                        $"{(relayHit ?? geoListHit ?? cloudHit)?.Provider}'s published list places the address in {city}",
                    _ => $"{citySource} places the address in {city}"
                };
                var kind = citySource switch
                {
                    "ptrHostname" or "ptrLabel" => "label",
                    "traceroutePrefixHub" or "tracerouteAsnHub" or "measuredEstimatePrior" => "traceroute",
                    _ when IsMeasuredSource(citySource) => "traceroute",
                    "upstreamCountryPrior" or "nameCountryPrior" or "asnHubFrequencyPrior" or "countryPrior"
                        or "dataCentrePrior" => "default",
                    _ when citySource.EndsWith("Region", StringComparison.Ordinal) => "cloud",
                    _ => "feed"
                };
                o.Add(new EvidenceItem(kind, detail));
            }

            if (snappedTo is not null && snapFit is not null)
            {
                o.Add(new EvidenceItem("datacentre", snapFit.Fitting == 1
                    ? $"{snappedTo.Provider} has a data centre at {snappedTo.Site}, the only one of its sites that all {snapFit.Probes} probes' round trips allow"
                    : $"{snappedTo.Provider} has a data centre at {snappedTo.Site}: {snapFit.Fitting} of its sites fit all {snapFit.Probes} probes' round trips, and this is the nearest to where they overlap"));
            }
            else if (snappedTo is not null && measured is not null)
            {
                o.Add(new EvidenceItem("datacentre",
                    $"{snappedTo.Provider} has a data centre at {snappedTo.Site}, the nearest of its sites within {Math.Round(RadiusKm(measured.RttMs, 25) + (double)ProbeSnapKm)} km of the probe in {measured.City}"));
            }

            if (corroboration is not null)
            {
                o.Add(new EvidenceItem("traceroute",
                    corroboration.Result == "agrees"
                        ? $"a probe in {corroboration.MeasuredCity} reached the block in {corroboration.RttMs} ms, {corroboration.DistanceKm} km from {corroboration.StatedCity}: it agrees"
                        : $"a probe in {corroboration.MeasuredCity} reached the block in {corroboration.RttMs} ms, {corroboration.DistanceKm} km from {corroboration.StatedCity}: {corroboration.StatedCity} cannot be right"));
            }
            else if (measured is not null && !IsMeasuredSource(citySource) && citySource != "measuredEstimatePrior")
            {
                o.Add(new EvidenceItem("traceroute",
                    measured is { EdgeOnly: true, City: null } ? "traces stopped at the operator's edge"
                    : !measured.Responding ? "traces got into the operator's network but not to the block"
                    : $"the fastest probe took {Round2(measured.RttMs)} ms, too far to place the block"));
            }

            return [.. o];
        }

        /// <summary>
        /// The radius a stated source gives its city, before any measurement is weighed against it (the same figures the record's
        /// accuracy radius uses for those sources).
        /// </summary>
        private static int StatedRadiusKm(string? source, string? region, string? listCategory, ObservedInfo? obs,
            HubBlock? hub)
        {
            return source switch
            {
                "icloudRelayFeed" or "digitalOceanFeed" or "linodeFeed" => 50,
                "starlinkFeed" or "ptrLabel" => 100,
                not null when source.EndsWith("Feed", StringComparison.Ordinal) =>
                    listCategory == "satellite" ? 100 : 50,
                not null when source.EndsWith("Region", StringComparison.Ordinal) =>
                    region is not null && CloudRegions.CoarseKm.TryGetValue(region, out var coarse) ? coarse : 50,
                "traceroutePrefixHub" => obs?.HubRadiusKm ?? 50,
                "tracerouteAsnHub" => hub?.RadiusKm ?? 50,
                _ => 50
            };
        }

        /// <summary>The lower of two confidences (none, low, medium, high).</summary>
        public static string Lowest(string a, string b)
        {
            return Rank(a) <= Rank(b) ? a : b;

            static int Rank(string c) => c switch { "high" => 3, "medium" => 2, "low" => 1, _ => 0 };
        }

        /// <summary>One notch up: low to medium, medium to high; high and none stay.</summary>
        public static string Raised(string confidence)
        {
            return confidence switch { "low" => "medium", "medium" => "high", _ => confidence };
        }

        /// <summary>One notch down: high to medium, medium to low; low and none stay.</summary>
        public static string Lowered(string confidence)
        {
            return confidence switch { "high" => "medium", "medium" => "low", _ => confidence };
        }

        private static readonly HashSet<string> secondLevelSuffixes = new(StringComparer.Ordinal)
            { "co", "com", "net", "org", "gov", "edu", "ac", "or", "ne", "biz", "info", "nom", "mil", "gob", "web" };

        /// <summary>
        /// Whether a registrable domain looks like the operator's own: its first label and a word of the operator's name or handle (four letters or more, case and punctuation ignored)
        /// contain one another. The domain comes from a reverse DNS name, which on a hosting or transit network is often a customer's, so false means "probably not the operator's".
        /// </summary>
        public static bool DomainResemblesOperator(string domain, string? name, string? handle)
        {
            var label = Norm(domain.Split('.')[0]);
            if (label.Length < 3)
            {
                return false;
            }

            var words = new List<string>();
            foreach (var source in new[] { name, handle })
            {
                if (source is null)
                {
                    continue;
                }

                words.AddRange(source.Split([' ', '-', '_', ',', '.'], StringSplitOptions.RemoveEmptyEntries)
                    .Select(Norm).Where(w => w.Length >= 4));
                words.Add(Norm(source));
            }

            return words.Any(w =>
                w.Length >= 3 && (w.Contains(label, StringComparison.Ordinal) ||
                                  label.Contains(w, StringComparison.Ordinal)));

            static string Norm(string v) => new([.. v.ToLowerInvariant().Where(char.IsLetterOrDigit)]);
        }

        /// <summary>Registrable domain of a hostname: last two labels, or three when the second-level label is a generic ccTLD prefix (co.uk, com.pl, ac.jp).</summary>
        public static string? RegistrableDomain(string? hostname)
        {
            if (string.IsNullOrWhiteSpace(hostname))
            {
                return null;
            }

            var labels = hostname.Trim().TrimEnd('.').ToLowerInvariant().Split('.');
            if (labels.Length < 2 || labels.All(l => l.All(char.IsDigit)))
            {
                return null;
            }

            var take = labels is [_, _, .., { Length: 2 }] && secondLevelSuffixes.Contains(labels[^2]) ? 3 : 2;
            return string.Join('.', labels[^take..]);
        }

        /// <summary>RPKI origin validation: valid when a covering ROA names this origin with maxLength >= the route length; invalid when ROAs cover it but none match; otherwise not found.</summary>
        private static string Rpki(Snapshot s, string prefix, long origin)
        {
            if (!Addr.TryParseCidr(prefix, out var isV4, out var k4, out var k6, out var len))
            {
                return "notFound";
            }

            var covering =
                (isV4 ? s.Roas4.Covering(k4).SelectMany(x => x.Value) : s.Roas6.Covering(k6).SelectMany(x => x.Value))
                .Where(r => r.PrefixLength <= len).ToArray();
            if (covering.Length == 0)
            {
                return "notFound";
            }

            return covering.Any(r => r.Asn == origin && r.MaxLength >= len) ? "valid" : "invalid";
        }

        /// <summary>
        /// Registry ASN names come as "HANDLE Description" (RIPE, APNIC) or "HANDLE - Description" (ARIN). Returns the handle and the
        /// human name separately; when there is no recognisable handle the whole string is the name.
        /// </summary>
        /// <summary>
        /// The country of the carrier a block is announced through, when that carrier serves a single country (most of the networks that
        /// use it as their upstream are registered there) and it is not the country the registry gives. It is only a third opinion:
        /// when the origin AS is registered in the same country as the allocation (T-Mobile Polska, Polish ASN, Polish range, transit
        /// from Deutsche Telekom) the two already agree and a foreign carrier changes nothing. Null otherwise.
        /// </summary>
        public static string? UpstreamCountry(Snapshot s, RouteInfo? route, DelegationInfo? delegation)
        {
            if (route is null)
            {
                return null;
            }

            var primary = route.Origins.MaxBy(o => o.Peers)!;
            if (s.AsnNames.TryGetValue(primary.Asn, out var origin) && origin.Country is not null &&
                string.Equals(origin.Country, delegation?.Country, StringComparison.OrdinalIgnoreCase))
            {
                return null; // the registry and the origin's own registration agree: no third opinion is needed
            }

            if (primary.Upstream is { } up && s.AsnNames.TryGetValue(up, out var info) &&
                info.Domestic is { } country &&
                !string.Equals(country, delegation?.Country, StringComparison.OrdinalIgnoreCase))
            {
                return country;
            }

            return null;
        }

        public static (string? Handle, string? Name) SplitName(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return (null, null);
            }

            var dash = raw.IndexOf(" - ", StringComparison.Ordinal);
            if (dash > 0 && IsHandle(raw.AsSpan(0, dash)))
            {
                return (raw[..dash], raw[(dash + 3)..].Trim());
            }

            var space = raw.IndexOf(' ');
            if (space > 0 && IsHandle(raw.AsSpan(0, space)) && space + 1 < raw.Length)
            {
                return (raw[..space], raw[(space + 1)..].Trim());
            }

            return (null, raw.Trim());
        }

        private static bool IsHandle(ReadOnlySpan<char> s)
        {
            if (s.Length < 2)
            {
                return false;
            }

            var letters = 0;
            foreach (var c in s)
            {
                if (char.IsLetter(c))
                {
                    if (char.IsLower(c))
                    {
                        return false;
                    }

                    letters++;
                }
                else if (!(char.IsDigit(c) || c == '-' || c == '_' || c == '.'))
                {
                    return false;
                }
            }

            return letters > 0;
        }
    }
}