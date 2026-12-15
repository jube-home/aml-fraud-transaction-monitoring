DO
$seed$
DECLARE
v_model integer;
    v_workflow_id
integer;
    v_workflow
uuid;
    v_status
uuid;
    v_item
uuid;
    v_now
timestamp := now() at time zone 'utc';
BEGIN
    IF
pg_temp.seed_skip('jube-seed:Seed:SeedDemonstrationCaseWorkflowSql') THEN
        RETURN;
END IF;

    v_model
:= pg_temp.seed_model_id();
    v_workflow_id
:= pg_temp.seed_workflow_id();
    v_workflow
:= pg_temp.seed_workflow_guid();

    IF
v_workflow IS NULL THEN
        PERFORM pg_temp.seed_not_applied('jube-seed:Seed:SeedDemonstrationCaseWorkflowSql', 'The example workflow could not be resolved.');
        RETURN;
END IF;

    IF
pg_temp.seed_is_as_seeded('CaseWorkflow', v_workflow) THEN
UPDATE "CaseWorkflow"
SET "ValueField" = 'AmountEUR'
WHERE "Id" = v_workflow_id
  AND coalesce("ValueField", '') = '';
END IF;

    v_status
:= pg_temp.seed_model_key('CaseWorkflowStatus', 'Not Fraudulent');

INSERT INTO "CaseWorkflowStatus" ("CaseWorkflowId", "Priority", "Name", "Active", "Locked", "CreatedDate",
                                  "CreatedUser", "Deleted", "ForeColor",
                                  "BackColor", "Version", "Guid", "OutcomeId", "EnableHttpEndpoint",
                                  "EnableNotification", "NotificationTypeId", "NotificationDestination",
                                  "NotificationSubject", "NotificationBody", "Sql", "Description")
SELECT v_workflow_id,
       5,
       'Not Fraudulent',
       1,
       0,
       v_now,
       'Administrator',
       0,
       '#260080',
       '#d1fae5',
       1,
       v_status,
       2,
       0,
       0,
       1,
       'fraud.team@example.com',
       'Case closed as not fraudulent',
       'Account [@rows[0].account@] has [@rows[0].earlier_cases@] cases on record. This one was closed as not fraudulent.',
       E'select c."CaseKeyValue" as account,\n       (select count(*) from "Case" o where o."CaseKeyValue" = c."CaseKeyValue") as earlier_cases\nfrom "Case" c\nwhere c."Id" = @Id', 'The activity was reviewed and found not to be fraud. Closing a case in this status teaches the case ranking what a false alarm looks like.' WHERE NOT EXISTS (SELECT 1 FROM "CaseWorkflowStatus" s
                      WHERE (s."CaseWorkflowId" = v_workflow_id AND lower(s."Name") = lower('Not Fraudulent') AND coalesce(s."Deleted", 0) = 0)
                         OR s."Guid" = v_status);

