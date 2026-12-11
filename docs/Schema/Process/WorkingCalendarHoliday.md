---
layout: default
title: WorkingCalendarHoliday
parent: Process Tables
grand_parent: Database Schema
generated: schema-constitution
---

# WorkingCalendarHoliday

A whole day on which a working calendar does not work, whatever the weekday. The date is a local calendar date in the time zone of the calendar.

The WorkingCalendarHoliday table is in the Process area of the database schema and has 8 columns.

Dynamic SQL may not read the WorkingCalendarHoliday table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## WorkingCalendarHoliday columns

```sql
CREATE TABLE "WorkingCalendarHoliday" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "WorkingCalendarId" integer NOT NULL,
    -- The working calendar the holiday belongs to.
    "HolidayDate" date NOT NULL,
    -- The local calendar date, in the calendar's time zone, on which nobody works.
    "Name" character varying(200) NOT NULL,
    -- What the holiday is called, such as Christmas Day. For people only.
    "Deleted" smallint DEFAULT (0) NOT NULL,
    -- 0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.
    "DeletedDate" timestamp without time zone,
    -- When the row was logically deleted, in UTC.
    "DeletedUser" character varying(255),
    -- The user who logically deleted the row, or the user who ran the Preservation import that cleared it.
    "ImportId" integer,
    -- The Preservation import that logically deleted the row as the first step of replacing the tenant's process configuration, or that created it, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.
    CONSTRAINT "PK_WorkingCalendarHoliday" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "WorkingCalendarHoliday" IS 'A whole day on which a working calendar does not work, whatever the weekday. The date is a local calendar date in the time zone of the calendar.';
```

## WorkingCalendarHoliday indexes

```sql
CREATE UNIQUE INDEX "UX_WorkingCalendarHoliday_Calendar_Date" ON "WorkingCalendarHoliday" USING btree ("WorkingCalendarId", "HolidayDate") WHERE "Deleted" = 0;
```

## WorkingCalendarHoliday relationships

The WorkingCalendarHoliday table joins to these tables:

```text
"WorkingCalendarHoliday"."ImportId" = "Import"."Id" (by name, many to zero or one, "WorkingCalendarHoliday" not readable by dynamic SQL)
"WorkingCalendarHoliday"."WorkingCalendarId" = "WorkingCalendar"."Id" (by name, many to one, "WorkingCalendarHoliday" not readable by dynamic SQL, "WorkingCalendar" not readable by dynamic SQL)
```

The diagram of the WorkingCalendarHoliday table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    Import {
        int Id PK
    }
    WorkingCalendar["WorkingCalendar (not readable by dynamic SQL)"] {
        int Id PK
    }
    WorkingCalendarHoliday["WorkingCalendarHoliday (not readable by dynamic SQL)"] {
        int Id PK
        int WorkingCalendarId
        int ImportId
    }
    WorkingCalendarHoliday }o..o| Import : "ImportId = Id, by name, not readable by dynamic SQL"
    WorkingCalendarHoliday }o..|| WorkingCalendar : "WorkingCalendarId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "WorkingCalendar", "WorkingCalendarHoliday". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## WorkingCalendarHoliday code

The WorkingCalendarHoliday table is mapped by the class `Jube.Data.Poco.WorkingCalendarHoliday` in `Jube.Data/Poco/WorkingCalendarHoliday.cs`.
