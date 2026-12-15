-- The whitelist of writes the version 2 migration may make to rows that already exist, accepted by the owner on 2026-12-08
-- (decision 2 of the non-invasive migration plan). One entry per column, with the W number of the plan and the reason. The
-- predicate is evaluated over b (the row before, jsonb) and a (the row after, jsonb); an entry excuses a change only where it
-- holds. Anything not listed here, on a row a client owns, is a violation.
INSERT INTO seedproof.upgrade_allowed (table_name, column_name, predicate, w, why)
VALUES ('EntityAnalysisModelActivationRule', 'ResponseElevation',
        $p$round((b ->> 'ResponseElevation'):: numeric) = (a ->> 'ResponseElevation')::numeric$p$, 'W1',
        'Response elevations become whole levels that map onto the new elevation ranges. A fractional elevation is rounded half up (2.5 becomes 3); the preflight lists every rule it reaches. Owner decision 5 (a).'),
       ('EntityAnalysisModelActivationRuleVersion', 'ResponseElevation',
        $p$round((b ->> 'ResponseElevation'):: numeric) = (a ->> 'ResponseElevation')::numeric$p$, 'W1',
        'The version rows of activation rules carry the same rounding as the rules themselves. Owner decision 5 (a).'),
       ('VisualisationRegistryDatasource', 'IncludeGrid',
        $p$(b ->> 'IncludeGrid') IS NULL OR (b ->> 'IncludeGrid') = '0' $p$, 'W2',
        'A datasource with no display kind is shown as a grid, which is how version 1 rendered it; the column records what version 1 did implicitly.'),
       ('VisualisationRegistryDatasourceVersion', 'IncludeGrid',
        $p$(b ->> 'IncludeGrid') IS NULL OR (b ->> 'IncludeGrid') = '0' $p$, 'W2',
        'The version rows of datasources carry the same display kind as the datasource.'),
       ('SanctionEntrySource', 'HttpLocation', $p$b ->> 'Name' = 'BOE' $p$, 'W3',
        'The Bank of England list moved to a new address. Updated only where the address is still the one version 1 shipped (narrowed by fix F15), so an address a client changed is never touched.'),
       ('SanctionEntrySource', '*', $p$b ->> 'Name' IN ('BOE', 'SDN ALT') $p$, 'W4',
        'The stock mappings of the United Kingdom list and the alternate names list were wrong; corrected only where the mapping is still the stock one, so their entries load correctly.'),
       ('SanctionEntry', 'Deleted', $p$true$p$, 'W4',
        'Entries loaded under the wrong stock mapping of the United Kingdom and alternate names lists are logically deleted so they reload under the corrected mapping; nothing is physically removed.'),
       ('SanctionEntry', 'DeletedDate', $p$true$p$, 'W4', 'Stamped with the logical deletion above.'),
       ('SanctionEntry', 'DeletedUser', $p$true$p$, 'W4', 'Stamped with the logical deletion above.'),
       ('SanctionEntry', 'SanctionEntryHash', $p$true$p$, 'W5',
        'Entry hashes are rekeyed from MD5 to SHA-256; the hash is an internal de-duplication key that no client reads.'),
       ('HttpResponseHeader', 'Value',
        $p$b ->> 'Header' = 'Content-Security-Policy' AND b ->> 'Value' = 'default-src ''self''; script-src ''self'' ''unsafe-inline'' ''unsafe-eval''; style-src ''self'' ''unsafe-inline''; img-src ''self'' data: https://*.tile.openstreetmap.org; font-src ''self'' data:; frame-ancestors ''none''; base-uri ''self''; form-action ''self''' $p$,
        'W6',
        'The stock content security policy is tightened; replaced only where the value is still the one version 1 shipped.'),
       ('DictionaryEvalExpression', 'Expression', $p$b ->> 'Name' = 'IsGmailEmail' $p$, 'W7',
        'The stock IsGmailEmail expression was inverted in version 1 (it answered true for addresses that are not Gmail); corrected only where it is still the stock text.'),
       ('PermissionSpecification', 'Name', $p$(b ->> 'Id')::integer IN (26, 42, 43)$p$, 'W8',
        'Platform reference data with no screen or API: id 26 is renamed for the reprocessing split; 42 and 43, the retired telemetry permissions, are named as having no effect.'),
       ('ArchiveKey', 'ProcessingTypeId',
        $p$(b ->> 'ProcessingTypeId')::integer = 5 AND (a ->> 'ProcessingTypeId')::integer = 13$p$, 'W10',
        'Keys written by TTL counters are retyped from 5 to 13 so the new archive key index tells them apart from search keys; the value and the entry are unchanged.'),
       ('ArchiveKey', 'Deleted', $p$true$p$, 'W10',
        'A duplicate (entry, key) row is logically deleted, keeping the row, so the new unique index can be built; the surviving row holds the same value.'),
       ('ArchiveKey', 'DeletedDate', $p$true$p$, 'W10', 'Stamped with the logical deletion above.'),
       ('EntityAnalysisModelRequestXpath', 'Name', $p$(a ->> 'Name') = regexp_replace(
               CASE WHEN btrim(b ->> 'Name') ~ '^[0-9]' THEN '_' ELSE '' END || btrim(b ->> 'Name'), '[^[:alnum:]_]',
               '_', 'g') OR (a ->> 'Name') ~ '__dup_[0-9]+(_[0-9]+)?_$'$p$, 'W11',
        'The token name rewrite of DatabaseMigration (StoredTokenNameData) stores the name as the token that rule code and the response use (owner decision 2026-12-09, a small rewrite to close the gap): characters other than letters, digits and underscore become underscore, and a name whose token another live record of its scope already holds takes the suffix of its Id.'),
       ('EntityAnalysisModelAbstractionRule', 'Name', $p$(a ->> 'Name') = regexp_replace(
               CASE WHEN btrim(b ->> 'Name') ~ '^[0-9]' THEN '_' ELSE '' END || btrim(b ->> 'Name'), '[^[:alnum:]_]',
               '_', 'g') OR (a ->> 'Name') ~ '__dup_[0-9]+(_[0-9]+)?_$'$p$, 'W11',
        'The token name rewrite of DatabaseMigration (StoredTokenNameData) stores the name as the token that rule code and the response use (owner decision 2026-12-09, a small rewrite to close the gap): characters other than letters, digits and underscore become underscore, and a name whose token another live record of its scope already holds takes the suffix of its Id.'),
       ('EntityAnalysisModelAbstractionCalculation', 'Name', $p$(a ->> 'Name') = regexp_replace(
               CASE WHEN btrim(b ->> 'Name') ~ '^[0-9]' THEN '_' ELSE '' END || btrim(b ->> 'Name'), '[^[:alnum:]_]',
               '_', 'g') OR (a ->> 'Name') ~ '__dup_[0-9]+(_[0-9]+)?_$'$p$, 'W11',
        'The token name rewrite of DatabaseMigration (StoredTokenNameData) stores the name as the token that rule code and the response use (owner decision 2026-12-09, a small rewrite to close the gap): characters other than letters, digits and underscore become underscore, and a name whose token another live record of its scope already holds takes the suffix of its Id.'),
       ('EntityAnalysisModelActivationRule', 'Name', $p$(a ->> 'Name') = regexp_replace(
               CASE WHEN btrim(b ->> 'Name') ~ '^[0-9]' THEN '_' ELSE '' END || btrim(b ->> 'Name'), '[^[:alnum:]_]',
               '_', 'g') OR (a ->> 'Name') ~ '__dup_[0-9]+(_[0-9]+)?_$'$p$, 'W11',
        'The token name rewrite of DatabaseMigration (StoredTokenNameData) stores the name as the token that rule code and the response use (owner decision 2026-12-09, a small rewrite to close the gap): characters other than letters, digits and underscore become underscore, and a name whose token another live record of its scope already holds takes the suffix of its Id.'),
       ('EntityAnalysisModelInlineFunction', 'Name', $p$(a ->> 'Name') = regexp_replace(
               CASE WHEN btrim(b ->> 'Name') ~ '^[0-9]' THEN '_' ELSE '' END || btrim(b ->> 'Name'), '[^[:alnum:]_]',
               '_', 'g') OR (a ->> 'Name') ~ '__dup_[0-9]+(_[0-9]+)?_$'$p$, 'W11',
        'The token name rewrite of DatabaseMigration (StoredTokenNameData) stores the name as the token that rule code and the response use (owner decision 2026-12-09, a small rewrite to close the gap): characters other than letters, digits and underscore become underscore, and a name whose token another live record of its scope already holds takes the suffix of its Id.'),
       ('EntityAnalysisModelTag', 'Name', $p$(a ->> 'Name') = regexp_replace(
               CASE WHEN btrim(b ->> 'Name') ~ '^[0-9]' THEN '_' ELSE '' END || btrim(b ->> 'Name'), '[^[:alnum:]_]',
               '_', 'g') OR (a ->> 'Name') ~ '__dup_[0-9]+(_[0-9]+)?_$'$p$, 'W11',
        'The token name rewrite of DatabaseMigration (StoredTokenNameData) stores the name as the token that rule code and the response use (owner decision 2026-12-09, a small rewrite to close the gap): characters other than letters, digits and underscore become underscore, and a name whose token another live record of its scope already holds takes the suffix of its Id.'),
       ('EntityAnalysisModelTtlCounter', 'Name', $p$(a ->> 'Name') = regexp_replace(
               CASE WHEN btrim(b ->> 'Name') ~ '^[0-9]' THEN '_' ELSE '' END || btrim(b ->> 'Name'), '[^[:alnum:]_]',
               '_', 'g') OR (a ->> 'Name') ~ '__dup_[0-9]+(_[0-9]+)?_$'$p$, 'W11',
        'The token name rewrite of DatabaseMigration (StoredTokenNameData) stores the name as the token that rule code and the response use (owner decision 2026-12-09, a small rewrite to close the gap): characters other than letters, digits and underscore become underscore, and a name whose token another live record of its scope already holds takes the suffix of its Id.'),
       ('EntityAnalysisModelSanction', 'Name', $p$(a ->> 'Name') = regexp_replace(
               CASE WHEN btrim(b ->> 'Name') ~ '^[0-9]' THEN '_' ELSE '' END || btrim(b ->> 'Name'), '[^[:alnum:]_]',
               '_', 'g') OR (a ->> 'Name') ~ '__dup_[0-9]+(_[0-9]+)?_$'$p$, 'W11',
        'The token name rewrite of DatabaseMigration (StoredTokenNameData) stores the name as the token that rule code and the response use (owner decision 2026-12-09, a small rewrite to close the gap): characters other than letters, digits and underscore become underscore, and a name whose token another live record of its scope already holds takes the suffix of its Id.'),
       ('EntityAnalysisModelHttpAdaptation', 'Name', $p$(a ->> 'Name') = regexp_replace(
               CASE WHEN btrim(b ->> 'Name') ~ '^[0-9]' THEN '_' ELSE '' END || btrim(b ->> 'Name'), '[^[:alnum:]_]',
               '_', 'g') OR (a ->> 'Name') ~ '__dup_[0-9]+(_[0-9]+)?_$'$p$, 'W11',
        'The token name rewrite of DatabaseMigration (StoredTokenNameData) stores the name as the token that rule code and the response use (owner decision 2026-12-09, a small rewrite to close the gap): characters other than letters, digits and underscore become underscore, and a name whose token another live record of its scope already holds takes the suffix of its Id.'),
       ('EntityAnalysisModelList', 'Name', $p$(a ->> 'Name') = regexp_replace(
               CASE WHEN btrim(b ->> 'Name') ~ '^[0-9]' THEN '_' ELSE '' END || btrim(b ->> 'Name'), '[^[:alnum:]_]',
               '_', 'g') OR (a ->> 'Name') ~ '__dup_[0-9]+(_[0-9]+)?_$'$p$, 'W11',
        'The token name rewrite of DatabaseMigration (StoredTokenNameData) stores the name as the token that rule code and the response use (owner decision 2026-12-09, a small rewrite to close the gap): characters other than letters, digits and underscore become underscore, and a name whose token another live record of its scope already holds takes the suffix of its Id.'),
       ('EntityAnalysisModelDictionary', 'Name', $p$(a ->> 'Name') = regexp_replace(
               CASE WHEN btrim(b ->> 'Name') ~ '^[0-9]' THEN '_' ELSE '' END || btrim(b ->> 'Name'), '[^[:alnum:]_]',
               '_', 'g') OR (a ->> 'Name') ~ '__dup_[0-9]+(_[0-9]+)?_$'$p$, 'W11',
        'The token name rewrite of DatabaseMigration (StoredTokenNameData) stores the name as the token that rule code and the response use (owner decision 2026-12-09, a small rewrite to close the gap): characters other than letters, digits and underscore become underscore, and a name whose token another live record of its scope already holds takes the suffix of its Id.'),
       ('ExhaustiveSearchInstance', 'Name', $p$(a ->> 'Name') = regexp_replace(
               CASE WHEN btrim(b ->> 'Name') ~ '^[0-9]' THEN '_' ELSE '' END || btrim(b ->> 'Name'), '[^[:alnum:]_]',
               '_', 'g') OR (a ->> 'Name') ~ '__dup_[0-9]+(_[0-9]+)?_$'$p$, 'W11',
        'The token name rewrite of DatabaseMigration (StoredTokenNameData) stores the name as the token that rule code and the response use (owner decision 2026-12-09, a small rewrite to close the gap): characters other than letters, digits and underscore become underscore, and a name whose token another live record of its scope already holds takes the suffix of its Id.'),
       ('AdvancedAnalyticsInstance', 'Name', $p$(a ->> 'Name') = regexp_replace(
               CASE WHEN btrim(b ->> 'Name') ~ '^[0-9]' THEN '_' ELSE '' END || btrim(b ->> 'Name'), '[^[:alnum:]_]',
               '_', 'g') OR (a ->> 'Name') ~ '__dup_[0-9]+(_[0-9]+)?_$'$p$, 'W11',
        'The token name rewrite of DatabaseMigration (StoredTokenNameData) stores the name as the token that rule code and the response use (owner decision 2026-12-09, a small rewrite to close the gap): characters other than letters, digits and underscore become underscore, and a name whose token another live record of its scope already holds takes the suffix of its Id.'),
       ('CaseWorkflowXPath', 'Name', $p$(a ->> 'Name') = regexp_replace(
               CASE WHEN btrim(b ->> 'Name') ~ '^[0-9]' THEN '_' ELSE '' END || btrim(b ->> 'Name'), '[^[:alnum:]_]',
               '_', 'g') OR (a ->> 'Name') ~ '__dup_[0-9]+(_[0-9]+)?_$'$p$, 'W11',
        'The token name rewrite of DatabaseMigration (StoredTokenNameData) stores the name as the token that rule code and the response use (owner decision 2026-12-09, a small rewrite to close the gap): characters other than letters, digits and underscore become underscore, and a name whose token another live record of its scope already holds takes the suffix of its Id.'),
       ('VisualisationRegistryParameter', 'Name', $p$(a ->> 'Name') = regexp_replace(
               CASE WHEN btrim(b ->> 'Name') ~ '^[0-9]' THEN '_' ELSE '' END || btrim(b ->> 'Name'), '[^[:alnum:]_]',
               '_', 'g') OR (a ->> 'Name') ~ '__dup_[0-9]+(_[0-9]+)?_$'$p$, 'W11',
        'The token name rewrite of DatabaseMigration (StoredTokenNameData) stores the name as the token that rule code and the response use (owner decision 2026-12-09, a small rewrite to close the gap): characters other than letters, digits and underscore become underscore, and a name whose token another live record of its scope already holds takes the suffix of its Id.'),
       ('EntityAnalysisModelAbstractionRule', 'SearchKey', $p$(a ->> 'SearchKey') = regexp_replace(
               CASE WHEN btrim(b ->> 'SearchKey') ~ '^[0-9]' THEN '_' ELSE '' END || btrim(b ->> 'SearchKey'),
               '[^[:alnum:]_]', '_', 'g') $p$, 'W11',
        'The token name rewrite of DatabaseMigration (StoredTokenNameData) stores a field that names another name as the token of that name (owner decision 2026-12-09, a small rewrite to close the gap), so a name typed with a space or another character matches the field it names.'),
       ('EntityAnalysisModelActivationRule', 'OverrideKey', $p$(a ->> 'OverrideKey') = regexp_replace(
               CASE WHEN btrim(b ->> 'OverrideKey') ~ '^[0-9]' THEN '_' ELSE '' END || btrim(b ->> 'OverrideKey'),
               '[^[:alnum:]_]', '_', 'g') $p$, 'W11',
        'The token name rewrite of DatabaseMigration (StoredTokenNameData) stores a field that names another name as the token of that name (owner decision 2026-12-09, a small rewrite to close the gap), so a name typed with a space or another character matches the field it names.'),
       ('EntityAnalysisModelActivationRule', 'CaseKey', $p$(a ->> 'CaseKey') = regexp_replace(
               CASE WHEN btrim(b ->> 'CaseKey') ~ '^[0-9]' THEN '_' ELSE '' END || btrim(b ->> 'CaseKey'),
               '[^[:alnum:]_]', '_', 'g') $p$, 'W11',
        'The token name rewrite of DatabaseMigration (StoredTokenNameData) stores a field that names another name as the token of that name (owner decision 2026-12-09, a small rewrite to close the gap), so a name typed with a space or another character matches the field it names.'),
       ('EntityAnalysisModelActivationRule', 'ResponseElevationKey', $p$(a ->> 'ResponseElevationKey') = regexp_replace(
               CASE WHEN btrim(b ->> 'ResponseElevationKey') ~ '^[0-9]' THEN '_' ELSE '' END ||
               btrim(b ->> 'ResponseElevationKey'), '[^[:alnum:]_]', '_', 'g') $p$, 'W11',
        'The token name rewrite of DatabaseMigration (StoredTokenNameData) stores a field that names another name as the token of that name (owner decision 2026-12-09, a small rewrite to close the gap), so a name typed with a space or another character matches the field it names.'),
       ('EntityAnalysisModelTtlCounter', 'TtlCounterDataName', $p$(a ->> 'TtlCounterDataName') = regexp_replace(
               CASE WHEN btrim(b ->> 'TtlCounterDataName') ~ '^[0-9]' THEN '_' ELSE '' END ||
               btrim(b ->> 'TtlCounterDataName'), '[^[:alnum:]_]', '_', 'g') $p$, 'W11',
        'The token name rewrite of DatabaseMigration (StoredTokenNameData) stores a field that names another name as the token of that name (owner decision 2026-12-09, a small rewrite to close the gap), so a name typed with a space or another character matches the field it names.'),
       ('EntityAnalysisModelTtlCounter', 'TtlCounterDataValue', $p$(a ->> 'TtlCounterDataValue') = regexp_replace(
               CASE WHEN btrim(b ->> 'TtlCounterDataValue') ~ '^[0-9]' THEN '_' ELSE '' END ||
               btrim(b ->> 'TtlCounterDataValue'), '[^[:alnum:]_]', '_', 'g') $p$, 'W11',
        'The token name rewrite of DatabaseMigration (StoredTokenNameData) stores a field that names another name as the token of that name (owner decision 2026-12-09, a small rewrite to close the gap), so a name typed with a space or another character matches the field it names.'),
       ('EntityAnalysisModelSanction', 'MultipartStringDataName', $p$(a ->> 'MultipartStringDataName') = regexp_replace(
               CASE WHEN btrim(b ->> 'MultipartStringDataName') ~ '^[0-9]' THEN '_' ELSE '' END ||
               btrim(b ->> 'MultipartStringDataName'), '[^[:alnum:]_]', '_', 'g') $p$, 'W11',
        'The token name rewrite of DatabaseMigration (StoredTokenNameData) stores a field that names another name as the token of that name (owner decision 2026-12-09, a small rewrite to close the gap), so a name typed with a space or another character matches the field it names.'),
       ('EntityAnalysisModelDictionary', 'DataName', $p$(a ->> 'DataName') = regexp_replace(
               CASE WHEN btrim(b ->> 'DataName') ~ '^[0-9]' THEN '_' ELSE '' END || btrim(b ->> 'DataName'),
               '[^[:alnum:]_]', '_', 'g') $p$, 'W11',
        'The token name rewrite of DatabaseMigration (StoredTokenNameData) stores a field that names another name as the token of that name (owner decision 2026-12-09, a small rewrite to close the gap), so a name typed with a space or another character matches the field it names.'),
       ('EntityAnalysisModelOverride', 'OverrideKey', $p$(a ->> 'OverrideKey') = regexp_replace(
               CASE WHEN btrim(b ->> 'OverrideKey') ~ '^[0-9]' THEN '_' ELSE '' END || btrim(b ->> 'OverrideKey'),
               '[^[:alnum:]_]', '_', 'g') $p$, 'W11',
        'The token name rewrite of DatabaseMigration (StoredTokenNameData) stores a field that names another name as the token of that name (owner decision 2026-12-09, a small rewrite to close the gap), so a name typed with a space or another character matches the field it names.'),
       ('EntityAnalysisModelActivationRuleOverride', 'OverrideKey', $p$(a ->> 'OverrideKey') = regexp_replace(
               CASE WHEN btrim(b ->> 'OverrideKey') ~ '^[0-9]' THEN '_' ELSE '' END || btrim(b ->> 'OverrideKey'),
               '[^[:alnum:]_]', '_', 'g') $p$, 'W11',
        'The token name rewrite of DatabaseMigration (StoredTokenNameData) stores a field that names another name as the token of that name (owner decision 2026-12-09, a small rewrite to close the gap), so a name typed with a space or another character matches the field it names.'),
       ('EntityAnalysisModelGatewayRule', 'Name',
        $p$b ->> 'Name' = 'CurrencyAmountAllGreaterThan0.' AND a ->> 'Name' = 'CurrencyAmountAllGreaterThan0_' $p$,
        'W11',
        'The token name rewrite of DatabaseMigration (StoredTokenNameData) renames the seeded gateway rule of the example model so its name is a token, and the seeds look for it under the new name (owner decision 2026-12-09); renamed only where it still carries the name version 1 shipped.');

INSERT INTO seedproof.upgrade_type_allowed (table_name, column_name, why)
VALUES ('EntityAnalysisModelActivationRule', 'ResponseElevation', 'Becomes an integer level (W1).'),
       ('EntityAnalysisModelActivationRuleVersion', 'ResponseElevation', 'Becomes an integer level (W1).');
