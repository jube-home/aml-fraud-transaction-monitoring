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

using System.Globalization;
using Jube.LoadTest.Models;

namespace Jube.LoadTest
{
    public static class ResponseSampleCsv
    {
        public const string Header =
            "Timestamp,TxnId,AccountId,ResponseMs,ImplicitAsyncTimedOut,Outcome,StatusCode,ScheduleLagMs,Endpoint,Phase";

        public static string Format(ResponseSample sample)
        {
            return string.Create(CultureInfo.InvariantCulture,
                $"{sample.TimestampUtc.ToUniversalTime():yyyy-MM-ddTHH:mm:ss.fffffffZ},{sample.TxnId},{sample.AccountId},{sample.ResponseMs:F1},{sample.ImplicitAsyncTimedOut},{sample.Outcome},{sample.StatusCode},{sample.ScheduleLagMs:F1},{Field(sample.Endpoint)},{Field(sample.Phase)}");
        }

        private static string Field(string value)
        {
            return value.AsSpan().IndexOfAny(',', '"') < 0 && !value.Contains('\n')
                ? value
                : "\"" + value.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
        }
    }
}