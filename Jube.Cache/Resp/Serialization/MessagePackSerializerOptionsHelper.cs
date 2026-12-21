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

namespace Jube.Cache.Resp.Serialization
{
    using DictionaryNoBoxing.MessagePack;
    using MessagePack;
    using MessagePack.Resolvers;

    public static class MessagePackSerializerOptionsHelper
    {
        private static readonly MessagePackSerializerOptions contractlessStandardResolverWithCompression;
        private static readonly MessagePackSerializerOptions contractlessStandardResolverWithoutCompression;
        private static readonly MessagePackSerializerOptions standardWithCompression;
        private static readonly MessagePackSerializerOptions standardWithoutCompression;
        private static readonly MessagePackSerializerOptions envelopeWithCompression;
        private static readonly MessagePackSerializerOptions envelopeWithoutCompression;

        static MessagePackSerializerOptionsHelper()
        {
            var contractlessResolver = CompositeResolver.Create(
                NativeDecimalResolver.Instance,
                NativeGuidResolver.Instance,
                NativeDateTimeResolver.Instance,
                ContractlessStandardResolver.Instance);

            contractlessStandardResolverWithCompression = ContractlessStandardResolver.Options
                .WithCompression(MessagePackCompression.Lz4BlockArray)
                .WithResolver(contractlessResolver);

            contractlessStandardResolverWithoutCompression = ContractlessStandardResolver.Options
                .WithResolver(contractlessResolver);

            var standardResolver = CompositeResolver.Create(
                NativeDecimalResolver.Instance,
                NativeGuidResolver.Instance,
                NativeDateTimeResolver.Instance,
                StandardResolver.Instance);

            standardWithCompression = StandardResolver.Options
                .WithCompression(MessagePackCompression.Lz4BlockArray)
                .WithResolver(standardResolver);

            standardWithoutCompression = StandardResolver.Options
                .WithResolver(standardResolver);

            envelopeWithCompression = StandardResolver.Options
                .WithCompression(MessagePackCompression.Lz4BlockArray)
                .WithResolver(EnvelopeDictionaryNoBoxingResolver.Instance);

            envelopeWithoutCompression = StandardResolver.Options
                .WithResolver(EnvelopeDictionaryNoBoxingResolver.Instance);
        }

        public static MessagePackSerializerOptions EnveloperMessagePackSerializerWithCompressionOptions(
            bool compression)
        {
            return compression ? envelopeWithCompression : envelopeWithoutCompression;
        }

        public static MessagePackSerializerOptions
            ContractlessStandardResolverWithCompressionMessagePackSerializerOptions(bool compression)
        {
            return compression
                ? contractlessStandardResolverWithCompression
                : contractlessStandardResolverWithoutCompression;
        }

        public static MessagePackSerializerOptions StandardMessagePackSerializerWithCompressionOptions(bool compression)
        {
            return compression ? standardWithCompression : standardWithoutCompression;
        }
    }
}