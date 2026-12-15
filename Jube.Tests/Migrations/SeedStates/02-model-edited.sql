-- State: model edited. A child renamed, a field changed on the model, a workflow setting changed, a status edited,
-- each with the stamps the repositories write (children: CreatedUser; model and workflow: UpdatedUser; Version raised).
UPDATE "EntityAnalysisModelRequestXpath"
SET "Name"        = 'EmailAddress',
    "XPath"       = '$.EmailAddress',
    "Version"     = coalesce("Version", 1) + 1,
    "CreatedUser" = 'Customer',
    "CreatedDate" = now() at time zone 'utc'
WHERE "EntityAnalysisModelId" =
      (SELECT "Id" FROM "EntityAnalysisModel" WHERE "Guid" = '90c425fd-101a-420b-91d1-cb7a24a969cc')
  AND "Name" = 'Email';

UPDATE "EntityAnalysisModel"
SET "MaxResponseElevation" = 7,
    "Version"              = coalesce("Version", 1) + 1,
    "UpdatedUser"          = 'Customer',
    "UpdatedDate"          = now() at time zone 'utc'
WHERE "Guid" = '90c425fd-101a-420b-91d1-cb7a24a969cc';

UPDATE "CaseWorkflow"
SET "EnableVisualisation" = 0,
    "Version"             = coalesce("Version", 1) + 1,
    "UpdatedUser"         = 'Customer',
    "UpdatedDate"         = now() at time zone 'utc'
WHERE "Name" = 'Detailed Account Financial Transactions Cases';

UPDATE "CaseWorkflowStatus"
SET "Priority"    = 9,
    "Version"     = coalesce("Version", 1) + 1,
    "CreatedUser" = 'Customer',
    "CreatedDate" = now() at time zone 'utc'
WHERE "Name" = 'Fraudulent'
  AND
    "CaseWorkflowId" = (SELECT "Id" FROM "CaseWorkflow" WHERE "Name" = 'Detailed Account Financial Transactions Cases');
