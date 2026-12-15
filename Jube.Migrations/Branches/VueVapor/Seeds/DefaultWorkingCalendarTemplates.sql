INSERT INTO "DefaultWorkingCalendar" ("Guid", "Key", "TimeZoneId", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('2d0f4cee-54e7-bcb5-d7c0-b7240a4c8893', 'Standard', 'UTC', now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultWorkingCalendarDay" ("DefaultWorkingCalendarId", "DayOfWeekId", "StartMinute", "EndMinute",
                                         "CreatedDate", "CreatedUser", "Deleted")
SELECT c."Id", d."DayOfWeekId", 540, 1020, now() at time zone 'utc', 'Administrator', 0
FROM "DefaultWorkingCalendar" c
         CROSS JOIN (VALUES (1), (2), (3), (4), (5)) AS d("DayOfWeekId")
WHERE c."Key" = 'Standard'
ORDER BY d."DayOfWeekId";
