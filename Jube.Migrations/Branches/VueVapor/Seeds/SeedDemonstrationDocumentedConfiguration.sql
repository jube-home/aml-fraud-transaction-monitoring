SELECT pg_temp.seed_not_applied('jube-seed:Seed:SeedDemonstrationDocumentedConfiguration', 'The example case workflow or the ExampleVisualisation dashboard could not be resolved.')
WHERE NOT pg_temp.seed_skip_work('jube-seed:Seed:SeedDemonstrationDocumentedConfiguration')
  AND (pg_temp.seed_workflow_id() IS NULL
       OR NOT EXISTS (SELECT 1 FROM "VisualisationRegistry" v WHERE v."TenantRegistryId" = pg_temp.seed_tenant() AND v."Name" = 'ExampleVisualisation' AND coalesce(v."Deleted", 0) = 0));

WITH go AS (
    SELECT pg_temp.seed_workflow_id() AS workflow_id, pg_temp.seed_model_key('CaseWorkflowForm', 'SAR') AS guid, now() at time zone 'utc' AS now
    WHERE NOT pg_temp.seed_skip_work('jube-seed:Seed:SeedDemonstrationDocumentedConfiguration')
      AND pg_temp.seed_workflow_id() IS NOT NULL
      AND NOT EXISTS (SELECT 1 FROM "CaseWorkflowForm" f
                      WHERE (f."CaseWorkflowId" = pg_temp.seed_workflow_id() AND lower(f."Name") = lower('SAR') AND coalesce(f."Deleted", 0) = 0)
                         OR f."Guid" = pg_temp.seed_model_key('CaseWorkflowForm', 'SAR'))
),
form AS (
    INSERT INTO "CaseWorkflowForm" ("CaseWorkflowId", "Name", "Active", "Locked", "CreatedDate", "CreatedUser", "Deleted", "Version", "Guid",
        "EnableHttpEndpoint", "EnableNotification", "Html", "Description")
    SELECT go.workflow_id, 'SAR', 1, 0, go.now, 'Administrator', 0, 1, go.guid, 0, 0,
        E'<form>\n  <label for="name">Name:</label><br>\n  <input type="text" name="name"><br>\n  <label for="DOB">DOB:</label><br>\n  <input type="date" name="DOB"><br>\n  <label for="first">First Transaction:</label><br>\n  <input type="datetime-local" name="first"><br>\n  <label for="last">Last Transaction:</label><br>\n  <input type="datetime-local" name="last"><br>\n  <label for="address">Address:</label><br>\n  <textarea name="address" rows="10"></textarea><br>\n  <label for="comments">Comments:</label><br>\n  <textarea name="comments" rows="10"></textarea>\n</form>',
        'Used to report a suspicion to the regulator'
    FROM go
    RETURNING "Guid", "CreatedDate"
)
INSERT INTO "CaseWorkflowFormRole" ("Guid", "CaseWorkflowFormGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
SELECT DISTINCT pg_temp.seed_guid('CaseWorkflowFormRole', 'SAR/' || a."RoleRegistryGuid"::text), f."Guid", a."RoleRegistryGuid", f."CreatedDate", 'Administrator', 0, 1
FROM form f
JOIN "CaseWorkflowStatusRole" a ON a."CaseWorkflowStatusGuid" = pg_temp.seed_status_guid('First Line Review') AND coalesce(a."Deleted", 0) = 0;

WITH go AS (
    SELECT v."Id" AS registry_id, now() at time zone 'utc' AS now
    FROM "VisualisationRegistry" v
    WHERE NOT pg_temp.seed_skip_work('jube-seed:Seed:SeedDemonstrationDocumentedConfiguration')
      AND v."Id" = (SELECT e."Id" FROM "VisualisationRegistry" e
                    WHERE e."TenantRegistryId" = pg_temp.seed_tenant() AND e."Name" = 'ExampleVisualisation' AND coalesce(e."Deleted", 0) = 0
                    ORDER BY e."Id" LIMIT 1)
),
tiles AS (
    INSERT INTO "VisualisationRegistryDatasource" ("VisualisationRegistryId", "Name", "Description", "Active", "Locked", "CreatedDate",
        "CreatedUser", "Deleted", "Version", "Command", "Priority", "IncludeGrid", "ColumnSpan", "RowSpan", "ColumnStart", "RowStart",
        "DisplayKindId", "TemplateText", "Guid")
    SELECT go.registry_id, t.name, t.description, 1, 0, go.now, 'Administrator', 0, 1, t.command, t.priority, 0, 3, 2, NULL, NULL,
        t.display_kind, t.template, pg_temp.seed_guid('VisualisationRegistryDatasource', 'ExampleVisualisation/' || t.name)
    FROM go
    CROSS JOIN (VALUES
        ('ExampleMap', 'A map of points: a bubble at each latitude and longitude, sized by the value and named by the city.',
         E'select "Latitude", "Longitude", "Sum" as "Value", "City"\nfrom "ExampleGeoCoded"', 3, 28, NULL),
        ('ExampleList', 'A template: each rule name beside its frequency, the larger frequencies in the error colour.',
         E'select "ActivationRuleName", "Frequency"\nfrom "ExampleCaseVolumeEntry"\norder by "Frequency" desc', 4, 29,
         E'<ul class="list">\n  <li v-for="row in rows">\n    <span class="font-semibold">[@row.ActivationRuleName@]</span>\n    <span class="[@row.Frequency > 100 ? ''text-error'' : ''text-secondary''@]">\n      [@row.Frequency | number@]\n    </span>\n  </li>\n</ul>\n<p v-if="truncated">Showing the first [@rowCount@] rows.</p>')
    ) AS t(name, description, command, priority, display_kind, template)
    WHERE NOT EXISTS (SELECT 1 FROM "VisualisationRegistryDatasource" d
                      WHERE d."Guid" = pg_temp.seed_guid('VisualisationRegistryDatasource', 'ExampleVisualisation/' || t.name)
                         OR (d."VisualisationRegistryId" = go.registry_id AND lower(d."Name") = lower(t.name) AND coalesce(d."Deleted", 0) = 0))
    RETURNING "Id", "Name"
)
INSERT INTO "VisualisationRegistryDatasourceSeries" ("VisualisationRegistryDatasourceId", "Name", "DataTypeId", "Ordinal", "RoleId", "RoleOrder", "Deleted")
SELECT t."Id", s.name, s.data_type, s.ordinal, NULL, NULL, 0
FROM tiles t
JOIN (VALUES
    ('ExampleMap', 'Latitude', 3, 1), ('ExampleMap', 'Longitude', 3, 2), ('ExampleMap', 'Value', 3, 3), ('ExampleMap', 'City', 1, 4),
    ('ExampleList', 'ActivationRuleName', 1, 1), ('ExampleList', 'Frequency', 2, 2)
) AS s(tile, name, data_type, ordinal) ON s.tile = t."Name";

SELECT pg_temp.seed_done('jube-seed:Seed:SeedDemonstrationDocumentedConfiguration');
