---
layout: default
title: DefaultWorkingCalendarDay
parent: Other Tables
grand_parent: Database Schema
generated: schema-constitution
---

# DefaultWorkingCalendarDay

One working period of one weekday of the template working calendar, copied into WorkingCalendarDay. Global, written only when the database is migrated.

The DefaultWorkingCalendarDay table is in the Other area of the database schema and has 10 columns.

Dynamic SQL may not read the DefaultWorkingCalendarDay table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## DefaultWorkingCalendarDay columns

```sql
CREATE TABLE "DefaultWorkingCalendarDay" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "DefaultWorkingCalendarId" integer NOT NULL,
    -- The template calendar the period belongs to.
    "DayOfWeekId" smallint NOT NULL,
    -- The weekday: 0 Sunday, 1 Monday, 2 Tuesday, 3 Wednesday, 4 Thursday, 5 Friday, 6 Saturday, the same numbering as the .NET DayOfWeek.
    "StartMinute" smallint NOT NULL,
    -- When the period starts, in minutes after local midnight, 0 to 1439. 540 is 09:00.
    "EndMinute" smallint NOT NULL,
    -- When the period ends, in minutes after local midnight, 1 to 1440 and after the start. 1020 is 17:00.
    "CreatedDate" timestamp without time zone NOT NULL,
    -- UTC. When the template row was written by the migration.
    "CreatedUser" character varying(255) NOT NULL,
    -- Always Administrator: templates are product data.
    "Deleted" smallint DEFAULT (0) NOT NULL,
    -- 0 while the period is shipped, 1 once it has been withdrawn.
    "DeletedDate" timestamp without time zone,
    -- When the period was withdrawn, in UTC.
    "DeletedUser" character varying(255),
    -- Who withdrew the period.
    CONSTRAINT "PK_DefaultWorkingCalendarDay" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_DefaultWorkingCalendarDay_DefaultWorkingCalendarId" FOREIGN KEY ("DefaultWorkingCalendarId") REFERENCES "DefaultWorkingCalendar" ("Id")
);
COMMENT ON TABLE "DefaultWorkingCalendarDay" IS 'One working period of one weekday of the template working calendar, copied into WorkingCalendarDay. Global, written only when the database is migrated.';
```

## DefaultWorkingCalendarDay indexes

```sql
CREATE INDEX "IX_DefaultWorkingCalendarDay_CalendarId" ON "DefaultWorkingCalendarDay" USING btree ("DefaultWorkingCalendarId");
```

## DefaultWorkingCalendarDay relationships

The DefaultWorkingCalendarDay table joins to these tables:

```text
"DefaultWorkingCalendarDay"."DefaultWorkingCalendarId" = "DefaultWorkingCalendar"."Id" (declared, many to one, "DefaultWorkingCalendarDay" not readable by dynamic SQL, "DefaultWorkingCalendar" not readable by dynamic SQL)
```

The diagram of the DefaultWorkingCalendarDay table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    DefaultWorkingCalendar["DefaultWorkingCalendar (not readable by dynamic SQL)"] {
        int Id PK
    }
    DefaultWorkingCalendarDay["DefaultWorkingCalendarDay (not readable by dynamic SQL)"] {
        int Id PK
        int DefaultWorkingCalendarId FK
    }
    DefaultWorkingCalendarDay }o--|| DefaultWorkingCalendar : "DefaultWorkingCalendarId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "DefaultWorkingCalendar", "DefaultWorkingCalendarDay". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## DefaultWorkingCalendarDay code

The DefaultWorkingCalendarDay table is mapped by the class `Jube.Data.Poco.DefaultWorkingCalendarDay` in `Jube.Data/Poco/DefaultWorkingCalendarDay.cs`.
