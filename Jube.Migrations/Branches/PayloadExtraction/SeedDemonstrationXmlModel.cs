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

namespace Jube.Migrations.Branches.PayloadExtraction
{
    using FluentMigrator;
    using Jube.Data.Seeding;

    [Migration(2026112211000000)]
    public class SeedDemonstrationXmlModel : Migration
    {
        public override void Up()
        {
            Execute.Sql(SeedAnchors.Sql);
            Execute.Sql("""
                        CREATE OR REPLACE FUNCTION pg_temp.clone_rows(tbl text, filter text, overrides jsonb)
                        RETURNS void AS $f$
                        DECLARE
                            cols text;
                            sel text;
                            key_expr text;
                        BEGIN
                            key_expr := CASE WHEN EXISTS (SELECT 1 FROM information_schema.columns k
                                                          WHERE k.table_schema = 'public' AND k.table_name = tbl AND k.column_name = 'Name')
                                             THEN format('coalesce(%I."Name", %I."Guid"::text, %I."Id"::text)', tbl, tbl, tbl)
                                             ELSE format('coalesce(%I."Guid"::text, %I."Id"::text)', tbl, tbl) END;

                            SELECT string_agg(quote_ident(c.column_name), ',' ORDER BY c.ordinal_position),
                                   string_agg(CASE
                                                  WHEN overrides ? c.column_name THEN overrides ->> c.column_name
                                                  WHEN c.column_name = 'Guid' THEN format('md5(''jube-seed:%s:Detailed Account Financial Transactions (XML)/'' || %s)::uuid', tbl, key_expr)
                                                  ELSE quote_ident(c.column_name)
                                                  END, ',' ORDER BY c.ordinal_position)
                            INTO cols, sel
                            FROM information_schema.columns c
                            WHERE c.table_schema = 'public' AND c.table_name = tbl AND c.column_name <> 'Id';
                        
                            EXECUTE format('INSERT INTO %I (%s) SELECT %s FROM %I WHERE (%s) AND pg_temp.seed_is_as_seeded(%L, %I."Guid")', tbl, cols, sel, tbl, filter, tbl, tbl);
                        END
                        $f$ LANGUAGE plpgsql;
                        
                        DO $seed$
                        DECLARE
                            src constant int := pg_temp.seed_model_id();
                            twinGuid constant uuid := '5a1c0b7e-2f4d-4c63-9e1a-7d3b2c4f8a91';
                            twinName constant text := 'Detailed Account Financial Transactions (XML)';
                            dst int;
                            srcGuid uuid;
                            byModel text := '"EntityAnalysisModelId" = ' || src || ' AND coalesce("Deleted", 0) = 0';
                            setModel jsonb;
                            kv record;
                        BEGIN
                            IF pg_temp.seed_skip('jube-seed:Seed:SeedDemonstrationXmlModel') THEN
                                RETURN;
                            END IF;

                            IF EXISTS (SELECT 1 FROM information_schema.columns
                                       WHERE table_schema = 'public' AND table_name = 'EntityAnalysisModel' AND column_name = 'Description') THEN
                                EXECUTE 'UPDATE "EntityAnalysisModel" SET "Description" = ''Demonstration copy owned by the seeds, created because the example model had been changed. Safe to delete.'' WHERE "Guid" = pg_temp.seed_copy_guid() AND "Description" IS NULL AND coalesce("Deleted", 0) = 0 AND pg_temp.seed_is_as_seeded(''EntityAnalysisModel'', "Guid")';
                            END IF;

                            IF EXISTS (SELECT 1 FROM "EntityAnalysisModel" WHERE ("Guid" = twinGuid OR "Name" = twinName) AND coalesce("Deleted", 0) = 0) THEN
                                RETURN;
                            END IF;
                        
                            SELECT "Guid" INTO srcGuid FROM "EntityAnalysisModel" WHERE "Id" = src;
                        
                            PERFORM pg_temp.clone_rows('EntityAnalysisModel', '"Id" = ' || src, jsonb_build_object(
                                'Name', quote_literal(twinName),
                                'Guid', quote_literal(twinGuid) || '::uuid',
                                'EntryXPath', quote_literal('/Transaction/TxnId'),
                                'ReferenceDateXPath', quote_literal('/Transaction/TxnDateTime'),
                                'EntryPayloadLocationTypeId', '2',
                                'Locked', '0',
                                'Version', '1',
                                'CreatedDate', 'now() at time zone ''utc'''));
                        
                            SELECT "Id" INTO dst FROM "EntityAnalysisModel" WHERE "Guid" = twinGuid AND coalesce("Deleted", 0) = 0;
                        
                            setModel := jsonb_build_object('EntityAnalysisModelId', dst::text, 'Version', '1');
                        
                            PERFORM pg_temp.clone_rows('EntityAnalysisModelRequestXpath', byModel, setModel || jsonb_build_object(
                                'XPath', '''/Transaction/'' || regexp_replace("XPath", ''^\$\.'', '''')'));
                        
                            PERFORM pg_temp.clone_rows('EntityAnalysisModelInlineScript', byModel, setModel);
                            PERFORM pg_temp.clone_rows('EntityAnalysisModelInlineFunction', byModel, setModel);
                            PERFORM pg_temp.clone_rows('EntityAnalysisModelGatewayRule', byModel, setModel);
                            PERFORM pg_temp.clone_rows('EntityAnalysisModelSanction', byModel, setModel);
                            PERFORM pg_temp.clone_rows('EntityAnalysisModelAbstractionRule', byModel, setModel);
                            PERFORM pg_temp.clone_rows('EntityAnalysisModelAbstractionCalculation', byModel, setModel);
                            PERFORM pg_temp.clone_rows('EntityAnalysisModelTtlCounter', byModel, setModel);
                            PERFORM pg_temp.clone_rows('EntityAnalysisModelHttpAdaptation', byModel, setModel);
                            PERFORM pg_temp.clone_rows('EntityAnalysisModelTag', byModel, setModel);
                        PERFORM pg_temp.clone_rows('EntityAnalysisModelResponseElevationRange', byModel, setModel);
                        PERFORM pg_temp.clone_rows('EntityAnalysisModelGraphRecall', byModel, setModel);
                        PERFORM pg_temp.clone_rows('EntityAnalysisModelSvirfd', byModel, setModel);
                            PERFORM pg_temp.clone_rows('EntityAnalysisModelActivationRule', byModel, setModel || jsonb_build_object(
                                'EnableCaseWorkflow', '0',
                                'CaseWorkflowGuid', 'NULL',
                                'CaseWorkflowStatusGuid', 'NULL'));
                        
                            PERFORM pg_temp.clone_rows('EntityAnalysisModelList', '"EntityAnalysisModelGuid" = ' || quote_literal(srcGuid)
                                || ' AND coalesce("Deleted", 0) = 0', jsonb_build_object('EntityAnalysisModelGuid', quote_literal(twinGuid) || '::uuid'));
                        
                            PERFORM pg_temp.clone_rows('EntityAnalysisModelListValue',
                                '"EntityAnalysisModelListId" IN (SELECT "Id" FROM "EntityAnalysisModelList" WHERE "EntityAnalysisModelGuid" = ' || quote_literal(srcGuid) || ') AND coalesce("Deleted", 0) = 0 AND EXISTS (SELECT 1 FROM "EntityAnalysisModelList" n JOIN "EntityAnalysisModelList" o ON o."Name" = n."Name" WHERE o."Id" = "EntityAnalysisModelListValue"."EntityAnalysisModelListId" AND n."EntityAnalysisModelGuid" = ' || quote_literal(twinGuid) || ' AND coalesce(n."Deleted", 0) = 0)',
                                jsonb_build_object('Guid', 'md5(''jube-seed:EntityAnalysisModelListValue:Detailed Account Financial Transactions (XML)/'' || (SELECT o."Name" FROM "EntityAnalysisModelList" o WHERE o."Id" = "EntityAnalysisModelListValue"."EntityAnalysisModelListId") || ''/'' || "EntityAnalysisModelListValue"."ListValue")::uuid', 'EntityAnalysisModelListId',
                                    '(SELECT n."Id" FROM "EntityAnalysisModelList" n JOIN "EntityAnalysisModelList" o ON o."Name" = n."Name" WHERE o."Id" = "EntityAnalysisModelListValue"."EntityAnalysisModelListId" AND n."EntityAnalysisModelGuid" = ' || quote_literal(twinGuid) || ')'));
                        
                            PERFORM pg_temp.clone_rows('EntityAnalysisModelDictionary', '"EntityAnalysisModelGuid" = ' || quote_literal(srcGuid)
                                || ' AND coalesce("Deleted", 0) = 0', jsonb_build_object('EntityAnalysisModelGuid', quote_literal(twinGuid) || '::uuid'));
                        
                            PERFORM pg_temp.clone_rows('EntityAnalysisModelDictionaryKvp',
                                '"EntityAnalysisModelDictionaryId" IN (SELECT "Id" FROM "EntityAnalysisModelDictionary" WHERE "EntityAnalysisModelGuid" = ' || quote_literal(srcGuid) || ') AND coalesce("Deleted", 0) = 0 AND EXISTS (SELECT 1 FROM "EntityAnalysisModelDictionary" n JOIN "EntityAnalysisModelDictionary" o ON o."Name" = n."Name" WHERE o."Id" = "EntityAnalysisModelDictionaryKvp"."EntityAnalysisModelDictionaryId" AND n."EntityAnalysisModelGuid" = ' || quote_literal(twinGuid) || ' AND coalesce(n."Deleted", 0) = 0)',
                                jsonb_build_object('Guid', 'md5(''jube-seed:EntityAnalysisModelDictionaryKvp:Detailed Account Financial Transactions (XML)/'' || (SELECT o."Name" FROM "EntityAnalysisModelDictionary" o WHERE o."Id" = "EntityAnalysisModelDictionaryKvp"."EntityAnalysisModelDictionaryId") || ''/'' || "EntityAnalysisModelDictionaryKvp"."KvpKey")::uuid', 'EntityAnalysisModelDictionaryId',
                                    '(SELECT n."Id" FROM "EntityAnalysisModelDictionary" n JOIN "EntityAnalysisModelDictionary" o ON o."Name" = n."Name" WHERE o."Id" = "EntityAnalysisModelDictionaryKvp"."EntityAnalysisModelDictionaryId" AND n."EntityAnalysisModelGuid" = ' || quote_literal(twinGuid) || ')'));
                        
                            PERFORM pg_temp.clone_rows('EntityAnalysisModelRole', '"EntityAnalysisModelGuid" = ' || quote_literal(srcGuid)
                                || ' AND coalesce("Deleted", 0) = 0', jsonb_build_object('EntityAnalysisModelGuid', quote_literal(twinGuid) || '::uuid',
                                    'Guid', 'md5(''jube-seed:EntityAnalysisModelRole:Detailed Account Financial Transactions (XML)/'' || coalesce((SELECT o."Name" FROM "RoleRegistry" o WHERE o."Guid" = "EntityAnalysisModelRole"."RoleRegistryGuid" ORDER BY o."Id" LIMIT 1), "EntityAnalysisModelRole"."RoleRegistryGuid"::text))::uuid'));
                        END
                        $seed$;
                        """);

            Execute.Sql("""
                        CREATE OR REPLACE FUNCTION pg_temp.approve_twin(tbl text, kind int, join_sql text, extra text)
                        RETURNS void AS $a$
                        DECLARE
                            v_row record;
                        BEGIN
                            FOR v_row IN EXECUTE format($q$
                                SELECT m."TenantRegistryId" AS tenant, r."Id" AS id
                                FROM %I r %s
                                WHERE m."Guid" = '5a1c0b7e-2f4d-4c63-9e1a-7d3b2c4f8a91' AND coalesce(m."Deleted", 0) = 0 AND coalesce(r."Deleted", 0) = 0
                                  AND m."TenantRegistryId" IS NOT NULL %s
                                $q$, tbl, join_sql, extra)
                            LOOP
                                PERFORM pg_temp.seed_approval(v_row.tenant, kind, v_row.id);
                            END LOOP;
                        END
                        $a$ LANGUAGE plpgsql;
                        
                        DO $approve$
                        DECLARE
                            byId constant text := 'JOIN "EntityAnalysisModel" m ON m."Id" = r."EntityAnalysisModelId"';
                            byGuid constant text := 'JOIN "EntityAnalysisModel" m ON m."Guid" = r."EntityAnalysisModelGuid"';
                        BEGIN
                            IF pg_temp.seed_skip('jube-seed:Seed:SeedDemonstrationXmlModel') THEN
                                RETURN;
                            END IF;

                            IF NOT EXISTS (SELECT 1 FROM "EntityAnalysisModel" WHERE "Guid" = '5a1c0b7e-2f4d-4c63-9e1a-7d3b2c4f8a91' AND coalesce("Deleted", 0) = 0) THEN
                                PERFORM pg_temp.seed_not_applied('jube-seed:Seed:SeedDemonstrationXmlModel', 'The XML twin of the target model does not exist.');
                                RETURN;
                            END IF;

                            IF EXISTS (SELECT 1 FROM "EntityApproval" a JOIN "EntityAnalysisModel" m ON m."Id" = a."EntityId"
                                       WHERE a."EntityApprovalKindId" = 1 AND m."Guid" = '5a1c0b7e-2f4d-4c63-9e1a-7d3b2c4f8a91' AND coalesce(m."Deleted", 0) = 0) THEN
                                RETURN;
                            END IF;

                            PERFORM pg_temp.seed_approval(m."TenantRegistryId", 1, m."Id")
                            FROM "EntityAnalysisModel" m
                            WHERE m."Guid" = '5a1c0b7e-2f4d-4c63-9e1a-7d3b2c4f8a91' AND coalesce(m."Deleted", 0) = 0;
                        
                            PERFORM pg_temp.approve_twin('EntityAnalysisModelRequestXpath', 6, byId, '');
                            PERFORM pg_temp.approve_twin('EntityAnalysisModelInlineScript', 7, byId, '');
                            PERFORM pg_temp.approve_twin('EntityAnalysisModelInlineFunction', 8, byId, '');
                            PERFORM pg_temp.approve_twin('EntityAnalysisModelGatewayRule', 9, byId, '');
                            PERFORM pg_temp.approve_twin('EntityAnalysisModelSanction', 10, byId, '');
                            PERFORM pg_temp.approve_twin('EntityAnalysisModelAbstractionRule', 11, byId, '');
                            PERFORM pg_temp.approve_twin('EntityAnalysisModelAbstractionCalculation', 12, byId, '');
                            PERFORM pg_temp.approve_twin('EntityAnalysisModelTtlCounter', 13, byId, '');
                            PERFORM pg_temp.approve_twin('EntityAnalysisModelHttpAdaptation', 14, byId, '');
                            PERFORM pg_temp.approve_twin('EntityAnalysisModelActivationRule', 16, byId, '');
                            PERFORM pg_temp.approve_twin('EntityAnalysisModelTag', 17, byId, '');
                        PERFORM pg_temp.approve_twin('EntityAnalysisModelResponseElevationRange', 19, byId, '');
                        PERFORM pg_temp.approve_twin('EntityAnalysisModelGraphRecall', 20, byId, '');
                        PERFORM pg_temp.approve_twin('EntityAnalysisModelSvirfd', 21, byId, '');
                            PERFORM pg_temp.approve_twin('EntityAnalysisModelList', 2, byGuid, '');
                            PERFORM pg_temp.approve_twin('EntityAnalysisModelDictionary', 4, byGuid, '');
                            PERFORM pg_temp.approve_twin('EntityAnalysisModelListValue', 3,
                                'JOIN "EntityAnalysisModelList" p ON p."Id" = r."EntityAnalysisModelListId" JOIN "EntityAnalysisModel" m ON m."Guid" = p."EntityAnalysisModelGuid"', '');
                            PERFORM pg_temp.approve_twin('EntityAnalysisModelDictionaryKvp', 5,
                                'JOIN "EntityAnalysisModelDictionary" p ON p."Id" = r."EntityAnalysisModelDictionaryId" JOIN "EntityAnalysisModel" m ON m."Guid" = p."EntityAnalysisModelGuid"', '');
                        END
                        $approve$;
                        """);
            Execute.Sql(SeedAnchors.Done(nameof(SeedDemonstrationXmlModel)));
        }

        public override void Down()
        {
        }
    }
}
