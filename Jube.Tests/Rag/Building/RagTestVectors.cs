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

using System;

namespace Jube.Test.Rag.Building
{
    public static class RagTestVectors
    {
        public const int Width = 1024;

        public static float[] Vector(int seed)
        {
            var random = new Random(seed);
            var vector = new float[Width];

            for (var i = 0; i < Width; i++)
            {
                vector[i] = (float)(random.NextDouble() * 2 - 1);
            }

            return vector;
        }

        public static float[] Halved(float[] vector)
        {
            var halved = new float[vector.Length];

            for (var i = 0; i < vector.Length; i++)
            {
                halved[i] = (float)(Half)vector[i];
            }

            return halved;
        }

        public static float[] EdgeVector()
        {
            var vector = Halved(Vector(7));

            vector[0] = 0f;
            vector[1] = -0f;
            vector[2] = (float)Half.Epsilon;
            vector[3] = (float)Half.MaxValue;
            vector[4] = (float)Half.MinValue;
            vector[5] = 0.5f;
            vector[6] = -1f / 16384f;
            vector[7] = 2048f;

            return vector;
        }
    }
}
