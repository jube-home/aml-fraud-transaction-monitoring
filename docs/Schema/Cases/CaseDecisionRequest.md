---
layout: default
title: CaseDecisionRequest
parent: Cases Tables
grand_parent: Database Schema
generated: schema-constitution
---

# CaseDecisionRequest

A decision on a case that an analyst asked for and that a process is driving to a final state, instead of taking effect at once: closing, moving status, reopening, releasing or refusing a held payment, submitting a form or running a macro. The row holds exactly what the action would have applied, who asked, and what became of it. At most one request of each kind is pending on a case.

The CaseDecisionRequest table is in the Cases area of the database schema and has 17 columns.

Dynamic SQL may not read the CaseDecisionRequest table. It is on the protected list that the SQL validator refuses, so no query written by a user or an agent can select from it.

## CaseDecisionRequest columns

```sql
CREATE TABLE "CaseDecisionRequest" (
    "Id" bigint GENERATED ALWAYS AS IDENTITY NOT NULL,
    "Guid" uuid NOT NULL,
    "TenantRegistryId" integer NOT NULL,
    "CaseId" integer NOT NULL,
    -- The case the decision is about, matching Case.Id.
    "KindId" smallint NOT NULL,
    -- What was asked for: 1 close, 2 status move, 3 reopen, 4 payment hold release, 5 payment hold refusal, 6 form, 7 macro, 8 note.
    "StateId" smallint NOT NULL,
    -- 1 pending, 2 applied, 3 rejected, 4 expired, 5 failed, 6 withdrawn. Only a pending request can move, and once it has moved it never changes again.
    "PayloadJson" jsonb NOT NULL,
    -- What the action would have applied, as the action's own arguments, kept as jsonb so it can be searched.
    "FingerprintJson" jsonb,
    -- The case's state when the request was made (status, lock holder and the like). Applying the request compares it with the case now, so a request is never applied over a case that moved on.
    "Requester" character varying(200) NOT NULL,
    -- The user who asked for the decision.
    "ProcessInstanceId" bigint,
    -- The ProcessInstance.Id of the process driving the decision. Null when no process is.
    "DecidedUser" character varying(200),
    -- Who or what decided the request, once it is no longer pending.
    "DecidedDate" timestamp without time zone,
    -- When the request stopped being pending (UTC). Null while it is pending.
    "DecisionReason" character varying(2000),
    -- The reason given when the request was rejected, withdrawn or expired.
    "ErrorCode" character varying(64),
    -- Why a failed request failed, as a short code, never error text.
    "CreatedDate" timestamp without time zone NOT NULL,
    "UpdatedDate" timestamp without time zone,
    "ExpiresDate" timestamp without time zone,
    -- When a request still pending is expired by the sweeper. Null means it does not expire by itself.
    CONSTRAINT "PK_CaseDecisionRequest" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "CaseDecisionRequest" IS 'A decision on a case that an analyst asked for and that a process is driving to a final state, instead of taking effect at once: closing, moving status, reopening, releasing or refusing a held payment, submitting a form or running a macro. The row holds exactly what the action would have applied, who asked, and what became of it. At most one request of each kind is pending on a case.';
```

## CaseDecisionRequest indexes

```sql
CREATE INDEX "IX_CaseDecisionRequest_Case" ON "CaseDecisionRequest" USING btree ("CaseId", "Id" DESC);
CREATE INDEX "IX_CaseDecisionRequest_Expiry" ON "CaseDecisionRequest" USING btree ("ExpiresDate") WHERE "StateId" = 1 AND "ExpiresDate" IS NOT NULL;
CREATE INDEX "IX_CaseDecisionRequest_PayloadJson" ON "CaseDecisionRequest" USING gin ("PayloadJson" jsonb_path_ops);
CREATE INDEX "IX_CaseDecisionRequest_Tenant_State" ON "CaseDecisionRequest" USING btree ("TenantRegistryId", "StateId", "Id" DESC);
CREATE UNIQUE INDEX "UX_CaseDecisionRequest_PendingKind" ON "CaseDecisionRequest" USING btree ("CaseId", "KindId") WHERE "StateId" = 1;
```

## CaseDecisionRequest relationships

The CaseDecisionRequest table joins to these tables:

```text
"CaseDecisionRequest"."CaseId" = "Case"."Id" (mapped in code, many to one, "CaseDecisionRequest" not readable by dynamic SQL)
"CaseDecisionRequest"."ProcessInstanceId" = "ProcessInstance"."Id" (by name, many to zero or one, "CaseDecisionRequest" not readable by dynamic SQL, "ProcessInstance" not readable by dynamic SQL)
"CaseDecisionRequest"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "CaseDecisionRequest" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the CaseDecisionRequest table shows it with 3 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    Case {
        int Id PK
    }
    CaseDecisionRequest["CaseDecisionRequest (not readable by dynamic SQL)"] {
        bigint Id PK
        int TenantRegistryId
        int CaseId
        bigint ProcessInstanceId
    }
    ProcessInstance["ProcessInstance (not readable by dynamic SQL)"] {
        bigint Id PK
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    CaseDecisionRequest }o..|| Case : "CaseId = Id, mapped in code, not readable by dynamic SQL"
    CaseDecisionRequest }o..o| ProcessInstance : "ProcessInstanceId = Id, by name, not readable by dynamic SQL"
    CaseDecisionRequest }o..|| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CaseDecisionRequest", "ProcessInstance", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## CaseDecisionRequest code

The CaseDecisionRequest table is mapped by the class `Jube.Data.Poco.CaseDecisionRequest` in `Jube.Data/Poco/CaseDecisionRequest.cs`.
