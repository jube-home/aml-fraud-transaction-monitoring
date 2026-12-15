INSERT INTO seedproof.allowed (table_name, column_name, why)
VALUES ('VisualisationRegistryParameter', 'Name',
        'The token name rewrite of DatabaseMigration (StoredTokenNameData), approved by the owner on 2026-12-09, stores the names of the parameters of version 1 as the token tile SQL uses (Percentage Contribution Greater Than becomes Percentage_Contribution_Greater_Than), which is the name the tiles already bound to; a seed never writes the column.'),
       ('PermissionSpecification', 'Name',
        'The permission catalogue is platform-owned reference data that no person edits (there is no screen or API for it). The migration renames id 26 to "Read Write Reprocessing Rule", and renames ids 42 and 43 (the retired OpenTelemetry landlord permissions) to "Deleted - no effect (...)". Both are conversions that reach every row by id, whoever owns the database.'),
       ('EntityAnalysisInlineScript', 'Code',
        'The seed script AddResponsePayloadToIssueOtpInlineScript adds the ResponsePayload attribute to the shipped Issue OTP script. It updates the row only where md5 of the code equals the md5 of the code the baseline shipped, so a script a person has changed is never touched; the row therefore differs from its before image exactly when it was still as shipped.');

INSERT INTO seedproof.pending_by_design (table_name, row_guid, why)
SELECT x.table_name, md5('jube-seed:' || x.table_name || ':' || m.name || '/' || x.natural_key)::uuid, x.why
FROM (VALUES ('EntityAnalysisModelActivationRule', 'RapidVelocityTightenedShadow',
              'Seeded with a submitted change awaiting a checker: the current version has no approval and the earlier approved version is the one the engine runs, so the approvals queue and the version history have a pending item to show.'),
             ('EntityAnalysisModelActivationRule', 'ImpossibleTravel',
              'Seeded with a submitted change awaiting a checker: the current version has no approval and the earlier approved version is the one the engine runs, so the approvals queue and the version history have a pending item to show.'),
             ('EntityAnalysisModelListValue', 'IPDenyList/203.0.113.77',
              'Seeded as an addition awaiting approval so the approvals queue has a pending list value; the engine does not load it until a checker approves it, which is the behaviour being demonstrated.'),
             ('EntityAnalysisModelListValue', 'WatchedAccounts/ACC-300',
              'Seeded as an addition awaiting approval so the approvals queue has a pending list value; the engine does not load it until a checker approves it, which is the behaviour being demonstrated.'),
             ('EntityAnalysisModelDictionaryKvp', 'VolumeThresholdByAccountId/CASH-BRANCH-07',
              'Seeded as an addition awaiting approval so the approvals queue has a pending dictionary value; the engine does not load it until a checker approves it, which is the behaviour being demonstrated.'),
             ('EntityAnalysisModelActivationRuleOverride', 'RapidVelocity/ACC-S0117',
              'Seeded as a Suppress override awaiting approval so the Override page and the approvals queue have a pending override; the engine does not apply it until a checker approves it, which is the behaviour being demonstrated.')) AS x(table_name, natural_key, why)
         CROSS JOIN (VALUES ('Detailed Account Financial Transactions'),
                            ('Detailed Account Financial Transactions (Demonstration)')) AS m(name);

INSERT INTO seedproof.allowed_counts (table_name, why)
VALUES ('LocalCacheInstance',
        'Written by the application itself: one row per start of the in-process cache. The "already seeded" state boots the application a second time, so the count rises by design and no seed writes it.'),
       ('LocalCacheInstanceKey',
        'Written by the application itself: per-key statistics of the in-process cache, sampled while the application runs.'),
       ('LocalCacheInstanceLru',
        'Written by the application itself: periodic samples of the in-process cache accounting.'),
       ('BackgroundJobPerformanceCounter',
        'Written by the application itself: one row per background job per node per minute while it runs.'),
       ('BackgroundQueuePerformanceCounter',
        'Written by the application itself: one row per queue gauge per node per minute while it runs.'),
       ('DynamicSqlPerformanceCounter',
        'Written by the application itself: per-consumer counters of dynamic SQL, written when there was activity.'),
       ('CaseKeyJournalPeer',
        'Derived by the application''s case key journal background job from case data on each run; no seed or migration writes it.'),
       ('GraphCommunity',
        'Derived by the application''s community detection background job on each run; no seed or migration writes it.');
