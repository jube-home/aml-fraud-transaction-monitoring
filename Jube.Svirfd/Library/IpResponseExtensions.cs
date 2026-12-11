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

namespace Svirfd
{
    /// <summary>Conveniences on the record, so callers do not have to name the narrative namespace.</summary>
    public static class IpResponseExtensions
    {
        /// <summary>
        /// The deterministic explanation of this record: a headline and a list of paragraphs per group, rendered by fixed rules from the
        /// record alone (nothing is invented, and what the record does not claim is said out loud). The same as
        /// <c>Svirfd.Narrative.Narrative.Render(record)</c>, which has the name of its own namespace and so is awkward to write.
        /// </summary>
        public static Narrative.NarrativeDto Narrate(this IpResponse record)
        {
            return Narrative.Narrative.Render(record);
        }
    }
}
