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

using System.Security.Cryptography;
using System.Text;

namespace Jube.AskJooby.Drift
{
    public sealed class EvidenceNovelty
    {
        private const string NothingNew = "Nothing new";
        private const int SignificantCharacters = 4000;

        private readonly Lock gate = new();
        private readonly HashSet<string> seen = new(StringComparer.Ordinal);
        private int novel;
        private int streak;
        private int outcomes;
        private int offPlanSincePrevious;

        public int Novel
        {
            get
            {
                lock (gate)
                {
                    return novel;
                }
            }
        }

        public int Streak
        {
            get
            {
                lock (gate)
                {
                    return streak;
                }
            }
        }

        public int Outcomes
        {
            get
            {
                lock (gate)
                {
                    return outcomes;
                }
            }
        }

        public void NoteOffPlanSpawn()
        {
            lock (gate)
            {
                offPlanSincePrevious++;
            }
        }

        public bool Record(bool spawn, string? resultText, bool failed)
        {
            lock (gate)
            {
                outcomes++;

                var heldBack = spawn && offPlanSincePrevious > 0;

                if (spawn)
                {
                    offPlanSincePrevious = 0;
                }

                var fresh = !string.IsNullOrWhiteSpace(resultText) && seen.Add(Fingerprint(resultText));

                var isNovel = fresh && !failed && !heldBack
                              && !resultText!.TrimStart().StartsWith(NothingNew, StringComparison.OrdinalIgnoreCase);

                if (isNovel)
                {
                    novel++;
                    streak = 0;
                }
                else
                {
                    streak++;
                }

                return isNovel;
            }
        }

        private static string Fingerprint(string text)
        {
            var normalised = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
                .ToLowerInvariant();

            if (normalised.Length > SignificantCharacters)
            {
                normalised = normalised[..SignificantCharacters];
            }

            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(normalised)));
        }
    }
}
