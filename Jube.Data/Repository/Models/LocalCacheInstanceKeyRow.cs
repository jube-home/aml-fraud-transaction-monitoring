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

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Data.Repository.Models
{
    using System;

    public sealed class LocalCacheInstanceKeyRow
    {
        public long Id { get; set; }
        public DateTime? CreatedDate { get; set; }
        public string Instance { get; set; }
        public string Key { get; set; }
        public int? Requests { get; set; }
        public int? Misses { get; set; }
        public long? UnpackResponseTime { get; set; }
        public int? HashSetSubscriptions { get; set; }
        public int? HashRemove { get; set; }
        public int? HashRemoveMiss { get; set; }
        public int? HashRemoveSubscription { get; set; }
        public int? HashRemoveSubscriptionMiss { get; set; }
        public int? DualMiss { get; set; }
    }
}
