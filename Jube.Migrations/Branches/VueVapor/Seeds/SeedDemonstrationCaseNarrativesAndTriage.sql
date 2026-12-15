DO
$seed$
DECLARE
v_tenant integer := pg_temp.seed_tenant();
    v_now
timestamp := date_trunc('second', now() at time zone 'utc');
BEGIN
    IF
pg_temp.seed_skip_work('jube-seed:Seed:SeedDemonstrationCaseNarrativesAndTriage') THEN
        RETURN;
END IF;

    IF
EXISTS (SELECT 1 FROM "CaseNote" e JOIN "Case" c ON c."Id" = e."CaseId" JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid" WHERE w."EntityAnalysisModelId" IN (SELECT m."Id" FROM "EntityAnalysisModel" m WHERE m."TenantRegistryId" = v_tenant) AND e."KindId" = 2 AND e."SourceId" = 3) THEN
        RETURN;
END IF;

    IF
pg_temp.seed_workflow_id() IS NULL THEN
        PERFORM pg_temp.seed_not_applied('jube-seed:Seed:SeedDemonstrationCaseNarrativesAndTriage', 'The example case workflow of the target model could not be resolved.');
        RETURN;
END IF;

INSERT INTO "CaseNote" ("Note", "CreatedDate", "CaseKey", "CreatedUser", "CaseKeyValue", "CaseId", "SourceId", "KindId",
                        "IsFinding", "Version", "SupersedesNoteId", "FactsHash", "PromptAdditionsHash", "FixedUser",
                        "FixedDate")
SELECT E'In late July 2026 an account under review was flagged after a card payment of about 3,912 euros was billed to Egypt. The case was opened for review on 21 July 2026 and has not been closed; no decision has been reached on it.\n\nThe record does not say who the account belongs to. No name, date of birth, address, telephone number, email or national identifier is held, and no counterparty, beneficiary or merchant is named on any of the transactions — those fields are empty on every one. The activity is therefore tied to an account and to places, not to a person.\n\nWhat is held begins on 25 August 2026 and runs to 3 November 2026: twelve outbound payments totalling 21,825.45 euros. They were made online, by card, by cash machine and person-to-person, and billed variously to the United Kingdom, Germany, Spain, the Netherlands, France and North Korea, with the card activity located in Central London, Berlin, Madrid, Amsterdam, Paris and Far East Asia. Several were made in the small hours — just after midnight, before five in the morning, just after six. The largest single movement, 9,587 euros, left on 3 November 2026. None of them carries a description or reference.\n\nThe review was raised because a series of payments had each been kept just under the amount that would normally prompt a check, repeated over a short period — amounts sitting below the line rather than clearing it. The account was also seen receiving money and passing it on quickly to several different recipients, the shape of an account being used to move funds for others. It was flagged for review again in the early hours of 3 November 2026.\n\nAgainst each of the twelve payments a screening comparison was run. Eleven returned no match. One, a cash withdrawal of 540.66 euros in Germany on 8 September 2026, returned a near match on a name — though which list, which name, and whether the resemblance is real or coincidental are not recorded.\n\nSixteen earlier cases of the same kind have been closed on this account. Four ended with fraud established or the matter reported to the authorities, and eleven closed without fraud being established — six of those at supervisor level and two with no conclusive outcome recorded.\n\nNo payment on this case was stopped, held or refused, and no file is attached.',
    v_now + (timestamp '2026-11-22T16:25:05.812' - timestamp '2026-11-23T08:02:12'),
       c."CaseKey",
       'Administrator',
       c."CaseKeyValue",
       c."Id",
       3,
       2,
       false,
       coalesce((SELECT max(n."Version") FROM "CaseNote" n WHERE n."CaseId" = c."Id" AND n."KindId" = 2), 0) + 1,
       (SELECT n."Id" FROM "CaseNote" n WHERE n."CaseId" = c."Id" AND n."KindId" = 2 ORDER BY n."Version" DESC LIMIT 1),
           '9829db624bdf83546fd5458f656b4d9b84d2141c0de0b680f3d811b52a633b84', NULL, NULL, NULL
FROM "Case" c
WHERE c."Id" = (SELECT c."Id" FROM (SELECT c."Id"
    , row_number() OVER (ORDER BY c."Id") AS ordinal FROM "Case" c JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid"
  AND w."EntityAnalysisModelId" = pg_temp.seed_model_id()
  AND coalesce (w."Deleted"
    , 0) = 0 WHERE w."Name" = pg_temp.seed_workflow_name()
  AND c."CaseKey" = 'AccountId'
  AND c."CaseKeyValue" = 'ACC-S0019') c WHERE c.ordinal = 13)
  AND NOT EXISTS (SELECT 1 FROM "CaseNote" n WHERE n."CaseId" = c."Id"
  AND n."KindId" = 2
  AND n."SourceId" = 3
  AND n."Note" = E 'In late July 2026 an account under review was flagged after a card payment of about 3,912 euros was billed to Egypt. The case was opened for review on 21 July 2026 and has not been closed; no decision has been reached on it.\n\nThe record does not say who the account belongs to. No name, date of birth, address, telephone number, email or national identifier is held, and no counterparty, beneficiary or merchant is named on any of the transactions — those fields are empty on every one. The activity is therefore tied to an account and to places, not to a person.\n\nWhat is held begins on 25 August 2026 and runs to 3 November 2026: twelve outbound payments totalling 21,825.45 euros. They were made online, by card, by cash machine and person-to-person, and billed variously to the United Kingdom, Germany, Spain, the Netherlands, France and North Korea, with the card activity located in Central London, Berlin, Madrid, Amsterdam, Paris and Far East Asia. Several were made in the small hours — just after midnight, before five in the morning, just after six. The largest single movement, 9,587 euros, left on 3 November 2026. None of them carries a description or reference.\n\nThe review was raised because a series of payments had each been kept just under the amount that would normally prompt a check, repeated over a short period — amounts sitting below the line rather than clearing it. The account was also seen receiving money and passing it on quickly to several different recipients, the shape of an account being used to move funds for others. It was flagged for review again in the early hours of 3 November 2026.\n\nAgainst each of the twelve payments a screening comparison was run. Eleven returned no match. One, a cash withdrawal of 540.66 euros in Germany on 8 September 2026, returned a near match on a name — though which list, which name, and whether the resemblance is real or coincidental are not recorded.\n\nSixteen earlier cases of the same kind have been closed on this account. Four ended with fraud established or the matter reported to the authorities, and eleven closed without fraud being established — six of those at supervisor level and two with no conclusive outcome recorded.\n\nNo payment on this case was stopped, held or refused, and no file is attached.');

INSERT INTO "CaseNote" ("Note", "CreatedDate", "CaseKey", "CreatedUser", "CaseKeyValue", "CaseId", "SourceId", "KindId",
                        "IsFinding", "Version", "SupersedesNoteId", "FactsHash", "PromptAdditionsHash", "FixedUser",
                        "FixedDate")
SELECT E'An account numbered ACC-S0047 is under review. No account holder, customer name or counterparty is named anywhere in the file, so no individual can be identified.\n\nOn 2 July 2026 at 16:56, about 1,139 euros was withdrawn from the account at a cash machine, billed to Great Britain. The payment completed. Two minutes later the institution opened a case on the account. A note that same evening recorded the payment, the channel, the billing country, and that activity on the account was running well above its usual level; it recorded that no decision had been reached. The case was locked to an analyst at 22:02 that night.\n\nThe account then went quiet until the autumn. On 12 November 2026, about 93 euros was taken at a cash machine, billed to Great Britain. On 17 November at 05:35, about 41 euros was charged to a card and billed to Iran; it was flagged as one of several payments in quick succession, as a crossing into a higher-risk country, and as bearing a loose name resemblance to a listed person. On 21 November at 03:13, about 215 euros was paid online and billed to Italy. All three payments were made while activity on the account was unusually heavy.\n\nThree channels are recorded — cash machine, card and online — and three billing countries: Great Britain, Iran and Italy. Coordinates place activity in Italy and the United Kingdom, and the 17 November payment was taken from a location that does not agree with where it was billed. Only coordinates are given, so no town, branch or address can be stated. No merchant, payee, receiving account or destination appears on any payment.\n\nThe institution opened the case the same day, wrote a note, assigned it, escalated it on 3 September 2026, ran sanctions screening in November 2026 — which produced two loose name matches, neither with a name or a result — and recorded a triage recommendation on 22 November 2026. The case is still open. No closure decision and no closure date exist. No category or type is recorded for it, so no comparable group can be quoted, and no similar decided cases were found; the account itself has fifteen earlier cases, every one closed and dismissed. There are no attached files.\n\nOne note on the file could not be read and is not described here.',
    v_now + (timestamp '2026-11-23T07:16:07.230892' - timestamp '2026-11-23T08:02:12'),
       c."CaseKey",
       'Administrator',
       c."CaseKeyValue",
       c."Id",
       3,
       2,
       false,
       coalesce((SELECT max(n."Version") FROM "CaseNote" n WHERE n."CaseId" = c."Id" AND n."KindId" = 2), 0) + 1,
       (SELECT n."Id" FROM "CaseNote" n WHERE n."CaseId" = c."Id" AND n."KindId" = 2 ORDER BY n."Version" DESC LIMIT 1),
           '2653f749b6ac1892542163cfaecdde009fc1c52ebc8744315bc9365aeee033a3', NULL, NULL, NULL
FROM "Case" c
WHERE c."Id" = (SELECT c."Id" FROM (SELECT c."Id"
    , row_number() OVER (ORDER BY c."Id") AS ordinal FROM "Case" c JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid"
  AND w."EntityAnalysisModelId" = pg_temp.seed_model_id()
  AND coalesce (w."Deleted"
    , 0) = 0 WHERE w."Name" = pg_temp.seed_workflow_name()
  AND c."CaseKey" = 'AccountId'
  AND c."CaseKeyValue" = 'ACC-S0047') c WHERE c.ordinal = 16)
  AND NOT EXISTS (SELECT 1 FROM "CaseNote" n WHERE n."CaseId" = c."Id"
  AND n."KindId" = 2
  AND n."SourceId" = 3
  AND n."Note" = E 'An account numbered ACC-S0047 is under review. No account holder, customer name or counterparty is named anywhere in the file, so no individual can be identified.\n\nOn 2 July 2026 at 16:56, about 1,139 euros was withdrawn from the account at a cash machine, billed to Great Britain. The payment completed. Two minutes later the institution opened a case on the account. A note that same evening recorded the payment, the channel, the billing country, and that activity on the account was running well above its usual level; it recorded that no decision had been reached. The case was locked to an analyst at 22:02 that night.\n\nThe account then went quiet until the autumn. On 12 November 2026, about 93 euros was taken at a cash machine, billed to Great Britain. On 17 November at 05:35, about 41 euros was charged to a card and billed to Iran; it was flagged as one of several payments in quick succession, as a crossing into a higher-risk country, and as bearing a loose name resemblance to a listed person. On 21 November at 03:13, about 215 euros was paid online and billed to Italy. All three payments were made while activity on the account was unusually heavy.\n\nThree channels are recorded — cash machine, card and online — and three billing countries: Great Britain, Iran and Italy. Coordinates place activity in Italy and the United Kingdom, and the 17 November payment was taken from a location that does not agree with where it was billed. Only coordinates are given, so no town, branch or address can be stated. No merchant, payee, receiving account or destination appears on any payment.\n\nThe institution opened the case the same day, wrote a note, assigned it, escalated it on 3 September 2026, ran sanctions screening in November 2026 — which produced two loose name matches, neither with a name or a result — and recorded a triage recommendation on 22 November 2026. The case is still open. No closure decision and no closure date exist. No category or type is recorded for it, so no comparable group can be quoted, and no similar decided cases were found; the account itself has fifteen earlier cases, every one closed and dismissed. There are no attached files.\n\nOne note on the file could not be read and is not described here.');

INSERT INTO "CaseNote" ("Note", "CreatedDate", "CaseKey", "CreatedUser", "CaseKeyValue", "CaseId", "SourceId", "KindId",
                        "IsFinding", "Version", "SupersedesNoteId", "FactsHash", "PromptAdditionsHash", "FixedUser",
                        "FixedDate")
SELECT E'On 3 August 2026 a bank transfer of about 3,930 euros left or entered the account ACC-S0017, billed to Great Britain, placed in Essex, England. It was roughly nine times the account''s typical transaction size, and it was one of a run of payments each kept just under the amount that would normally prompt a check. No counterparty, recipient account, device or internet address is recorded for it, so who was on the other side cannot be said. The payment was not held, and it settled.\n\nThe account is the only party the record names. Over 349 days it saw 59 transactions totalling about 66,620 euros, spread across web, transfer, card, cash machine and person-to-person channels, billed to thirteen countries including Nigeria, Myanmar, North Korea, Egypt, Turkey and the United Arab Emirates. Between October 2025 and September 2026 twenty-nine separate alerts were raised on twenty-seven of those payments, on five distinct grounds: amounts kept near a threshold, repeated similar amounts in short windows, aggregate volume over rolling periods, payments from places impossible to reach from the previous transaction, and payments in countries inconsistent with the account''s normal home. Five payments were also run against screening lists on a similarity of name and came back as possible matches; whose name, which list, and what was concluded are not recorded. Neither the screening results nor any of the alerts are documented as resolved.\n\nNo attachment, questionnaire or recorded research sits on the file. Exactly one note does, written the same afternoon, describing the payment and the pattern around it.\n\nThe case was opened fifteen minutes after the money moved and sat unassigned in first-line review for seventy-five days before an automated process moved it to supervisor review, where it has remained a further thirty-seven days. One analyst took it up seven hours after the payment; he recorded no note and no conclusion. There is no outcome, no closure, no decision.\n\nTwenty-one earlier cases on the account were all decided. Four were reported to the authorities, one was confirmed as fraud with the payment stopped before settlement, nine closed on the customer confirming their own ordinary activity, six on the check catching ordinary behaviour, and one as a duplicate. Five earlier cases turned on precisely this behaviour; two of those were reported, two closed as over-triggering, one with no reasoning recorded.',
    v_now + (timestamp '2026-11-23T07:41:05.930108' - timestamp '2026-11-23T08:02:12'),
       c."CaseKey",
       'Administrator',
       c."CaseKeyValue",
       c."Id",
       3,
       2,
       false,
       coalesce((SELECT max(n."Version") FROM "CaseNote" n WHERE n."CaseId" = c."Id" AND n."KindId" = 2), 0) + 1,
       (SELECT n."Id" FROM "CaseNote" n WHERE n."CaseId" = c."Id" AND n."KindId" = 2 ORDER BY n."Version" DESC LIMIT 1),
           '2ce002fb8add23a256503494b7a1d59f056c1100089f0a5963ac0f2ff6f889ea', NULL, NULL, NULL
FROM "Case" c
WHERE c."Id" = (SELECT c."Id" FROM (SELECT c."Id"
    , row_number() OVER (ORDER BY c."Id") AS ordinal FROM "Case" c JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid"
  AND w."EntityAnalysisModelId" = pg_temp.seed_model_id()
  AND coalesce (w."Deleted"
    , 0) = 0 WHERE w."Name" = pg_temp.seed_workflow_name()
  AND c."CaseKey" = 'AccountId'
  AND c."CaseKeyValue" = 'ACC-S0017') c WHERE c.ordinal = 18)
  AND NOT EXISTS (SELECT 1 FROM "CaseNote" n WHERE n."CaseId" = c."Id"
  AND n."KindId" = 2
  AND n."SourceId" = 3
  AND n."Note" = E 'On 3 August 2026 a bank transfer of about 3,930 euros left or entered the account ACC-S0017, billed to Great Britain, placed in Essex, England. It was roughly nine times the account''s typical transaction size, and it was one of a run of payments each kept just under the amount that would normally prompt a check. No counterparty, recipient account, device or internet address is recorded for it, so who was on the other side cannot be said. The payment was not held, and it settled.\n\nThe account is the only party the record names. Over 349 days it saw 59 transactions totalling about 66,620 euros, spread across web, transfer, card, cash machine and person-to-person channels, billed to thirteen countries including Nigeria, Myanmar, North Korea, Egypt, Turkey and the United Arab Emirates. Between October 2025 and September 2026 twenty-nine separate alerts were raised on twenty-seven of those payments, on five distinct grounds: amounts kept near a threshold, repeated similar amounts in short windows, aggregate volume over rolling periods, payments from places impossible to reach from the previous transaction, and payments in countries inconsistent with the account''s normal home. Five payments were also run against screening lists on a similarity of name and came back as possible matches; whose name, which list, and what was concluded are not recorded. Neither the screening results nor any of the alerts are documented as resolved.\n\nNo attachment, questionnaire or recorded research sits on the file. Exactly one note does, written the same afternoon, describing the payment and the pattern around it.\n\nThe case was opened fifteen minutes after the money moved and sat unassigned in first-line review for seventy-five days before an automated process moved it to supervisor review, where it has remained a further thirty-seven days. One analyst took it up seven hours after the payment; he recorded no note and no conclusion. There is no outcome, no closure, no decision.\n\nTwenty-one earlier cases on the account were all decided. Four were reported to the authorities, one was confirmed as fraud with the payment stopped before settlement, nine closed on the customer confirming their own ordinary activity, six on the check catching ordinary behaviour, and one as a duplicate. Five earlier cases turned on precisely this behaviour; two of those were reported, two closed as over-triggering, one with no reasoning recorded.');

INSERT INTO "CaseNote" ("Note", "CreatedDate", "CaseKey", "CreatedUser", "CaseKeyValue", "CaseId", "SourceId", "KindId",
                        "IsFinding", "Version", "SupersedesNoteId", "FactsHash", "PromptAdditionsHash", "FixedUser",
                        "FixedDate")
SELECT E'On 3 August 2026 at about 19:22, a peer-to-peer payment of roughly 219 euros was sent from the account identified to the institution as ACC-S0066 to another individual. That payment recorded Egypt as its billing country, and the record carries a location near Cairo. The account has a long history of ordinary activity — cash machine withdrawals, bank transfers and online payments — billed mostly to the United Kingdom, France, the Netherlands and Germany, with a cluster of earlier records also sited in Egypt and one further record billed to Nigeria.\n\nThe payment was one of a run of small, quick peer-to-peer and cash machine payments across the surrounding weeks: about 198 euros withdrawn at a cash machine in late July, the 219 euros on 3 August, about 302 euros by bank transfer to Germany on 8 August, and about 203 euros at a cash machine in September. Each was unremarkable in size against the account''s other spending. What stood out was pace — the payments came far faster than the account''s normal rhythm — and, on 3 August, funds reaching an unrelated individual from an account that otherwise operates in Western Europe.\n\nThe institution opened a case on 3 August 2026. An analyst reviewed the account and its transaction journal and accepted the case for investigation the following morning. The account was allocated to that reviewer and the case has stayed open since, now at supervisor review. No decision has been reached and nothing has been closed.\n\nEarlier cases on this account total twenty-nine. Three of the most recent were decided as fraudulent, with the payment stopped before settlement. Eight were confirmed as suspicious and reported onward to the authorities. Two were closed as duplicates. Nine were found not suspicious after enquiries. Seven turned out to be threshold noise, with reviewers recording that ordinary account behaviour had been caught.\n\nSeveral facts could not be found: the account holder''s name or any identity details, address or branch; any counterparty name; any attached documents; any sanctions screening result for this case; and any hold, decline, release or customer notification recorded against it.',
    v_now + (timestamp '2026-11-23T07:42:07.275713' - timestamp '2026-11-23T08:02:12'),
       c."CaseKey",
       'Administrator',
       c."CaseKeyValue",
       c."Id",
       3,
       2,
       false,
       coalesce((SELECT max(n."Version") FROM "CaseNote" n WHERE n."CaseId" = c."Id" AND n."KindId" = 2), 0) + 1,
       (SELECT n."Id" FROM "CaseNote" n WHERE n."CaseId" = c."Id" AND n."KindId" = 2 ORDER BY n."Version" DESC LIMIT 1),
           '53f2f37433b813b597697462da89144d9755729ddc38c3313b0a6d7f2512cfea', NULL, NULL, NULL
FROM "Case" c
WHERE c."Id" = (SELECT c."Id" FROM (SELECT c."Id"
    , row_number() OVER (ORDER BY c."Id") AS ordinal FROM "Case" c JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid"
  AND w."EntityAnalysisModelId" = pg_temp.seed_model_id()
  AND coalesce (w."Deleted"
    , 0) = 0 WHERE w."Name" = pg_temp.seed_workflow_name()
  AND c."CaseKey" = 'AccountId'
  AND c."CaseKeyValue" = 'ACC-S0066') c WHERE c.ordinal = 24)
  AND NOT EXISTS (SELECT 1 FROM "CaseNote" n WHERE n."CaseId" = c."Id"
  AND n."KindId" = 2
  AND n."SourceId" = 3
  AND n."Note" = E 'On 3 August 2026 at about 19:22, a peer-to-peer payment of roughly 219 euros was sent from the account identified to the institution as ACC-S0066 to another individual. That payment recorded Egypt as its billing country, and the record carries a location near Cairo. The account has a long history of ordinary activity — cash machine withdrawals, bank transfers and online payments — billed mostly to the United Kingdom, France, the Netherlands and Germany, with a cluster of earlier records also sited in Egypt and one further record billed to Nigeria.\n\nThe payment was one of a run of small, quick peer-to-peer and cash machine payments across the surrounding weeks: about 198 euros withdrawn at a cash machine in late July, the 219 euros on 3 August, about 302 euros by bank transfer to Germany on 8 August, and about 203 euros at a cash machine in September. Each was unremarkable in size against the account''s other spending. What stood out was pace — the payments came far faster than the account''s normal rhythm — and, on 3 August, funds reaching an unrelated individual from an account that otherwise operates in Western Europe.\n\nThe institution opened a case on 3 August 2026. An analyst reviewed the account and its transaction journal and accepted the case for investigation the following morning. The account was allocated to that reviewer and the case has stayed open since, now at supervisor review. No decision has been reached and nothing has been closed.\n\nEarlier cases on this account total twenty-nine. Three of the most recent were decided as fraudulent, with the payment stopped before settlement. Eight were confirmed as suspicious and reported onward to the authorities. Two were closed as duplicates. Nine were found not suspicious after enquiries. Seven turned out to be threshold noise, with reviewers recording that ordinary account behaviour had been caught.\n\nSeveral facts could not be found: the account holder''s name or any identity details, address or branch; any counterparty name; any attached documents; any sanctions screening result for this case; and any hold, decline, release or customer notification recorded against it.');

INSERT INTO "CaseNote" ("Note", "CreatedDate", "CaseKey", "CreatedUser", "CaseKeyValue", "CaseId", "SourceId", "KindId",
                        "IsFinding", "Version", "SupersedesNoteId", "FactsHash", "PromptAdditionsHash", "FixedUser",
                        "FixedDate")
SELECT E'An account identified only as ACC-S0053 was brought into review on a payment of EUR 4,094.00 sent to another person at 09:16 on 6 August 2026. Nothing in the file names the account holder, and nothing names who received the money: no beneficiary, merchant, receiving account or reference is recorded on any payment reviewed, so neither party to the movement can be described beyond the account number and the fact that the recipient was an individual. The record also holds no address, nationality or customer type.\n\nThe account had been active since early June 2026. Payments were small and sporadic at first, then grew: transfers, card payments, automated cash withdrawals and person-to-person payments, all outward, with no incoming credit, salary or refund anywhere in the history. On 3 August a person-to-person payment of EUR 9,020.00 left the account at 18:05; three days later the EUR 4,094.00 payment followed. Both were round sums, both completed without decline, and the second was kept just below the level at which a payment would ordinarily draw a routine check.\n\nThe stated country on those two payments was Germany and then the United Kingdom, but across the wider history the account''s billing country moves from payment to payment — the Netherlands, Spain, Turkey, Poland, Iran, North Korea and Myanmar — and cash was taken from machines in the United Kingdom, Spain, Germany and Turkey. Payments in restricted jurisdictions sat within weeks of ordinary European activity.\n\nThe case was opened two minutes after the payment, a decision to triage was recommended the same morning and accepted by Jonas Berg that afternoon. He locked the case at 17:29 and it remains open, assigned and undecided, with no disposition recorded and no hold or release on any payment. No correspondence with the customer and no attachment exists on the file. Name-matching alerts raised in August, September and October were reviewed and closed, but no confirmed match appears on the file.\n\nTwelve earlier cases exist on this account, thirteen in total. Eleven are closed; ten were found not suspicious, mostly because a check was catching ordinary behaviour, the rest because the customer explained or confirmed the activity. One, on the 3 August payment, was confirmed as fraud, the payment having been stopped before settlement.',
    v_now + (timestamp '2026-11-23T07:44:59.652277' - timestamp '2026-11-23T08:02:12'),
       c."CaseKey",
       'Administrator',
       c."CaseKeyValue",
       c."Id",
       3,
       2,
       false,
       coalesce((SELECT max(n."Version") FROM "CaseNote" n WHERE n."CaseId" = c."Id" AND n."KindId" = 2), 0) + 1,
       (SELECT n."Id" FROM "CaseNote" n WHERE n."CaseId" = c."Id" AND n."KindId" = 2 ORDER BY n."Version" DESC LIMIT 1),
           'aec7d01b4042fe987c2be0a18f8e5a174a132f0082d6ad464f374ba6331b6c6e', NULL, NULL, NULL
FROM "Case" c
WHERE c."Id" = (SELECT c."Id" FROM (SELECT c."Id"
    , row_number() OVER (ORDER BY c."Id") AS ordinal FROM "Case" c JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid"
  AND w."EntityAnalysisModelId" = pg_temp.seed_model_id()
  AND coalesce (w."Deleted"
    , 0) = 0 WHERE w."Name" = pg_temp.seed_workflow_name()
  AND c."CaseKey" = 'AccountId'
  AND c."CaseKeyValue" = 'ACC-S0053') c WHERE c.ordinal = 11)
  AND NOT EXISTS (SELECT 1 FROM "CaseNote" n WHERE n."CaseId" = c."Id"
  AND n."KindId" = 2
  AND n."SourceId" = 3
  AND n."Note" = E 'An account identified only as ACC-S0053 was brought into review on a payment of EUR 4,094.00 sent to another person at 09:16 on 6 August 2026. Nothing in the file names the account holder, and nothing names who received the money: no beneficiary, merchant, receiving account or reference is recorded on any payment reviewed, so neither party to the movement can be described beyond the account number and the fact that the recipient was an individual. The record also holds no address, nationality or customer type.\n\nThe account had been active since early June 2026. Payments were small and sporadic at first, then grew: transfers, card payments, automated cash withdrawals and person-to-person payments, all outward, with no incoming credit, salary or refund anywhere in the history. On 3 August a person-to-person payment of EUR 9,020.00 left the account at 18:05; three days later the EUR 4,094.00 payment followed. Both were round sums, both completed without decline, and the second was kept just below the level at which a payment would ordinarily draw a routine check.\n\nThe stated country on those two payments was Germany and then the United Kingdom, but across the wider history the account''s billing country moves from payment to payment — the Netherlands, Spain, Turkey, Poland, Iran, North Korea and Myanmar — and cash was taken from machines in the United Kingdom, Spain, Germany and Turkey. Payments in restricted jurisdictions sat within weeks of ordinary European activity.\n\nThe case was opened two minutes after the payment, a decision to triage was recommended the same morning and accepted by Jonas Berg that afternoon. He locked the case at 17:29 and it remains open, assigned and undecided, with no disposition recorded and no hold or release on any payment. No correspondence with the customer and no attachment exists on the file. Name-matching alerts raised in August, September and October were reviewed and closed, but no confirmed match appears on the file.\n\nTwelve earlier cases exist on this account, thirteen in total. Eleven are closed; ten were found not suspicious, mostly because a check was catching ordinary behaviour, the rest because the customer explained or confirmed the activity. One, on the 3 August payment, was confirmed as fraud, the payment having been stopped before settlement.');

INSERT INTO "CaseNote" ("Note", "CreatedDate", "CaseKey", "CreatedUser", "CaseKeyValue", "CaseId", "SourceId", "KindId",
                        "IsFinding", "Version", "SupersedesNoteId", "FactsHash", "PromptAdditionsHash", "FixedUser",
                        "FixedDate")
SELECT E'At 22:43 on 10 August 2026 a EUR 117 transfer billed to the Netherlands was submitted from account ACC-S0087. Small in itself, it was not out of character in size — it was out of character in pace. It arrived inside a burst of payments moving through the account far faster than the account normally behaved, and that speed is the whole reason the matter was looked at. The amount was never the concern.\n\nThe account holder is not named anywhere in what the institution recorded, and no counterparty, beneficiary, merchant, device or address is attached to the payment either. So the picture of who was involved is thin: an account, a transfer out, a destination country, and a rate of activity that did not fit.\n\nTwo minutes later the institution opened a case. Within the following hour it was triaged, a reviewer opened a review, the triage was accepted, and a single note was written recording the payment, the abnormally fast run of payments, and the fact that no decision had been reached. The case was then locked manually, and there it has stayed. It was triaged again and reviewed again in late November, and a follow-up date of 29 November 2026 was set against Carlos Mendes, which has not yet been reached. Today the case sits in supervisor review, still without a decision.\n\nWhat is suspicious is narrow and behavioural: a low-value transfer sent at an unusual velocity. Nothing on the record says anyone contacted the customer, asked for information, held the payment, escalated it, or reported it onward, and no sanctions or screening result was recorded at all.\n\nFifteen earlier cases were raised on this same account between December 2025 and October 2026, all now closed. Thirteen were closed after the customer confirmed the activity as consistent with the account''s established pattern. Three were put down to a threshold catching ordinary behaviour, with a recommendation that it be reviewed for this kind of customer. One, in February 2026, was treated as confirmed suspicion and reported to the nominated officer. This is the only one of the sixteen still open.',
    v_now + (timestamp '2026-11-23T07:47:17.147821' - timestamp '2026-11-23T08:02:12'),
       c."CaseKey",
       'Administrator',
       c."CaseKeyValue",
       c."Id",
       3,
       2,
       false,
       coalesce((SELECT max(n."Version") FROM "CaseNote" n WHERE n."CaseId" = c."Id" AND n."KindId" = 2), 0) + 1,
       (SELECT n."Id" FROM "CaseNote" n WHERE n."CaseId" = c."Id" AND n."KindId" = 2 ORDER BY n."Version" DESC LIMIT 1),
           'ec9eb499fd616f8abff7b8de971b56c3df81cd76837c985dcf1302d4e1a74a06', NULL, NULL, NULL
FROM "Case" c
WHERE c."Id" = (SELECT c."Id" FROM (SELECT c."Id"
    , row_number() OVER (ORDER BY c."Id") AS ordinal FROM "Case" c JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid"
  AND w."EntityAnalysisModelId" = pg_temp.seed_model_id()
  AND coalesce (w."Deleted"
    , 0) = 0 WHERE w."Name" = pg_temp.seed_workflow_name()
  AND c."CaseKey" = 'AccountId'
  AND c."CaseKeyValue" = 'ACC-S0087') c WHERE c.ordinal = 13)
  AND NOT EXISTS (SELECT 1 FROM "CaseNote" n WHERE n."CaseId" = c."Id"
  AND n."KindId" = 2
  AND n."SourceId" = 3
  AND n."Note" = E 'At 22:43 on 10 August 2026 a EUR 117 transfer billed to the Netherlands was submitted from account ACC-S0087. Small in itself, it was not out of character in size — it was out of character in pace. It arrived inside a burst of payments moving through the account far faster than the account normally behaved, and that speed is the whole reason the matter was looked at. The amount was never the concern.\n\nThe account holder is not named anywhere in what the institution recorded, and no counterparty, beneficiary, merchant, device or address is attached to the payment either. So the picture of who was involved is thin: an account, a transfer out, a destination country, and a rate of activity that did not fit.\n\nTwo minutes later the institution opened a case. Within the following hour it was triaged, a reviewer opened a review, the triage was accepted, and a single note was written recording the payment, the abnormally fast run of payments, and the fact that no decision had been reached. The case was then locked manually, and there it has stayed. It was triaged again and reviewed again in late November, and a follow-up date of 29 November 2026 was set against Carlos Mendes, which has not yet been reached. Today the case sits in supervisor review, still without a decision.\n\nWhat is suspicious is narrow and behavioural: a low-value transfer sent at an unusual velocity. Nothing on the record says anyone contacted the customer, asked for information, held the payment, escalated it, or reported it onward, and no sanctions or screening result was recorded at all.\n\nFifteen earlier cases were raised on this same account between December 2025 and October 2026, all now closed. Thirteen were closed after the customer confirmed the activity as consistent with the account''s established pattern. Three were put down to a threshold catching ordinary behaviour, with a recommendation that it be reviewed for this kind of customer. One, in February 2026, was treated as confirmed suspicion and reported to the nominated officer. This is the only one of the sixteen still open.');

INSERT INTO "CaseNote" ("Note", "CreatedDate", "CaseKey", "CreatedUser", "CaseKeyValue", "CaseId", "SourceId", "KindId",
                        "IsFinding", "Version", "SupersedesNoteId", "FactsHash", "PromptAdditionsHash", "FixedUser",
                        "FixedDate")
SELECT E'The account belongs to a single customer, ACC-S0024, and it is the only party named on the file. No beneficiary, recipient, payee or device is recorded on any payment the account made, so no other person or business can be identified from the record, and no party appears to have been screened against sanctions lists at all — there is no screening result anywhere on the account, because with no counterparty recorded there was nothing to screen.\n\nThe activity centres on a payment of about 237 euros made by bank transfer on 11 August 2026 and billed to Great Britain. That payment was not unusual in size; it was made in a much faster run of payments than the account normally produced. A case was opened the same day, and Carlos Mendes took it on that afternoon and locked it to himself that evening.\n\nWhat followed, from September to November 2026, was twelve more payments: round amounts up to 4,402 euros and small ones down to 23 euros, by card, web, transfer, person-to-person and cash machine. They were made from London repeatedly, then from the Netherlands, Paris twice, Berlin, and finally Pyongyang, North Korea, on 14 November. Billing countries moved between Britain, France, the Netherlands, Germany and North Korea within seven weeks. Two of these stands out: a pair of payments on 5 November from Berlin that were followed by activity impossible to have been made in person given where the previous payment was made. A cash withdrawal of 1,777.87 euros and a 4,402 euro payment in Paris sit among routine small purchases.\n\nThat pattern is what makes it suspicious: an account using several countries in weeks, mixing large and trivial amounts, moving faster than its own history, with one apparent attempt to break up a larger sum. The bank has no record of who received any of it.\n\nThe institution opened thirty-one cases on this account between November 2025 and November 2026. Thirty were closed by five different analysts; three were closed as reported onward. The account has produced a new case roughly every two to three weeks for a year. This one has never been decided — no finding, no attachment and no recorded outcome exist on it, and it remains open in supervisor review.',
    v_now + (timestamp '2026-11-23T07:48:44.146061' - timestamp '2026-11-23T08:02:12'),
       c."CaseKey",
       'Administrator',
       c."CaseKeyValue",
       c."Id",
       3,
       2,
       false,
       coalesce((SELECT max(n."Version") FROM "CaseNote" n WHERE n."CaseId" = c."Id" AND n."KindId" = 2), 0) + 1,
       (SELECT n."Id" FROM "CaseNote" n WHERE n."CaseId" = c."Id" AND n."KindId" = 2 ORDER BY n."Version" DESC LIMIT 1),
           '9731960985e774fc9c9c5c0f4d0a94b509d6d1058f10e09b6064b68b00905bd2', NULL, 'Reviewer', v_now + (timestamp '2026-11-23T08:01:59.570513' - timestamp '2026-11-23T08:02:12')
FROM "Case" c
WHERE c."Id" = (SELECT c."Id" FROM (SELECT c."Id"
    , row_number() OVER (ORDER BY c."Id") AS ordinal FROM "Case" c JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid"
  AND w."EntityAnalysisModelId" = pg_temp.seed_model_id()
  AND coalesce (w."Deleted"
    , 0) = 0 WHERE w."Name" = pg_temp.seed_workflow_name()
  AND c."CaseKey" = 'AccountId'
  AND c."CaseKeyValue" = 'ACC-S0024') c WHERE c.ordinal = 26)
  AND NOT EXISTS (SELECT 1 FROM "CaseNote" n WHERE n."CaseId" = c."Id"
  AND n."KindId" = 2
  AND n."SourceId" = 3
  AND n."Note" = E 'The account belongs to a single customer, ACC-S0024, and it is the only party named on the file. No beneficiary, recipient, payee or device is recorded on any payment the account made, so no other person or business can be identified from the record, and no party appears to have been screened against sanctions lists at all — there is no screening result anywhere on the account, because with no counterparty recorded there was nothing to screen.\n\nThe activity centres on a payment of about 237 euros made by bank transfer on 11 August 2026 and billed to Great Britain. That payment was not unusual in size; it was made in a much faster run of payments than the account normally produced. A case was opened the same day, and Carlos Mendes took it on that afternoon and locked it to himself that evening.\n\nWhat followed, from September to November 2026, was twelve more payments: round amounts up to 4,402 euros and small ones down to 23 euros, by card, web, transfer, person-to-person and cash machine. They were made from London repeatedly, then from the Netherlands, Paris twice, Berlin, and finally Pyongyang, North Korea, on 14 November. Billing countries moved between Britain, France, the Netherlands, Germany and North Korea within seven weeks. Two of these stands out: a pair of payments on 5 November from Berlin that were followed by activity impossible to have been made in person given where the previous payment was made. A cash withdrawal of 1,777.87 euros and a 4,402 euro payment in Paris sit among routine small purchases.\n\nThat pattern is what makes it suspicious: an account using several countries in weeks, mixing large and trivial amounts, moving faster than its own history, with one apparent attempt to break up a larger sum. The bank has no record of who received any of it.\n\nThe institution opened thirty-one cases on this account between November 2025 and November 2026. Thirty were closed by five different analysts; three were closed as reported onward. The account has produced a new case roughly every two to three weeks for a year. This one has never been decided — no finding, no attachment and no recorded outcome exist on it, and it remains open in supervisor review.');

INSERT INTO "CaseNote" ("Note", "CreatedDate", "CaseKey", "CreatedUser", "CaseKeyValue", "CaseId", "SourceId", "KindId",
                        "IsFinding", "Version", "SupersedesNoteId", "FactsHash", "PromptAdditionsHash", "FixedUser",
                        "FixedDate")
SELECT E'On 11 August 2026, at about five in the afternoon, a payment of 222.00 EUR left account ACC-S0081 by bank transfer, billed to Spain. It was the only money that moved on that account in the days either side of it: nothing on the tenth, nothing on the twelfth, and nothing again until 26 August, when a 42.90 EUR person-to-person payment went out to the Netherlands. The account is identified by number only. No account holder''s name, no beneficiary, no receiving party and no merchant is recorded for the payment, and the account holder''s own country is not stated.\n\nThe case was raised on the same day, on the strength of that transaction. The single note on file, written that evening, records the payment roughly as described and adds that it came in an unusually fast run of payments, far quicker than the account''s normal pace. That claim is not borne out by the account''s record, which shows one payment and then a fortnight of nothing; the two cannot be reconciled. That discrepancy, the round-sum cross-border transfer with no recoverable beneficiary, and the subsequent spread of activity across several countries are the substance of the concern. There is no screening result against this account anywhere in the record — an absence, not a clearance.\n\nAn analyst took the case, locked it and triaged it that evening, and it was assigned to her. No hold, block, release, customer contact or decision of any kind was recorded on it. It sat in first-line review until 14 November 2026, when it escalated automatically to supervisor review, where it still sits, locked to the same analyst, undecided.\n\nThirty cases have been raised on this account before. All thirty were closed; twenty-nine in first-line review, one escalated to supervisor review and closed two days later. The recorded grounds were consistently that enquiries left insufficient evidence of suspicion, or that the customer confirmed the activity as consistent with ordinary use.\n\nNo attachments, counterparties, device or authentication details, and no closing decision exist for this one.',
    v_now + (timestamp '2026-11-23T07:52:01.16472' - timestamp '2026-11-23T08:02:12'),
       c."CaseKey",
       'Administrator',
       c."CaseKeyValue",
       c."Id",
       3,
       2,
       false,
       coalesce((SELECT max(n."Version") FROM "CaseNote" n WHERE n."CaseId" = c."Id" AND n."KindId" = 2), 0) + 1,
       (SELECT n."Id" FROM "CaseNote" n WHERE n."CaseId" = c."Id" AND n."KindId" = 2 ORDER BY n."Version" DESC LIMIT 1),
           '47ed8d6392283f22498837cd8a4c12540c9eff617171a3184fb9abe0a13419b8', NULL, NULL, NULL
FROM "Case" c
WHERE c."Id" = (SELECT c."Id" FROM (SELECT c."Id"
    , row_number() OVER (ORDER BY c."Id") AS ordinal FROM "Case" c JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid"
  AND w."EntityAnalysisModelId" = pg_temp.seed_model_id()
  AND coalesce (w."Deleted"
    , 0) = 0 WHERE w."Name" = pg_temp.seed_workflow_name()
  AND c."CaseKey" = 'AccountId'
  AND c."CaseKeyValue" = 'ACC-S0081') c WHERE c.ordinal = 22)
  AND NOT EXISTS (SELECT 1 FROM "CaseNote" n WHERE n."CaseId" = c."Id"
  AND n."KindId" = 2
  AND n."SourceId" = 3
  AND n."Note" = E 'On 11 August 2026, at about five in the afternoon, a payment of 222.00 EUR left account ACC-S0081 by bank transfer, billed to Spain. It was the only money that moved on that account in the days either side of it: nothing on the tenth, nothing on the twelfth, and nothing again until 26 August, when a 42.90 EUR person-to-person payment went out to the Netherlands. The account is identified by number only. No account holder''s name, no beneficiary, no receiving party and no merchant is recorded for the payment, and the account holder''s own country is not stated.\n\nThe case was raised on the same day, on the strength of that transaction. The single note on file, written that evening, records the payment roughly as described and adds that it came in an unusually fast run of payments, far quicker than the account''s normal pace. That claim is not borne out by the account''s record, which shows one payment and then a fortnight of nothing; the two cannot be reconciled. That discrepancy, the round-sum cross-border transfer with no recoverable beneficiary, and the subsequent spread of activity across several countries are the substance of the concern. There is no screening result against this account anywhere in the record — an absence, not a clearance.\n\nAn analyst took the case, locked it and triaged it that evening, and it was assigned to her. No hold, block, release, customer contact or decision of any kind was recorded on it. It sat in first-line review until 14 November 2026, when it escalated automatically to supervisor review, where it still sits, locked to the same analyst, undecided.\n\nThirty cases have been raised on this account before. All thirty were closed; twenty-nine in first-line review, one escalated to supervisor review and closed two days later. The recorded grounds were consistently that enquiries left insufficient evidence of suspicion, or that the customer confirmed the activity as consistent with ordinary use.\n\nNo attachments, counterparties, device or authentication details, and no closing decision exist for this one.');

INSERT INTO "CaseNote" ("Note", "CreatedDate", "CaseKey", "CreatedUser", "CaseKeyValue", "CaseId", "SourceId", "KindId",
                        "IsFinding", "Version", "SupersedesNoteId", "FactsHash", "PromptAdditionsHash", "FixedUser",
                        "FixedDate")
SELECT E'An account held under the reference ACC-S0003 is the subject of this matter. The account holder''s name, address and other identifying particulars are not recorded on the case, so the person behind the account could not be identified. No second party, beneficiary or merchant is recorded against the payment either.\n\nOn 17 August 2026 at 03:04 in the morning, a card payment of about 260 euros was made on the account, billed to the United Kingdom. It was authorised and completed. It was not an isolated entry: it fell inside an unusually dense run of card payments on the same account, far quicker than the account''s ordinary pace, and the account continued to transact by card through the rest of that day and into the following weeks, including amounts considerably larger than this one.\n\nThe suspicion is about timing and tempo rather than size or destination. A modest payment arriving in the small hours, inside a burst of other payments far faster than the account had ever settled into, resembles activity seen when an account has been taken over or is being used to test whether it still works. No geography beyond the United Kingdom billing country, no device and no counterparty were recorded, so nothing links the activity to a particular place or person.\n\nThe institution raised a case at 03:06 the same morning, minutes after the payment. A triage review was recommended at 03:11 and an analyst opened the case record at 05:32. Triage was accepted at 05:36 and the case was taken under manual control at 07:34, where it remains. No hold, block or restriction was placed on the payment, no funds were stopped, and no report was made to any authority. The case sits open for supervisor review with no decision recorded and no attachments filed. No sanctions screening result exists for this account or payment, so nothing can be said about screening.\n\nEighteen earlier matters on this account preceded it. Twelve were closed with the activity accepted as consistent with the account''s established pattern, five as ordinary behaviour caught by a threshold, one as a duplicate of another, one was confirmed as fraud with the payment stopped before settlement, and two were confirmed as suspicious and reported to the authorities.',
    v_now + (timestamp '2026-11-23T08:01:09.915247' - timestamp '2026-11-23T08:02:12'),
       c."CaseKey",
       'Administrator',
       c."CaseKeyValue",
       c."Id",
       3,
       2,
       false,
       coalesce((SELECT max(n."Version") FROM "CaseNote" n WHERE n."CaseId" = c."Id" AND n."KindId" = 2), 0) + 1,
       (SELECT n."Id" FROM "CaseNote" n WHERE n."CaseId" = c."Id" AND n."KindId" = 2 ORDER BY n."Version" DESC LIMIT 1),
           'e8d83e05662c1c897d9ce53d83259cbb0a3b8e5b7a30d23bfb3444b0cf02b772', NULL, NULL, NULL
FROM "Case" c
WHERE c."Id" = (SELECT c."Id" FROM (SELECT c."Id"
    , row_number() OVER (ORDER BY c."Id") AS ordinal FROM "Case" c JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid"
  AND w."EntityAnalysisModelId" = pg_temp.seed_model_id()
  AND coalesce (w."Deleted"
    , 0) = 0 WHERE w."Name" = pg_temp.seed_workflow_name()
  AND c."CaseKey" = 'AccountId'
  AND c."CaseKeyValue" = 'ACC-S0003') c WHERE c.ordinal = 18)
  AND NOT EXISTS (SELECT 1 FROM "CaseNote" n WHERE n."CaseId" = c."Id"
  AND n."KindId" = 2
  AND n."SourceId" = 3
  AND n."Note" = E 'An account held under the reference ACC-S0003 is the subject of this matter. The account holder''s name, address and other identifying particulars are not recorded on the case, so the person behind the account could not be identified. No second party, beneficiary or merchant is recorded against the payment either.\n\nOn 17 August 2026 at 03:04 in the morning, a card payment of about 260 euros was made on the account, billed to the United Kingdom. It was authorised and completed. It was not an isolated entry: it fell inside an unusually dense run of card payments on the same account, far quicker than the account''s ordinary pace, and the account continued to transact by card through the rest of that day and into the following weeks, including amounts considerably larger than this one.\n\nThe suspicion is about timing and tempo rather than size or destination. A modest payment arriving in the small hours, inside a burst of other payments far faster than the account had ever settled into, resembles activity seen when an account has been taken over or is being used to test whether it still works. No geography beyond the United Kingdom billing country, no device and no counterparty were recorded, so nothing links the activity to a particular place or person.\n\nThe institution raised a case at 03:06 the same morning, minutes after the payment. A triage review was recommended at 03:11 and an analyst opened the case record at 05:32. Triage was accepted at 05:36 and the case was taken under manual control at 07:34, where it remains. No hold, block or restriction was placed on the payment, no funds were stopped, and no report was made to any authority. The case sits open for supervisor review with no decision recorded and no attachments filed. No sanctions screening result exists for this account or payment, so nothing can be said about screening.\n\nEighteen earlier matters on this account preceded it. Twelve were closed with the activity accepted as consistent with the account''s established pattern, five as ordinary behaviour caught by a threshold, one as a duplicate of another, one was confirmed as fraud with the payment stopped before settlement, and two were confirmed as suspicious and reported to the authorities.');

INSERT INTO "CaseEvent" ("CaseEventTypeId", "Before", "CreatedUser", "CreatedDate", "CaseKey", "After", "CaseKeyValue",
                         "CaseId")
SELECT 39,
       '2',
       'Reviewer',
       v_now + (timestamp '2026-11-23T08:01:59.588824' - timestamp '2026-11-23T08:02:12'),
       c."CaseKey",
       '2516',
       c."CaseKeyValue",
       c."Id"
FROM "Case" c
WHERE c."Id" = (SELECT c."Id"
                FROM (SELECT c."Id", row_number() OVER (ORDER BY c."Id") AS ordinal
                      FROM "Case" c
                               JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid" AND
                                                        w."EntityAnalysisModelId" = pg_temp.seed_model_id() AND
                                                        coalesce(w."Deleted", 0) = 0
                      WHERE w."Name" = pg_temp.seed_workflow_name()
                        AND c."CaseKey" = 'AccountId'
                        AND c."CaseKeyValue" = 'ACC-S0024') c
                WHERE c.ordinal = 26)
  AND NOT EXISTS (SELECT 1
                  FROM "CaseEvent" e
                  WHERE e."CaseId" = c."Id"
                    AND e."CaseEventTypeId" = 39
                    AND e."CreatedDate" =
                        v_now + (timestamp '2026-11-23T08:01:59.588824' - timestamp '2026-11-23T08:02:12'));
END
$seed$;

DO
$seed$
DECLARE
v_tenant integer := pg_temp.seed_tenant();
    v_now
timestamp := date_trunc('second', now() at time zone 'utc');
BEGIN
    IF
pg_temp.seed_skip_work('jube-seed:Seed:SeedDemonstrationCaseNarrativesAndTriage') THEN
        RETURN;
END IF;

    IF
EXISTS (SELECT 1 FROM "CaseAgentRun" e WHERE e."TenantRegistryId" = v_tenant AND e."ModelName" IS DISTINCT FROM 'smoke-seed') THEN
        RETURN;
END IF;

    IF
pg_temp.seed_workflow_id() IS NULL THEN
        PERFORM pg_temp.seed_not_applied('jube-seed:Seed:SeedDemonstrationCaseNarrativesAndTriage', 'The example case workflow of the target model could not be resolved.');
        RETURN;
END IF;

INSERT INTO "CaseAgentRun" ("Guid", "TenantRegistryId", "CaseId", "RecommendedOutcomeId", "Rationale", "Evidence",
                            "FactsHash", "ModelName", "AgentDefinitionHash", "StateId", "OverrideReason", "DecidedUser",
                            "DecidedDate", "CreatedDate")
SELECT '8651eb56-225b-4652-91db-bda3264dc4f8',
       v_tenant,
       c."Id",
       1,
       'The facts point one way. A EUR 9,500 peer-to-peer transfer left ACC-441 for ACC-02 on 12 Nov 2026, and a note records ACC-102 sending EUR 9,800 to that same recipient from the same device, DEV-8831A, within a minute -- two accounts, one device, one minute, near-identical amounts. An analyst note marked as a finding records eleven cash deposits from branch seven in nine days, each just under EUR 5,000, consistent with structuring. A further note puts the card in London forty minutes after a purchase in Cairo. The EUR 9,500 is an outlier against this account''s own history and no legitimate purpose is recorded; the customer could not be reached. Nothing explains the activity. Escalate.',
       '["Note 1: EUR 9,500 P2P ACC-441 to ACC-02 within a minute of ACC-102 sending EUR 9,800 to the same account, same device DEV-8831A","Note 3 (finding): eleven cash deposits, branch seven, nine days, each just under EUR 5,000, consistent with structuring","Note 4: card present in London 40 minutes after a purchase in Cairo","Note 2: customer called, no answer, voicemail left","Journal txn DEMO-441-P2P, 2026-11-12T21:08:55, EUR 9,500, ACC-441 to ACC-02, device DEV-8831A, billing country EG"]',
       '252a529beeeb72ce9202c410190e0147c5cf1e96f0343f40b93de2c78674cc11',
       'deepseek-v4.1-flash',
       '98fc5a828f5b9032e40c5eeaf84b2bf94ab5fd1fd0993c1826d1f9e7c0e48551',
       2,
       NULL,
       'Reviewer',
       v_now + (timestamp '2026-11-23T06:59:41.249184' - timestamp '2026-11-23T08:02:12'),
       v_now + (timestamp '2026-11-22T16:23:09.131392' - timestamp '2026-11-23T08:02:12')
FROM "Case" c
WHERE c."Id" = (SELECT c."Id"
                FROM (SELECT c."Id", row_number() OVER (ORDER BY c."Id") AS ordinal
                      FROM "Case" c
                               JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid" AND
                                                        w."EntityAnalysisModelId" = pg_temp.seed_model_id() AND
                                                        coalesce(w."Deleted", 0) = 0
                      WHERE w."Name" = pg_temp.seed_workflow_name()
                        AND c."CaseKey" = 'AccountId'
                        AND c."CaseKeyValue" = 'ACC-441') c
                WHERE c.ordinal = 1)
  AND NOT EXISTS (SELECT 1 FROM "CaseAgentRun" e WHERE e."Guid" = '8651eb56-225b-4652-91db-bda3264dc4f8');

INSERT INTO "CaseAgentRun" ("Guid", "TenantRegistryId", "CaseId", "RecommendedOutcomeId", "Rationale", "Evidence",
                            "FactsHash", "ModelName", "AgentDefinitionHash", "StateId", "OverrideReason", "DecidedUser",
                            "DecidedDate", "CreatedDate")
SELECT '07747469-1c0b-4936-a5df-d5934f387470',
       v_tenant,
       c."Id",
       2,
       'No rule fired on any of the six journal transactions: activation count and response elevation are 0 throughout, nothing was held, and sanctions screening shows no hit. The activity is a slow, even one-per-day card series in Egypt (230, 310, 390, 470, 550, 630 EUR) on the same device, card and billing identity (Kwame Osei) — a gentle ramp, not a burst or structuring pattern. The customer confirmed those card purchases by telephone, a direct explanation from the account holder. The one adverse fact is the shared device DEV-8831A and card CARD-7F2A with ACC-915, closed as fraudulent, but ACC-915 fired no activation either and carries a different customer identity; that link justifies the open Supervisor Review rather than escalation.',
       '["Case 2 (AccountId ACC-778), status Supervisor Review, open, no risk rating","Journal ids 246-251, six card transactions totalling 2,580 EUR, one per day 2026-11-04 to 2026-11-09","All six journal rows: ActivationCount=0, ResponseElevation=0, no hold state","Amounts by day 230, 310, 390, 470, 550, 630 EUR","Note 6 (2026-11-21): customer confirmed the recent card purchases by telephone","Note 5 (2026-11-20): shares device DEV-8831A and card CARD-7F2A with ACC-915, closed as fraudulent","Journal payload FingerprintHash=DEV-8831A, CreditCardHash=CARD-7F2A, BillingCountry=EG, BillingName Kwame Osei","No sanction or adaptation distance on any transaction","ACC-915 (case 3) and ACC-441 (case 4) both closed without confirmation on the same device hash"]',
       '079b69b3de13ac87338240c7c9c54126dece39ade3ee5e376a260ad53897a692',
       'deepseek-v4.1-flash',
       'e4a745f6ba00f0478f8ba4889ff00f483891a7e50d774392d8edf23069572279',
       3,
       'The device and card are shared with ACC-915, which was closed as fraudulent. A telephone confirmation does not explain that link, so the case stays open for a supervisor.',
       'Reviewer',
       v_now + (timestamp '2026-11-23T06:59:41.352304' - timestamp '2026-11-23T08:02:12'),
       v_now + (timestamp '2026-11-22T16:23:59.65078' - timestamp '2026-11-23T08:02:12')
FROM "Case" c
WHERE c."Id" = (SELECT c."Id"
                FROM (SELECT c."Id", row_number() OVER (ORDER BY c."Id") AS ordinal
                      FROM "Case" c
                               JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid" AND
                                                        w."EntityAnalysisModelId" = pg_temp.seed_model_id() AND
                                                        coalesce(w."Deleted", 0) = 0
                      WHERE w."Name" = pg_temp.seed_workflow_name()
                        AND c."CaseKey" = 'AccountId'
                        AND c."CaseKeyValue" = 'ACC-778') c
                WHERE c.ordinal = 1)
  AND NOT EXISTS (SELECT 1 FROM "CaseAgentRun" e WHERE e."Guid" = '07747469-1c0b-4936-a5df-d5934f387470');

INSERT INTO "CaseAgentRun" ("Guid", "TenantRegistryId", "CaseId", "RecommendedOutcomeId", "Rationale", "Evidence",
                            "FactsHash", "ModelName", "AgentDefinitionHash", "StateId", "OverrideReason", "DecidedUser",
                            "DecidedDate", "CreatedDate")
SELECT '0cf22176-e03b-40dd-a3dd-2522194d6dfb',
       v_tenant,
       c."Id",
       1,
       'Case 1423 (AccountId ACC-S0047) is open, never closed, locked and sitting in Supervisor Review since an automatic escalation on 2026-09-03, with only one system-sourced note and no decision recorded. Its own trigger is the mildest fact: a EUR 1,138.81 ATM transaction billed to GB, volume well above the account''s usual. The journal since is what carries it: ThresholdSanctionsDistance fired twice (EXE-24335, EXE-21155), each on a sanctions fuzzy-match distance of 1 at Level 3; HighRiskCountryCrossing fired on an IR-billed card transaction (EXE-24837); RapidVelocity fired twice. Repeated sanctions proximity in a case whose key already has a prior fraudulent finding, with no retained rationale, warrants escalation rather than closure.',
       '["Case note 2203 on case 1423: system-sourced, isFinding=false, no decision reached","Journal: ThresholdSanctionsDistance fired on EXE-24335 and EXE-21155, both with FuzzyMatchDistance2JoinedName = 1 at Level 3","Journal: HighRiskCountryCrossing fired on EXE-24837 driven by BillingCountry = IR","Journal: RapidVelocity fired on EXE-24837 and EXE-23805","Case events: automatic escalation 2026-09-03, current status Supervisor Review, manual lock by Carlos Mendes still in force","Prior case 1232 on the same key closed Fraudulent; 22 cases overall on ACC-S0047"]',
       '2653f749b6ac1892542163cfaecdde009fc1c52ebc8744315bc9365aeee033a3',
       'deepseek-v4.1-flash',
       'bfe882ca4307b4000b5b377942c2fb4565c4ec4c42b9497b70f47c40f88de2bf',
       1,
       NULL,
       NULL,
       NULL,
       v_now + (timestamp '2026-11-22T16:24:56.117808' - timestamp '2026-11-23T08:02:12')
FROM "Case" c
WHERE c."Id" = (SELECT c."Id"
                FROM (SELECT c."Id", row_number() OVER (ORDER BY c."Id") AS ordinal
                      FROM "Case" c
                               JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid" AND
                                                        w."EntityAnalysisModelId" = pg_temp.seed_model_id() AND
                                                        coalesce(w."Deleted", 0) = 0
                      WHERE w."Name" = pg_temp.seed_workflow_name()
                        AND c."CaseKey" = 'AccountId'
                        AND c."CaseKeyValue" = 'ACC-S0047') c
                WHERE c.ordinal = 16)
  AND NOT EXISTS (SELECT 1 FROM "CaseAgentRun" e WHERE e."Guid" = '0cf22176-e03b-40dd-a3dd-2522194d6dfb');

INSERT INTO "CaseAgentRun" ("Guid", "TenantRegistryId", "CaseId", "RecommendedOutcomeId", "Rationale", "Evidence",
                            "FactsHash", "ModelName", "AgentDefinitionHash", "StateId", "OverrideReason", "DecidedUser",
                            "DecidedDate", "CreatedDate")
SELECT '48a86816-6786-467d-a732-d1682233d5e4',
       v_tenant,
       c."Id",
       1,
       'Case 1498 on AccountId ACC-S0019 is an open case on a sustained pattern of twelve outbound movements totalling 21,825.45 EUR between 2026-08-25 and 2026-11-03, with four distinct rule firings across structuring, a sanctions near-match, a high-risk country crossing and a mule-ring fan-out of 9,587 EUR. Several movements are in the small hours, none carries a description, and the account has no holder, counterparty or beneficiary identity at all — activity tied to places, not a person. Sixteen earlier cases of the same kind sit on this account and four of those had fraud confirmed or reported to the authorities. Nothing was held on any payment. The residual gaps — which list the near-match came from, and the absence of any identity — deepen rather than explain the picture. Escalate.',
       '["Prevailing activation rule \u0022StructuringTuned\u0022 on card payment EXE-16733, 3,912 EUR, BillingCountry EG, 2026-07-21","MuleRingFanOut fired 2026-11-03T06:40:20 on 9,587 EUR, ChannelId Transfer, BillingCountry GB, ResponseElevation Level 3","HighRiskCountryCrossing fired 2026-10-11T21:44:53 on BillingCountry KP (Far East Asia)","ThresholdSanctionsDistance fired 2026-09-08T04:22:03 with sanction FuzzyMatchDistance2JoinedName = 1","Note 2509: twelve outbound payments 2026-08-25..2026-11-03 totalling 21,825.45 EUR, several in the small hours, none with a description or reference","Note 2509: account has no holder identity (no name, DOB, address, phone, email, national identifier) and no counterparty, beneficiary or merchant on any transaction","Four of sixteen prior cases on the same account closed with fraud confirmed or reported to the authorities (cases 428, 1388, 1679, 2007)","HoldState null on all 12 journal rows \u2014 no payment stopped, held or refused"]',
       '9829db624bdf83546fd5458f656b4d9b84d2141c0de0b680f3d811b52a633b84',
       'deepseek-v4.1-flash',
       'a4f33e1c55f9c658fbddd76af0f45b4930295e6412d645e4fe38b4de713d250f',
       1,
       NULL,
       NULL,
       NULL,
       v_now + (timestamp '2026-11-22T16:39:45.411376' - timestamp '2026-11-23T08:02:12')
FROM "Case" c
WHERE c."Id" = (SELECT c."Id"
                FROM (SELECT c."Id", row_number() OVER (ORDER BY c."Id") AS ordinal
                      FROM "Case" c
                               JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid" AND
                                                        w."EntityAnalysisModelId" = pg_temp.seed_model_id() AND
                                                        coalesce(w."Deleted", 0) = 0
                      WHERE w."Name" = pg_temp.seed_workflow_name()
                        AND c."CaseKey" = 'AccountId'
                        AND c."CaseKeyValue" = 'ACC-S0019') c
                WHERE c.ordinal = 13)
  AND NOT EXISTS (SELECT 1 FROM "CaseAgentRun" e WHERE e."Guid" = '48a86816-6786-467d-a732-d1682233d5e4');

INSERT INTO "CaseAgentRun" ("Guid", "TenantRegistryId", "CaseId", "RecommendedOutcomeId", "Rationale", "Evidence",
                            "FactsHash", "ModelName", "AgentDefinitionHash", "StateId", "OverrideReason", "DecidedUser",
                            "DecidedDate", "CreatedDate")
SELECT '195db7b5-46d1-4986-93c7-379e4090e384',
       v_tenant,
       c."Id",
       0,
       'The anchor transaction (EXE-17477, EUR 4,968, Transfer, billed GB) sits in a 200-EUR band beneath a round 5,000 alongside five similar payments across five months, which is a genuine sub-threshold signature and not one isolated event. Against that, the sole adverse statement on case 1555 is a system narrative quoting no amounts, dates or counterparty, no analyst finding has been recorded, and all fifteen closed cases on this same key/value ended with a satisfactory customer explanation or a mis-tuned rule. Counterparty, beneficiary, merchant and device identity are null across every journal row, so the facts cannot settle whether this payment is suspicious or the established pattern of the account. Neither escalation nor dismissal is supported on the evidence returned.',
       '["56 journal rows; six amounts inside a ~200-EUR band under 5,000 (4968, 4714, 4933, 4816, 4912, 4818), no row at 5,000 exactly","Anchor case 1555 raised on activation rule \u0022StructuringTuned\u0022 (forced: false), responseElevation Level 2 (2.009), journal Id 17759","All 56 rows have null ToAccountId, ToAccountExternalRef, DeviceId, IP, FingerprintHash and AcquirerBankName - no counterparty identity anywhere in this case","Note 2221 (2026-07-31) is system-authored and states the run of payments was \u0022kept just below the amount that would normally prompt a check\u0022 with no count, amount, date or counterparty, and records no decision","16 cases on ACC-S0014: fifteen closed at closedStatusId=3, notes reading \u0022Customer confirmed the activity; consistent with the established pattern of the account\u0022 (9) or \u0022Threshold caught ordinary behaviour; recommend the rule is reviewed for this segment\u0022 (4)","Files/attachments [], research [], pinned transactions [] and suppression requests [] all empty on case 1555","Sanctions: sanction:FuzzyMatchDistance2JoinedName null in all 56 rows despite two ThresholdSanctionsDistance fires (EXE-6790, EXE-8354) with no readable persisted distance"]',
       '6941e92f50488b385075604b03f4206028c9e376b268417f5b197bbb0dbdb20c',
       'deepseek-v4.1-flash',
       '59b5432fc06bc2b880387940a381d3a272ea216c1a00a362eb404bffaa6627a2',
       1,
       NULL,
       NULL,
       NULL,
       v_now + (timestamp '2026-11-23T06:49:32.729483' - timestamp '2026-11-23T08:02:12')
FROM "Case" c
WHERE c."Id" = (SELECT c."Id"
                FROM (SELECT c."Id", row_number() OVER (ORDER BY c."Id") AS ordinal
                      FROM "Case" c
                               JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid" AND
                                                        w."EntityAnalysisModelId" = pg_temp.seed_model_id() AND
                                                        coalesce(w."Deleted", 0) = 0
                      WHERE w."Name" = pg_temp.seed_workflow_name()
                        AND c."CaseKey" = 'AccountId'
                        AND c."CaseKeyValue" = 'ACC-S0014') c
                WHERE c.ordinal = 12)
  AND NOT EXISTS (SELECT 1 FROM "CaseAgentRun" e WHERE e."Guid" = '195db7b5-46d1-4986-93c7-379e4090e384');

INSERT INTO "CaseAgentRun" ("Guid", "TenantRegistryId", "CaseId", "RecommendedOutcomeId", "Rationale", "Evidence",
                            "FactsHash", "ModelName", "AgentDefinitionHash", "StateId", "OverrideReason", "DecidedUser",
                            "DecidedDate", "CreatedDate")
SELECT 'eaec2c01-0afe-483e-bad8-d7e966489bcf',
       v_tenant,
       c."Id",
       0,
       'The case is open with a genuine live firing — StructuringTuned hit the window''s largest transaction (4,577.00 EUR, EXE-21941, 2026-10-05, elevation 2.181/Level 2) and RapidVelocity also fired — which points toward suspicion. But the facts do not close the question. The counter values and thresholds behind both rules are unreadable from the features lens, so it cannot be shown the activity crossed a structuring boundary rather than being a large ordinary payment. Neither firing has a benign explanation on file, yet there are no counterparties recorded, no sanctions hits, and the velocity analytics show no real burst. The single note''s 2 August ~173 EUR ATM narrative matches no journal row and is uncorroborated. No supporting record lets this be confirmed, and no documented explanation lets it be cleared.',
       '["StructuringTuned fired once on transaction 22223 / EXE-21941, 2026-10-05, 4,577.00 EUR, elevation 2.181 (Level 2) \u2014 CaseKeyJournalGet, lens rules","RapidVelocity fired once on transaction 21806 / EXE-21524, 2026-09-29, 386.00 EUR, elevation 1.457 \u2014 CaseKeyJournalGet, lens rules","No abstraction/counter/threshold columns for this key in the features lens; observed value vs threshold could not be read \u2014 CaseKeyJournalGet, lens features","All counterparty fields null on all 10 journal rows; no counterparties to scrutinise \u2014 CaseKeyJournalGet, lens payload","No sanctions distance or HTTP-adaptation columns on any of the 10 transactions \u2014 CaseKeyJournalGet, lens sanctions","Velocity shows no burst: 1-hour max 1 (ratio 1.0), 24-hour max 1 (ratio 1.0) \u2014 CaseKeyJournalAnalyticsGet","Single note (id 2222, 2026-08-02, Administrator) narrates a ~173 EUR ES ATM payment with no matching journal row and offers no benign explanation \u2014 CaseNoteListByCaseKeyValue","Attachments empty \u2014 CaseFileListByCaseKeyValue"]',
       'd93ceff92456e06d4e604bff26e2d71068ac1fa91c19b769e279e455da43a94d',
       'deepseek-v4.1-flash',
       '42911dcb809a12a40ca58f34c49390dcb3c2c37bf1a63c3820a2f5a764a29a82',
       1,
       NULL,
       NULL,
       NULL,
       v_now + (timestamp '2026-11-23T06:51:16.805648' - timestamp '2026-11-23T08:02:12')
FROM "Case" c
WHERE c."Id" = (SELECT c."Id"
                FROM (SELECT c."Id", row_number() OVER (ORDER BY c."Id") AS ordinal
                      FROM "Case" c
                               JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid" AND
                                                        w."EntityAnalysisModelId" = pg_temp.seed_model_id() AND
                                                        coalesce(w."Deleted", 0) = 0
                      WHERE w."Name" = pg_temp.seed_workflow_name()
                        AND c."CaseKey" = 'AccountId'
                        AND c."CaseKeyValue" = 'ACC-S0006') c
                WHERE c.ordinal = 27)
  AND NOT EXISTS (SELECT 1 FROM "CaseAgentRun" e WHERE e."Guid" = 'eaec2c01-0afe-483e-bad8-d7e966489bcf');

INSERT INTO "CaseAgentRun" ("Guid", "TenantRegistryId", "CaseId", "RecommendedOutcomeId", "Rationale", "Evidence",
                            "FactsHash", "ModelName", "AgentDefinitionHash", "StateId", "OverrideReason", "DecidedUser",
                            "DecidedDate", "CreatedDate")
SELECT 'e9b5b12d-61d2-44aa-aba7-fda77859a569',
       v_tenant,
       c."Id",
       0,
       'The account shows real, repeated triggers — ImpossibleTravel at elevation 2.347 on 2026-09-20, HighRiskCountryCrossing plus VolumeThresholdByAccountId at 2.877 on 2026-09-22, and HighRiskCountryCrossing at 1.805 on 2026-09-26 — and a repeat out-of-pattern foreign location (lat 39.26/lon 126.19) against a median activity point of 51.75/9.58. That supports suspicion. But the structuring characterisation rests on a single auto-generated narrative note, not analyst findings; the EUR 3,930 transfer in it cannot be tied to any journal row, six weeks earlier; there are no attachments, no payment ever held, and no sanctions result on record. Small-sample, low-confidence analytics. The facts support neither escalation nor a clean explanation.',
       '["ImpossibleTravel fired 2026-09-20 on EXE-20880, ResponseElevation 2.347 (Level 2)","HighRiskCountryCrossing \u002B VolumeThresholdByAccountId fired 2026-09-22 on EXE-20992, elevation 2.877","Journal locations 39.2605/126.1913 and 39.2621/126.2129 repeat far from account median 51.75/9.58","Case note 2223 (sourceId 2, System-generated) alleges just-under-threshold transfers billed to GB, ~EUR 3,930","No journal row ties to the EUR 3,930; analytics sample self-flagged low confidence (\u003C20 txns)","CaseFileListByCaseKeyValue returned no files; CaseHoldList caseId 1570 returned an empty array","No sanctions screening match, score or true/false positive returned by any case tool on this key pair","Case status Supervisor Review, open, locked by Carlos Mendes since 2026-08-03"]',
       '2ce002fb8add23a256503494b7a1d59f056c1100089f0a5963ac0f2ff6f889ea',
       'deepseek-v4.1-flash',
       '696f2f6495ce0ee8c7e38018d9e2cb2967976d5adf74888c314d13b7d2e12f2e',
       1,
       NULL,
       NULL,
       NULL,
       v_now + (timestamp '2026-11-23T06:52:32.871772' - timestamp '2026-11-23T08:02:12')
FROM "Case" c
WHERE c."Id" = (SELECT c."Id"
                FROM (SELECT c."Id", row_number() OVER (ORDER BY c."Id") AS ordinal
                      FROM "Case" c
                               JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid" AND
                                                        w."EntityAnalysisModelId" = pg_temp.seed_model_id() AND
                                                        coalesce(w."Deleted", 0) = 0
                      WHERE w."Name" = pg_temp.seed_workflow_name()
                        AND c."CaseKey" = 'AccountId'
                        AND c."CaseKeyValue" = 'ACC-S0017') c
                WHERE c.ordinal = 18)
  AND NOT EXISTS (SELECT 1 FROM "CaseAgentRun" e WHERE e."Guid" = 'e9b5b12d-61d2-44aa-aba7-fda77859a569');

INSERT INTO "CaseAgentRun" ("Guid", "TenantRegistryId", "CaseId", "RecommendedOutcomeId", "Rationale", "Evidence",
                            "FactsHash", "ModelName", "AgentDefinitionHash", "StateId", "OverrideReason", "DecidedUser",
                            "DecidedDate", "CreatedDate")
SELECT '8fa33480-786a-4ced-8073-2ee068929ab0',
       v_tenant,
       c."Id",
       0,
       'The case rests on a RapidVelocity activation for a 219 EUR P2P payment billed to EG, but RapidVelocity is the account''s dominant recurring rule and a prior RapidVelocity case (2083) closed with the customer confirming the activity as consistent with the account''s established pattern. Recent amount and elevation are unremarkable (percentile 57.1 and 42.9). Against that, the record carries real unexplained weight: three prior Fraudulent dispositions, an ImpossibleTravel hit (NG, 2544.5 EUR) and a sanctions fuzzy-match distance of 1 that no note addresses, plus an Automatic Escalation with no stated reason and no finding note. The file neither supports escalation nor provides a reasonable explanation yet.',
       '["Case 1574 payload: EXE-17637, AmountEUR 219, P2P, BillingCountry EG, responseElevation 1.617, prevailing rule RapidVelocity with createCase true","Note 2225 on case 1574: unusually fast run of payments; no decision reached; isFinding false","Activation journal on ACC-S0066: RapidVelocity x2, ImpossibleTravel x1 (BillingCountry NG, AmountEUR 2544.5), ThresholdSanctionsDistance x1 (FuzzyMatchDistance2JoinedName = 1), VolumeThresholdByAccountId x1","Closed case history for the key: 29 closed cases including Fraudulent ids 1834, 1396, 465","Note 1998 on closed case 2083: customer confirmed the activity; consistent with the established pattern of the account","Case event on 1574: Automatic Escalation 2026-09-26T03:46:11 with no stated reason; status Supervisor Review, open, closedStatusId 0","No payment holds (HoldState null on all journal rows) and no files or suppression requests on the pair"]',
       '53f2f37433b813b597697462da89144d9755729ddc38c3313b0a6d7f2512cfea',
       'deepseek-v4.1-flash',
       '55c8f9e050e6b1fe89790dc56d8e7d94f8a305536c8905cbe65688347a7f0b33',
       1,
       NULL,
       NULL,
       NULL,
       v_now + (timestamp '2026-11-23T06:53:33.363584' - timestamp '2026-11-23T08:02:12')
FROM "Case" c
WHERE c."Id" = (SELECT c."Id"
                FROM (SELECT c."Id", row_number() OVER (ORDER BY c."Id") AS ordinal
                      FROM "Case" c
                               JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid" AND
                                                        w."EntityAnalysisModelId" = pg_temp.seed_model_id() AND
                                                        coalesce(w."Deleted", 0) = 0
                      WHERE w."Name" = pg_temp.seed_workflow_name()
                        AND c."CaseKey" = 'AccountId'
                        AND c."CaseKeyValue" = 'ACC-S0066') c
                WHERE c.ordinal = 24)
  AND NOT EXISTS (SELECT 1 FROM "CaseAgentRun" e WHERE e."Guid" = '8fa33480-786a-4ced-8073-2ee068929ab0');

UPDATE "CaseAgentRun" o
SET "StateId" = 4
WHERE o."TenantRegistryId" = v_tenant
  AND o."StateId" = 1
  AND EXISTS (SELECT 1
              FROM "CaseAgentRun" n
              WHERE n."CaseId" = o."CaseId"
                AND n."TenantRegistryId" = v_tenant
                AND n."CreatedDate" > o."CreatedDate"
                AND n."Guid" IN ('8651eb56-225b-4652-91db-bda3264dc4f8', '07747469-1c0b-4936-a5df-d5934f387470',
                                 '0cf22176-e03b-40dd-a3dd-2522194d6dfb', '48a86816-6786-467d-a732-d1682233d5e4',
                                 '195db7b5-46d1-4986-93c7-379e4090e384', 'eaec2c01-0afe-483e-bad8-d7e966489bcf',
                                 'e9b5b12d-61d2-44aa-aba7-fda77859a569', '8fa33480-786a-4ced-8073-2ee068929ab0'));

UPDATE "Case" c
SET "QaSampleStatusId" = 2,
    "QaSampleDate"     = v_now + (timestamp '2026-11-23T06:59:41.409043' - timestamp '2026-11-23T08:02:12')
WHERE c."Id" = (SELECT c."Id"
                FROM (SELECT c."Id", row_number() OVER (ORDER BY c."Id") AS ordinal
                      FROM "Case" c
                               JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid" AND
                                                        w."EntityAnalysisModelId" = pg_temp.seed_model_id() AND
                                                        coalesce(w."Deleted", 0) = 0
                      WHERE w."Name" = pg_temp.seed_workflow_name()
                        AND c."CaseKey" = 'AccountId'
                        AND c."CaseKeyValue" = 'ACC-778') c
                WHERE c.ordinal = 1)
  AND c."QaSampleStatusId" IS DISTINCT
FROM 2;

INSERT INTO "CaseEvent" ("CaseEventTypeId", "Before", "CreatedUser", "CreatedDate", "CaseKey", "After", "CaseKeyValue",
                         "CaseId")
SELECT 29,
       NULL,
       'Administrator',
       v_now + (timestamp '2026-11-22T16:23:09.144751' - timestamp '2026-11-23T08:02:12'),
       c."CaseKey",
       '1',
       c."CaseKeyValue",
       c."Id"
FROM "Case" c
WHERE c."Id" = (SELECT c."Id"
                FROM (SELECT c."Id", row_number() OVER (ORDER BY c."Id") AS ordinal
                      FROM "Case" c
                               JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid" AND
                                                        w."EntityAnalysisModelId" = pg_temp.seed_model_id() AND
                                                        coalesce(w."Deleted", 0) = 0
                      WHERE w."Name" = pg_temp.seed_workflow_name()
                        AND c."CaseKey" = 'AccountId'
                        AND c."CaseKeyValue" = 'ACC-441') c
                WHERE c.ordinal = 1)
  AND NOT EXISTS (SELECT 1
                  FROM "CaseEvent" e
                  WHERE e."CaseId" = c."Id"
                    AND e."CaseEventTypeId" = 29
                    AND e."CreatedDate" =
                        v_now + (timestamp '2026-11-22T16:23:09.144751' - timestamp '2026-11-23T08:02:12'));

INSERT INTO "CaseEvent" ("CaseEventTypeId", "Before", "CreatedUser", "CreatedDate", "CaseKey", "After", "CaseKeyValue",
                         "CaseId")
SELECT 29,
       NULL,
       'Administrator',
       v_now + (timestamp '2026-11-22T16:23:59.660142' - timestamp '2026-11-23T08:02:12'),
       c."CaseKey",
       '2',
       c."CaseKeyValue",
       c."Id"
FROM "Case" c
WHERE c."Id" = (SELECT c."Id"
                FROM (SELECT c."Id", row_number() OVER (ORDER BY c."Id") AS ordinal
                      FROM "Case" c
                               JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid" AND
                                                        w."EntityAnalysisModelId" = pg_temp.seed_model_id() AND
                                                        coalesce(w."Deleted", 0) = 0
                      WHERE w."Name" = pg_temp.seed_workflow_name()
                        AND c."CaseKey" = 'AccountId'
                        AND c."CaseKeyValue" = 'ACC-778') c
                WHERE c.ordinal = 1)
  AND NOT EXISTS (SELECT 1
                  FROM "CaseEvent" e
                  WHERE e."CaseId" = c."Id"
                    AND e."CaseEventTypeId" = 29
                    AND e."CreatedDate" =
                        v_now + (timestamp '2026-11-22T16:23:59.660142' - timestamp '2026-11-23T08:02:12'));

INSERT INTO "CaseEvent" ("CaseEventTypeId", "Before", "CreatedUser", "CreatedDate", "CaseKey", "After", "CaseKeyValue",
                         "CaseId")
SELECT 29,
       NULL,
       'Administrator',
       v_now + (timestamp '2026-11-22T16:24:56.120217' - timestamp '2026-11-23T08:02:12'),
       c."CaseKey",
       '1',
       c."CaseKeyValue",
       c."Id"
FROM "Case" c
WHERE c."Id" = (SELECT c."Id"
                FROM (SELECT c."Id", row_number() OVER (ORDER BY c."Id") AS ordinal
                      FROM "Case" c
                               JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid" AND
                                                        w."EntityAnalysisModelId" = pg_temp.seed_model_id() AND
                                                        coalesce(w."Deleted", 0) = 0
                      WHERE w."Name" = pg_temp.seed_workflow_name()
                        AND c."CaseKey" = 'AccountId'
                        AND c."CaseKeyValue" = 'ACC-S0047') c
                WHERE c.ordinal = 16)
  AND NOT EXISTS (SELECT 1
                  FROM "CaseEvent" e
                  WHERE e."CaseId" = c."Id"
                    AND e."CaseEventTypeId" = 29
                    AND e."CreatedDate" =
                        v_now + (timestamp '2026-11-22T16:24:56.120217' - timestamp '2026-11-23T08:02:12'));

INSERT INTO "CaseEvent" ("CaseEventTypeId", "Before", "CreatedUser", "CreatedDate", "CaseKey", "After", "CaseKeyValue",
                         "CaseId")
SELECT 29,
       NULL,
       'Administrator',
       v_now + (timestamp '2026-11-22T16:39:45.424256' - timestamp '2026-11-23T08:02:12'),
       c."CaseKey",
       '1',
       c."CaseKeyValue",
       c."Id"
FROM "Case" c
WHERE c."Id" = (SELECT c."Id"
                FROM (SELECT c."Id", row_number() OVER (ORDER BY c."Id") AS ordinal
                      FROM "Case" c
                               JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid" AND
                                                        w."EntityAnalysisModelId" = pg_temp.seed_model_id() AND
                                                        coalesce(w."Deleted", 0) = 0
                      WHERE w."Name" = pg_temp.seed_workflow_name()
                        AND c."CaseKey" = 'AccountId'
                        AND c."CaseKeyValue" = 'ACC-S0019') c
                WHERE c.ordinal = 13)
  AND NOT EXISTS (SELECT 1
                  FROM "CaseEvent" e
                  WHERE e."CaseId" = c."Id"
                    AND e."CaseEventTypeId" = 29
                    AND e."CreatedDate" =
                        v_now + (timestamp '2026-11-22T16:39:45.424256' - timestamp '2026-11-23T08:02:12'));

INSERT INTO "CaseEvent" ("CaseEventTypeId", "Before", "CreatedUser", "CreatedDate", "CaseKey", "After", "CaseKeyValue",
                         "CaseId")
SELECT 29,
       NULL,
       'Administrator',
       v_now + (timestamp '2026-11-23T06:49:32.741054' - timestamp '2026-11-23T08:02:12'),
       c."CaseKey",
       '0',
       c."CaseKeyValue",
       c."Id"
FROM "Case" c
WHERE c."Id" = (SELECT c."Id"
                FROM (SELECT c."Id", row_number() OVER (ORDER BY c."Id") AS ordinal
                      FROM "Case" c
                               JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid" AND
                                                        w."EntityAnalysisModelId" = pg_temp.seed_model_id() AND
                                                        coalesce(w."Deleted", 0) = 0
                      WHERE w."Name" = pg_temp.seed_workflow_name()
                        AND c."CaseKey" = 'AccountId'
                        AND c."CaseKeyValue" = 'ACC-S0014') c
                WHERE c.ordinal = 12)
  AND NOT EXISTS (SELECT 1
                  FROM "CaseEvent" e
                  WHERE e."CaseId" = c."Id"
                    AND e."CaseEventTypeId" = 29
                    AND e."CreatedDate" =
                        v_now + (timestamp '2026-11-23T06:49:32.741054' - timestamp '2026-11-23T08:02:12'));

INSERT INTO "CaseEvent" ("CaseEventTypeId", "Before", "CreatedUser", "CreatedDate", "CaseKey", "After", "CaseKeyValue",
                         "CaseId")
SELECT 29,
       NULL,
       'Administrator',
       v_now + (timestamp '2026-11-23T06:51:16.807509' - timestamp '2026-11-23T08:02:12'),
       c."CaseKey",
       '0',
       c."CaseKeyValue",
       c."Id"
FROM "Case" c
WHERE c."Id" = (SELECT c."Id"
                FROM (SELECT c."Id", row_number() OVER (ORDER BY c."Id") AS ordinal
                      FROM "Case" c
                               JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid" AND
                                                        w."EntityAnalysisModelId" = pg_temp.seed_model_id() AND
                                                        coalesce(w."Deleted", 0) = 0
                      WHERE w."Name" = pg_temp.seed_workflow_name()
                        AND c."CaseKey" = 'AccountId'
                        AND c."CaseKeyValue" = 'ACC-S0006') c
                WHERE c.ordinal = 27)
  AND NOT EXISTS (SELECT 1
                  FROM "CaseEvent" e
                  WHERE e."CaseId" = c."Id"
                    AND e."CaseEventTypeId" = 29
                    AND e."CreatedDate" =
                        v_now + (timestamp '2026-11-23T06:51:16.807509' - timestamp '2026-11-23T08:02:12'));

INSERT INTO "CaseEvent" ("CaseEventTypeId", "Before", "CreatedUser", "CreatedDate", "CaseKey", "After", "CaseKeyValue",
                         "CaseId")
SELECT 29,
       NULL,
       'Administrator',
       v_now + (timestamp '2026-11-23T06:52:32.87356' - timestamp '2026-11-23T08:02:12'),
       c."CaseKey",
       '0',
       c."CaseKeyValue",
       c."Id"
FROM "Case" c
WHERE c."Id" = (SELECT c."Id"
                FROM (SELECT c."Id", row_number() OVER (ORDER BY c."Id") AS ordinal
                      FROM "Case" c
                               JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid" AND
                                                        w."EntityAnalysisModelId" = pg_temp.seed_model_id() AND
                                                        coalesce(w."Deleted", 0) = 0
                      WHERE w."Name" = pg_temp.seed_workflow_name()
                        AND c."CaseKey" = 'AccountId'
                        AND c."CaseKeyValue" = 'ACC-S0017') c
                WHERE c.ordinal = 18)
  AND NOT EXISTS (SELECT 1
                  FROM "CaseEvent" e
                  WHERE e."CaseId" = c."Id"
                    AND e."CaseEventTypeId" = 29
                    AND e."CreatedDate" =
                        v_now + (timestamp '2026-11-23T06:52:32.87356' - timestamp '2026-11-23T08:02:12'));

INSERT INTO "CaseEvent" ("CaseEventTypeId", "Before", "CreatedUser", "CreatedDate", "CaseKey", "After", "CaseKeyValue",
                         "CaseId")
SELECT 29,
       NULL,
       'Administrator',
       v_now + (timestamp '2026-11-23T06:53:33.36561' - timestamp '2026-11-23T08:02:12'),
       c."CaseKey",
       '0',
       c."CaseKeyValue",
       c."Id"
FROM "Case" c
WHERE c."Id" = (SELECT c."Id"
                FROM (SELECT c."Id", row_number() OVER (ORDER BY c."Id") AS ordinal
                      FROM "Case" c
                               JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid" AND
                                                        w."EntityAnalysisModelId" = pg_temp.seed_model_id() AND
                                                        coalesce(w."Deleted", 0) = 0
                      WHERE w."Name" = pg_temp.seed_workflow_name()
                        AND c."CaseKey" = 'AccountId'
                        AND c."CaseKeyValue" = 'ACC-S0066') c
                WHERE c.ordinal = 24)
  AND NOT EXISTS (SELECT 1
                  FROM "CaseEvent" e
                  WHERE e."CaseId" = c."Id"
                    AND e."CaseEventTypeId" = 29
                    AND e."CreatedDate" =
                        v_now + (timestamp '2026-11-23T06:53:33.36561' - timestamp '2026-11-23T08:02:12'));

INSERT INTO "CaseEvent" ("CaseEventTypeId", "Before", "CreatedUser", "CreatedDate", "CaseKey", "After", "CaseKeyValue",
                         "CaseId")
SELECT 30,
       '1',
       'Reviewer',
       v_now + (timestamp '2026-11-23T06:59:41.27928' - timestamp '2026-11-23T08:02:12'),
       c."CaseKey",
       NULL,
       c."CaseKeyValue",
       c."Id"
FROM "Case" c
WHERE c."Id" = (SELECT c."Id"
                FROM (SELECT c."Id", row_number() OVER (ORDER BY c."Id") AS ordinal
                      FROM "Case" c
                               JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid" AND
                                                        w."EntityAnalysisModelId" = pg_temp.seed_model_id() AND
                                                        coalesce(w."Deleted", 0) = 0
                      WHERE w."Name" = pg_temp.seed_workflow_name()
                        AND c."CaseKey" = 'AccountId'
                        AND c."CaseKeyValue" = 'ACC-441') c
                WHERE c.ordinal = 1)
  AND NOT EXISTS (SELECT 1
                  FROM "CaseEvent" e
                  WHERE e."CaseId" = c."Id"
                    AND e."CaseEventTypeId" = 30
                    AND e."CreatedDate" =
                        v_now + (timestamp '2026-11-23T06:59:41.27928' - timestamp '2026-11-23T08:02:12'));

INSERT INTO "CaseEvent" ("CaseEventTypeId", "Before", "CreatedUser", "CreatedDate", "CaseKey", "After", "CaseKeyValue",
                         "CaseId")
SELECT 31,
       '2',
       'Reviewer',
       v_now + (timestamp '2026-11-23T06:59:41.366835' - timestamp '2026-11-23T08:02:12'),
       c."CaseKey",
       'The device and card are shared with ACC-915, which was closed as fraudulent. A telephone confirmation does not explain that link, so the case stays open for a supervisor.',
       c."CaseKeyValue",
       c."Id"
FROM "Case" c
WHERE c."Id" = (SELECT c."Id"
                FROM (SELECT c."Id", row_number() OVER (ORDER BY c."Id") AS ordinal
                      FROM "Case" c
                               JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid" AND
                                                        w."EntityAnalysisModelId" = pg_temp.seed_model_id() AND
                                                        coalesce(w."Deleted", 0) = 0
                      WHERE w."Name" = pg_temp.seed_workflow_name()
                        AND c."CaseKey" = 'AccountId'
                        AND c."CaseKeyValue" = 'ACC-778') c
                WHERE c.ordinal = 1)
  AND NOT EXISTS (SELECT 1
                  FROM "CaseEvent" e
                  WHERE e."CaseId" = c."Id"
                    AND e."CaseEventTypeId" = 31
                    AND e."CreatedDate" =
                        v_now + (timestamp '2026-11-23T06:59:41.366835' - timestamp '2026-11-23T08:02:12'));

INSERT INTO "CaseEvent" ("CaseEventTypeId", "Before", "CreatedUser", "CreatedDate", "CaseKey", "After", "CaseKeyValue",
                         "CaseId")
SELECT 20,
       NULL,
       'Reviewer',
       v_now + (timestamp '2026-11-23T06:59:41.409043' - timestamp '2026-11-23T08:02:12'),
       c."CaseKey",
       '0.3',
       c."CaseKeyValue",
       c."Id"
FROM "Case" c
WHERE c."Id" = (SELECT c."Id"
                FROM (SELECT c."Id", row_number() OVER (ORDER BY c."Id") AS ordinal
                      FROM "Case" c
                               JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid" AND
                                                        w."EntityAnalysisModelId" = pg_temp.seed_model_id() AND
                                                        coalesce(w."Deleted", 0) = 0
                      WHERE w."Name" = pg_temp.seed_workflow_name()
                        AND c."CaseKey" = 'AccountId'
                        AND c."CaseKeyValue" = 'ACC-778') c
                WHERE c.ordinal = 1)
  AND NOT EXISTS (SELECT 1
                  FROM "CaseEvent" e
                  WHERE e."CaseId" = c."Id"
                    AND e."CaseEventTypeId" = 20
                    AND e."CreatedDate" =
                        v_now + (timestamp '2026-11-23T06:59:41.409043' - timestamp '2026-11-23T08:02:12'));
END
$seed$;

SELECT pg_temp.seed_done('jube-seed:Seed:SeedDemonstrationCaseNarrativesAndTriage');
