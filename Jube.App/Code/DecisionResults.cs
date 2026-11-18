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

using Jube.Service.Exceptions.Repository.Case;
using log4net;
using Microsoft.AspNetCore.Http;

namespace Jube.App.Code
{
    public static class DecisionResults
    {
        public static IResult Pending(DecisionPendingException exception, string route, string? user, ILog log)
        {
            if (log.IsInfoEnabled)
            {
                log.Info($"{route}: 202 (decision pending) user={user} request={exception.RequestId}");
            }

            return TypedResults.Json(
                new
                {
                    code = exception.Code,
                    message = exception.Message,
                    requestId = exception.RequestId,
                    kind = exception.Kind
                }, statusCode: StatusCodes.Status202Accepted);
        }

        public static IResult Unavailable(
            DecisionGateUnavailableException exception, string route, string? user, ILog log)
        {
            if (log.IsWarnEnabled)
            {
                log.Warn($"{route}: 503 (decision gate unavailable) user={user}");
            }

            return TypedResults.Json(new { code = exception.Code, message = exception.Message },
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }
    }
}
