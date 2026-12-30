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

using System.ComponentModel;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Query.EntityAnalysisModelInvokeExample
{
    [MessagePackObject]
    public class EntityAnalysisModelInvokeExampleDto
    {
        [Description("Guid of the Entity Analysis Model the example is for.")]
        [Key(0)]
        public Guid EntityAnalysisModelGuid { get; set; }

        [Description("Name of the Entity Analysis Model.")]
        [Key(1)]
        public string Name { get; set; } = string.Empty;

        [Description("Content type of the request body the model reads: application/json or application/xml.")]
        [Key(2)]
        public string ContentType { get; set; } = string.Empty;

        [Description("Path of the invoke endpoint for the model.")]
        [Key(3)]
        public string Path { get; set; } = string.Empty;

        [Description("Example request body built from the active Request XPaths of the model.")]
        [Key(4)]
        public string Body { get; set; } = string.Empty;

        [Description("Request XPath entries whose path could not be turned back into a document.")]
        [Key(5)]
        public List<string> CouldNotPlace { get; set; } = [];

        [Description("The largest request body, in bytes, the invoke endpoint accepts.")]
        [Key(6)]
        public int MaximumRequestBytes { get; set; }

        [Description("Whether requests are relayed by this server rather than sent by the browser.")]
        [Key(7)]
        public bool EnableProxy { get; set; }

        [Description("The front of the URL requests are relayed to, or null when the relay is not configured.")]
        [Key(8)]
        public string? ProxyStub { get; set; }
    }
}