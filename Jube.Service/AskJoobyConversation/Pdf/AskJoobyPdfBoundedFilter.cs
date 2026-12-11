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

using System.IO.Compression;
using UglyToad.PdfPig.Filters;
using UglyToad.PdfPig.Tokens;

namespace Jube.Service.AskJoobyConversation.Pdf
{
    public sealed class AskJoobyPdfBoundedFilter(IFilter inner, AskJoobyPdfDecodeBudget budget) : IFilter
    {
        private const int MaxExpandingInputBytes = 64 * 1024;

        private const double MaxDimension = 100_000;

        private const double MaxRowBits = 4_000_000;

        private static readonly string[] dimensionKeys = ["Columns", "Colors", "BitsPerComponent", "Rows"];

        public bool IsSupported => inner.IsSupported;

        public Memory<byte> Decode(Memory<byte> input, DictionaryToken streamDictionary,
            IFilterProvider filterProvider, int filterIndex)
        {
            var image = streamDictionary.Data.TryGetValue("Subtype", out var subtype)
                        && subtype is NameToken { Data: "Image" };

            var limit = budget.StreamLimit(image);

            if (budget.Exceeded || !ParametersAreBounded(streamDictionary) || !InputIsBounded(input, limit))
            {
                throw Refusal();
            }

            var output = inner.Decode(input, streamDictionary, filterProvider, filterIndex);

            if (output.Length > limit)
            {
                throw Refusal();
            }

            budget.Spend(output.Length);

            return output;
        }

        private InvalidOperationException Refusal()
        {
            budget.Refuse();

            return new InvalidOperationException("The PDF stream is over the decode limit.");
        }

        private bool InputIsBounded(Memory<byte> input, long limit)
        {
            return inner switch
            {
                FlateFilter => InflatesWithin(input, limit),
                LzwFilter or RunLengthFilter => input.Length <= MaxExpandingInputBytes,
                _ => true
            };
        }

        private static bool InflatesWithin(Memory<byte> input, long limit)
        {
            if (input.Length < 2)
            {
                return true;
            }

            var buffer = new byte[64 * 1024];
            long total = 0;

            try
            {
                using var source = new MemoryStream(input[2..].ToArray(), false);
                using var inflate = new DeflateStream(source, CompressionMode.Decompress);

                int read;

                while ((read = inflate.Read(buffer, 0, buffer.Length)) > 0)
                {
                    total += read;

                    if (total > limit)
                    {
                        return false;
                    }
                }
            }
            catch (InvalidDataException)
            {
                return true;
            }

            return true;
        }

        private static bool ParametersAreBounded(DictionaryToken dictionary)
        {
            foreach (var key in new[] { "DecodeParms", "DP" })
            {
                if (!dictionary.Data.TryGetValue(key, out var parameters))
                {
                    continue;
                }

                var all = parameters is ArrayToken array ? array.Data : [parameters];

                if (all.OfType<DictionaryToken>().Any(one => !RowIsBounded(one)))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool RowIsBounded(DictionaryToken parameters)
        {
            var rowBits = 1d;

            foreach (var key in dimensionKeys)
            {
                if (!parameters.Data.TryGetValue(key, out var token))
                {
                    continue;
                }

                if (token is not NumericToken number || number.Double < 0 || number.Double > MaxDimension)
                {
                    return false;
                }

                if (key != "Rows")
                {
                    rowBits *= Math.Max(1, number.Double);
                }
            }

            return rowBits <= MaxRowBits;
        }
    }
}
