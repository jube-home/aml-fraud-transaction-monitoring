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
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Query.ApproveEntireModelQuery;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.ModelScaffolding;
using Jube.Test.Infrastructure.Transient;
using Npgsql;

namespace Jube.Test.Audit.Pipeline.Support
{
    public static class AuditSyncRows
    {
        public const string Checker = "ZzTestChecker";

        public static async Task<long> ScalarAsync(string sql, params (string Name, object? Value)[] parameters)
        {
            await using var connection = new NpgsqlConnection(ModelScaffold.ConnectionString);
            await TransientStep.OpenAsync(connection);
            await using var command = new NpgsqlCommand(sql, connection);

            foreach (var (name, value) in parameters)
            {
                command.Parameters.AddWithValue(name, value ?? DBNull.Value);
            }

            var result = await command.ExecuteScalarAsync();

            return result is null or DBNull ? 0 : Convert.ToInt64(result);
        }

        public static Task ExecuteAsync(string sql, params (string Name, object? Value)[] parameters)
        {
            return ScalarAsync(sql + "; select 0", parameters);
        }

        public static Task SoftDeleteAllAsync(int modelId, string table)
        {
            return ExecuteAsync($"UPDATE \"{table}\" SET \"Deleted\" = 1 WHERE \"EntityAnalysisModelId\" = @m",
                ("m", modelId));
        }

        public static Task<long> InsertGatewayAsync(int modelId, string name, string? script, double? sample,
            double? maxElevation, short active = 1, short deleted = 0, double? priority = 1)
        {
            return ScalarAsync("""
                               INSERT INTO "EntityAnalysisModelGatewayRule" ("EntityAnalysisModelId","Name","CoderRuleScript",
                                   "RuleScriptTypeId","GatewaySample","MaxResponseElevation","Active","Deleted","Version","Priority",
                                   "Guid","CreatedDate","CreatedUser")
                               VALUES (@m,@n,@s,2,@sample,@max,@a,@d,1,@p,gen_random_uuid(),now() at time zone 'utc','ZzTest')
                               RETURNING "Id"
                               """, ("m", modelId), ("n", name), ("s", script), ("sample", sample),
                ("max", maxElevation),
                ("a", active), ("d", deleted), ("p", priority));
        }

        public static Task<long> InsertActivationAsync(int modelId, string name, string? script, double? priority,
            bool visible = true, double? responseElevation = null, bool enableResponseElevation = false)
        {
            return ScalarAsync("""
                               INSERT INTO "EntityAnalysisModelActivationRule" ("EntityAnalysisModelId","Name","CoderRuleScript",
                                   "RuleScriptTypeId","Priority","Visible","ResponseElevation","EnableResponseElevation","Active",
                                   "Deleted","Version","ActivationSample","ResponsePayload","Guid","CreatedDate","CreatedUser")
                               VALUES (@m,@n,@s,2,@p,@v,@r,@e,1,0,1,1,1,gen_random_uuid(),now() at time zone 'utc','ZzTest')
                               RETURNING "Id"
                               """, ("m", modelId), ("n", name), ("s", script), ("p", priority),
                ("v", (short)(visible ? 1 : 0)),
                ("r", responseElevation), ("e", (short)(enableResponseElevation ? 1 : 0)));
        }

        public static Task<long> InsertAbstractionAsync(int modelId, string name, string script, int functionType,
            string? functionKey, short active = 1, short deleted = 0)
        {
            return ScalarAsync("""
                               INSERT INTO "EntityAnalysisModelAbstractionRule" ("EntityAnalysisModelId","Name","SearchKey",
                                   "SearchFunctionTypeId","SearchFunctionKey","SearchInterval","SearchValue","Search","ResponsePayload",
                                   "CoderRuleScript","RuleScriptTypeId","Active","Deleted","Version","Guid","CreatedDate","CreatedUser")
                               VALUES (@m,@n,'AccountId',@f,@k,'d',1,1,1,@s,2,@a,@d,1,gen_random_uuid(),now() at time zone 'utc','ZzTest')
                               RETURNING "Id"
                               """, ("m", modelId), ("n", name), ("f", functionType), ("k", functionKey), ("s", script),
                ("a", active), ("d", deleted));
        }

        public static async Task ApproveAsync(int modelId)
        {
            await using var dbContext =
                DataConnectionDbContext.GetResilientDbContextDataConnection(ModelScaffold.ConnectionString,
                    TestLog.NoOp);

            await new ApproveEntireModelQuery(dbContext).ExecuteAsync(modelId, Checker);
        }

        public static ModelSnapshot Snapshot(ModelEngineHost engine, ModelScaffold scaffold)
        {
            return engine.FindActiveModel(scaffold.ModelGuid)!.Snapshot;
        }

        public static string Unique()
        {
            return "ZzTestAcc" + Guid.NewGuid().ToString("N")[..10];
        }

        public static PayloadBuilder Payload(string account)
        {
            return Payloads.Example().With("AccountId", account).With("TxnId", Guid.NewGuid().ToString("N"))
                .With("TxnDateTime",
                    DateTime.UtcNow.AddMinutes(-1).ToString("yyyy-MM-ddTHH:mm:ss.fff",
                        System.Globalization.CultureInfo.InvariantCulture));
        }
    }
}