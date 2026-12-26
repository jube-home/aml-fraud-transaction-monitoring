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

namespace Jube.Engine.Helpers.RespMessageQueueSerialization
{
    using System;
    using System.Buffers;
    using Jube.Dictionary;
    using MessagePack;
    using MessagePack.Formatters;

#pragma warning disable MsgPack009
    public sealed class DictionaryNoBoxingStringMessagePackFormatter : IMessagePackFormatter<DictionaryNoBoxing<string>>
#pragma warning restore MsgPack009
    {
        private const int MinimumCapacity = 8;

        public void Serialize(ref MessagePackWriter writer, DictionaryNoBoxing<string> value,
            MessagePackSerializerOptions options)
        {
            if (value == null)
            {
                writer.WriteNil();

                return;
            }

            writer.WriteArrayHeader(value.Count);

            foreach (var (key, item) in value)
            {
                writer.WriteArrayHeader(3);
                writer.Write(key);
                writer.Write((byte)item.Type);

                switch (item.Type)
                {
                    case InternalValue.ValueType.Int:
                        writer.Write(item.AsInt());

                        break;
                    case InternalValue.ValueType.Double:
                        writer.Write(item.AsDouble());

                        break;
                    case InternalValue.ValueType.Bool:
                        writer.Write(item.AsBool());

                        break;
                    case InternalValue.ValueType.String:
                        writer.Write(item.Equals(new InternalValue(null)) ? null : item.AsString());

                        break;
                    case InternalValue.ValueType.DateTime:
                        writer.Write(item.AsDateTime().Ticks);

                        break;
                    case InternalValue.ValueType.Guid:
                        writer.Write(item.AsGuid().ToByteArray());

                        break;
                    case InternalValue.ValueType.None:
                    default:
                        writer.WriteNil();

                        break;
                }
            }
        }

        public DictionaryNoBoxing<string> Deserialize(ref MessagePackReader reader,
            MessagePackSerializerOptions options)
        {
            if (reader.TryReadNil())
            {
                return null;
            }

            var count = reader.ReadArrayHeader();
            var data = new DictionaryNoBoxing<string>(Math.Max(count, MinimumCapacity));

            for (var i = 0; i < count; i++)
            {
                if (reader.ReadArrayHeader() != 3)
                {
                    throw new MessagePackSerializationException("A dictionary entry is not a key, a type and a value.");
                }

                var key = reader.ReadString();
                var type = (InternalValue.ValueType)reader.ReadByte();

                switch (type)
                {
                    case InternalValue.ValueType.Int:
                        data.AddUnchecked(key, reader.ReadInt32());

                        break;
                    case InternalValue.ValueType.Double:
                        data.AddUnchecked(key, reader.ReadDouble());

                        break;
                    case InternalValue.ValueType.Bool:
                        data.AddUnchecked(key, reader.ReadBoolean());

                        break;
                    case InternalValue.ValueType.String:
                        data.AddUnchecked(key, reader.ReadString());

                        break;
                    case InternalValue.ValueType.DateTime:
                        data.AddUnchecked(key, new DateTime(reader.ReadInt64(), DateTimeKind.Utc));

                        break;
                    case InternalValue.ValueType.Guid:
                        var bytes = reader.ReadBytes() ?? throw new InvalidOperationException("Nullable object must have a value.");
                        data.AddUnchecked(key, new InternalValue(new Guid(bytes.ToArray())));

                        break;
                    case InternalValue.ValueType.None:
                    default:
                        reader.Skip();
                        data.AddUnchecked(key, new InternalValue());

                        break;
                }
            }

            return data;
        }
    }
}