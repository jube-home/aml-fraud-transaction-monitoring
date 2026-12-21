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

using System.Buffers.Binary;
using System.Text;
using Jube.Analytics.Datasets.Models;
using Newtonsoft.Json;

namespace Jube.Analytics.Datasets
{
    public static class AdvancedAnalyticsPacking
    {
        public const int CurrentVersion = 1;
        public const int MetadataVersion = 2;

        public static byte[] Pack(double[] values)
        {
            ArgumentNullException.ThrowIfNull(values);

            var bytes = new byte[values.Length * sizeof(double)];

            for (var i = 0; i < values.Length; i++)
            {
                BinaryPrimitives.WriteInt64LittleEndian(bytes.AsSpan(i * sizeof(double), sizeof(double)),
                    BitConverter.DoubleToInt64Bits(values[i]));
            }

            return bytes;
        }

        public static byte[] Pack(double[] values, TrainingDataMetadata metadata)
        {
            ArgumentNullException.ThrowIfNull(metadata);

            var header = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(metadata));
            var body = Pack(values);
            var bytes = new byte[sizeof(int) + header.Length + body.Length];

            BinaryPrimitives.WriteInt32LittleEndian(bytes, header.Length);
            header.CopyTo(bytes, sizeof(int));
            body.CopyTo(bytes, sizeof(int) + header.Length);

            return bytes;
        }

        public static TrainingDataMetadata? ReadMetadata(byte[] bytes, int packingVersion)
        {
            ArgumentNullException.ThrowIfNull(bytes);

            return packingVersion == MetadataVersion
                ? JsonConvert.DeserializeObject<TrainingDataMetadata>(
                    Encoding.UTF8.GetString(bytes, sizeof(int), HeaderLength(bytes)))
                : null;
        }

        public static int ValueBytes(byte[] bytes, int packingVersion)
        {
            ArgumentNullException.ThrowIfNull(bytes);

            return packingVersion == MetadataVersion
                ? bytes.Length - sizeof(int) - HeaderLength(bytes)
                : bytes.Length;
        }

        public static double[] Unpack(byte[] bytes, int packingVersion)
        {
            ArgumentNullException.ThrowIfNull(bytes);

            if (packingVersion == MetadataVersion)
            {
                bytes = bytes[(sizeof(int) + HeaderLength(bytes))..];
            }
            else if (packingVersion != CurrentVersion)
            {
                throw new NotSupportedException($"Unsupported packing version {packingVersion}.");
            }

            if (bytes.Length % sizeof(double) != 0)
            {
                throw new ArgumentException("Packed length is not a multiple of eight bytes.", nameof(bytes));
            }

            var values = new double[bytes.Length / sizeof(double)];

            for (var i = 0; i < values.Length; i++)
            {
                values[i] = BitConverter.Int64BitsToDouble(
                    BinaryPrimitives.ReadInt64LittleEndian(bytes.AsSpan(i * sizeof(double), sizeof(double))));
            }

            return values;
        }

        private static int HeaderLength(byte[] bytes)
        {
            var length = bytes.Length < sizeof(int) ? -1 : BinaryPrimitives.ReadInt32LittleEndian(bytes);

            if (length < 0 || length > bytes.Length - sizeof(int))
            {
                throw new ArgumentException("The packed metadata length is not valid.", nameof(bytes));
            }

            return length;
        }
    }
}