DO $seed$
DECLARE
    v_now timestamp := now() at time zone 'utc';
    v_override record;
    v_id integer;
BEGIN
    IF pg_temp.seed_skip_work('jube-seed:Seed:SeedDemonstrationFirstResponderThresholds') THEN
        RETURN;
    END IF;

    FOR v_override IN
        SELECT * FROM (VALUES
            ('Runtime.CpuShare', 90::double precision, 1::smallint,
             'The demonstration nodes run batch scoring that holds the CPU near 85 percent by design, so the alert is raised to 90.'),
            ('AskJooby.OffTrackTurns', NULL::double precision, 0::smallint,
             'Off track turns are reviewed weekly in Ask Jooby itself, so this check is switched off here.')
        ) AS o(key, value, active, note)
    LOOP
        IF EXISTS (SELECT 1 FROM "FirstResponderThresholdVersion" v WHERE v."Key" = v_override.key) THEN
            CONTINUE;
        END IF;

        INSERT INTO "FirstResponderThreshold" ("Guid", "Key", "OverrideValue", "Active", "Version", "CreatedDate",
            "CreatedUser", "UpdatedDate", "UpdatedUser")
        VALUES (gen_random_uuid(), v_override.key, v_override.value, v_override.active, 1, v_now,
            'Administrator', v_now, 'Administrator')
        RETURNING "Id" INTO v_id;

        INSERT INTO "FirstResponderThresholdVersion" ("FirstResponderThresholdId", "Key", "OverrideValue", "Active",
            "Version", "ActionId", "ChangeNote", "CreatedDate", "CreatedUser")
        VALUES (v_id, v_override.key, v_override.value, v_override.active, 1, 1, v_override.note, v_now,
            'Administrator');
    END LOOP;
END
$seed$;

SELECT pg_temp.seed_done('jube-seed:Seed:SeedDemonstrationFirstResponderThresholds');