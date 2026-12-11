---
layout: default
title: WafAttack
parent: Monitoring Tables
grand_parent: Database Schema
generated: schema-constitution
---

# WafAttack

One request the web application firewall matched against a signature, with where it came from, what matched and what was done about it.

The WafAttack table is in the Monitoring area of the database schema and has 15 columns.

Dynamic SQL may not read the WafAttack table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## WafAttack columns

```sql
CREATE TABLE "WafAttack" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "CreatedDate" timestamp without time zone,
    "Transport" text,
    "Route" text,
    "Method" text,
    "RemoteIp" text,
    "UserName" text,
    "WafSignatureId" integer,
    "SignatureName" text,
    "Category" text,
    "MatchedField" text,
    "MatchedValue" text,
    "Action" text,
    "CorrelationId" text,
    "Instance" text,
    CONSTRAINT "PK_WafAttack" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "WafAttack" IS 'One request the web application firewall matched against a signature, with where it came from, what matched and what was done about it.';
```

## WafAttack indexes

```sql
CREATE INDEX "IX_WafAttack_Action" ON "WafAttack" USING btree ("Action");
CREATE INDEX "IX_WafAttack_Category" ON "WafAttack" USING btree ("Category");
CREATE INDEX "IX_WafAttack_Category_Trgm" ON "WafAttack" USING gin ((lower("Category")) gin_trgm_ops);
CREATE INDEX "IX_WafAttack_CreatedDate" ON "WafAttack" USING btree ("CreatedDate");
CREATE INDEX "IX_WafAttack_MatchedField_Trgm" ON "WafAttack" USING gin ((lower("MatchedField")) gin_trgm_ops);
CREATE INDEX "IX_WafAttack_MatchedValue_Trgm" ON "WafAttack" USING gin ((lower("MatchedValue")) gin_trgm_ops);
CREATE INDEX "IX_WafAttack_RemoteIp" ON "WafAttack" USING btree ("RemoteIp");
CREATE INDEX "IX_WafAttack_RemoteIp_Trgm" ON "WafAttack" USING gin ((lower("RemoteIp")) gin_trgm_ops);
CREATE INDEX "IX_WafAttack_Route_Trgm" ON "WafAttack" USING gin ((lower("Route")) gin_trgm_ops);
CREATE INDEX "IX_WafAttack_SignatureName" ON "WafAttack" USING btree ("SignatureName");
CREATE INDEX "IX_WafAttack_SignatureName_Trgm" ON "WafAttack" USING gin ((lower("SignatureName")) gin_trgm_ops);
CREATE INDEX "IX_WafAttack_Transport" ON "WafAttack" USING btree ("Transport");
CREATE INDEX "IX_WafAttack_UserName" ON "WafAttack" USING btree ("UserName");
CREATE INDEX "IX_WafAttack_UserName_Trgm" ON "WafAttack" USING gin ((lower("UserName")) gin_trgm_ops);
```

## WafAttack relationships

The WafAttack table joins to these tables:

```text
"WafAttack"."WafSignatureId" = "WafSignature"."Id" (by name, many to zero or one, "WafAttack" not readable by dynamic SQL, "WafSignature" not readable by dynamic SQL)
```

The diagram of the WafAttack table shows it with 1 table it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    WafAttack["WafAttack (not readable by dynamic SQL)"] {
        bigint Id PK
        int WafSignatureId
    }
    WafSignature["WafSignature (not readable by dynamic SQL)"] {
        int Id PK
    }
    WafAttack }o..o| WafSignature : "WafSignatureId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "WafAttack", "WafSignature". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## WafAttack code

The WafAttack table is mapped by the class `Jube.Data.Poco.WafAttack` in `Jube.Data/Poco/WafAttack.cs`.
