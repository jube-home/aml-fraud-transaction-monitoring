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
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using LinqToDB.Data;

namespace Jube.Data.Query.UpdateUserRegistryTotpPendingSecretByNameQuery
{
    public class UpdateUserRegistryTotpPendingSecretByNameQuery(DbContext dbContext)
    {
        private const string Sql = """
                                   UPDATE "UserRegistry"
                                   SET "TotpSecret" = @secret, "TotpEnrolledDate" = NULL, "TotpLastAcceptedStep" = NULL
                                   WHERE "Name" = @user AND "TotpEnrolledDate" IS NULL AND "TotpEnrolmentCodeHash" = @codeHash
                                     AND "TotpEnrolmentCodeIssuedDate" >= @notBefore AND ("Deleted" IS NULL OR "Deleted" = 0)
                                   """;

        public Task<int> ExecuteAsync(string userName, string protectedSecret, string codeHash,
            DateTime notBefore, CancellationToken token = default)
        {
            return dbContext.ExecuteAsync(Sql, token, new DataParameter("secret", protectedSecret),
                new DataParameter("user", userName), new DataParameter("codeHash", codeHash),
                new DataParameter("notBefore", notBefore));
        }
    }
}