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

using Jube.Data.Extraction;
using Jube.Data.Query.GetCaseFieldCatalogueByEntityAnalysisModelIdQuery.Models;
using Jube.Dto.Repository.CaseWorkflowXPath;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Jube.Service.Repository.CaseWorkflowXPath
{
    internal static class CaseWorkflowXPathPreviewSampler
    {
        private const int MaxSamples = 5;
        private const int MaxSampleLength = 200;

        internal static JObject Parse(string? json)
        {
            try
            {
                using var reader = new JsonTextReader(new StringReader(json ?? "{}"));
                reader.DateParseHandling = DateParseHandling.None;

                return JObject.Load(reader);
            }
            catch (JsonException)
            {
                return new JObject();
            }
        }

        internal static CaseWorkflowXPathPreviewMemberDto Sample(CaseField field, string memberName, bool masked,
            IReadOnlyList<JObject> documents)
        {
            var values = documents.Select(d => Read(d, field)).OfType<string>().ToList();

            return new CaseWorkflowXPathPreviewMemberDto
            {
                Guid = field.Guid,
                MemberId = (int)field.Member,
                MemberName = memberName,
                Path = field.SelectTokenPath,
                DataTypeId = field.DataTypeId,
                Coverage = values.Count,
                Samples = masked
                    ? []
                    : [.. values.Distinct(StringComparer.Ordinal).Take(MaxSamples).Select(Shorten)],
                Masked = masked
            };
        }

        internal static CaseWorkflowXPathPreviewMemberDto Sample(ExtractionExpression expression, bool masked,
            IReadOnlyList<JObject> documents)
        {
            var values = documents.Select(expression.Value).Select(ExtractionValues.Render)
                .Where(rendered => rendered is not null).ToList();

            return new CaseWorkflowXPathPreviewMemberDto
            {
                DataTypeId = expression.DataTypeId,
                Coverage = values.Count,
                Samples = masked
                    ? []
                    : [.. values.Distinct(StringComparer.Ordinal).Take(MaxSamples).Select(Shorten)],
                Masked = masked
            };
        }

        private static string? Read(JObject document, CaseField field)
        {
            JToken? token;

            try
            {
                token = document.SelectTokens(field.SelectTokenPath).FirstOrDefault();
            }
            catch (JsonException)
            {
                return null;
            }

            if (token == null || token.Type == JTokenType.Null)
            {
                return null;
            }

            if (field.Extraction != CaseFieldExtraction.Value || token is JContainer)
            {
                return bool.TrueString;
            }

            return token.Type == JTokenType.String ? token.Value<string>() : token.ToString(Formatting.None);
        }

        private static string Shorten(string value)
        {
            return value.Length > MaxSampleLength ? value[..MaxSampleLength] : value;
        }
    }
}