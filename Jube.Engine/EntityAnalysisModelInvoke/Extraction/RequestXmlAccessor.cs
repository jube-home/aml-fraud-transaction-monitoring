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

using Jube.Engine.EntityAnalysisModelInvoke.Extraction.Interfaces;

namespace Jube.Engine.EntityAnalysisModelInvoke.Extraction
{
    using System;
    using System.Collections.Concurrent;
    using System.Globalization;
    using System.IO;
    using System.Xml;
    using System.Xml.XPath;
    using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;

    public sealed class RequestXmlAccessor : IRequestFieldAccessor
    {
        private const int MaximumCachedExpressions = 4096;

        private static readonly ConcurrentDictionary<string, XPathExpression> expressions = new(StringComparer.Ordinal);

        private readonly XmlDocument document;
        private readonly XPathNavigator navigator;

        private RequestXmlAccessor(XmlDocument document)
        {
            this.document = document;
            navigator = document?.CreateNavigator();
        }

        public XmlDocument Document => document;

        public static RequestXmlAccessor Create(MemoryStream inputStream)
        {
            if (inputStream.Length == 0)
            {
                return new RequestXmlAccessor(null);
            }

            inputStream.Position = 0;

            var settings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                MaxCharactersFromEntities = 0,
                IgnoreComments = true,
                IgnoreProcessingInstructions = true
            };

            using var reader = new LocalNameXmlReader(XmlReader.Create(inputStream, settings));

            var loaded = new XmlDocument
            {
                XmlResolver = null,
                PreserveWhitespace = false
            };

            loaded.Load(reader);

            return new RequestXmlAccessor(loaded);
        }

        public RequestFieldExtraction.Selection Select(string path, string defaultValue)
        {
            try
            {
                var value = Evaluate(path);

                if (value == null && !string.IsNullOrEmpty(defaultValue))
                {
                    return new RequestFieldExtraction.Selection(defaultValue, true, null);
                }

                return new RequestFieldExtraction.Selection(value, false, null);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                return string.IsNullOrEmpty(defaultValue)
                    ? new RequestFieldExtraction.Selection(null, false, ex)
                    : new RequestFieldExtraction.Selection(defaultValue, true, ex);
            }
        }

        public bool TryGetInt32(string path, out int value)
        {
            value = 0;

            return false;
        }

        public bool TryGetDouble(string path, out double value)
        {
            value = 0;

            return false;
        }

        public bool TryGetBoolean(string path, out bool value)
        {
            value = false;

            return false;
        }

        public bool TrySelectToString(string path, out string value)
        {
            value = Evaluate(path);

            return value != null;
        }

        public string SelectToString(string path)
        {
            return Evaluate(path);
        }

        public DateTime ReferenceDate(int referenceDatePayloadLocationTypeId, string referenceDatePath,
            bool assumeLocal, DateTime utcNow)
        {
            if (referenceDatePayloadLocationTypeId == RequestFieldExtraction.ReferenceDateFromClock)
            {
                return utcNow;
            }

            var value = Evaluate(referenceDatePath);

            return value == null ? utcNow : RequestFieldExtraction.ParseDate(value, assumeLocal, utcNow);
        }

        public void AttachDocument(EntityAnalysisModelInstanceEntryPayload payload)
        {
            payload.JObject = null;
            payload.DeferXmlDocument(() => document);
        }

        private string Evaluate(string path)
        {
            if (navigator == null || string.IsNullOrWhiteSpace(path))
            {
                return null;
            }

            var expression = Compile(path).Clone();

            var result = navigator.Evaluate(expression);

            switch (result)
            {
                case XPathNodeIterator iterator:
                    return iterator.MoveNext() ? iterator.Current.Value : null;
                case double number:
                    return number.ToString("R", CultureInfo.InvariantCulture);
                case bool flag:
                    return flag ? "true" : "false";
                case string text:
                    return text;
                default:
                    return null;
            }
        }

        private static XPathExpression Compile(string path)
        {
            if (expressions.TryGetValue(path, out var cached))
            {
                return cached;
            }

            var compiled = XPathExpression.Compile(path);

            if (expressions.Count < MaximumCachedExpressions)
            {
                expressions.TryAdd(path, compiled);
            }

            return compiled;
        }
    }
}
