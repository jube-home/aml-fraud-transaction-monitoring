---
layout: default
title: Process Tables
nav_order: 9
has_children: true
parent: Database Schema
generated: schema-constitution
---

# Process Tables

Process definitions, instances, task claims, hooks, offers and working calendars. The Process area of the database schema has 16 tables.

## Process table list

- [ProcessBinding](ProcessBinding.md): A process attached to one case workflow form, macro or status, or a process that decides closing the cases of a case workflow, set up on that entity and elective: nothing happens until a row exists and is enabled.
- [ProcessDecisionLog](ProcessDecisionLog.md): The record of every decision table evaluation made for a case, kept by Jube so that the engine does not have to keep it.
- [ProcessDefinition](ProcessDefinition.md): A BPMN process or DMN decision table a tenant has put in the catalogue, identified by its kind and its process or decision id (DefinitionKey).
- [ProcessDefinitionVersion](ProcessDefinitionVersion.md): One uploaded revision of a definition and where it stands in maker-checker approval.
- [ProcessEmission](ProcessEmission.md): A record of every attempt to hand a platform event to the process machinery, kept so that nothing that was meant to start or advance a process can go missing without a trace.
- [ProcessHook](ProcessHook.md): A case event: a rule that starts a process, or correlates a message into a waiting one, when a platform event of a given kind happens, for example when a case is created.
- [ProcessInstance](ProcessInstance.md): One process Jube started on the process engine, for a business key such as a case id.
- [ProcessOffer](ProcessOffer.md): A process offered to people working a case in one case workflow status, or in a case workflow as the default for every status that offers nothing of its own.
- [ProcessOutbox](ProcessOutbox.md): Durable queue of platform events waiting to be matched to hooks.
- [ProcessStepLedger](ProcessStepLedger.md): One row for each process engine external task a Jube worker has picked up, written before the step runs and finished before the engine is told.
- [ProcessTaskClaim](ProcessTaskClaim.md): Who claimed a process task and when, so a task held too long can be released and a supervisor can see how long it has been held.
- [ProcessTaskCompletion](ProcessTaskCompletion.md): One row for each process user task a person has completed through Jube, keyed by the engine's task id.
- [ProcessTaskEmail](ProcessTaskEmail.md): One row for each email the process task notifier has sent, or tried to send, to one person about one process user task.
- [WorkingCalendar](WorkingCalendar.md): The working calendar of one tenant, one row per tenant: the time zone in which working hours are read.
- [WorkingCalendarDay](WorkingCalendarDay.md): One working period of one weekday in a working calendar.
- [WorkingCalendarHoliday](WorkingCalendarHoliday.md): A whole day on which a working calendar does not work, whatever the weekday.

## Process joins

Every declared, mapped or by name join that has a table of the Process area at either end, child table first:

