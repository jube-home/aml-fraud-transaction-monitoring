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
using System.Collections;
using System.Collections.Generic;
using System.Text.Json;
using MessagePack;

namespace Jube.Test.App.Wire.Models
{
    [MessagePackObject]
    public sealed class WireRoundTripShapeProbe
    {
        [Key(0)]
        public int? Count { get; set; }

        [Key(1)]
        public char Interval { get; set; }

        [Key(2)]
        public List<int?> Items { get; set; } = [];

        [Key(3)]
        public Dictionary<string, object> Extras { get; set; } = new();

        [Key(4)]
        public DateTimeOffset? When { get; set; }

        [Key(5)]
        public List<Dictionary<string, object>> Rows { get; set; } = [];

        [Key(6)]
        public Dictionary<string, object>[] Maps { get; set; } = [];
    }
}
