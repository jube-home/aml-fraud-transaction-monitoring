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

namespace Svirfd.AddressType
{
    internal enum Signal
    {
        CloudList,
        OperatorList,
        CommunityList,
        Hostname,
        OperatorName,
        OperatorMix,
        SharedAddress
    }

    /// <summary>One signal's log-odds for each of the four classes (in AddressClass order). Holds no text, so a span of them can live on the stack.</summary>
    internal readonly struct EvidenceItem(Signal signal, EvidenceKind kind, double r, double m, double h, double b)
    {
        public Signal Signal { get; } = signal;
        public EvidenceKind Kind { get; } = kind;

        public double this[int c] => c switch { 0 => r, 1 => m, 2 => h, _ => b };

        /// <summary>How hard the signal pushes at all, for ordering the evidence strongest first.</summary>
        public double Strength => Math.Max(Math.Max(Math.Abs(r), Math.Abs(m)), Math.Max(Math.Abs(h), Math.Abs(b)));

        /// <summary>The classes the signal speaks for: every class it raises by the most it raises any.</summary>
        public string Supports
        {
            get
            {
                var best = Math.Max(Math.Max(r, m), Math.Max(h, b));
                var names = new List<string>(2);
                for (var c = 0; c < AddressClasses.Count; c++)
                {
                    if (this[c] >= best)
                    {
                        names.Add(AddressClasses.Name((AddressClass)c));
                    }
                }

                return string.Join(',', names);
            }
        }

        public string SignalName => Signal switch
        {
            Signal.CloudList => "cloudList",
            Signal.OperatorList => "operatorList",
            Signal.CommunityList => "communityList",
            Signal.Hostname => "hostname",
            Signal.OperatorName => "operatorName",
            Signal.OperatorMix => "operatorMix",
            _ => "sharedAddress"
        };
    }
}