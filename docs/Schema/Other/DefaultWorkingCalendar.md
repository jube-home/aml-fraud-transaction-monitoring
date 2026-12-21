---
layout: default
title: DefaultWorkingCalendar
parent: Other Tables
grand_parent: Database Schema
generated: schema-constitution
---

# DefaultWorkingCalendar

The template of the working calendar the platform ships: the time zone and, in DefaultWorkingCalendarDay, the working hours that are copied into WorkingCalendar when a tenant is given its default working calendar. Global, so it holds no tenant, and written only when the database is migrated. A tenant has at most one live working calendar, so there is one template.

The DefaultWorkingCalendar table is in the Other area of the database schema and has 9 columns.

Dynamic SQL may not read the DefaultWorkingCalendar table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## DefaultWorkingCalendar columns

```sql
CREATE TABLE "DefaultWorkingCalendar" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid NOT NULL,
    -- The stable identity of the template, the same on every install: the md5 of the template table name and Key as a Guid, written as a literal in the seed.
    "Key" character varying(200) NOT NULL,
    -- A readable name that never changes, such as Standard.
    "TimeZoneId" character varying(100) NOT NULL,
    -- The IANA time zone name the copy takes, such as UTC. A reset leaves the time zone of a tenant alone, because it is a fact about the tenant.
    "CreatedDate" timestamp without time zone NOT NULL,
    -- UTC. When the template row was written by the migration.
    "CreatedUser" character varying(255) NOT NULL,
    -- Always Administrator: templates are product data.
    "Deleted" smallint DEFAULT (0) NOT NULL,
    -- 0 while the template is shipped, 1 once it has been withdrawn. A withdrawn template is not copied.
    "DeletedDate" timestamp without time zone,
    -- When the template was withdrawn, in UTC.
    "DeletedUser" character varying(255),
    -- Who withdrew the template.
    CONSTRAINT "PK_DefaultWorkingCalendar" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "DefaultWorkingCalendar" IS 'The template of the working calendar the platform ships: the time zone and, in DefaultWorkingCalendarDay, the working hours that are copied into WorkingCalendar when a tenant is given its default working calendar. Global, so it holds no tenant, and written only when the database is migrated. A tenant has at most one live working calendar, so there is one template.';
```

## DefaultWorkingCalendar indexes

```sql
CREATE UNIQUE INDEX "UX_DefaultWorkingCalendar_Guid" ON "DefaultWorkingCalendar" USING btree ("Guid");
CREATE UNIQUE INDEX "UX_DefaultWorkingCalendar_Key" ON "DefaultWorkingCalendar" USING btree ("Key");
```

## DefaultWorkingCalendar relationships

These tables join to the DefaultWorkingCalendar table:

```text
"DefaultWorkingCalendarDay"."DefaultWorkingCalendarId" = "DefaultWorkingCalendar"."Id" (declared, many to one, "DefaultWorkingCalendarDay" not readable by dynamic SQL, "DefaultWorkingCalendar" not readable by dynamic SQL)
```

The diagram of the DefaultWorkingCalendar table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    DefaultWorkingCalendar["DefaultWorkingCalendar (not readable by dynamic SQL)"] {
        int Id PK
    }
    DefaultWorkingCalendarDay["DefaultWorkingCalendarDay (not readable by dynamic SQL)"] {
        int DefaultWorkingCalendarId FK
    }
    DefaultWorkingCalendarDay }o--|| DefaultWorkingCalendar : "DefaultWorkingCalendarId = Id, declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "DefaultWorkingCalendar", "DefaultWorkingCalendarDay". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## DefaultWorkingCalendar code

The DefaultWorkingCalendar table is mapped by the class `Jube.Data.Poco.DefaultWorkingCalendar` in `Jube.Data/Poco/DefaultWorkingCalendar.cs`.
