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

using System.Net.Http.Headers;
using Jube.Data.Poco;
using Jube.Dto.Query.EntityAnalysisModelInvokeExample;
using Jube.Service.Query.EntityAnalysisModelInvokeExample.Models;

namespace Jube.Service.Query.EntityAnalysisModelInvokeExample
{
    internal static class EntityAnalysisModelInvokeExampleMapper
    {
        public static InvokeExampleField ToField(EntityAnalysisModelRequestXpath source)
        {
            return new InvokeExampleField(source.Name ?? string.Empty, source.XPath ?? string.Empty,
                source.DataTypeId ?? 1, source.DefaultValue);
        }

        public static EntityAnalysisModelInvokeExampleDto ToDto(Data.Poco.EntityAnalysisModel source,
            InvokeExampleBody example,
            string contentType, string path, int maximumRequestBytes, bool enableProxy, string? proxyStub)
        {
            return new EntityAnalysisModelInvokeExampleDto
            {
                EntityAnalysisModelGuid = source.Guid,
                Name = source.Name ?? string.Empty,
                ContentType = contentType,
                Path = path,
                Body = example.Body,
                CouldNotPlace = example.CouldNotPlace,
                MaximumRequestBytes = maximumRequestBytes,
                EnableProxy = enableProxy,
                ProxyStub = proxyStub
            };
        }

        public static IEnumerable<EntityAnalysisModelInvokeExampleRelayHeaderDto> ToDto(HttpHeaders source)
        {
            return source
                .Where(header => !header.Key.Equals("Set-Cookie", StringComparison.OrdinalIgnoreCase))
                .Select(header => new EntityAnalysisModelInvokeExampleRelayHeaderDto
                {
                    Name = header.Key,
                    Value = string.Join(", ", header.Value)
                });
        }
    }
}