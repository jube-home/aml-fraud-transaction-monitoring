---
layout: default
title: Platform Troubleshooting
nav_order: 3
parent: Platform Operation
grand_parent: Concepts
---

# Platform troubleshooting

Each entry gives what you see, why, and what to do.
The [First Responder](../../Configuration/Administration/FirstResponder/index.md) page runs the platform's own health
checks and is the first place to look when something is wrong and it is not clear what.

## The application does not start

### It stops naming a missing Environment Variable

*You see:* `Missing ConnectionString`, `Missing PasswordHashingKey` or `Missing JWTKey in Environment Variables.`

*Cause:* these have no default and are not generated.

*Do:* set them. See [Environment Variables](../EnvironmentVariables/index.md).

### It stops naming the schema

*You see:* a message about the schema that holds `VersionInfo`.

*Cause:* the connection strings do not resolve to the schema the application is in, or resolve to different schemas.

*Do:* give all four connection strings the same `Search Path`.
See [Upgrading](../../GettingStarted/Upgrading/index.md#the-application-schema).

### The first start takes a long time

*You see:* the container is not yet healthy, and the log shows migrations running.

*Cause:* the first migration of an empty database takes minutes, and an Archive Key history upgrade of a large archive
can take hours.

*Do:* wait, and watch the log. The progress of the history walk is written at least every ten seconds. Do not start a
second node meanwhile.

## It starts but does not serve

### `/api/ready` answers 503

*Cause:* the node is shutting down, or the engine or relay it was told to run is not yet loaded.
See [Orchestration and Health](../Orchestration/index.md).

*Do:* check the log for the model, sanction and cache loading; a node that is ready answers 200.

### Nobody can sign in after a redeployment

*Cause:* `PasswordHashingKey` changed, so stored password hashes no longer match.

*Do:* put the original key back. If it is lost, reset passwords with the [CLI](../CLI/PasswordReset/index.md).

### Every request fails with an origin or certificate error

*Cause:* the page was opened under a different name than the one the deployment expects.

*Do:* use the address the deployment is configured for, for example `localhost:5001` exactly.

## It serves but does not behave

### A change to a rule or model has no effect

*Cause:* the change is waiting for approval, or the engine has not yet taken it up.

*Do:* check the approval state on the record and the Integrity page of the model, which names what is pending and what
the engine is running. See [Model Integrity](../../Configuration/Models/ModelIntegrity/index.md).

### A newly flagged field returns no history

*Cause:* the keys of the transactions already archived are still being written, or the field is not an Archive Key.

*Do:* see the status on the [Archive Keys](../../Configuration/Administration/ArchiveKeys/index.md) view of a model.

### A page looks out of date after an upgrade

*Cause:* a tab is still running the earlier client build.

*Do:* reload the page. See [Client Service Worker](../../Developers/VueProtocols/ClientServiceWorker/index.md).

## Related

* [Process troubleshooting](../../Configuration/Models/Processes/Troubleshooting/index.md)
* [Ask Jooby troubleshooting](../../AskJooby/Troubleshooting.md)
* [RAG corpus troubleshooting](../../AskJooby/RagCorpus/Troubleshooting/index.md)