```text
"AskJoobyRun"."ProcessInstanceId" = "ProcessInstance"."Id" (by name, many to zero or one, "ProcessInstance" not readable by dynamic SQL)
"CaseDecisionRequest"."ProcessInstanceId" = "ProcessInstance"."Id" (by name, many to zero or one, "CaseDecisionRequest" not readable by dynamic SQL, "ProcessInstance" not readable by dynamic SQL)
"ProcessBinding"."ImportId" = "Import"."Id" (by name, many to zero or one, "ProcessBinding" not readable by dynamic SQL)
"ProcessBinding"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "ProcessBinding" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"ProcessDecisionLog"."CaseId" = "Case"."Id" (by name, many to zero or one, "ProcessDecisionLog" not readable by dynamic SQL)
"ProcessDecisionLog"."ProcessInstanceId" = "ProcessInstance"."Id" (by name, many to zero or one, "ProcessDecisionLog" not readable by dynamic SQL, "ProcessInstance" not readable by dynamic SQL)
"ProcessDecisionLog"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "ProcessDecisionLog" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"ProcessDefinition"."ImportId" = "Import"."Id" (by name, many to zero or one, "ProcessDefinition" not readable by dynamic SQL)
"ProcessDefinition"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "ProcessDefinition" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"ProcessDefinitionVersion"."ImportId" = "Import"."Id" (by name, many to zero or one, "ProcessDefinitionVersion" not readable by dynamic SQL)
"ProcessDefinitionVersion"."ProcessDefinitionId" = "ProcessDefinition"."Id" (declared, many to one, "ProcessDefinitionVersion" not readable by dynamic SQL, "ProcessDefinition" not readable by dynamic SQL)
"ProcessEmission"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "ProcessEmission" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"ProcessHook"."ImportId" = "Import"."Id" (by name, many to zero or one, "ProcessHook" not readable by dynamic SQL)
"ProcessHook"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "ProcessHook" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"ProcessInstance"."DefinitionVersionId" = "ProcessDefinitionVersion"."Id" (declared, many to one, "ProcessInstance" not readable by dynamic SQL, "ProcessDefinitionVersion" not readable by dynamic SQL)
"ProcessInstance"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "ProcessInstance" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"ProcessOffer"."ImportId" = "Import"."Id" (by name, many to zero or one, "ProcessOffer" not readable by dynamic SQL)
"ProcessOffer"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "ProcessOffer" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"ProcessOutbox"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "ProcessOutbox" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"ProcessStepLedger"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "ProcessStepLedger" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"ProcessTaskClaim"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "ProcessTaskClaim" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"ProcessTaskCompletion"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "ProcessTaskCompletion" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"ProcessTaskEmail"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "ProcessTaskEmail" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"WorkingCalendar"."ImportId" = "Import"."Id" (by name, many to zero or one, "WorkingCalendar" not readable by dynamic SQL)
"WorkingCalendar"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "WorkingCalendar" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"WorkingCalendarDay"."ImportId" = "Import"."Id" (by name, many to zero or one, "WorkingCalendarDay" not readable by dynamic SQL)
"WorkingCalendarDay"."WorkingCalendarId" = "WorkingCalendar"."Id" (by name, many to one, "WorkingCalendarDay" not readable by dynamic SQL, "WorkingCalendar" not readable by dynamic SQL)
"WorkingCalendarHoliday"."ImportId" = "Import"."Id" (by name, many to zero or one, "WorkingCalendarHoliday" not readable by dynamic SQL)
"WorkingCalendarHoliday"."WorkingCalendarId" = "WorkingCalendar"."Id" (by name, many to one, "WorkingCalendarHoliday" not readable by dynamic SQL, "WorkingCalendar" not readable by dynamic SQL)
```

The diagram of the Process area shows its 16 tables, the 5 joins between them and the 24 joins that leave the area, each ending at a table of another area. A table that is not in the table list above belongs to another area. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with where the join comes from, and the columns are in the list of joins above.

