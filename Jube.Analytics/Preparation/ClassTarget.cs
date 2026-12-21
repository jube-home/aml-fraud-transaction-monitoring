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

namespace Jube.Analytics.Preparation
{
    public static class ClassTarget
    {
        public const int DefaultBootstrapTo = 30000;

        public static int PerClass(int positives, int negatives, bool bootstrap, int? bootstrapTo)
        {
            var majority = Math.Max(positives, negatives);
            var minority = Math.Min(positives, negatives);

            return bootstrap ? Math.Min(Math.Max(2, bootstrapTo ?? DefaultBootstrapTo) / 2, majority) : minority;
        }
    }
}
