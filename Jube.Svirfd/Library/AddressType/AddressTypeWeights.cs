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
    /// <summary>
    /// Every number the address-type score rests on, in one place. Weights are log-odds added to a class's prior; the score is
    /// the logistic of the sum. They are judgement, set once by hand: nothing here is trained, and each line says why it is what it is.
    /// </summary>
    public static class AddressTypeWeights
    {
        /// <summary>Where every class starts: most addresses are none of the four in particular, so a class needs evidence to rise (logistic(-2) = 0.12).</summary>
        public const double Prior = -2;

        /// <summary>A cloud provider's own published range is the strongest statement open data makes that machines, not households, sit there.</summary>
        public const double CloudHosting = 6;

        /// <summary>The same range counts hard against a household line...</summary>
        public const double CloudResidential = -4;

        /// <summary>...and against a phone network...</summary>
        public const double CloudMobile = -4;

        /// <summary>...and a little against an office, since a company can rent a cloud address.</summary>
        public const double CloudBusiness = -2;

        /// <summary>A VPN operator's or a relay's own list says the address is a server run for that purpose: hosting-like, but not a data-centre range, so less than a cloud range.</summary>
        public const double OperatorListHosting = 4;

        public const double OperatorListResidential = -3;
        public const double OperatorListMobile = -3;

        /// <summary>The community VPN aggregate also holds relay and CDN ranges and is not an operator's word, so it only nudges.</summary>
        public const double CommunityListHosting = 1;

        // Tor has no weight on purpose: exits run in homes and in data centres alike, so a Tor listing says nothing about the kind of network.

        /// <summary>The block's own reverse-DNS name is the operator's naming of that very block: strong, but a name is a proxy for the use, and a majority of a few samples, so it stops short of a list.</summary>
        public const double HostnameOwnClass = 4.5;

        /// <summary>The same name counts against the other three classes.</summary>
        public const double HostnameOtherClasses = -1.5;

        /// <summary>An operator that registers itself as a host or data centre mostly sells servers, but its customer ranges and offices exist too, so below a hostname.</summary>
        public const double OperatorNameHosting = 3;

        /// <summary>A registered "mobile" or "cellular" name is a carrier that also runs fixed lines, so slightly less than hosting's.</summary>
        public const double OperatorNameMobile = 2.5;

        /// <summary>Other blocks of the same operator need to be at least this many before their mix is read: a handful of neighbours is anecdote.</summary>
        public const int MixMinBlocks = 10;

        /// <summary>The mix's per-class log-odds are clamped to this, so one lopsided operator cannot outweigh a list.</summary>
        public const double MixClamp = 3;

        /// <summary>Added after the clamp so that a strong majority (+3 + 1.5 = 4.5, as strong as a hostname) can reach a label alone.</summary>
        public const double MixOffset = 1.5;

        /// <summary>The mix is the operator's habit, not this block's own word, so beside a hostname or a list it counts for half.</summary>
        public const double MixWithOtherEvidence = 0.5;

        /// <summary>A name that marks carrier-grade NAT means many subscribers share the address, which a household line and a phone network both do; it is no help beyond that.</summary>
        public const double SharedAddress = 1;

        /// <summary>A label needs a score of at least this: three in four for the odd one out is not a claim worth making.</summary>
        public const double LabelMinScore = 0.90;

        /// <summary>...and a lead over the next class of at least this, so two classes both scoring high never get a label.</summary>
        public const double LabelMinLead = 0.30;

        /// <summary>Held-out blocks are chosen by a stable hash of the prefix, one in this many (about 10%).</summary>
        public const int HeldOutOneIn = 10;

        /// <summary>A class may carry an operator-basis label only with at least this many held-out labels...</summary>
        public const int GateMinLabels = 200;

        /// <summary>...and at least this share of them agreeing with the block's own hostname. Agreement with the operators' naming, a proxy for the truth and not the truth.</summary>
        public const double GateMinAgreement = 0.95;

        /// <summary>The most evidence items a record lists.</summary>
        public const int MaxEvidence = 5;

        /// <summary>A model older than this is rebuilt when a delta is applied.</summary>
        public static readonly TimeSpan MaxModelAge = TimeSpan.FromHours(24);

        public const string Version = "at-1";
    }
}