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
using Svirfd.Store;

namespace Svirfd.AddressType
{
    /// <summary>
    /// What a lookup needs besides the block's own facts, counted once per full snapshot: each origin operator's mix of PTR-block
    /// classes, and the result of checking the scoring against the operators' own hostnames (the gate). Immutable, and it holds
    /// nothing of the snapshot it was built from, so replacing the snapshot frees the old index.
    /// </summary>
    public sealed class AddressTypeModel
    {
        /// <summary>No mix and every operator-basis label withheld: what a snapshot that never met a store scores with.</summary>
        public static readonly AddressTypeModel Empty = new(DateTime.MinValue, OperatorMix.Empty,
            AddressTypeCheck.Empty);

        private AddressTypeModel(DateTime builtAt, OperatorMix mix, AddressTypeCheck check)
        {
            BuiltAt = builtAt;
            Mix = mix;
            Check = check;
            Gate = check.Gate;
        }

        // ReSharper disable once ReplaceAutoPropertyWithComputedProperty
        public string Version { get; } = AddressTypeWeights.Version;
        public DateTime BuiltAt { get; }
        public OperatorMix Mix { get; }
        public AddressTypeCheck Check { get; }
        public AddressTypeGate Gate { get; }

        public AddressTypeBlock Score(in AddressTypeFacts facts)
        {
            return AddressTypeScorer.Score(in facts, Gate);
        }

        /// <summary>One PTR block as the build reads it: small, and gone when the build ends.</summary>
        private struct Block
        {
            public long Asn; // 0: not routed, so a lookup would give no block
            public sbyte Class; // -1: the hostname says nothing counted
            public byte Votes, Samples;
            public bool Shared, NameAllowed, NameHosting, NameMobile, Held;
            public ListSignals Lists;
        }

        /// <summary>
        /// Counts the mix over every PTR block, then checks the scoring against the hostnames on a held-out tenth of them and sets
        /// the gate. Deterministic: the held-out blocks are chosen by a stable hash of the prefix, and nothing is random or timed.
        /// </summary>
        public static AddressTypeModel Build(Snapshot s, DateTime builtAt)
        {
            var blocks = new List<Block>(s.Ptr4.Count + s.Ptr6.Count);
            var names = new Dictionary<long, (bool Hosting, bool Mobile)>();
            var routedBlocks = 0;
            foreach (var (net, len, ptr) in s.Ptr4.Entries())
            {
                var route = s.Routes4.TryLookup(net, out var r, out _) ? r : null;
                var lists = ListSignals.Of(s.Lists4.Covering(net).SelectMany(c => c.Value));
                blocks.Add(Read(s, ptr, route, lists, IsHeldOut(0, 0, net, len), names));
            }

            foreach (var (net, len, ptr) in s.Ptr6.Entries())
            {
                var route = s.Routes6.TryLookup(net, out var r, out _) ? r : null;
                var lists = ListSignals.Of(s.Lists6.Covering(net).SelectMany(c => c.Value));
                blocks.Add(Read(s, ptr, route, lists, IsHeldOut(1, (ulong)(net >> 64), (ulong)net, len), names));
            }

            var served = new OperatorMix.Builder();
            var held = new OperatorMix.Builder();
            var cloudBlocks = 0;
            var cloudHosting = 0;
            foreach (var b in blocks)
            {
                if (b.Asn != 0)
                {
                    routedBlocks++;
                }

                if (b.Lists.Cloud && b.Class >= 0)
                {
                    cloudBlocks++;
                    if (b.Class == (sbyte)AddressClass.Hosting)
                    {
                        cloudHosting++;
                    }
                }

                if (b.Asn == 0 || b.Class < 0)
                {
                    continue;
                }

                served.Add(b.Asn, (AddressClass)b.Class);
                if (!b.Held)
                {
                    held.Add(b.Asn, (AddressClass)b.Class);
                }
            }

            var servedMix = served.Build();
            var checkMix = held.Build();

            // Held-out blocks scored without their hostname, the check mix not containing any held-out block, so a block never votes for itself.
            // Only labels whose strongest evidence is the operator are counted: those are the ones the gate guards.
            var labelled = new int[AddressClasses.Count];
            var agreed = new int[AddressClasses.Count];
            var hostnameBlocks = new int[AddressClasses.Count];
            var heldOut = 0;
            var heldWithHostname = 0;
            // ReSharper disable once ForeachCanBePartlyConvertedToQueryUsingAnotherGetEnumerator
            foreach (var b in blocks)
            {
                if (!b.Held || b.Asn == 0)
                {
                    continue;
                }

                heldOut++;
                if (b.Class < 0)
                {
                    continue;
                }

                heldWithHostname++;
                hostnameBlocks[b.Class]++;
                var facts = new AddressTypeFacts(CloudListed: b.Lists.Cloud, OperatorListed: b.Lists.Operator,
                    CommunityListed: b.Lists.Community,
                    NameHosting: b.NameHosting, NameMobile: b.NameMobile, Mix: checkMix.Of(b.Asn));
                var (label, basis) = AddressTypeScorer.Decide(in facts);
                if (label is not { } l || basis != EvidenceKind.Operator)
                {
                    continue;
                }

                labelled[(int)l]++;
                if ((int)l == b.Class)
                {
                    agreed[(int)l]++;
                }
            }

            var rows = new AgreementRow[AddressClasses.Count];
            for (var c = 0; c < rows.Length; c++)
            {
                var share = labelled[c] == 0 ? (double?)null : Math.Round((double)agreed[c] / labelled[c], 4);
                var open = labelled[c] >= AddressTypeWeights.GateMinLabels &&
                           share >= AddressTypeWeights.GateMinAgreement;
                rows[c] = new AgreementRow(AddressClasses.Name((AddressClass)c), labelled[c], agreed[c], share,
                    hostnameBlocks[c],
                    hostnameBlocks[c] == 0 ? null : Math.Round((double)agreed[c] / hostnameBlocks[c], 4), open);
            }

            var gate = new AddressTypeGate(rows[0].Open, rows[1].Open, rows[2].Open, rows[3].Open);

            // Coverage under what will be served: every block, the whole mix with the block's own count taken out, the gate applied.
            var byClass = new int[AddressClasses.Count];
            int listed = 0, byHostname = 0, byOperator = 0, withheld = 0;
            // ReSharper disable once ForeachCanBePartlyConvertedToQueryUsingAnotherGetEnumerator
            foreach (var b in blocks)
            {
                if (b.Asn == 0)
                {
                    continue;
                }

                var own = b.Class >= 0 ? (AddressClass?)(AddressClass)b.Class : null;
                var facts = new AddressTypeFacts(own, b.Votes, b.Samples, b.Lists.Cloud, b.Lists.Operator,
                    b.Lists.Community,
                    b is { NameAllowed: true, NameHosting: true }, b is { NameAllowed: true, NameMobile: true },
                    b.Shared, servedMix.Of(b.Asn).Without(own));
                var (label, basis) = AddressTypeScorer.Decide(in facts);
                if (label is not { } l)
                {
                    continue;
                }

                if (basis == EvidenceKind.Operator && !gate.Allows(l))
                {
                    withheld++;
                    continue;
                }

                byClass[(int)l]++;
                switch (basis)
                {
                    case EvidenceKind.Listed:
                        listed++;
                        break;
                    case EvidenceKind.Hostname:
                        byHostname++;
                        break;
                    case EvidenceKind.Operator:
                    default:
                        byOperator++;
                        break;
                }
            }

            var coverage = new AddressTypeCoverage(blocks.Count, routedBlocks, listed + byHostname + byOperator, listed,
                byHostname, byOperator,
                withheld, byClass[0], byClass[1], byClass[2], byClass[3]);
            var check = new AddressTypeCheck(heldOut, heldWithHostname, rows,
                new CloudHostnameCheck(cloudBlocks, cloudHosting,
                    cloudBlocks == 0 ? null : Math.Round((double)cloudHosting / cloudBlocks, 4)),
                coverage);
            return new AddressTypeModel(builtAt, servedMix, check);
        }

