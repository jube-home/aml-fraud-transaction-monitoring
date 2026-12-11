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
namespace Jube.GraphRecallProtocol
{
    using MessagePack;
    [MessagePackObject]
    public sealed class GraphTagProximity
    {
        public GraphTagProximity(int beyond)
        {
            Distance = beyond;
        }

        [Key(0)]
        public int Distance { get; set; }
        [Key(1)]
        public int Within1 { get; set; }
        [Key(2)]
        public int Within2 { get; set; }
        [Key(3)]
        public int Within3 { get; set; }
        [Key(4)]
        public bool Known { get; set; }

        public static GraphTagProximity Unknown(int beyond)
        {
            return new GraphTagProximity(beyond);
        }
    }
}
