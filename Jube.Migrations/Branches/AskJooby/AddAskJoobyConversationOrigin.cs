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

using FluentMigrator;

namespace Jube.Migrations.Branches.AskJooby
{
    [Migration(2026112313000000)]
    public class AddAskJoobyConversationOrigin : Migration
    {
        public const int ReadConversationsId = 91;

        public override void Up()
        {
            Alter.Table("AskJoobyConversation").AddColumn("OriginId").AsByte().Nullable();

            Execute.Sql("COMMENT ON COLUMN public.\"AskJoobyConversation\".\"OriginId\" IS 'What started the conversation: 1 a person in the Ask Jooby window, 2 the case narrative job, 3 the case triage job, 4 an agent step of a process. Null on rows from before it was recorded and treated as 1. Only conversations a person started are listed in that person''s Ask Jooby history; the others are found through the conversation search in Administration.'");

            Execute.Sql("""
                        UPDATE "AskJoobyConversation" c SET "OriginId" = 2
                        WHERE EXISTS (SELECT 1 FROM "CaseNote" n WHERE n."AskJoobyConversationId" = c."Id" AND n."KindId" = 2);
                        """);

            Execute.Sql("""
                        UPDATE "AskJoobyConversation" c SET "OriginId" = 3
                        WHERE c."OriginId" IS NULL
                          AND EXISTS (SELECT 1 FROM "CaseAgentRun" a WHERE a."AskJoobyConversationId" = c."Id");
                        """);

            Execute.Sql("""
                        UPDATE "AskJoobyConversation" c SET "OriginId" = 4
                        WHERE c."OriginId" IS NULL
                          AND EXISTS (SELECT 1 FROM "AskJoobyRun" r
                                      WHERE r."AskJoobyConversationId" = c."Id" AND r."ProcessInstanceId" IS NOT NULL);
                        """);

            Execute.Sql("""UPDATE "AskJoobyConversation" SET "OriginId" = 1 WHERE "OriginId" IS NULL;""");

            Insert.IntoTable("PermissionSpecification")
                .Row(new { Id = ReadConversationsId, Name = "Read Ask Jooby Conversations" });

            Execute.Sql($"""
                        INSERT INTO public."RoleRegistryPermission" ("RoleRegistryId", "PermissionSpecificationId", "Active", "CreatedDate", "CreatedUser", "Version", "Guid")
                        SELECT r."Id", {ReadConversationsId}, 1, now() at time zone 'utc', 'Administrator', 1,
                               md5('jube-seed:RoleRegistryPermission:' || coalesce((SELECT t."Name" FROM public."TenantRegistry" t WHERE t."Id" = r."TenantRegistryId"), '') || '/' || r."Name" || '/' || {ReadConversationsId})::uuid
                        FROM public."RoleRegistry" r
                        WHERE r."Name" = 'Administrator' AND (r."Deleted" = 0 OR r."Deleted" IS NULL)
                          AND NOT EXISTS (SELECT 1 FROM public."RoleRegistryPermission" x WHERE x."RoleRegistryId" = r."Id"
                              AND x."PermissionSpecificationId" = {ReadConversationsId} AND (x."Deleted" = 0 OR x."Deleted" IS NULL));
                        """);
        }

        public override void Down()
        {
        }
    }
}
