---
layout: default
title: Process Troubleshooting
nav_order: 7
parent: Processes
grand_parent: Models
---

# Process troubleshooting

Each entry gives what you see, why, and what to do. The Process status page shows the engine, the outbox, decisions
waiting and dead letters, and the [Operator's Guide](../OperatorsGuide/index.md) explains each of them.

## The process pages say the engine is off

*Cause:* the installation was started with `EnableProcess` False.

*Do:* set it to True and run the engine. See [Settings](../OperatorsGuide/index.md#settings).

## The engine is not reachable

*You see:* the pages say the engine cannot be reached.

*Cause:* the engine is starting, stopped or misconfigured. In the Docker quickstart the `fluxnova` container stays in
the state Created until `jube` is healthy. A container restarting with `no schema has been selected to create in` was
started before the migration that creates its schema had run.

*Do:* wait for `jube` to report healthy, then check `docker compose ps` and `docker compose logs fluxnova`. Check
`ProcessEngineUrl`, `ProcessEngineUser` and `ProcessEnginePassword`.

## An event started nothing

*Cause:* the case event is disabled, no approved version of the process exists, a limit on starts was reached, or the
event could not be delivered.

*Do:* look it up on the emissions of the [Operator's Guide](../OperatorsGuide/index.md#where-an-event-went-emissions). A
dead letter is requeued with permission 84 once the cause is fixed.

## A process stopped part way

*Cause:* an incident, which is a step that failed after its retries, or a task that is waiting for somebody.

*Do:* open the instance page. Retry the incident, or find out who holds the role the task waits for.

## A case cannot be closed or moved

*You see:* a refusal naming a running process or an open next step.

*Cause:* a running process holds the case, or it has an open person task.

*Do:* complete the task, or cancel the instance with a reason (permission 84).
See [releasing a held case](../OperatorsGuide/index.md#completion-policies-and-releasing-a-held-case).

## An action is refused as the review process is unavailable

*Cause:* the action is decided by a process and the engine cannot run it. The action is never made without its review.

*Do:* restore the engine. Removing the binding is the way to act without a process.

## An agent step reports `agent_unavailable`

*Cause:* Ask Jooby is switched off or has no chat model.

*Do:* see [Ask Jooby troubleshooting](../../../../AskJooby/Troubleshooting.md).
