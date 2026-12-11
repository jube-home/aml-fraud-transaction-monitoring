---
layout: default
title: WorkingCalendar
parent: Process Tables
grand_parent: Database Schema
generated: schema-constitution
---

# WorkingCalendar

The working calendar of one tenant, one row per tenant: the time zone in which working hours are read. A process step that declares its due time in working hours (the jube.dueBusiness property) counts only the time inside the working days and holidays recorded against this calendar. A tenant with no row uses Monday to Friday 09:00 to 17:00 UTC with no holidays.

The WorkingCalendar table is in the Process area of the database schema and has 13 columns.

Dynamic SQL may not read the WorkingCalendar table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## WorkingCalendar columns

```sql
CREATE TABLE "WorkingCalendar" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid NOT NULL,
    -- The stable identifier of the calendar.
    "TenantRegistryId" integer NOT NULL,
    -- The tenant the calendar belongs to. A tenant has at most one.
    "TimeZoneId" character varying(100) NOT NULL,
    -- The IANA time zone name, such as Europe/London, in which the working day start and end times and the holidays are read. Daylight saving changes follow the zone.
    "CreatedUser" character varying(200),
    -- The user who first saved the calendar, or null for the seeded default.
    "CreatedDate" timestamp without time zone,
    -- When the calendar was first saved, in UTC.
    "UpdatedUser" character varying(200),
    -- The user who last saved the calendar.
    "UpdatedDate" timestamp without time zone,
    -- When the calendar was last saved, in UTC.
    "Deleted" smallint DEFAULT (0) NOT NULL,
    -- 0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.
    "DeletedDate" timestamp without time zone,
    -- When the row was logically deleted, in UTC.
    "DeletedUser" character varying(255),
    -- The user who logically deleted the row, or the user who ran the Preservation import that cleared it.
    "ImportId" integer,
    -- The Preservation import that logically deleted the row as the first step of replacing the tenant's process configuration, or that created it, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.
    "DefaultTemplateGuid" uuid,
    -- The Guid of the DefaultWorkingCalendar template this calendar was provisioned from, or adopted as. Non-null means the working hours of the calendar are the platform default until a person changes them; NULL means a person created the calendar and the default was never applied to it. Never changed by editing the calendar and never shown in the form.
    CONSTRAINT "PK_WorkingCalendar" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "WorkingCalendar" IS 'The working calendar of one tenant, one row per tenant: the time zone in which working hours are read. A process step that declares its due time in working hours (the jube.dueBusiness property) counts only the time inside the working days and holidays recorded against this calendar. A tenant with no row uses Monday to Friday 09:00 to 17:00 UTC with no holidays.';
```

## WorkingCalendar indexes

```sql
CREATE UNIQUE INDEX "UX_WorkingCalendar_Tenant" ON "WorkingCalendar" USING btree ("TenantRegistryId") WHERE "Deleted" = 0;
```

## WorkingCalendar relationships

The WorkingCalendar table joins to these tables:

```text
"WorkingCalendar"."ImportId" = "Import"."Id" (by name, many to zero or one, "WorkingCalendar" not readable by dynamic SQL)
"WorkingCalendar"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "WorkingCalendar" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

These tables join to the WorkingCalendar table:

```text
"WorkingCalendarDay"."WorkingCalendarId" = "WorkingCalendar"."Id" (by name, many to one, "WorkingCalendarDay" not readable by dynamic SQL, "WorkingCalendar" not readable by dynamic SQL)
"WorkingCalendarHoliday"."WorkingCalendarId" = "WorkingCalendar"."Id" (by name, many to one, "WorkingCalendarHoliday" not readable by dynamic SQL, "WorkingCalendar" not readable by dynamic SQL)
```

The diagram of the WorkingCalendar table shows it with 4 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    Import {
        int Id PK
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    WorkingCalendar["WorkingCalendar (not readable by dynamic SQL)"] {
        int Id PK
        int TenantRegistryId
        int ImportId
    }
    WorkingCalendarDay["WorkingCalendarDay (not readable by dynamic SQL)"] {
        int WorkingCalendarId
    }
    WorkingCalendarHoliday["WorkingCalendarHoliday (not readable by dynamic SQL)"] {
        int WorkingCalendarId
    }
    WorkingCalendar }o..o| Import : "ImportId = Id, by name, not readable by dynamic SQL"
    WorkingCalendar }o..|| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
    WorkingCalendarDay }o..|| WorkingCalendar : "WorkingCalendarId = Id, by name, not readable by dynamic SQL"
    WorkingCalendarHoliday }o..|| WorkingCalendar : "WorkingCalendarId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "TenantRegistry", "WorkingCalendar", "WorkingCalendarDay", "WorkingCalendarHoliday". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## WorkingCalendar code

The WorkingCalendar table is mapped by the class `Jube.Data.Poco.WorkingCalendar` in `Jube.Data/Poco/WorkingCalendar.cs`.
