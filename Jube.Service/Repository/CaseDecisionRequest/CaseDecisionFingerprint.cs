/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using RulePoco = Jube.Data.Poco.Case;

namespace Jube.Service.Repository.CaseDecisionRequest
{
    public static class CaseDecisionFingerprint
    {
        public static bool Matches(RulePoco existing, string? stored)
        {
            if (string.IsNullOrWhiteSpace(stored))
            {
                return false;
            }

            try
            {
                return JToken.DeepEquals(JToken.Parse(stored), JToken.Parse(Of(existing)));
            }
            catch (JsonReaderException)
            {
                return false;
            }
        }

        public static string Of(RulePoco existing)
        {
            return JsonConvert.SerializeObject(new
            {
                status = existing.CaseWorkflowStatusGuid,
                closed = existing.ClosedStatusId
            });
        }
    }
}
