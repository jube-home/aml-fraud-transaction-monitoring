-- State: model logically deleted. The delete flag is set on the model and on every child, as the application leaves them.
DO
$fixture$
DECLARE
v_model integer;
    v_guid
uuid := '90c425fd-101a-420b-91d1-cb7a24a969cc';
    v_workflow
integer;
    v_table
text;
    v_now
timestamp := now() at time zone 'utc';
BEGIN
SELECT "Id"
INTO v_model
FROM "EntityAnalysisModel"
WHERE "Guid" = v_guid;
SELECT "Id"
INTO v_workflow
FROM "CaseWorkflow"
WHERE "EntityAnalysisModelId" = v_model;

FOREACH
v_table IN ARRAY ARRAY['CaseWorkflowStatus', 'CaseWorkflowXPath', 'CaseWorkflowAction', 'CaseWorkflowDisplay',
        'CaseWorkflowFilter', 'CaseWorkflowForm', 'CaseWorkflowMacro'] LOOP
        EXECUTE format('UPDATE %I SET "Deleted" = 1, "DeletedUser" = ''Customer'', "DeletedDate" = $1 WHERE "CaseWorkflowId" = $2', v_table)
            USING v_now, v_workflow;
END LOOP;

    FOREACH
v_table IN ARRAY ARRAY['CaseWorkflow', 'EntityAnalysisModelRequestXpath', 'EntityAnalysisModelInlineScript',
        'EntityAnalysisModelInlineFunction', 'EntityAnalysisModelGatewayRule', 'EntityAnalysisModelSanction',
        'EntityAnalysisModelAbstractionRule', 'EntityAnalysisModelAbstractionCalculation', 'EntityAnalysisModelTtlCounter',
        'EntityAnalysisModelHttpAdaptation', 'EntityAnalysisModelTag', 'EntityAnalysisModelActivationRule'] LOOP
        EXECUTE format('UPDATE %I SET "Deleted" = 1, "DeletedUser" = ''Customer'', "DeletedDate" = $1 WHERE "EntityAnalysisModelId" = $2', v_table)
            USING v_now, v_model;
END LOOP;

UPDATE "EntityAnalysisModelListValue"
SET "Deleted"     = 1,
    "DeletedUser" = 'Customer',
    "DeletedDate" = v_now
WHERE "EntityAnalysisModelListId" IN
      (SELECT "Id" FROM "EntityAnalysisModelList" WHERE "EntityAnalysisModelGuid" = v_guid);
UPDATE "EntityAnalysisModelDictionaryKvp"
SET "Deleted"     = 1,
    "DeletedUser" = 'Customer',
    "DeletedDate" = v_now
WHERE "EntityAnalysisModelDictionaryId" IN
      (SELECT "Id" FROM "EntityAnalysisModelDictionary" WHERE "EntityAnalysisModelGuid" = v_guid);
UPDATE "EntityAnalysisModelList"
SET "Deleted"     = 1,
    "DeletedUser" = 'Customer',
    "DeletedDate" = v_now
WHERE "EntityAnalysisModelGuid" = v_guid;
UPDATE "EntityAnalysisModelDictionary"
SET "Deleted"     = 1,
    "DeletedUser" = 'Customer',
    "DeletedDate" = v_now
WHERE "EntityAnalysisModelGuid" = v_guid;
UPDATE "EntityAnalysisModel"
SET "Deleted"     = 1,
    "DeletedUser" = 'Customer',
    "DeletedDate" = v_now
WHERE "Id" = v_model;
END
$fixture$;
