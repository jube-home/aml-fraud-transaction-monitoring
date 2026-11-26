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
using System.Reflection;
using FluentAssertions;
using Jube.App.Endpoints.Repository;
using Jube.Service.Exceptions.Repository.Case;
using Jube.Test.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Xunit;

namespace Jube.Test.App.Code
{
    [Trait("Category", "Unit")]
    public sealed class ProcessTaskEndpointsMappingTests
    {
        private static IResult Map(Exception exception)
        {
            var method = typeof(ProcessTaskEndpoints).GetMethod("Map", BindingFlags.Static | BindingFlags.NonPublic)!;

            return (IResult)method.Invoke(null, [exception, "POST", "/api/ProcessTask/x/Claim", "alex", TestLog.NoOp])!;
        }

        [Fact]
        public void ACaseAreaRefusalRaisedWhileTheTaskIsActedOnAnswers403NotAServerError()
        {
            Map(new ForbiddenException("No.", [1])).Should().BeOfType<ForbidHttpResult>();
            Map(new NotAuthenticatedException("No.")).Should().BeOfType<ForbidHttpResult>();
        }

        [Fact]
        public void ACaseAreaConflictAnswers409()
        {
            Map(new ConflictException("Busy.")).Should().BeOfType<Conflict<string>>();
        }

        [Fact]
        public void AnUnexpectedFailureStillAnswers500()
        {
            Map(new InvalidOperationException("boom")).Should().BeOfType<StatusCodeHttpResult>();
        }
    }
}