```mermaid
erDiagram
    AskJoobyRun
    Case
    CaseDecisionRequest["CaseDecisionRequest (not readable by dynamic SQL)"]
    Import
    ProcessBinding["ProcessBinding (not readable by dynamic SQL)"]
    ProcessDecisionLog["ProcessDecisionLog (not readable by dynamic SQL)"]
    ProcessDefinition["ProcessDefinition (not readable by dynamic SQL)"]
    ProcessDefinitionVersion["ProcessDefinitionVersion (not readable by dynamic SQL)"]
    ProcessEmission["ProcessEmission (not readable by dynamic SQL)"]
    ProcessHook["ProcessHook (not readable by dynamic SQL)"]
    ProcessInstance["ProcessInstance (not readable by dynamic SQL)"]
    ProcessOffer["ProcessOffer (not readable by dynamic SQL)"]
    ProcessOutbox["ProcessOutbox (not readable by dynamic SQL)"]
    ProcessStepLedger["ProcessStepLedger (not readable by dynamic SQL)"]
    ProcessTaskClaim["ProcessTaskClaim (not readable by dynamic SQL)"]
    ProcessTaskCompletion["ProcessTaskCompletion (not readable by dynamic SQL)"]
    ProcessTaskEmail["ProcessTaskEmail (not readable by dynamic SQL)"]
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"]
    WorkingCalendar["WorkingCalendar (not readable by dynamic SQL)"]
    WorkingCalendarDay["WorkingCalendarDay (not readable by dynamic SQL)"]
    WorkingCalendarHoliday["WorkingCalendarHoliday (not readable by dynamic SQL)"]
    AskJoobyRun }o..o| ProcessInstance : "by name, not readable by dynamic SQL"
    CaseDecisionRequest }o..o| ProcessInstance : "by name, not readable by dynamic SQL"
    ProcessBinding }o..o| Import : "by name, not readable by dynamic SQL"
    ProcessBinding }o..|| TenantRegistry : "by name, not readable by dynamic SQL"
    ProcessDecisionLog }o..o| Case : "by name, not readable by dynamic SQL"
    ProcessDecisionLog }o..o| ProcessInstance : "by name, not readable by dynamic SQL"
    ProcessDecisionLog }o..|| TenantRegistry : "by name, not readable by dynamic SQL"
    ProcessDefinition }o..o| Import : "by name, not readable by dynamic SQL"
    ProcessDefinition }o..|| TenantRegistry : "by name, not readable by dynamic SQL"
    ProcessDefinitionVersion }o..o| Import : "by name, not readable by dynamic SQL"
    ProcessDefinitionVersion }o--|| ProcessDefinition : "declared, not readable by dynamic SQL"
    ProcessEmission }o..o| TenantRegistry : "by name, not readable by dynamic SQL"
    ProcessHook }o..o| Import : "by name, not readable by dynamic SQL"
    ProcessHook }o..|| TenantRegistry : "by name, not readable by dynamic SQL"
    ProcessInstance }o--|| ProcessDefinitionVersion : "declared, not readable by dynamic SQL"
    ProcessInstance }o..|| TenantRegistry : "by name, not readable by dynamic SQL"
    ProcessOffer }o..o| Import : "by name, not readable by dynamic SQL"
    ProcessOffer }o..|| TenantRegistry : "by name, not readable by dynamic SQL"
    ProcessOutbox }o..|| TenantRegistry : "by name, not readable by dynamic SQL"
    ProcessStepLedger }o..|| TenantRegistry : "by name, not readable by dynamic SQL"
    ProcessTaskClaim }o..|| TenantRegistry : "by name, not readable by dynamic SQL"
    ProcessTaskCompletion }o..|| TenantRegistry : "by name, not readable by dynamic SQL"
    ProcessTaskEmail }o..|| TenantRegistry : "by name, not readable by dynamic SQL"
    WorkingCalendar }o..o| Import : "by name, not readable by dynamic SQL"
    WorkingCalendar }o..|| TenantRegistry : "by name, not readable by dynamic SQL"
    WorkingCalendarDay }o..o| Import : "by name, not readable by dynamic SQL"
    WorkingCalendarDay }o..|| WorkingCalendar : "by name, not readable by dynamic SQL"
    WorkingCalendarHoliday }o..o| Import : "by name, not readable by dynamic SQL"
    WorkingCalendarHoliday }o..|| WorkingCalendar : "by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "CaseDecisionRequest", "ProcessBinding", "ProcessDecisionLog", "ProcessDefinition", "ProcessDefinitionVersion", "ProcessEmission", "ProcessHook", "ProcessInstance", "ProcessOffer", "ProcessOutbox", "ProcessStepLedger", "ProcessTaskClaim", "ProcessTaskCompletion", "ProcessTaskEmail", "TenantRegistry", "WorkingCalendar", "WorkingCalendarDay", "WorkingCalendarHoliday". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

Back to the [database schema overview](../index.md).
