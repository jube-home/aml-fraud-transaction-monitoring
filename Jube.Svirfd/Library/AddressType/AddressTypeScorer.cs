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
using System.Globalization;
using System.Linq;

namespace Svirfd.AddressType
{
    /// <summary>
    /// Facts in, block out. Pure: no snapshot, no clock, no randomness. Each signal adds log-odds to each class's prior; a class's
    /// score is the logistic of the sum. With no signal at all the answer is unknown (null), which is not the same as "not this".
    /// </summary>
    public static class AddressTypeScorer
    {
        private const int MaxItems = 8;

        /// <summary>The block for these facts, the label gated by <paramref name="gate"/>.</summary>
        public static AddressTypeBlock Score(in AddressTypeFacts facts, AddressTypeGate gate)
        {
            Span<EvidenceItem> items = stackalloc EvidenceItem[MaxItems];
            var n = Collect(in facts, items);
            if (n == 0)
            {
                return new AddressTypeBlock(null, null, null, null, null, null, [], AddressTypeWeights.Version);
            }

            var items1 = items[..n];
            Span<double> scores = stackalloc double[AddressClasses.Count];
            Scores(items1, scores);
            var label = Label(scores, items1, out var basis);
            if (label is { } l && basis == EvidenceKind.Operator && !gate.Allows(l))
            {
                label = null; // the scores stay; only the claim is withheld
            }

            var f = facts;
            var evidence = items1.ToArray()
                .OrderByDescending(i => i.Strength).ThenByDescending(i => i.Kind)
                .Take(AddressTypeWeights.MaxEvidence)
                .Select(i => new AddressTypeEvidence(i.SignalName, Detail(i, in f), i.Supports)).ToArray();
            return new AddressTypeBlock(label is { } t ? AddressClasses.Name(t) : null,
                label is null ? null : EvidenceKinds.Name(basis),
                scores[0], scores[1], scores[2], scores[3], evidence, AddressTypeWeights.Version);
        }

        /// <summary>
        /// The ungated label and its basis for facts, without any text: what the build's check and coverage count in bulk.
        /// Null label with no evidence or when the scores do not clear the bar.
        /// </summary>
        internal static (AddressClass? Label, EvidenceKind Basis) Decide(in AddressTypeFacts facts)
        {
            Span<EvidenceItem> items = stackalloc EvidenceItem[MaxItems];
            var n = Collect(in facts, items);
            if (n == 0)
            {
                return (null, EvidenceKind.Operator);
            }

            var items1 = items[..n];
            Span<double> scores = stackalloc double[AddressClasses.Count];
            Scores(items1, scores);
            return (Label(scores, items1, out var basis), basis);
        }

        private static void Scores(ReadOnlySpan<EvidenceItem> items, Span<double> scores)
        {
            for (var c = 0; c < scores.Length; c++)
            {
                var logit = AddressTypeWeights.Prior;
                foreach (var i in items)
                {
                    logit += i[c];
                }

                scores[c] = Math.Round(1 / (1 + Math.Exp(-logit)), 2, MidpointRounding.AwayFromZero);
            }
        }

        /// <summary>The top class when it clears the bar and leads the next by enough; its basis is the strongest kind of evidence that raises it.</summary>
        private static AddressClass? Label(ReadOnlySpan<double> scores, ReadOnlySpan<EvidenceItem> items,
            out EvidenceKind basis)
        {
            basis = EvidenceKind.Operator;
            var top = 0;
            for (var c = 1; c < scores.Length; c++)
            {
                if (scores[c] > scores[top])
                {
                    top = c;
                }
            }

            var second = double.MinValue;
            for (var c = 0; c < scores.Length; c++)
            {
                if (c != top && scores[c] > second)
                {
                    second = scores[c];
                }
            }

            // The scores are rounded to two places, so the bars are compared with a hair of slack.
            if (scores[top] + 1e-9 < AddressTypeWeights.LabelMinScore ||
                scores[top] - second + 1e-9 < AddressTypeWeights.LabelMinLead)
            {
                return null;
            }

            var found = false;
            foreach (var i in items)
            {
                if (i[top] <= 0 || (found && i.Kind <= basis))
                {
                    continue;
                }

                basis = i.Kind;
                found = true;
            }

            return found ? (AddressClass)top : null;
        }

