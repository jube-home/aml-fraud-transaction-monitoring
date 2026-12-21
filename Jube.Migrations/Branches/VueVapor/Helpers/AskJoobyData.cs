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

namespace Jube.Migrations.Branches.VueVapor.Helpers
{
    using FluentMigrator;

    public static class AskJoobyData
    {
        public static void AddEmbeddingFee(Migration migration)
        {
            migration.Execute.Sql("""
                                  INSERT INTO "AskJoobyEndpointFee"
                                  ("EndpointKindId","Monday","Tuesday","Wednesday","Thursday","Friday","Saturday","Sunday",
                                   "StartTimeOfDay","EndTimeOfDay","RateInputPerMillionTokens","RateCachedInputPerMillionTokens",
                                   "RateOutputPerMillionTokens","CreatedDate","CreatedUser")
                                  SELECT 2,true,true,true,true,true,true,true,'00:00:00','23:59:59',0.01,NULL,NULL,now(),'Administrator'
                                  WHERE NOT EXISTS (SELECT 1 FROM "AskJoobyEndpointFee" WHERE "EndpointKindId" = 2);
                                  """);
        }

        public static void AddTheDefaultRerankerFee(Migration migration)
        {
            migration.Execute.Sql("""
                                  INSERT INTO "AskJoobyRerankFee"
                                  ("ModelTypeId","RatePerDocumentCompared","RatePerMillionTokensCompared","CreatedDate","CreatedUser")
                                  SELECT 5,NULL,0.20,now(),'Administrator'
                                  WHERE NOT EXISTS (SELECT 1 FROM "AskJoobyRerankFee" WHERE "ModelTypeId" = 5);
                                  """);
        }

        public static void NameTheDefaultRerankerOnTheModelTypeColumns(Migration migration)
        {
            const string withUnknown =
                "See Jube.Data.Repository.Models.AskJoobyModelType. 0=Unknown, 1=DeepSeekV41Flash, 2=DeepSeekV4Pro, " +
                "3=BgeM3, 4=BgeRerankerV2M3, 5=Qwen3Reranker06B. NULL behaves as 0.";

            SchemaComment.OnColumn(migration, "AskJoobyEmbeddingCall", "ModelTypeId", withUnknown);
            SchemaComment.OnColumn(migration, "AskJoobyRerankCall", "ModelTypeId", withUnknown);
            SchemaComment.OnColumn(migration, "AskJoobyRerankFee", "ModelTypeId",
                "See Jube.Data.Repository.Models.AskJoobyModelType. 1=DeepSeekV41Flash, 2=DeepSeekV4Pro, " +
                "3=BgeM3, 4=BgeRerankerV2M3, 5=Qwen3Reranker06B.");
            SchemaComment.OnColumn(migration, "AskJoobyModelCall", "ModelTypeId",
                "See Jube.Data.Repository.Models.AskJoobyModelType. 0=Unknown (the provider reported a model " +
                "string this deployment does not recognise), 1=DeepSeekV41Flash, 2=DeepSeekV4Pro, " +
                "3=BgeM3, 4=BgeRerankerV2M3, 5=Qwen3Reranker06B. NULL behaves as 0.");
        }

        public static void CopyErrataOntoPromptAdditions(Migration migration)
        {
            migration.Execute.Sql("""
                                  INSERT INTO "AskJoobyPromptAddition"
                                                      ("Guid", "TenantRegistryId", "Scope", "Body", "Description", "Active", "Version",
                                                       "CreatedDate", "CreatedUser", "UpdatedDate", "UpdatedUser", "Deleted")
                                                  SELECT md5('jube-seed:AskJoobyPromptAddition:' || e."Id")::uuid, (SELECT MIN("Id") FROM "TenantRegistry"),
                                                         COALESCE(NULLIF(e."Affects", ''), 'All'), LEFT(e."Body", 2000),
                                                         'Carried over from the instance wide errata.', e."Active", 1,
                                                         COALESCE(e."CreatedDate", now() AT TIME ZONE 'utc'), COALESCE(e."CreatedUser", 'Administrator'),
                                                         COALESCE(e."CreatedDate", now() AT TIME ZONE 'utc'), COALESCE(e."CreatedUser", 'Administrator'), 0
                                                  FROM "AskJoobyErrata" e
                                                  WHERE EXISTS (SELECT 1 FROM "TenantRegistry")
                                                  ORDER BY e."Id";
                                  """);

            migration.Execute.Sql("""
                                  INSERT INTO "AskJoobyPromptAdditionVersion"
                                                      ("AskJoobyPromptAdditionId", "Guid", "TenantRegistryId", "Scope", "Body", "Description",
                                                       "Active", "Version", "ActionId", "ChangeNote", "CreatedDate", "CreatedUser", "Deleted")
                                                  SELECT a."Id", a."Guid", a."TenantRegistryId", a."Scope", a."Body", a."Description",
                                                         a."Active", 1, 1, 'Carried over from the instance wide errata.', a."CreatedDate",
                                                         a."CreatedUser", 0
                                                  FROM "AskJoobyPromptAddition" a;
                                  """);
        }

        public static void MarkConversationsWithoutAnOriginAsStartedInAskJooby(Migration migration)
        {
            migration.Execute.Sql("""
                                  UPDATE "AskJoobyConversation" SET "OriginId" = 1 WHERE "OriginId" IS NULL;
                                  """);
        }
    }
}