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

namespace Jube.Engine.EntityAnalysisModelInvoke.Response
{
    using System;
    using System.Globalization;
    using System.IO;
    using System.Text;
    using System.Xml;
    using Newtonsoft.Json;
    using Newtonsoft.Json.Linq;

    public static class ResponseTranscoder
    {
        public const string RootElementName = "Response";
        public const string ItemElementName = "Item";
        public const string JsonContentType = "application/json";
        public const string XmlContentType = "application/xml";

        public static byte[] JsonToXml(byte[] json)
        {
            if (json == null || json.Length == 0)
            {
                return json;
            }

            JToken token;

            try
            {
                token = Load(json, FloatParseHandling.Decimal);
            }
            catch (JsonReaderException)
            {
                token = Load(json, FloatParseHandling.Double);
            }

            return TokenToXml(token);
        }

        public static byte[] ValueToXml(object value)
        {
            return TokenToXml(value == null ? JValue.CreateNull() : JToken.FromObject(value));
        }

        public static byte[] TokenToXml(JToken token)
        {
            var stream = new MemoryStream();

            var settings = new XmlWriterSettings
            {
                Encoding = new UTF8Encoding(false),
                Indent = false,
                CheckCharacters = false,
                OmitXmlDeclaration = false
            };

            using (var writer = XmlWriter.Create(stream, settings))
            {
                writer.WriteStartDocument();
                WriteElement(writer, RootElementName, token);
                writer.WriteEndDocument();
            }

            return stream.ToArray();
        }

        public static string ElementName(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return "_";
            }

            return XmlConvert.EncodeLocalName(name);
        }

        public static string Text(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return value;
            }

            StringBuilder builder = null;

            for (var i = 0; i < value.Length; i++)
            {
                var c = value[i];

                if (char.IsHighSurrogate(c) && i + 1 < value.Length && char.IsLowSurrogate(value[i + 1]))
                {
                    builder?.Append(c).Append(value[i + 1]);
                    i++;
                    continue;
                }

                if (XmlConvert.IsXmlChar(c))
                {
                    builder?.Append(c);
                    continue;
                }

                builder ??= new StringBuilder(value, 0, i, value.Length);
                builder.Append('\uFFFD');
            }

            return builder?.ToString() ?? value;
        }

        private static JToken Load(byte[] json, FloatParseHandling floatParseHandling)
        {
            using var textReader = new StreamReader(new MemoryStream(json), Encoding.UTF8);
            using var jsonReader = new JsonTextReader(textReader)
            {
                DateParseHandling = DateParseHandling.None,
                FloatParseHandling = floatParseHandling
            };

            return JToken.Load(jsonReader);
        }

        private static void WriteElement(XmlWriter writer, string name, JToken token)
        {
            switch (token.Type)
            {
                case JTokenType.Null:
                case JTokenType.Undefined:
                    if (name == RootElementName)
                    {
                        writer.WriteStartElement(name);
                        writer.WriteEndElement();
                    }

                    return;
                case JTokenType.Object:
                    writer.WriteStartElement(name);

                    foreach (var property in ((JObject)token).Properties())
                    {
                        WriteElement(writer, ElementName(property.Name), property.Value);
                    }

                    writer.WriteEndElement();

                    return;
                case JTokenType.Array:
                    if (name == RootElementName)
                    {
                        writer.WriteStartElement(name);

                        foreach (var item in (JArray)token)
                        {
                            WriteElement(writer, ItemElementName, item);
                        }

                        writer.WriteEndElement();

                        return;
                    }

                    foreach (var item in (JArray)token)
                    {
                        if (item.Type == JTokenType.Null)
                        {
                            writer.WriteStartElement(name);
                            writer.WriteEndElement();
                            continue;
                        }

                        WriteElement(writer, name, item);
                    }

                    return;
                default:
                    writer.WriteStartElement(name);
                    writer.WriteString(Text(ScalarText(token)));
                    writer.WriteEndElement();

                    return;
            }
        }

        private static string ScalarText(JToken token)
        {
            if (token is not JValue value)
            {
                return token.ToString(Newtonsoft.Json.Formatting.None);
            }

            switch (value.Value)
            {
                case bool flag:
                    return flag ? "true" : "false";
                case string text:
                    return text;
                case IFormattable formattable:
                    return formattable.ToString(null, CultureInfo.InvariantCulture);
                case null:
                    return string.Empty;
                default:
                    return Convert.ToString(value.Value, CultureInfo.InvariantCulture);
            }
        }
    }
}