        private static int Collect(in AddressTypeFacts f, Span<EvidenceItem> items)
        {
            var n = 0;
            if (f.CloudListed)
            {
                items[n++] = new EvidenceItem(Signal.CloudList, EvidenceKind.Listed,
                    AddressTypeWeights.CloudResidential, AddressTypeWeights.CloudMobile,
                    AddressTypeWeights.CloudHosting, AddressTypeWeights.CloudBusiness);
            }

            if (f.OperatorListed)
            {
                items[n++] = new EvidenceItem(Signal.OperatorList, EvidenceKind.Listed,
                    AddressTypeWeights.OperatorListResidential, AddressTypeWeights.OperatorListMobile,
                    AddressTypeWeights.OperatorListHosting, 0);
            }
            else if (f.CommunityListed)
            {
                // A nudge, not a listing an operator stands behind: were it to count as one, a label really resting on the mix would pass the gate.
                items[n++] = new EvidenceItem(Signal.CommunityList, EvidenceKind.Operator, 0, 0,
                    AddressTypeWeights.CommunityListHosting, 0);
            }

            if (f.Own is { } own)
            {
                var scale = f is { Votes: > 0, Samples: > 0 } ? Math.Min(1, (double)f.Votes / f.Samples) : 1;

                double W(int c) =>
                    (c == (int)own ? AddressTypeWeights.HostnameOwnClass : AddressTypeWeights.HostnameOtherClasses) *
                    scale;

                items[n++] = new EvidenceItem(Signal.Hostname, EvidenceKind.Hostname, W(0), W(1), W(2), W(3));
            }
            else if (f.NameHosting)
            {
                items[n++] = new EvidenceItem(Signal.OperatorName, EvidenceKind.Operator, 0, 0,
                    AddressTypeWeights.OperatorNameHosting, 0);
            }
            else if (f.NameMobile)
            {
                items[n++] = new EvidenceItem(Signal.OperatorName, EvidenceKind.Operator, 0,
                    AddressTypeWeights.OperatorNameMobile, 0, 0);
            }

            var total = f.Mix.Total;
            if (total >= AddressTypeWeights.MixMinBlocks)
            {
                var factor = f.Own is not null || f.Listed ? AddressTypeWeights.MixWithOtherEvidence : 1;
                Span<double> w = stackalloc double[AddressClasses.Count];
                for (var c = 0; c < w.Length; c++)
                {
                    var k = f.Mix[(AddressClass)c];
                    var odds = Math.Log((k + 0.5) / (total - k + 0.5));
                    w[c] = (Math.Clamp(odds, -AddressTypeWeights.MixClamp, AddressTypeWeights.MixClamp) +
                            AddressTypeWeights.MixOffset) * factor;
                }

                items[n++] = new EvidenceItem(Signal.OperatorMix, EvidenceKind.Operator, w[0], w[1], w[2], w[3]);
            }

            if (f.Shared)
            {
                // A nudge like the community list: it must not lend a hostname basis to a label the operator's mix made.
                items[n++] = new EvidenceItem(Signal.SharedAddress, EvidenceKind.Operator,
                    AddressTypeWeights.SharedAddress, AddressTypeWeights.SharedAddress, 0, 0);
            }

            return n;
        }

        /// <summary>The one line a record gives for a signal.</summary>
        private static string Detail(in EvidenceItem item, in AddressTypeFacts f)
        {
            switch (item.Signal)
            {
                case Signal.CloudList:
                    return $"listed in {f.CloudProvider ?? "a cloud provider"}'s published ranges";
                case Signal.OperatorList:
                    return $"listed by {f.ListProvider ?? "a VPN operator or relay"}";
                case Signal.CommunityList:
                    return "in a community VPN list only";
                case Signal.Hostname:
                    return $"the block's reverse DNS reads {AddressClasses.Name(f.Own!.Value)}" +
                           (f.Votes > 0 && f.Samples > f.Votes ? $" ({f.Votes} of {f.Samples} samples)" : "");
                case Signal.OperatorName:
                    return item[(int)AddressClass.Hosting] > 0
                        ? "the operator's registered name reads as a hosting business"
                        : "the operator's registered name reads as a mobile carrier";
                case Signal.OperatorMix:
                    var top = 0;
                    for (var c = 1; c < AddressClasses.Count; c++)
                    {
                        if (item[c] > item[top])
                        {
                            top = c;
                        }
                    }

                    var klass = (AddressClass)top;
                    return string.Create(CultureInfo.InvariantCulture,
                        $"{f.Mix[klass]} of {f.Mix.Total} other classified blocks of {f.Operator ?? "the operator"} read {AddressClasses.Name(klass)}");
                case Signal.SharedAddress:
                default:
                    return "the reverse name marks a shared (carrier-grade NAT) address";
            }
        }
    }
}