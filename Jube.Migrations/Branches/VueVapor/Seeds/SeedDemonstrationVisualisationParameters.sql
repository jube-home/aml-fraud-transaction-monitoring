WITH go AS (SELECT pg_temp.seed_tenant()                                                  AS tenant,
                   pg_temp.seed_role_guid()                                               AS role,
                   pg_temp.seed_guid('VisualisationRegistry', 'Parameters Demonstration') AS guid,
                   now() at time zone 'utc'                                               AS now
WHERE NOT pg_temp.seed_skip_work('jube-seed:Seed:SeedDemonstrationVisualisationParameters')
  AND pg_temp.seed_role_guid() IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM "VisualisationRegistry" v
    WHERE v."Guid" = pg_temp.seed_guid('VisualisationRegistry'
    , 'Parameters Demonstration'))
  AND NOT EXISTS (SELECT 1 FROM "VisualisationRegistry" v
    WHERE v."TenantRegistryId" = pg_temp.seed_tenant()
  AND lower (v."Name") = lower ('Parameters Demonstration')
  AND coalesce (v."Deleted"
    , 0) = 0)
    )
    , registry AS (
INSERT
INTO "VisualisationRegistry" ("Name", "Description", "CreatedUser", "Active", "Locked", "CreatedDate",
                              "TenantRegistryId",
                              "Columns", "ColumnWidth", "RowHeight", "Version", "Guid", "ContextKindId", "Deleted")
SELECT 'Parameters Demonstration', 'Shows the Parameters strip while arranging: one Parameter used by the tile, one not used, and a name the tile uses that no Parameter declares yet.', 'Administrator', 1, 0, go.now, go.tenant, 6, 300, 300, 1, go.guid, 1, 0
FROM go
    RETURNING "Id", "Guid", "CreatedDate"
    ), grant_role AS (
INSERT
INTO "VisualisationRegistryRole" ("Guid", "VisualisationRegistryGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser",
                                  "Deleted", "Version")
SELECT pg_temp.seed_guid('VisualisationRegistryRole', 'Parameters Demonstration/Administrator'), r."Guid", go.role, r."CreatedDate", 'Administrator', 0, 1
FROM registry r CROSS JOIN go
    ), parameters AS (
INSERT
INTO "VisualisationRegistryParameter" ("VisualisationRegistryId", "Name", "Description", "Active", "Locked",
                                       "CreatedDate",
                                       "CreatedUser", "Deleted", "Version", "DataTypeId", "DefaultValue", "Required",
                                       "Guid")
SELECT r."Id", p.name, p.description, 1, 0, r."CreatedDate", 'Administrator', 0, 1, p.data_type, p.default_value, 0, pg_temp.seed_guid('VisualisationRegistryParameter', 'Parameters Demonstration/' || p.name)
FROM registry r
    CROSS JOIN (VALUES
    ('Frequency_Greater_Than', 'Only rules that fired more often than this are listed. Used by the tile.', 2:: smallint, '0'), ('Rule_Name_Contains', 'Declared but not yet used by any tile, so the strip marks it as not used.', 1:: smallint, '')
    ) AS p(name, description, data_type, default_value)
    ), tile AS (
INSERT
INTO "VisualisationRegistryDatasource" ("VisualisationRegistryId", "Name", "Description", "Active", "Locked",
                                        "CreatedDate",
                                        "CreatedUser", "Deleted", "Version", "Command", "Priority", "IncludeGrid",
                                        "ColumnSpan", "RowSpan", "ColumnStart", "RowStart",
                                        "DisplayKindId", "TemplateText", "Guid")
SELECT r."Id", 'Rules above a frequency', 'Uses @Frequency_Greater_Than, which is declared, and @Percentage_Contribution_Greater_Than, which no Parameter declares yet, so the strip offers to declare it.', 1, 0, r."CreatedDate", 'Administrator', 0, 1, 'select "ActivationRuleName", "Frequency", "PercentageContribution"
from "ExampleCaseVolumeEntry"
where "Frequency" > @Frequency_Greater_Than
and "PercentageContribution" > @Percentage_Contribution_Greater_Than
order by "Frequency" desc', 1, 1, 3, 2, 1, 1, NULL, NULL, pg_temp.seed_guid('VisualisationRegistryDatasource', 'Parameters Demonstration/Rules above a frequency')
FROM registry r
    RETURNING "Id"
    )
INSERT
INTO "VisualisationRegistryDatasourceSeries" ("VisualisationRegistryDatasourceId", "Name", "DataTypeId", "Ordinal",
                                              "RoleId", "RoleOrder", "Deleted")
SELECT t."Id", s.name, s.data_type, s.ordinal, NULL, NULL, 0
FROM tile t
         CROSS JOIN (VALUES ('ActivationRuleName', 1, 1),
                            ('Frequency', 2, 2),
                            ('PercentageContribution', 3, 3)) AS s(name, data_type, ordinal);

SELECT pg_temp.seed_done('jube-seed:Seed:SeedDemonstrationVisualisationParameters');
