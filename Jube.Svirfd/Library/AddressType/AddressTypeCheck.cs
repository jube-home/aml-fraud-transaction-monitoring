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

using System.Linq;

namespace Svirfd.AddressType
{
    /// <summary>
    /// What the model found out about itself when it was built, from the snapshot alone: held-out agreement per class, the
    /// hostname check inside cloud ranges, and coverage. Hostnames are the operators' own naming: a proxy for truth, so this is
    /// agreement and never accuracy.
    /// </summary>
    public sealed record AddressTypeCheck(
        int HeldOut,
        int HeldOutWithHostname,
        AgreementRow[] Agreement,
        CloudHostnameCheck CloudRanges,
        AddressTypeCoverage Coverage)
    {
        public static readonly AddressTypeCheck Empty = new(0, 0, [], new CloudHostnameCheck(0, 0, null),
            new AddressTypeCoverage(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0));

        /// <summary>The gate: a class may carry an operator-basis label only with enough held-out labels agreeing often enough.</summary>
        public AddressTypeGate Gate
        {
            get
            {
                return new AddressTypeGate(Open(AddressClass.Residential), Open(AddressClass.Mobile),
                    Open(AddressClass.Hosting), Open(AddressClass.Business));

                bool Open(AddressClass c) =>
                    Agreement.FirstOrDefault(r => r.Class == AddressClasses.Name(c))?.Open ?? false;
            }
        }
    }
}