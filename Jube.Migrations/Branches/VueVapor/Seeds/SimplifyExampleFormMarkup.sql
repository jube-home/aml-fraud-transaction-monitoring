UPDATE "CaseWorkflowForm" f
SET "Html" = '<form><label for="ExampleTextboxElement">Example textbox element</label><input name="ExampleTextboxElement"></form>'
WHERE f."Name" = 'ExampleForm'
  AND f."CaseWorkflowId" = pg_temp.seed_workflow_id()
  AND f."Html" LIKE '%ExampleTextboxElement%'
  AND f."Html" LIKE '%<input id=%'
  AND pg_temp.seed_is_as_seeded('CaseWorkflowForm', f."Guid");

SELECT pg_temp.seed_refresh('CaseWorkflowForm', ARRAY['Html']);
