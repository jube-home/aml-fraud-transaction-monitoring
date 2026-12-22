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

namespace Jube.Engine.EntityAnalysisModelInvoke.Extraction
{
    using System;
    using System.Xml;
    using System.Xml.Schema;

    internal sealed class LocalNameXmlReader(XmlReader inner) : XmlReader
    {
        private const string XmlnsNamespace = "http://www.w3.org/2000/xmlns/";

        private bool Renamed =>
            inner.NodeType is XmlNodeType.Element or XmlNodeType.Attribute or XmlNodeType.EndElement &&
            inner.Prefix != "xml";

        private bool OnNamespaceDeclaration =>
            inner.NodeType == XmlNodeType.Attribute && inner.NamespaceURI == XmlnsNamespace;

        public override XmlNodeType NodeType => inner.NodeType;
        public override string Name => Renamed ? inner.LocalName : inner.Name;
        public override string LocalName => inner.LocalName;
        public override string NamespaceURI => Renamed ? string.Empty : inner.NamespaceURI;
        public override string Prefix => Renamed ? string.Empty : inner.Prefix;
        public override bool HasValue => inner.HasValue;
        public override string Value => inner.Value;
        public override int Depth => inner.Depth;
        public override string BaseURI => inner.BaseURI;
        public override bool IsEmptyElement => inner.IsEmptyElement;
        public override bool EOF => inner.EOF;
        public override ReadState ReadState => inner.ReadState;
        public override XmlNameTable NameTable => inner.NameTable;
        public override XmlReaderSettings Settings => inner.Settings;
        public override bool IsDefault => inner.IsDefault;
        public override char QuoteChar => inner.QuoteChar;
        public override XmlSpace XmlSpace => inner.XmlSpace;
        public override string XmlLang => inner.XmlLang;
        public override IXmlSchemaInfo SchemaInfo => inner.SchemaInfo;

        public override int AttributeCount
        {
            get
            {
                if (inner.NodeType != XmlNodeType.Element)
                {
                    return inner.AttributeCount;
                }

                var count = 0;

                if (!inner.MoveToFirstAttribute())
                {
                    return count;
                }

                do
                {
                    if (!OnNamespaceDeclaration)
                    {
                        count++;
                    }
                } while (inner.MoveToNextAttribute());

                inner.MoveToElement();

                return count;
            }
        }

        public override bool HasAttributes => AttributeCount > 0;

        public override string GetAttribute(string name)
        {
            return Find(a => a.Name == name || a.LocalName == name, out var value) ? value : null;
        }

        public override string GetAttribute(string name, string namespaceUri)
        {
            return Find(a => a.LocalName == name, out var value) ? value : null;
        }

        public override string GetAttribute(int i)
        {
            return Find(i, out var value) ? value : null;
        }

        public override bool MoveToAttribute(string name)
        {
            var original = inner.NodeType == XmlNodeType.Element;

            if (!original && inner.NodeType != XmlNodeType.Attribute)
            {
                return false;
            }

            inner.MoveToElement();

            if (inner.MoveToFirstAttribute())
            {
                do
                {
                    if (!OnNamespaceDeclaration && (Name == name || inner.LocalName == name))
                    {
                        return true;
                    }
                } while (inner.MoveToNextAttribute());
            }

            inner.MoveToElement();

            return false;
        }

        public override bool MoveToAttribute(string name, string ns)
        {
            return MoveToAttribute(name);
        }

        public override void MoveToAttribute(int i)
        {
            inner.MoveToElement();

            if (inner.MoveToFirstAttribute())
            {
                var index = 0;

                do
                {
                    if (OnNamespaceDeclaration)
                    {
                        continue;
                    }

                    if (index++ == i)
                    {
                        return;
                    }
                } while (inner.MoveToNextAttribute());
            }

            inner.MoveToElement();

            throw new ArgumentOutOfRangeException(nameof(i));
        }

        public override bool MoveToFirstAttribute()
        {
            if (!inner.MoveToFirstAttribute())
            {
                return false;
            }

            return !OnNamespaceDeclaration || MoveToNextAttribute();
        }

        public override bool MoveToNextAttribute()
        {
            while (inner.MoveToNextAttribute())
            {
                if (!OnNamespaceDeclaration)
                {
                    return true;
                }
            }

            return false;
        }

        public override bool MoveToElement()
        {
            return inner.MoveToElement();
        }

        public override bool ReadAttributeValue()
        {
            return inner.ReadAttributeValue();
        }

        public override bool Read()
        {
            return inner.Read();
        }

        public override void ResolveEntity()
        {
            inner.ResolveEntity();
        }

        public override string LookupNamespace(string prefix)
        {
            return inner.LookupNamespace(prefix);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                inner.Dispose();
            }

            base.Dispose(disposing);
        }

        private bool Find(Func<XmlReader, bool> match, out string value)
        {
            value = null;

            if (inner.NodeType != XmlNodeType.Element)
            {
                return false;
            }

            var found = false;

            if (!inner.MoveToFirstAttribute())
            {
                return found;
            }

            do
            {
                if (OnNamespaceDeclaration || !match(this))
                {
                    continue;
                }

                value = inner.Value;
                found = true;

                break;
            } while (inner.MoveToNextAttribute());

            inner.MoveToElement();

            return found;
        }

        private bool Find(int i, out string value)
        {
            value = null;

            if (inner.NodeType != XmlNodeType.Element)
            {
                return false;
            }

            var found = false;
            var index = 0;

            if (!inner.MoveToFirstAttribute())
            {
                return found;
            }

            do
            {
                if (OnNamespaceDeclaration)
                {
                    continue;
                }

                if (index++ != i)
                {
                    continue;
                }

                value = inner.Value;
                found = true;

                break;
            } while (inner.MoveToNextAttribute());

            inner.MoveToElement();

            return found;
        }
    }
}