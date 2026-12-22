---
layout: default
title: WorkingCalendarDay
parent: Process Tables
grand_parent: Database Schema
generated: schema-constitution
---

# WorkingCalendarDay

One working period of one weekday in a working calendar. A weekday with no row is not a working day, and a weekday may have several rows, for example a morning and an afternoon either side of a break.

The WorkingCalendarDay table is in the Process area of the database schema and has 9 columns.

Dynamic SQL may not read the WorkingCalendarDay table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## WorkingCalendarDay columns

```sql
CREATE TABLE "WorkingCalendarDay" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "WorkingCalendarId" integer NOT NULL,
    -- The working calendar the period belongs to.
    "DayOfWeekId" smallint NOT NULL,
    -- The weekday: 0 Sunday, 1 Monday, 2 Tuesday, 3 Wednesday, 4 Thursday, 5 Friday, 6 Saturday, the same numbering as the .NET DayOfWeek.
    "StartMinute" smallint NOT NULL,
    -- When the period starts, in minutes after local midnight in the calendar's time zone, 0 to 1439. 540 is 09:00.
    "EndMinute" smallint NOT NULL,
    -- When the period ends, in minutes after local midnight in the calendar's time zone, 1 to 1440 and after the start. 1020 is 17:00.
    "Deleted" smallint DEFAULT (0) NOT NULL,
    -- 0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.
    "DeletedDate" timestamp without time zone,
    -- When the row was logically deleted, in UTC.
    "DeletedUser" character varying(255),
    -- The user who logically deleted the row, or the user who ran the Preservation import that cleared it.
    "ImportId" integer,
    -- The Preservation import that logically deleted the row as the first step of replacing the tenant's process configuration, or that created it, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.
    CONSTRAINT "PK_WorkingCalendarDay" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "WorkingCalendarDay" IS 'One working period of one weekday in a working calendar. A weekday with no row is not a working day, and a weekday may have several rows, for example a morning and an afternoon either side of a break.';
```

## WorkingCalendarDay indexes

```sql
CREATE INDEX "IX_WorkingCalendarDay_Calendar" ON "WorkingCalendarDay" USING btree ("WorkingCalendarId");
```

## WorkingCalendarDay relationships

The WorkingCalendarDay table joins to these tables:

```text
"WorkingCalendarDay"."ImportId" = "Import"."Id" (by name, many to zero or one, "WorkingCalendarDay" not readable by dynamic SQL)
"WorkingCalendarDay"."WorkingCalendarId" = "WorkingCalendar"."Id" (by name, many to one, "WorkingCalendarDay" not readable by dynamic SQL, "WorkingCalendar" not readable by dynamic SQL)
```

The diagram of the WorkingCalendarDay table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    Import {
        int Id PK
    }
    WorkingCalendar["WorkingCalendar (not readable by dynamic SQL)"] {
        int Id PK
    }
    WorkingCalendarDay["WorkingCalendarDay (not readable by dynamic SQL)"] {
        int Id PK
        int WorkingCalendarId
        int ImportId
    }
    WorkingCalendarDay }o..o| Import : "ImportId = Id, by name, not readable by dynamic SQL"
    WorkingCalendarDay }o..|| WorkingCalendar : "WorkingCalendarId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "WorkingCalendar", "WorkingCalendarDay". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## WorkingCalendarDay code

The WorkingCalendarDay table is mapped by the class `Jube.Data.Poco.WorkingCalendarDay` in `Jube.Data/Poco/WorkingCalendarDay.cs`.
