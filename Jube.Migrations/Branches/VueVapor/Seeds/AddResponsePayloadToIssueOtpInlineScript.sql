UPDATE "EntityAnalysisInlineScript"
SET "Code" = replace("Code", 'Public Property OTP As String',
                     '<ResponsePayload> Public Property OTP As String')
WHERE "Name" = 'Issue OTP'
  AND md5("Code") = '468d4f9e2cc1e737f376d5c65dd5006a';

SELECT pg_temp.seed_done('jube-seed:Seed:AddResponsePayloadToIssueOtpInlineScript');
