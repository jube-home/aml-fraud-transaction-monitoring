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

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using CaseRow = Jube.Data.Poco.Case;

namespace Jube.Service.Query.PaymentHold
{
    internal static class PaymentHoldHookBody
    {
        public static string Default(string action, Guid entryGuid, CaseRow? existingCase, string? rangeName,
            int elevation, string reason, string user)
        {
            var body = new JObject
            {
                ["source"] = existingCase == null ? "paymentHold" : "caseHold",
                ["action"] = action,
                ["entityAnalysisModelInstanceEntryGuid"] = entryGuid
            };

            if (existingCase != null)
            {
                body["caseId"] = existingCase.Id;
                body["caseKey"] = existingCase.CaseKey;
                body["caseKeyValue"] = existingCase.CaseKeyValue;
            }

            body["rangeName"] = rangeName;
            body["elevation"] = elevation;
            body["reason"] = reason.Trim();
            body["user"] = user;

            return body.ToString(Formatting.None);
        }
    }
}
