-- State: model renamed. The model and the workflow carry the customer's names.
UPDATE "EntityAnalysisModel"
SET "Name"        = 'Card Payments',
    "Version"     = coalesce("Version", 1) + 1,
    "UpdatedUser" = 'Customer',
    "UpdatedDate" = now() at time zone 'utc'
WHERE "Guid" = '90c425fd-101a-420b-91d1-cb7a24a969cc';

UPDATE "CaseWorkflow"
SET "Name"        = 'Card Payment Cases',
    "Version"     = coalesce("Version", 1) + 1,
    "UpdatedUser" = 'Customer',
    "UpdatedDate" = now() at time zone 'utc'
WHERE "Name" = 'Detailed Account Financial Transactions Cases';
