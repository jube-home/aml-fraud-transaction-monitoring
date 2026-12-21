/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System.Text;
using System.Xml;
using Jube.Process.Abstractions.Models;

namespace Jube.Process.Guard
{
    public static class ProcessDocumentWriter
    {
        private const string DecisionLanguage = "feel";

        private static readonly HashSet<string> decisionCells = new(StringComparer.Ordinal)
        {
            "inputExpression", "inputEntry", "outputEntry", "literalExpression"
        };

        public static byte[]? TryWrite(byte[] content, ProcessDefinitionKind kind)
        {
            try
            {
                var printed = 0;
                var written = Write(content, kind, ref printed);

                return Verify(written, printed) ? written : null;
            }
            catch (Exception exception) when (exception is XmlException or ArgumentException
                                                  or InvalidOperationException or Exceptions.ExpressionRefusedException)
            {
                return null;
            }
        }

        private static XmlReaderSettings ReaderSettings()
        {
            return new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                MaxCharactersFromEntities = 0,
                IgnoreComments = true,
                IgnoreProcessingInstructions = true
            };
        }

        private static byte[] Write(byte[] content, ProcessDefinitionKind kind, ref int printed)
        {
            using var input = new MemoryStream(content, false);
            using var reader = XmlReader.Create(input, ReaderSettings());
            using var output = new MemoryStream();

            using (var writer = XmlWriter.Create(output, new XmlWriterSettings { Encoding = new UTF8Encoding(false) }))
            {
                var condition = default(StringBuilder);
                var replaced = false;

                while (reader.Read())
                {
                    // ReSharper disable once SwitchStatementMissingSomeEnumCasesNoDefault, SwitchStatementHandlesSomeKnownEnumValuesWithDefault, SwitchExpressionHandlesSomeKnownEnumValuesWithExceptionInDefault
                    switch (reader.NodeType)
                    {
                        case XmlNodeType.Element:
                            var isCondition = reader is
                            {
                                NamespaceURI: GuardVocabulary.BpmnModel, LocalName: "conditionExpression"
                            };
                            var isEmpty = reader.IsEmptyElement;
                            var bound = Start(reader, writer, kind);

                            if (bound is not null)
                            {
                                writer.WriteString(ExpressionPrinter.ToEngineVariable(bound));
                                printed++;
                                replaced = !isEmpty;
                            }

                            if (isCondition)
                            {
                                condition = new StringBuilder();
                            }

                            if (isEmpty)
                            {
                                if (isCondition)
                                {
                                    throw new InvalidOperationException("A condition is empty.");
                                }

                                writer.WriteEndElement();
                            }

                            break;
                        case XmlNodeType.Text:
                        case XmlNodeType.CDATA:
                        case XmlNodeType.SignificantWhitespace:
                        case XmlNodeType.Whitespace:
                            if (condition is not null)
                            {
                                condition.Append(reader.Value);
                            }
                            else if (!replaced && writer.WriteState != WriteState.Start &&
                                     writer.WriteState != WriteState.Prolog)
                            {
                                writer.WriteString(reader.Value);
                            }

                            break;
                        case XmlNodeType.EndElement:
                            if (condition is not null)
                            {
                                writer.WriteString(
                                    ExpressionPrinter.ToEngine(ConditionParser.Parse(condition.ToString())));
                                printed++;
                                condition = null;
                            }

                            replaced = false;
                            writer.WriteFullEndElement();

                            break;
                    }
                }
            }

            return output.ToArray();
        }

        private static string? Start(XmlReader reader, XmlWriter writer, ProcessDefinitionKind kind)
        {
            var ns = reader.NamespaceURI;
            var local = reader.LocalName;
            var stamp = kind == ProcessDefinitionKind.Dmn && GuardVocabulary.DmnModels.Contains(ns)
                                                          && decisionCells.Contains(local);
            var bound = default(string);

            writer.WriteStartElement(reader.Prefix, local, ns);

            if (reader.MoveToFirstAttribute())
            {
                do
                {
                    if (reader.NamespaceURI == GuardVocabulary.Jube)
                    {
                        if (reader.LocalName == GuardVocabulary.BoundVariable)
                        {
                            bound = reader.Value;
                        }

                        continue;
                    }

                    if (reader is { NamespaceURI: GuardVocabulary.XmlNamespaces, Value: GuardVocabulary.Jube })
                    {
                        continue;
                    }

                    writer.WriteAttributeString(reader.Prefix, reader.LocalName, reader.NamespaceURI, reader.Value);
                } while (reader.MoveToNextAttribute());

                reader.MoveToElement();
            }

            if (stamp)
            {
                writer.WriteAttributeString("expressionLanguage", DecisionLanguage);
            }

            return bound;
        }

        private static bool Verify(byte[] written, int printed)
        {
            using var input = new MemoryStream(written, false);
            using var reader = XmlReader.Create(input, ReaderSettings());
            var text = new Stack<StringBuilder>();
            var opened = 0;

            while (reader.Read())
            {
                // ReSharper disable once SwitchStatementMissingSomeEnumCasesNoDefault, SwitchStatementHandlesSomeKnownEnumValuesWithDefault, SwitchExpressionHandlesSomeKnownEnumValuesWithExceptionInDefault
                switch (reader.NodeType)
                {
                    case XmlNodeType.Element:
                        var isEmpty = reader.IsEmptyElement;

                        while (reader.MoveToNextAttribute())
                        {
                            if (!Accept(reader.Value))
                            {
                                return false;
                            }
                        }

                        if (!isEmpty)
                        {
                            text.Push(new StringBuilder());
                        }

                        break;
                    case XmlNodeType.Text:
                    case XmlNodeType.CDATA:
                        if (text.Count > 0)
                        {
                            text.Peek().Append(reader.Value);
                        }

                        break;
                    case XmlNodeType.EndElement:
                        if (!Accept(text.Pop().ToString()))
                        {
                            return false;
                        }

                        break;
                }
            }

            return opened == printed;

            bool Accept(string value)
            {
                for (var at = value.IndexOf("${", StringComparison.Ordinal);
                     at >= 0;
                     at = value.IndexOf("${", at + 2, StringComparison.Ordinal))
                {
                    opened++;
                }

                return TemplateDelimiters.All.Where(delimiter => delimiter != "${" && delimiter != "}}")
                           .All(delimiter => !value.Contains(delimiter, StringComparison.Ordinal))
                       && !value.Contains("}}", StringComparison.Ordinal);
            }
        }
    }
}