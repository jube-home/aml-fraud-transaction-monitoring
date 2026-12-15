DO
$seed$
DECLARE
v_workflow uuid;
    v_case
integer;
    v_note
integer;
    v_item
record;
    v_bytes
bytea;
    v_now
timestamp := now() at time zone 'utc';
BEGIN
    IF
pg_temp.seed_skip_work('jube-seed:Seed:SeedDemonstrationCaseEvidence') THEN
        RETURN;
END IF;

    v_workflow
:= pg_temp.seed_workflow_guid();

SELECT c."Id"
INTO v_case
FROM "Case" c
WHERE c."CaseWorkflowGuid" = v_workflow
  AND c."CaseKey" = 'AccountId'
  AND c."CaseKeyValue" = 'ACC-441'
  AND c."ClosedStatusId" IN (0, 1)
ORDER BY c."Id" LIMIT 1;

IF
v_case IS NULL THEN
        PERFORM pg_temp.seed_not_applied('jube-seed:Seed:SeedDemonstrationCaseEvidence', 'No open demonstration case for account ACC-441 was found.');
        RETURN;
END IF;

FOR v_item IN
SELECT *
FROM (VALUES (1, 'Chart of the daily cash deposits taken from the branch report.', 'cash-deposits-by-day.png',
              'image/png', '.png',
              'iVBORw0KGgoAAAANSUhEUgAAADAAAAAYCAIAAAAzn+mLAAAAPUlEQVR42mP4+PXnoEIMow4acg5STX6NC406aNRBow6im4Po6ehRB406aNRBtHb0qINGHTTqIFqrGXQOAgC2W7kHzbsuiQAAAABJRU5ErkJggg=='),
             (2, 'Written record of the call attempt to the customer.', 'call-note.txt', 'text/plain', '.txt',
              'Q2FsbCBub3RlCkN1c3RvbWVyOiBkZW1vbnN0cmF0aW9uIGFjY291bnQgQUNDLTQ0MQpPdXRjb21lOiBubyBhbnN3ZXIsIHZvaWNlbWFpbCBsZWZ0LgpOZXh0IHN0ZXA6IGNhbGwgYWdhaW4gd2l0aGluIG9uZSB3b3JraW5nIGRheS4K'),
             (3, 'One page statement summarising the deposits and the transfer that followed them.',
              'account-statement.pdf', 'application/pdf', '.pdf',
              'JVBERi0xLjQKMSAwIG9iago8PCAvVHlwZSAvQ2F0YWxvZyAvUGFnZXMgMiAwIFIgPj4KZW5kb2JqCjIgMCBvYmoKPDwgL1R5cGUgL1BhZ2VzIC9LaWRzIFszIDAgUl0gL0NvdW50IDEgPj4KZW5kb2JqCjMgMCBvYmoKPDwgL1R5cGUgL1BhZ2UgL1BhcmVudCAyIDAgUiAvTWVkaWFCb3ggWzAgMCA1OTUgODQyXSAvUmVzb3VyY2VzIDw8IC9Gb250IDw8IC9GMSA1IDAgUiA+PiA+PiAvQ29udGVudHMgNCAwIFIgPj4KZW5kb2JqCjQgMCBvYmoKPDwgL0xlbmd0aCAxOTMgPj4Kc3RyZWFtCkJUIC9GMSAxNCBUZiA0MCA3ODAgVGQgKERlbW9uc3RyYXRpb24gc3RhdGVtZW50IGZvciBhY2NvdW50IEFDQy00NDEpIFRqIDAgLTI0IFRkICgxMSBjYXNoIGRlcG9zaXRzLCBlYWNoIHVuZGVyIEVVUiA1LDAwMCwgaW4gbmluZSBkYXlzLikgVGogMCAtMjQgVGQgKE9uZSB0cmFuc2ZlciBvZiBFVVIgOSw1MDAgdG8gQUNDLTAyLikgVGogRVQKZW5kc3RyZWFtCmVuZG9iago1IDAgb2JqCjw8IC9UeXBlIC9Gb250IC9TdWJ0eXBlIC9UeXBlMSAvQmFzZUZvbnQgL0hlbHZldGljYSA+PgplbmRvYmoKeHJlZgowIDYKMDAwMDAwMDAwMCA2NTUzNSBmIAowMDAwMDAwMDA5IDAwMDAwIG4gCjAwMDAwMDAwNTggMDAwMDAgbiAKMDAwMDAwMDExNSAwMDAwMCBuIAowMDAwMDAwMjQxIDAwMDAwIG4gCjAwMDAwMDA0ODUgMDAwMDAgbiAKdHJhaWxlcgo8PCAvU2l6ZSA2IC9Sb290IDEgMCBSID4+CnN0YXJ0eHJlZgo1NTUKJSVFT0YK')) AS x(position, note, file_name, content_type, extension, content) LOOP
        IF EXISTS (SELECT 1 FROM "CaseFile" f WHERE f."CaseId" = v_case AND f."Name" = v_item.file_name) THEN
            CONTINUE;
END IF;

        v_bytes
:= decode(v_item.content, 'base64');

INSERT INTO "CaseNote" ("Note", "PriorityId", "CreatedDate", "CaseKey", "CreatedUser", "CaseKeyValue", "CaseId",
                        "SourceId", "KindId",
                        "IsFinding", "Version")
VALUES (v_item.note, 3, v_now + v_item.position * interval '1 second', 'AccountId', 'Administrator', 'ACC-441', v_case,
        1, 1, false, 1) RETURNING "Id"
INTO v_note;

INSERT INTO "CaseFile" ("CaseId", "CaseKey", "CaseKeyValue", "Name", "ContentType", "Extension", "Size", "Object",
                        "CreatedDate", "CreatedUser",
                        "Deleted", "CaseNoteId", "Hash")
VALUES (v_case, 'AccountId', 'ACC-441', v_item.file_name, v_item.content_type, v_item.extension, octet_length(v_bytes),
        v_bytes,
        v_now + v_item.position * interval '1 second', 'Administrator', 0, v_note, encode(sha256(v_bytes), 'hex'));
END LOOP;
END
$seed$;

SELECT pg_temp.seed_done('jube-seed:Seed:SeedDemonstrationCaseEvidence');
