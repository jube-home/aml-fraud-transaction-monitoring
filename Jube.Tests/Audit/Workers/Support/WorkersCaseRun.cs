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

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Jube.Engine.BackgroundTasks.TaskStarters.Case;
using Jube.Engine.EntityAnalysisModelInvoke.Models.CaseManagement;
using Jube.Engine.Helpers;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB.Async;
using log4net;
using CaseRow = Jube.Data.Poco.Case;

namespace Jube.Test.Audit.Workers.Support
{
    internal static class WorkersCaseRun
    {
        public static readonly JsonSerializationHelper Serialization = new();

        public static Jube.DynamicEnvironment.DynamicEnvironment Environment(DatabaseFixture fx) =>
            TestDynamicEnvironment.Create(new Dictionary<string, string>
            {
                ["ConnectionString"] = fx.ConnectionString
            });

        public static Task CreateAsync(DatabaseFixture fx, CreateCase createCase, ILog? log = null,
            bool throwOnFailure = false) =>
            CaseProcessing.CreateAsync(Environment(fx), createCase, log ?? TestLog.NoOp, Serialization,
                throwOnFailure: throwOnFailure);

        public static async Task<List<CaseRow>> CasesAsync(DatabaseFixture fx, string caseKeyValue)
        {
            await using var dbContext = fx.GetDbContext();

            return await dbContext.Case.Where(c => c.CaseKeyValue == caseKeyValue).OrderBy(c => c.Id)
                .ToListAsync();
        }
    }
}