IF
FOUND THEN
        INSERT INTO "CaseWorkflowStatusRole" ("Guid", "CaseWorkflowStatusGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
SELECT pg_temp.seed_guid('CaseWorkflowStatusRole', v_status::text || '/' || a."RoleRegistryGuid"::text),
       v_status,
       a."RoleRegistryGuid",
       v_now,
       'Administrator',
       0,
       1
FROM "CaseWorkflowStatusRole" a
WHERE a."CaseWorkflowStatusGuid" = pg_temp.seed_status_guid('Fraudulent')
  AND coalesce(a."Deleted", 0) = 0;
END IF;

INSERT INTO "CaseWorkflowDisplay" ("CaseWorkflowId", "Name", "Active", "Locked", "CreatedDate", "CreatedUser",
                                   "Deleted", "Version", "Guid", "Sql",
                                   "Html", "Description")
SELECT v_workflow_id,
       'Account history',
       1,
       0,
       v_now,
       'Administrator',
       0,
       1,
       pg_temp.seed_model_key('CaseWorkflowDisplay', 'Account history'),
       E'select c."Id" as case_id,\n       c."CreatedDate" as opened,\n       s."Name" as status,\n       (c."Json" -> ''payload'' ->> ''AmountEUR'')::numeric as amount_eur\nfrom "Case" c\njoin "CaseWorkflowStatus" s on s."Guid" = c."CaseWorkflowStatusGuid"\nwhere c."CaseKeyValue" = @CaseKeyValue\norder by c."CreatedDate" desc\nlimit 20', E'<p class="text-lg font-semibold">Cases on this account: [@rowCount@]</p>\n<p v-if="rows[0]">Newest is case [@rows[0].case_id@], [@rows[0].status@], opened [@rows[0].opened | date@].</p>\n<p v-else>No cases were returned.</p>\n<table class="table table-sm">\n  <thead>\n    <tr><th>Case</th><th>Opened</th><th>Status</th><th>Amount</th></tr>\n  </thead>\n  <tbody>\n    <tr v-for="row in rows">\n      <td>[@row.case_id@]</td>\n      <td>[@row.opened | dateTime@]</td>\n      <td>[@row.status@]</td>\n      <td>[@row.amount_eur | currency(''EUR'')@]</td>\n    </tr>\n  </tbody>\n</table>', 'Draws its table from the rows of its SQL: every case held for the account of the case being looked at.' WHERE NOT EXISTS (SELECT 1 FROM "CaseWorkflowDisplay" d
                      WHERE (d."CaseWorkflowId" = v_workflow_id AND lower(d."Name") = lower('Account history') AND coalesce(d."Deleted", 0) = 0)
                         OR d."Guid" = pg_temp.seed_model_key('CaseWorkflowDisplay', 'Account history'));

IF
FOUND THEN
        INSERT INTO "CaseWorkflowDisplayRole" ("Guid", "CaseWorkflowDisplayGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
SELECT DISTINCT pg_temp.seed_guid('CaseWorkflowDisplayRole', 'Account history/' || a."RoleRegistryGuid"::text),
                pg_temp.seed_model_key('CaseWorkflowDisplay', 'Account history'),
                a."RoleRegistryGuid",
                v_now,
                'Administrator',
                0,
                1
FROM "CaseWorkflowStatusRole" a
WHERE a."CaseWorkflowStatusGuid" = pg_temp.seed_status_guid('First Line Review')
  AND coalesce(a."Deleted", 0) = 0;
END IF;

INSERT INTO "CaseWorkflowForm" ("CaseWorkflowId", "Name", "Active", "Locked", "CreatedDate", "CreatedUser", "Deleted",
                                "Version", "Guid",
                                "EnableHttpEndpoint", "EnableNotification", "Sql", "Html", "Description")
SELECT v_workflow_id,
       'Customer contact',
       1,
       0,
       v_now,
       'Administrator',
       0,
       1,
       pg_temp.seed_model_key('CaseWorkflowForm', 'Customer contact'),
       0,
       0,
       E'select c."CaseKeyValue" as account,\n       (c."Json" -> ''payload'' ->> ''AmountEUR'')::numeric as amount_eur\nfrom "Case" c\nwhere c."Id" = @Id', E'<form>\n  <p v-if="rows[0]">Account [@rows[0].account@], payment of [@rows[0].amount_eur | currency(''EUR'')@].</p>\n  <label for="ContactMethod">Contact method</label>\n  <select name="ContactMethod">\n    <option value="Phone">Phone</option>\n    <option value="Email">Email</option>\n  </select>\n  <label for="ContactedOn">Date of contact</label>\n  <input type="date" name="ContactedOn">\n  <label for="AmountConfirmed">Amount the customer confirms (EUR)</label>\n  <input type="number" name="AmountConfirmed">\n  <label for="ContactNote">What the customer said</label>\n  <textarea name="ContactNote"></textarea>\n</form>', 'Records a call or message to the customer. Its validators show a required value, a length, a range and a check against the case in SQL.' WHERE NOT EXISTS (SELECT 1 FROM "CaseWorkflowForm" f
                      WHERE (f."CaseWorkflowId" = v_workflow_id AND lower(f."Name") = lower('Customer contact') AND coalesce(f."Deleted", 0) = 0)
                         OR f."Guid" = pg_temp.seed_model_key('CaseWorkflowForm', 'Customer contact'));

IF
FOUND THEN
        INSERT INTO "CaseWorkflowFormRole" ("Guid", "CaseWorkflowFormGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
SELECT DISTINCT pg_temp.seed_guid('CaseWorkflowFormRole', 'Customer contact/' || a."RoleRegistryGuid"::text),
                pg_temp.seed_model_key('CaseWorkflowForm', 'Customer contact'),
                a."RoleRegistryGuid",
                v_now,
                'Administrator',
                0,
                1
FROM "CaseWorkflowStatusRole" a
WHERE a."CaseWorkflowStatusGuid" = pg_temp.seed_status_guid('First Line Review')
  AND coalesce(a."Deleted", 0) = 0;

INSERT INTO "CaseWorkflowFormValidator" ("Guid", "CaseWorkflowFormGuid", "Name", "FieldName", "KindId", "Argument1",
                                         "Argument2", "Sql",
                                         "Message", "Active", "CreatedDate", "CreatedUser", "Deleted", "Version",
                                         "Description")
SELECT pg_temp.seed_model_key('CaseWorkflowFormValidator', 'Customer contact/' || x.name),
       pg_temp.seed_model_key('CaseWorkflowForm', 'Customer contact'),
       x.name,
       x.field,
       x.kind,
       x.argument1,
       x.argument2,
       x.sql,
       x.message,
       1,
       v_now + x.position * interval '1 second', 'Administrator', 0, 1, x.description
FROM (VALUES
    (1, 'Date of contact is given', 'ContactedOn', 1, NULL, NULL, NULL, 'Please give the date of the contact.', 'Refuses the form when no date is given.'), (2, 'Note says something', 'ContactNote', 4, '10', '500', NULL, 'Please write between 10 and 500 characters.', 'Keeps the note long enough to be useful.'), (3, 'Amount is not negative', 'AmountConfirmed', 3, '0', NULL, NULL, 'The amount cannot be negative.', 'A range with a minimum and no maximum.'), (4, 'Amount does not exceed the payment', 'AmountConfirmed', 9, NULL, NULL, E 'select cast(@value as numeric) <= coalesce((select (c."Json" -> ''payload'' ->> ''AmountEUR'')::numeric from "Case" c where c."Id" = @CaseId), 0)', 'The customer cannot confirm more than the payment on the case.', 'An SQL check of the value entered against the case it is entered on.')
    ) AS x(position, name, field, kind, argument1, argument2, sql, message, description);
END IF;

INSERT INTO "CaseWorkflowAction" ("CaseWorkflowId", "Name", "Active", "Locked", "CreatedDate", "CreatedUser", "Deleted",
                                  "Version", "Guid",
                                  "EnableHttpEndpoint", "EnableNotification", "NotificationTypeId",
                                  "NotificationDestination", "NotificationSubject", "NotificationBody", "Sql",
                                  "Description")
SELECT v_workflow_id,
       'Escalate with account summary',
       1,
       0,
       v_now,
       'Administrator',
       0,
       1,
       pg_temp.seed_model_key('CaseWorkflowAction', 'Escalate with account summary'),
       0,
       0,
       1,
       'fraud.team@example.com',
       'Escalation: account summary',
       'Account [@rows[0].account@] has [@rows[0].open_cases@] open cases. The notification is switched off until a destination is chosen.',
       E'select c."CaseKeyValue" as account,\n       (select count(*) from "Case" o where o."CaseKeyValue" = c."CaseKeyValue" and o."ClosedStatusId" in (0, 1)) as open_cases\nfrom "Case" c\nwhere c."Id" = @Id', 'An action whose message is written from the rows of its SQL. Its notification is switched off.' WHERE NOT EXISTS (SELECT 1 FROM "CaseWorkflowAction" a
                      WHERE (a."CaseWorkflowId" = v_workflow_id AND lower(a."Name") = lower('Escalate with account summary') AND coalesce(a."Deleted", 0) = 0)
                         OR a."Guid" = pg_temp.seed_model_key('CaseWorkflowAction', 'Escalate with account summary'));

IF
FOUND THEN
        INSERT INTO "CaseWorkflowActionRole" ("Guid", "CaseWorkflowActionGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
SELECT DISTINCT pg_temp.seed_guid('CaseWorkflowActionRole',
                                  'Escalate with account summary/' || a."RoleRegistryGuid"::text),
                pg_temp.seed_model_key('CaseWorkflowAction', 'Escalate with account summary'),
                a."RoleRegistryGuid",
                v_now,
                'Administrator',
                0,
                1
FROM "CaseWorkflowStatusRole" a
WHERE a."CaseWorkflowStatusGuid" = pg_temp.seed_status_guid('First Line Review')
  AND coalesce(a."Deleted", 0) = 0;
END IF;

INSERT INTO "CaseWorkflowMacro" ("CaseWorkflowId", "Name", "Active", "Locked", "CreatedDate", "CreatedUser", "Deleted",
                                 "Version", "Guid",
                                 "EnableHttpEndpoint", "EnableNotification", "NotificationTypeId",
                                 "NotificationDestination", "NotificationSubject",
                                 "NotificationBody", "Sql", "Description", "SuccessMessage", "FailureMessage")
SELECT v_workflow_id,
       'Tell the relationship manager',
       1,
       0,
       v_now,
       'Administrator',
       0,
       1,
       pg_temp.seed_model_key('CaseWorkflowMacro', 'Tell the relationship manager'),
       0,
       0,
       1,
       'relationship.manager@example.com',
       'A case on one of your accounts',
       'Account [@rows[0].account@] had a payment of [@rows[0].amount_eur | currency(''EUR'')@] raised for review.',
       E'select c."CaseKeyValue" as account,\n       (c."Json" -> ''payload'' ->> ''AmountEUR'')::numeric as amount_eur\nfrom "Case" c\nwhere c."Id" = @Id', 'A macro whose message is written from the rows of its SQL. Its notification is switched off.',
       'The relationship manager has been told about this case.',
       'The relationship manager could not be told. Call the branch instead.' WHERE NOT EXISTS (SELECT 1 FROM "CaseWorkflowMacro" a
                      WHERE (a."CaseWorkflowId" = v_workflow_id AND lower(a."Name") = lower('Tell the relationship manager') AND coalesce(a."Deleted", 0) = 0)
                         OR a."Guid" = pg_temp.seed_model_key('CaseWorkflowMacro', 'Tell the relationship manager'));

IF
FOUND THEN
        INSERT INTO "CaseWorkflowMacroRole" ("Guid", "CaseWorkflowMacroGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted", "Version")
SELECT DISTINCT pg_temp.seed_guid('CaseWorkflowMacroRole',
                                  'Tell the relationship manager/' || a."RoleRegistryGuid"::text),
                pg_temp.seed_model_key('CaseWorkflowMacro', 'Tell the relationship manager'),
                a."RoleRegistryGuid",
                v_now,
                'Administrator',
                0,
                1
FROM "CaseWorkflowStatusRole" a
WHERE a."CaseWorkflowStatusGuid" = pg_temp.seed_status_guid('First Line Review')
  AND coalesce(a."Deleted", 0) = 0;
END IF;
END
$seed$;

SELECT pg_temp.seed_done('jube-seed:Seed:SeedDemonstrationCaseWorkflowSql');
