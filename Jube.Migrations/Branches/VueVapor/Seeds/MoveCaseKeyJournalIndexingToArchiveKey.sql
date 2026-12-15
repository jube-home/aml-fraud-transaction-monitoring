UPDATE "Case" c
SET "RiskLaneId"                = l."LaneId",
    "RiskPriority"              = l."Priority",
    "RiskLikelihoodProbability" = l."LikelihoodProbability",
    "RiskNextDeadlineDate"      = l."NextDeadlineDate",
    "RiskValue"                 = (l."ImpactComponentsJson" ->> 'value')::double precision, "RiskSequence" = l."Sequence"
FROM (SELECT DISTINCT ON (a."CaseId") a.* FROM "CaseRiskAssessment" a ORDER BY a."CaseId", a."Sequence" DESC) l
WHERE l."CaseId" = c."Id" AND c."RiskSequence" IS DISTINCT
FROM l."Sequence";