        private static Block Read(Snapshot s, PtrInfo ptr, RouteInfo? route, ListSignals lists, bool held,
            Dictionary<long, (bool Hosting, bool Mobile)> names)
        {
            var primary = route?.Origins.MaxBy(o => o.Peers);
            var hosting = false;
            var mobile = false;
            if (primary is not null)
            {
                if (!names.TryGetValue(primary.Asn, out var known))
                {
                    // The same reading a lookup takes: a hosting name, or else a mobile one on the display name.
                    var raw = s.AsnNames.GetValueOrDefault(primary.Asn)?.Name;
                    var host = OperatorName.LooksLikeHosting(raw);
                    known = (host, !host && OperatorName.LooksLikeMobile(Lookup.SplitName(raw).Name));
                    names[primary.Asn] = known;
                }

                (hosting, mobile) = known;
            }

            var cls = AddressClasses.FromNetworkType(ptr.NetworkType);
            return new Block
            {
                Asn = primary?.Asn ?? 0,
                Class = cls is { } c ? (sbyte)c : (sbyte)-1,
                Votes = ptr.TypeVotes, Samples = ptr.TypeSamples,
                Shared = Lookup.IsSharedName(ptr.HostName),
                NameAllowed = ptr.NetworkType is null or "Unknown",
                NameHosting = hosting, NameMobile = mobile,
                Held = held, Lists = lists
            };
        }

        /// <summary>One block in <see cref="AddressTypeWeights.HeldOutOneIn"/>, picked by a mix of the prefix's own bits: the same prefix is always on the same side.</summary>
        private static bool IsHeldOut(int family, ulong hi, ulong lo, int len)
        {
            unchecked
            {
                var x = hi * 0x9E3779B97F4A7C15UL ^ lo ^ ((uint)len | (ulong)(uint)family << 8) << 52;
                x ^= x >> 30;
                x *= 0xBF58476D1CE4E5B9UL;
                x ^= x >> 27;
                x *= 0x94D049BB133111EBUL;
                x ^= x >> 31;
                return x % AddressTypeWeights.HeldOutOneIn == 0;
            }
        }
    }
}