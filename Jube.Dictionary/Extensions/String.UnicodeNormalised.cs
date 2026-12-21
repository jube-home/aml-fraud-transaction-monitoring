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

using System.Text;

namespace Jube.Dictionary.Extensions
{
    public static partial class Extensions
    {
        [Description("The text in Unicode normalisation form NFC, NFD, NFKC or NFKD.")]
        public static string UnicodeNormalised(this string? @this,
            [Description("The normalisation form: NFC, NFD, NFKC or NFKD.")]
            string? form)
        {
            var normalizationForm = (form ?? "NFC").Trim().ToUpperInvariant() switch
            {
                "NFC" => NormalizationForm.FormC,
                "NFD" => NormalizationForm.FormD,
                "NFKC" => NormalizationForm.FormKC,
                "NFKD" => NormalizationForm.FormKD,
                _ => throw new ArgumentException("Form must be NFC, NFD, NFKC or NFKD.", nameof(form))
            };

            return (@this ?? "").Normalize(normalizationForm);
        }
    }
}