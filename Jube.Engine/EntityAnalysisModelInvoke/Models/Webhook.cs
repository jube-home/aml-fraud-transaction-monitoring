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

namespace Jube.Engine.EntityAnalysisModelInvoke.Models
{
    using MessagePack;
    using System;

    [MessagePackObject]
    public class Webhook
    {
        [Key(0)]
        public string Url { get; init; }
        [Key(1)]
        public int HttpEndpointTypeId { get; init; }
        [Key(2)]
        public string Body { get; init; }
        [Key(3)]
        public string HeaderName { get; init; }
        [Key(4)]
        public string SecretEnvironmentVariable { get; init; }
        [Key(5)]
        public int TenantRegistryId { get; init; }
        [Key(6)]
        public Guid EntityAnalysisModelInstanceEntryGuid { get; init; }
        [Key(7)]
        public Guid IdempotencyKey { get; init; }
        [Key(8)]
        public Guid EntityAnalysisModelGuid { get; init; }
    }
}