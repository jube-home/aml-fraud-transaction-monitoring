---
layout: default
title: Preservation
nav_order: 9
parent: Configuration
---

# Preservation

Preservation answers two questions that every administrator of a configured system comes to ask. The first is: having
built and tested this configuration here, how is it to be carried to another environment without building it again by
hand. The second is: having changed this configuration, how is it to be put back as it was. The first is answered by
Move, which writes the configuration to an encrypted file that another environment can read, and the second by
Safeguard, which keeps copies of the configuration inside the environment itself.

The rule that governs all of this: the options exist on export only and decide what is put in the file; import has no
options of its own and applies the package.

A handful of terms are used throughout:

| Term          | Meaning                                                                                                                                                                                                                                       |
|---------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Configuration | The definitions that make the system behave as it does: Models and everything beneath them, Case Workflows, and optionally Visualisations, Roles, Lists, Dictionaries and trained models. It is not the transactions, the cases or the users. |
| Package       | A single file, ending `.jemp`, holding the configuration of one tenant, compressed and encrypted with a password.                                                                                                                             |
| Export        | Writing a package from the configuration as it stands. Nothing is changed by an export.                                                                                                                                                       |
| Import        | Replacing the whole configuration of a tenant with the contents of a package. It is a replacement and not a merge: what is not in the package is removed.                                                                                     |
| Preview       | Reading a package, or a snapshot, and stating what would change were it to be imported or restored, without changing anything.                                                                                                                |
| Snapshot      | A copy of the configuration of a tenant kept in the database of the same environment, to be compared with or restored later.                                                                                                                  |
| Restore       | Replacing the whole configuration of a tenant with the contents of a snapshot, by the same means as an import.                                                                                                                                |

Two examples are carried through this page. In the first, the default model Detailed Account Financial Transactions has
been configured in a test environment and is to be carried to production: a password is typed, the package is downloaded
in test, and in production the same password is typed, the file chosen, the preview read and the import confirmed. In
the second, an administrator about to rework the Activation Rules of that model takes a snapshot named Before rule
changes, makes the changes, compares the snapshot with the live configuration to see exactly what was altered, and, the
changes having proved mistaken, restores the snapshot.

Preservation is functionality to allow for the Export and Import of definitions and various lookup data to facilitate
the migration of configuration between environments, and for the keeping of snapshots of that configuration within an
environment, such that there is always a way back. Entity Analysis Model Configuration Data, and all data rolling up to
Entity Analysis Models, is exported in all cases, and includes:

* Entity Analysis Models definition data.
* Request XPath definition data.
* Inline Function definition data.
* Inline Script definition data, but not including the Inline Script itself.
* Gateway Rule definition data.
* Sanction matching definition data, but not including the Sanctions data itself.
* Tag definition data.
* Time To Live Counter definition data.
* Abstraction Rule definition data.
* Abstraction Calculation data.
* HTTP Adaptation definition data, but not the models which are available on a remote basis.
* Activation Rule definition data.
* Case Workflow definition data:
    * Case Workflow Status definition data.
    * Case Workflow XPath definition data.
    * Case Workflow Form definition data.
    * Case Workflow Action definition data.
    * Case Workflow Display definition data.
    * Case Workflow Macro definition data.
    * Case Workflow Filter definition data.

In the case of certain data rolling up to Entity Analysis Models, the data can be both selectively exported and imported
in the case of:

* Exhaustive models: instances, variables, trials, promotions (with the trained model, its variables, sensitivity and
  ROC curve) and uploaded datasets. The bulk training detail of an instance is a separate option, described under Making
  a smaller package below.
* Lists and List Values, which have the potential to contain sensitive or production data.
* Dictionaries and Dictionary Values, which have the potential to contain sensitive or production data.
* Advanced Analytics instances, trained models and training history.

Overrides are deliberately not carried by Preservation, in either direction. An override suppresses or forces an
Activation Rule for one live key value, such as a card or a customer, hence it is operational data belonging to a
running estate, not model configuration, and moving it between environments would carry production decisions into places
they were never meant to reach. Overrides are administered on the Override page and expire on their own Delete Expiry
Date.

Visualisation Registry (reports configuration) data, and all data rolling up to Visualisation Registries, can be
selectively exported, but is adjacent configuration not otherwise subordinate to Entity Analysis Model definition data.

Roles and Role Permissions can also be selectively exported, and are likewise adjacent configuration not otherwise
subordinate to Entity Analysis Model definition data. Users themselves, and the allocation of Users to Tenants, are
never exported or imported, and the consequence of this for existing Users when Roles are imported is described under
Role Import and Orphaned Users below.

## Production Data

Production data is not exported and the Preservation functionality is not intended as a replacement for database or
cache backup procedures. Production data includes, but is not limited to:

* Archive transaction data.
* Case data, such as:
    * Case Notes.
    * Case Event data.
    * Case Execution Log data.
    * Case Search and Case Filter Session data.
    * Case Form data.
    * Case Audit data.
    * Case File Uploads.
* Search Key Cache calculation data, such as:
    * Search Key Cache Instance Data.
    * Distinct Values processed in Search Key Cache Instance for each key.
    * Abstraction Values that are created for each key value, and also stored in cache.
* System Performance and Monitoring data:
    * HTTP Processing Counters.
    * Asynchronous Queue Balances.
    * Entity Analysis Model Asynchronous Queue Balances.
    * Entity Analysis Model Processing.
* Users.
* Tenant Registry.
* Tenant Registry User Allocations.
* Sanctions.
* Engine Instance data.
* Model Synchronisation data.
* Reprocessing instance data.
* Inline Script code data.
* Any and all data in the cache.
* Migrations Version History data.

## Where it lives

Navigate through the menu to Administration, then Governance, then Preservation. Preservation answers two different
concerns, and each has its own tab on the page:

| Concern   | Tab                    | Purpose                                                                                   |
|-----------|------------------------|-------------------------------------------------------------------------------------------|
| Safeguard | Snapshots              | Keep, compare and restore the configuration of one estate, so there is always a way back. |
| Move      | JEMP import and export | Carry configuration between environments as an encrypted `.jemp` file.                    |

The Snapshots tab is presented first. The tab in view is held in the address of the browser, taking the form
`/administration/preservation?tab=move`, such that either tab can be linked to directly.

Both assume permission 38, Allow Preservation Import and Export, is granted to the Role. Restoring a snapshot needs the
separate permission described under Snapshots.

Ask Jooby can say what an export would carry: the `PreservationSummary` tool, held by the Preservation Summary agent
under Access Control and Tenancy, returns the same section by section summary as the Export tab (entities and bytes for
each include switch, including the two large ones, the total size, whether this installation allows the large switches,
the largest package it will export, and the fewest characters an export password may have) under the same permission 38,
and changes nothing. Exporting and importing take a password or a file, so they are not tools and are done on this page.

## Move

The JEMP import and export tab holds two steps, Export a package and Import a package, and each asks for its own
Password. The password is the only secret needed to move a file, as the key is derived from it as described in the
Encryption Scheme below, and nothing about the environment is involved. In the export step it must be at least 12
characters: until it is, the page states The password must be at least 12 characters. Export stays switched off until it
is., Download package stays switched off, and the server refuses to export with a shorter one. The minimum exists
because the password is the whole of the protection of the file: the key is derived from it and from nothing else, hence
a short password could be found by trial however strong the encryption. Beneath the export password the page states: The
password is the encryption key of the package. The same password is needed to import it again. The import step asks for
The password the package was exported with. and sets no minimum, so Preview import is available as soon as a file is
chosen. Neither password is stored in the browser nor in the server, and upon the page being reloaded it must be typed
again.

{% comment %}SHOT id=preservation-move-tab
     route=/administration/preservation
     steps=open-tab:JEMP import and export
     frame=page
     state=the JEMP import and export tab opened, showing the Export a package step listing what is always included and each optional switch with its counts and size
     conveys=the export shows what it would carry before anything is downloaded
     alt=The JEMP import and export tab of the Preservation page, with an export step listing each kind of data with a switch, a count and a size{% endcomment %}

![The JEMP import and export tab of the Preservation page, with an export step listing each kind of data with a switch, a count and a size](preservation-move-tab.png)

### Export

The step titled Export a package lists what the package would carry. Models and their configuration, the Approval
history, the Processes (definitions, bindings, case events, offers and working hours), and the Graphs (registries, their
edges and their role grants), are marked Always included. Each kind of optional data has its own switch, and beside it
the number of items it carries and how large it is, taken from the live configuration, with a running total of the size
before compression and encryption:

| Switch                     | Default | Carries                                                                                                                              |
|----------------------------|---------|--------------------------------------------------------------------------------------------------------------------------------------|
| Visualisations             | On      | Visualisation Registry data and all data rolling up to it.                                                                           |
| Roles                      | On      | Role and Role Permission data. See Role Import and Orphaned Users below.                                                             |
| Lists                      | On      | Lists and List Values, which may contain sensitive or production data.                                                               |
| Dictionaries               | On      | Dictionaries and Dictionary Values, which may contain sensitive or production data.                                                  |
| Exhaustive                 | On      | Exhaustive instances, their trials and promotions, variables and the record of each uploaded dataset.                                |
| Exhaustive training detail | On      | The stored training rows and the predicted against actual results of every promoted model, which are very large. Needs Exhaustive.   |
| Exhaustive dataset rows    | On      | The rows of the uploaded training datasets. The dataset record, columns and mapping always travel with Exhaustive. Needs Exhaustive. |
| Dataset upload content     | On      | The bytes of dataset uploads still waiting or being read, so they are read after the import. Needs Exhaustive.                       |
| Advanced Analytics         | On      | Advanced Analytics instances, trained models and training history.                                                                   |

The step is introduced with: Download this environment's configuration as an encrypted .jemp package to import into
another environment. Models, approval history, processes and graphs are always included; choose what else to carry.
Beside each row is written its content in the form Items 12, nested 340, being the number of items of that kind and the
number of rows held beneath them, and its size, and the running total reads About 1.2 MB before compression and
encryption., rising and falling as the switches are moved. The switches return to their defaults upon the page being
reloaded. Where the content cannot be established the step states What the package would carry could not be worked out.,
and a download that fails is reported as The package could not be exported.

What travels, and what does not, is henceforth as follows. Always: the Models with everything defined beneath them, the
Case Workflows, the approval history of each, the process configuration described under Processes below, and the graph
configuration described under Graphs below. By choice: Visualisations, Roles, Lists, Dictionaries, Exhaustive models
(with the record, columns and mapping of their uploaded datasets and the record of each upload,
`ExhaustiveInstanceDatasetUpload`), Exhaustive training detail, Exhaustive dataset rows, the content of dataset uploads
(`ExhaustiveInstanceDatasetUploadFile`) and Advanced Analytics. Never: transactions, cases, users, sanctions entries,
overrides, the code of Inline Scripts, anything held in the cache, and the remainder set out under Production Data
above. Three kinds of tenant configuration are deliberately not carried and stay per environment pending a uniform
environment policy (owner, 2026-11-19): sanction exemptions, model governance records and case report profiles. In the
first example, the package made in test with the defaults carries the default model, its rules, its Case Workflow, the
Lists IPDenyList and WatchedAccounts with their values and the Dictionary VolumeThresholdByAccountId, yet none of the
demonstration transactions nor the three demonstration cases.

Clicking Download package starts a background job that compresses and encrypts the export model to the scheme below and
stores it; the page follows the job and then reads the package back in pieces and saves a file. The page shows Waiting
to start, Running and Downloading the package, with a Cancel button. The file name is a GUID allocated in the auditing
of the export process, as described below. The file extension is .jemp, which stands for Jube Encrypted Message Pack.

An export is only ever a background job: no route builds the package and returns it in the one request. A script starts
the job with `POST /api/PreservationOperation`, follows it with `GET /api/PreservationOperation/{guid}?waitSeconds=`,
and reads the pieces of the package from `/api/PreservationPackage/{guid}/Chunk/{sequence}`. Only the user who started
the export can read the package.

The file is not human-readable, in that it is encrypted and authenticated, and cannot be opened without the password.

Given binary serialisation and compression, .jemp files are very small, which allows for the simple exchange of files
via email, irrespective of content filtering.

### Import

Importing, in the step titled Import a package, is a matter of three actions, being to choose a `.jemp` file, to preview
it, and to confirm. Only .jemp files are eligible for upload, decryption, deserialisation and import.

Choosing a file and pressing Preview import uploads the package once, in pieces of 8 MiB, each an ordinary serialised
request (JSON or MessagePack) carrying the piece, its position and its SHA-256 hash, never a form or the query string. A
piece that fails, for a dropped connection or a Platform hold, is sent again. The preview and then the import each run
as a background job on the stored package, so the file is not sent twice and no request lasts long enough for a proxy to
cut it. The password is sent once with each start. The format of the package itself, and the checks made on it, do not
depend on how it travels. See Background jobs and stored packages below.

Preview import decrypts and reads the stored package with the password given in the import step and compares it with the
live configuration. Nothing is imported. Changing the password or the Skip box starts another preview of the same stored
package without uploading it again; choosing another file deletes the stored one. While it works the page shows
Uploading the package with a progress bar, then Waiting to start and Running, with a Cancel button; leaving the page and
coming back finds the job again. The preview shows:

* How many entities the import would add, remove and change, and how many are unchanged, by section and then entity by
  entity, with the before and after of every changed property. Identifiers, GUIDs, audit stamps, versions and the
  numeric references between entities are ignored, because they differ between environments without meaning anything.
* Warnings, which do not stop the import: the file carries no approval history (see Approval History below), the file
  carries no Roles (an import replaces the tenant's Roles, so they would be removed), the file carries Lists,
  Dictionaries or Exhaustive data that may be large or hold production data, the file is of an older format, an approved
  process version runs as a user who does not exist in this tenant, or a process definition fails validation and will be
  skipped because Skip definitions that fail validation is ticked.
* Blockers, which disable the confirmation: a Privilege blocker as described below, or a process definition that fails
  validation, naming the definition key and the validation finding code, while Skip definitions that fail validation is
  not ticked.
* The Users who would be left without a Role and deactivated (see Role Import and Orphaned Users below), and whether the
  importing User stays active.
* What the package was made with, as the sentence This package was made with: followed by the switches, or This package
  does not record what it was made with. for a package made before the options were recorded. An import restores exactly
  what the package carries and nothing it does not: a package made without Exhaustive training detail restores the
  promotions and trials without it.

The preview is headed What the import would change, with the four counts Added, Removed, Changed and Unchanged, followed
by By section and then Differences, the latter listing for each entity its Section, Where it sits, the Change and the
Detail, a changed property being written as its name, its value before and its value after. Where the package and the
live configuration are the same it states: Nothing would change: the package matches the live configuration. Where the
differences are too numerous to list it states There are more differences than are listed here. The counts are complete.
The Users who would be left without a Role are stated as a number, followed by You stay active; everybody else affected
is deactivated. or They would all be deactivated. as the case may be.

In the first example, the preview in a production environment still holding the configuration of a clean installation
would show the rules altered in test as Changed, any rule created in test as Added, any rule deleted in test as Removed,
and the great majority of entities as Unchanged, which is the assurance sought before confirming.

The missing user warning reads, for example, 1 approved process version(s) run as a user who does not exist in this
tenant (reviewer). They will still import and deploy, but their instances fail at the first service task until that user
exists. It is worked out from the run-as user written on each approved version in the package and the users of the
tenant being imported into, so it is also given when a snapshot is previewed for restore. The preview is dropped when
the import password, the file or the Skip definitions that fail validation box changes, so a stale preview can never be
imported. Preview import pressed without a file having been chosen states Choose a package file first.

Import package needs the box I understand this replaces the tenant's configuration ticked, and replaces the
configuration of the tenant the User is switched into with the contents of the file. Assuming the decryption is valid to
the scheme, the bytes are decompressed, deserialised and iterated to import all data. Above the box the page warns:
Importing replaces the whole of this tenant's configuration with the package. Package imported. is returned on success,
with the statement The package was imported. A snapshot of the previous configuration was taken first, so the change can
be undone., the file chooser being emptied and the preview withdrawn, or an error in the event of failure. A file that
cannot be decrypted, which is to say a wrong password as much as a damaged or foreign file, is reported as That file
could not be read as a package. Check the file and the password. A user refused by the server is told You are not
permitted to import packages., and any other failure is given as The package could not be previewed or imported.

Beneath the file chooser is the box Skip definitions that fail validation, with the note that process definitions that
fail validation are left out entirely, not even as drafts, and everything else is imported. It is off by default and
needs no permission beyond that of import. With it off, a package holding a process definition that fails validation is
refused whole, and the page and the API answer with the reason in the language of the user, naming only the definition
key and the validation finding code, for example The package was refused because process definition pres-review failed
validation (ElementNotAllowed). Nothing was changed. Correct or remove that definition, or choose to skip definitions
that fail validation, and import again. With it on, every definition that fails is excluded together with all of its
versions, the bindings, offers and case events that name it are dropped with it, everything else is imported, and the
result is listed beneath the confirmation as Process definitions skipped because they failed validation: 1, followed by
one line per definition such as pres-review (version 2): ElementNotAllowed. Both outcomes are written to the audit log
(Jube.Audit) with the definition key, the version and the finding codes, and a refusal is also stored on the import
record, which is marked as having failed, with the reason. A package that is not valid for any other reason, such as two
approved versions of one definition, is refused as an unreadable package in either case.

Every import first takes a safety snapshot of the configuration it is about to replace, named Before import of followed
by the identifier of the package and with everything included, so an import can always be undone from the Snapshots tab.
Where that snapshot cannot be made, nothing is imported or restored, and the page states The safety snapshot taken
before an import could not be made, so nothing was imported. The API answers such a request with 400, the same sentence
and the code BeforeImportSnapshotFailed.

### Privilege limit

An import (and a snapshot restore) replaces the tenant's Roles and their permission grants, so it is refused unless the
person importing holds every permission carried by the Roles in the package and by the Roles about to be replaced.
Landlord users are exempt. Users whose Role is left without a match are given a recovery Role carrying only the
importer's own permissions.

The preview shows this up front. When the package, or the Roles it would replace, carry a permission the importing User
does not hold, the preview lists a Privilege blocker and the confirmation stays disabled, rather than the refusal
arriving only when Import package is clicked. The blocker reads The package or the tenant's current roles carry
permissions you do not hold, so the import would be refused. Only a user holding every one of those permissions, or a
landlord, can import. The refusal itself, should the import be requested through the API regardless, is a bare 403, the
same as any permission refusal.

### Safeguards on import

Two imports into the same tenant at the same time are serialised, which is to say that the second waits for the first to
commit and then replaces its result, so the tenant never ends with two copies of the configuration.

Permission rows (the role grants on Models, Case Workflows and Visualisations) that name a Model, Case Workflow,
Visualisation or Role which is not part of the package are discarded on import, so a package can never attach a grant to
something belonging to another tenant. The tenant a row is stamped with is always the importer's own, whatever the file
says.

The size of a package is bounded as follows:

| Environment Variable                   | Default             | Description                                                                                                                                                                                                                                                        |
|----------------------------------------|---------------------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| PreservationImportMaxBytes             | 1073741824 (1 GiB)  | The largest package the upload accepts in total. A larger declared size is refused with 413.                                                                                                                                                                       |
| PreservationImportMaxDecompressedBytes | 1073741824 (1 GiB)  | The largest size to which a package may decompress. It is checked before anything is decompressed, on import and on export, so every package that exports can be imported.                                                                                         |
| PreservationSynchronousMaxBytes        | 104857600 (100 MiB) | The largest package of the API routes that do the whole work in one request (`/api/Preservation/Import` and `ImportPreview`). The request body limit of the import and preview routes is derived from it, allowing for base64 text and a 1 MiB envelope. |

A package refused for its size is reported in the page as The package is larger than this server accepts. Ask an
administrator to raise PreservationImportMaxBytes or export less. None of the three byte limits can exceed 2000000000.

## Background jobs and stored packages

The page works through two sets of routes, both under permission 38 and both protected by the antiforgery token for a
browser session:

| Route                        | What it does                                                                                                                                                                                                                                                                                                                       |
|------------------------------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `/api/PreservationPackage`   | Creates a stored package, receives its pieces (`PUT {guid}/Chunk`), completes it, deletes it, and returns the pieces of a package an export produced. A package belongs to the user who created it: nobody else, in the tenant or outside it, can add to it, read it or delete it, and an uploaded package can never be read back. |
| `/api/PreservationOperation` | Starts an import preview, an import or an export (202), reads one (with `waitSeconds` it answers when the job has ended), lists the recent ones and cancels one. Any holder of permission 38 in the tenant can read and cancel.                                                                                                    |

A job is run by whichever node claims it, one at a time on each node, as the user who started it: the user's tenant and
permissions are resolved again when it runs, and a user who has since lost them has the job refused. The import itself
is the same single transaction, with the same privilege limit and safety snapshot, as the synchronous import route. Cancelling
before the import commits changes nothing; after it commits the request is ignored. A node that stops cleanly hands its
job back to be run again. A node that dies leaves a job that is marked Failed after five minutes and is not run again;
check whether the change was applied before starting it once more. Nothing is claimed during a Platform hold.

The password is never stored. The request that starts a job derives the key of that one package from it, and the key is
held encrypted under a key derived from `JWTKey` only while the job is waiting or running. Rotating `JWTKey` while a job
waits makes that job fail, and it is started again.

A stored package is emptied when its import succeeds, when it is deleted, and in any case 24 hours after it was created.

| Environment Variable                    | Default         | Meaning                                                                       |
|-----------------------------------------|-----------------|-------------------------------------------------------------------------------|
| PreservationUploadChunkBytes            | 8388608 (8 MiB) | The size of one piece, between 1 MiB and 32 MiB.                              |
| PreservationPackageMaxHeldPerTenant     | 3               | The most packages, uploaded and exported together, held for a tenant at once. |
| PreservationOperationMaxQueuedPerTenant | 4               | The most jobs waiting or running for a tenant.                                |
| PreservationPackageRetentionMinutes     | 1440            | How long after its creation a stored package is emptied.                      |
| PreservationSummaryBudgetSeconds        | 10              | The most seconds the summary of what an export would carry spends measuring; a section not measured in time is shown as empty. |
| EnablePreservationOperationJobs         | True            | Whether this node runs Preservation jobs.                                     |
| WaitPreservationOperationJobs           | 2000            | The milliseconds between looks for a waiting job.                             |

An ingress or proxy in front of Jube must accept a request of 16 MiB for the pieces. The Helm chart sets
`nginx.ingress.kubernetes.io/proxy-body-size` to `16m`; the synchronous import routes need about 135 MiB there for their
largest package, which the chart does not set. No single database statement of an import may be silent for longer than
the proxy to Postgres allows.

An import needs memory for the package, what it unpacks to and the objects built from it, and an export about the same
and a second copy of the package, so a node moving packages near the limits needs several GiB free.

## Making a smaller package

Most of a package is small. What can be very large is the Exhaustive training detail, and a package that is too large to
move is nearly always large for that reason. Three tables make it up: `ExhaustiveSearchInstanceData`, the training rows
stored when an instance trained (about 60 bytes and 9 more for each variable, per row); and, for every promoted model,
`ExhaustiveSearchInstancePromotedTrialInstancePredictedActual` (one row for each test row) and
`ExhaustiveSearchInstancePromotedTrialInstancePredictedActualVariableValue` (one row for each test row and each
normalised variable). A model trained on 200,000 rows with 40 variables and three promotions comes to about 400 MB
uncompressed with this detail, and a few megabytes without it. The detail is therefore a separate switch, Exhaustive
training detail, which can be switched off to make the package smaller. Exhaustive promotions and trials are always
carried whenever Exhaustive is: the trained model, its variables, normalisation, topology, scores, sensitivity and ROC
curve, and the topology and activation search history. Since an import removes whatever the package does not hold,
anything switched off is gone from the importing tenant afterwards. A restore without the detail scores exactly as
before; the charts that draw on it (performance, calibration, error histogram, predicted against actual) show No data
available. Detail may not be carried. until the instance is trained again.

The second switch, Dataset upload content, carries the bytes of uploads that are still waiting or being read (see
Uploaded datasets and upload records below), so that an upload that had not yet been read is read after the import.
Where it is switched off such an upload is restored as failed.

The third, Exhaustive dataset rows, carries the rows of the uploaded training datasets, which can be up to a million
rows by 500 columns each. With it switched off the dataset record, its columns and its mapping still travel, so
instances, trials and promotions that refer to a dataset restore with a valid reference, but the restored dataset has no
rows: the Training dataset panel says so, and training an instance on it ends as Stopped for an unexpected reason
(status 17, with the reason in the log) until the file is uploaded again. A package never keeps the tenant's old rows
attached to a replaced dataset: the old dataset is logically deleted with its rows and the new one has exactly the rows
the package holds.

All three switches need Exhaustive, and the page shows them off and unavailable while it is off. Beside each is its
estimated size, worked out before anything is built, and the total beside Download package follows the switches. One
Environment Variable guards them:

| Environment Variable       | Default            | Description                                                                                                                                                                        |
|----------------------------|--------------------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| PreservationExportMaxBytes | 1073741824 (1 GiB) | The largest package an export may produce, after compression and encryption. Zero removes the limit. |

An export refused because the large options are estimated to be over the limit builds nothing; one found to be over once
built stores no package. The sentence names the switch to turn off, for example: The package would be about 1400 MB,
over the export limit of 1073 MB set for this installation. Switch off "Exhaustive training detail" and export again, or
ask an administrator to raise PreservationExportMaxBytes. A package that would unpack to more than
PreservationImportMaxDecompressedBytes is refused in the same way, with a sentence naming that variable. The Export and
Import records keep a copy of a package of up to 100 MiB; above that they keep the record without the bytes.

### Defaults, for the page and for the API

The page, the API and the Ask Jooby tools share one set of defaults, and every option is on: Lists, Dictionaries,
Visualisations, Roles, Advanced Analytics, Exhaustive, Exhaustive training detail, Exhaustive dataset rows and Dataset
upload content. An import is an exact copy of the package, removing whatever the package does not hold, so a package
made with the defaults removes nothing of what it was made from. The options control what is exported only; import has
none.

A caller that starts an export job, or Ask Jooby, that leaves an option out therefore has it carried, and sends false to leave
it out. The same defaults apply to a snapshot request. A snapshot is held to PreservationSnapshotMaxBytes (104857600,
100 MiB), and where the large data takes it over that it is refused.

The safety snapshot taken before every import and every restore carries every option, whatever the package being
imported carries, and is held to PreservationSnapshotMaxBytes like any other snapshot. Where the large data of the
tenant is over it, nothing is imported or restored and the sentence says how large the snapshot would be. Such a tenant
can still export.

Where the large data of either side of a preview or a comparison with the live configuration is over
PreservationSnapshotMaxBytes (for a package, where it unpacks to more than that), Exhaustive training detail, dataset
rows and dataset upload content are left out of the row by row comparison on both sides, and the page says so.
Everything else, including blockers, orphaned users and the privilege check, is unaffected.

### Uploaded datasets and upload records

An export carries an uploaded dataset's rows (`ExhaustiveInstanceCsv`/`ExhaustiveInstanceJson` in the preservation
payload) alongside the owning `ExhaustiveSearchInstance` whenever the export's `Exhaustive` option is set — the same
option that carries the rest of the Exhaustive tree. The instance's `ExhaustiveInstanceCsvId` and
`ExhaustiveInstanceJsonId` foreign keys are remapped to whatever id the dataset gets on import, exactly like every other
Exhaustive foreign key.

If the instance's `DataSourceId` is `UploadedDataset` but the dataset itself was never exported (for example a dataset
still mid-upload and not yet confirmed when the export ran), the import cannot resolve the missing foreign key. Rather
than fail the whole import over one instance's unavailable dataset, the importer nulls
`ExhaustiveInstanceCsvId`/`ExhaustiveInstanceJsonId` and resets `DataSourceId` back to `Archive` on that instance, so it
imports cleanly and falls back to sampling from the archive the next time it trains.

The rows of an uploaded dataset travel only with the separate Exhaustive dataset rows option (on by default); the
dataset record, its columns and its mapping always travel with Exhaustive. The stored training rows of an instance
(`ExhaustiveSearchInstanceData`) are a different table and travel only with Exhaustive training detail.

An export made with the Exhaustive option also carries the record of every upload of the tenant
(`ExhaustiveInstanceDatasetUpload`), because the platform is used in regulated environments and the record of what was
uploaded, by whom and with what outcome is evidence. The bytes of an upload (`ExhaustiveInstanceDatasetUploadFile`) are
carried only when the separate Dataset upload content option is switched on. It is on by default, although the content
of an upload is held only while the upload is waiting or being read and can be up to the upload limit (50 MB by
default, up to eight uploads queued for a tenant); an upload that has been read has empty content in any case. The
option needs Exhaustive and counts towards the export limit (`PreservationExportMaxBytes`). The
package records whether it was made with it.

An import restores exactly what the package holds, in one transaction, as a replacement and never as an addition:

* Every upload the tenant held before the import is logically deleted (`Deleted`, `DeletedDate` and `DeletedUser`, the
  same columns as the datasets beside them), the bytes of a deleted upload are emptied in the same statement, and the
  uploads of the package take their place. Importing the same package into the same tenant twice therefore leaves one
  set of uploads, equal to the package, with the guids the package carries. A guid is replaced by a new one only when
  another live upload in the database already holds it, for example when the same package is imported into a second
  tenant while the first still holds its copies.
* With the content in the package, a Pending upload stays Pending and a Running one becomes Pending: it was part way
  through reading, no dataset had been committed (the dataset and the upload outcome are written together), and the
  background job reads it again in the restored environment, exactly as for a new upload. The node, heartbeat, start
  and end of the earlier attempt are cleared. A Succeeded upload is restored with the dataset it produced and is never
  read again.
* Without the content in the package, an upload that was Pending or Running cannot be read, and is restored as Failed
  with the plain sentence that it was not read on import, and with no node, heartbeat or claim.
* The ids are new, and the `DatasetId` of a Succeeded upload follows the dataset it produced to its new id (it is left
  empty when that dataset was not carried, for example because it was never confirmed).
* The tenant and the node are taken from the importing tenant, never from the file. A file whose uploads or files are
  inconsistent (an unknown status or kind, an empty or over long name, a malformed report, a file with no upload, two
  files for one upload) is refused whole, and so is a file that fails anywhere else: the tenant is left exactly as it
  was.

### Instances still training

An Exhaustive instance that is queued or still training when a package is made is carried as it is, as the package holds
exactly what is there,, and a warning says so: on the Export step, in the summary that Ask Jooby reads, in the result of
the export, in the import preview and in the result of the import, in the language of the caller, naming the instances.
The statuses concerned are 0 to 15 (Awaiting server through Supervised learning) and 18 (Stopping). What the restore
does differs, and the warning says which: an instance restored at status 0 is queued, so the training job in the
importing environment picks it up and starts it from the beginning; an instance restored at any other of those statuses
stays at that status and is not picked up, since the job only takes status 0, so it does not continue by itself and has
to be stopped and trained again. The package records the names and statuses.

The export records the switches it was made with inside the package, and the import preview says so.

## Import is a replacement of exactly what the package holds

Import deletes nothing physically and has no options. In one transaction it logically deletes what the tenant held and
inserts the contents of the package, so importing the same package twice leaves one set, never two. If anything fails,
however late, the whole of it is rolled back. Before every import a safety snapshot is taken of the current
configuration, and importing that snapshot restores it.

## Snapshots

An Export produces an encrypted file for a person to keep. A Snapshot is the same export body, kept inside Jube instead,
stored as JSON in a jsonb column so that it can be both restored and queried.

Snapshots exist so there is always a way back. The intention is that a snapshot is taken before configuration changes,
so the state before the change can be restored, and so the estate can be examined as it stood at a point in time without
reading through audit tables.

Snapshots are reached from the Snapshots tab. The tab is laid out as numbered steps, being Take a snapshot, the list of
Snapshots, Compare and, upon Restore being clicked for a snapshot, Restore.

The list shows the tenant's snapshots, most recent first and 10 to a page, with the following columns:

| Column  | Description                                                                  |
|---------|------------------------------------------------------------------------------|
| Name    | The name given, or Snapshot followed by its identifier where none was given. |
| Source  | What took the snapshot, as set out below.                                    |
| Taken   | When it was taken.                                                           |
| By      | By whom.                                                                     |
| Models  | How many Models the body holds.                                              |
| Size    | The size of the body.                                                        |
| State   | Ready, or Failed where it did not complete.                                  |
| Actions | Compare, Restore, Download and Delete.                                       |

The body itself is never listed, only described, but a row's Download action saves the JSON, as a file named snapshot-
followed by the identifier, a failure being reported as The snapshot could not be downloaded. Before any snapshot has
been taken the list states No snapshots have been taken yet., and where the list cannot be read, The snapshots could not
be loaded.

{% comment %}SHOT id=preservation-snapshots-tab
     route=/administration/preservation
     steps=none
     frame=page
     state=the Snapshots tab with several snapshots listed from differing sources, including one named Before import of followed by an identifier, and the Compare step beneath with its From and To selections
     conveys=snapshots are taken, listed, compared and restored in one place, and every import leaves a snapshot behind it
     alt=The Snapshots tab of the Preservation page, with a step to take a snapshot, a list of snapshots with their source, date, user, size and state, and the step for comparing two of them{% endcomment %}

![The Snapshots tab of the Preservation page, with a step to take a snapshot, a list of snapshots with their source, date, user, size and state, and the step for comparing two of them](preservation-snapshots-tab.png)

### Taking one

Take snapshot records the tenant's configuration as it currently stands, with an optional name for the reason. A
snapshot always includes the Exhaustive models with their trials and promotions, and by default also the Exhaustive
training detail, the Exhaustive dataset rows and the content of dataset uploads, which can be very large to keep as text
in a column; a restore from a snapshot taken without them brings the models back with their promotions and without that
data, and what the tenant held of it is replaced (logically deleted) like everything else the snapshot does not hold.
The page offers no switches: the snapshot it takes carries everything. The request to take a snapshot made through the
API or Ask Jooby carries these as switches. Nothing in the running configuration is changed by taking a snapshot. The
step carries a single field, Name (optional), and upon Take snapshot being clicked the page confirms Snapshot taken.,
the field is emptied and the new snapshot appears at the head of the list. In the second example the name typed is
Before rule changes, and the row reads Before rule changes, Preservation page, the date and time, the user, the number
of Models, the Size and Ready.

A snapshot name may be at most 200 characters, and the source of a request made directly (not by a process) must be a
known one other than Before import, which only an import can claim.

Each snapshot records what took it:

| Source            | Meaning                                                                                              |
|-------------------|------------------------------------------------------------------------------------------------------|
| Preservation page | A person clicked Take snapshot                                                                       |
| Model sync        | A model synchronisation state change caused one to be taken                                          |
| Ask Jooby         | Ask Jooby took one before changing configuration, so the change can be undone                        |
| Before import     | An import of a `.jemp` file or the restore of a snapshot took one before replacing the configuration |

The user is recorded in every case, including where a process forced the snapshot rather than a person asking for it, so
it is always possible to see whose change a snapshot belongs to. A snapshot that failed is marked as Failed and can be
deleted but not compared, restored or downloaded.

### Retention

Every import and every Ask Jooby change adds a full copy of the configuration to the PreservationSnapshot table, and it
follows that snapshots are pruned. After each new snapshot the oldest are pruned so that no more than
PreservationSnapshotMaxPerTenant (200 by default) are kept per tenant and none is older than
PreservationSnapshotMaxAgeDays (365 by default). Pruning empties the stored copy and marks the row deleted rather than
deleting the row, so the history of what was taken remains.

Deleting a snapshot by hand, which seeks confirmation under the heading Delete this snapshot?, does likewise: the stored
copy is emptied and the row is marked deleted, and the snapshot cannot be recovered thereafter. The confirmation states
The snapshot cannot be recovered once deleted: followed by the name of the snapshot, offering Delete and Keep, and upon
deletion the page confirms Snapshot deleted. and the row leaves the list.

### Comparing

Compare shows what differs between two snapshots, or between a snapshot and the live configuration. A From and a To are
chosen, each of which can be Live configuration, then Compare is clicked. A row's Compare action compares that snapshot
with the live configuration. At least one side must be a snapshot and the two sides must differ, the page stating Choose
two different sides to compare. and Compare remaining switched off until they do, and a comparison of two sides having
identical content states as much. Only snapshots that completed are offered. Changing either side withdraws the result
shown, and a comparison that fails is reported as The comparison could not be made.

In the second example, Compare on the row Before rule changes sets From to that snapshot and To to Live configuration
and runs at once. Had one Activation Rule been altered and one created since the snapshot, the result would read Added
1, Removed 0, Changed 1, with the altered rule listed under Differences alongside the property that changed, its value
in the snapshot and its value now.

The result is the same as the import preview: counts of entities added, removed, changed and unchanged, by section and
then entity by entity with the before and after of each changed property, under the same rules for what is ignored. Very
large differences are cut off at five thousand entries, with the counts still complete and a note stating as much.

Every comparison is recorded, with its counts, in the PreservationDiff table, and the page shows its identifier, as
Recorded as comparison followed by the identifier.

### Restoring one

Restore on a row first shows a preview of what would change, as an import preview does, and rolls the tenant back to
that snapshot only once the box I understand this replaces the current configuration is ticked and Restore snapshot is
clicked, by running the same import a Preservation package uses. This replaces configuration and is not itself
reversible, but because the restore takes a Before import snapshot first, it can be undone by restoring that snapshot.
Restore is disabled for a snapshot that did not complete or is in error. The step names the snapshot after the word
Restoring, warns Restoring replaces the whole configuration of this tenant with the snapshot. A snapshot of the current
configuration is taken first., and offers Cancel, which withdraws the step without changing anything. Upon success the
page confirms Snapshot restored., and the list gains a snapshot of the source Before import, being the configuration as
it stood the moment before. A preview that cannot be made is reported as The restore could not be previewed., and a
restore that fails as The restore failed., except that a restore refused because the safety snapshot could not be made
states The safety snapshot taken before an import could not be made, so nothing was imported.

In the second example, Restore on the row Before rule changes previews the reverse of the comparison above, which is to
say Added 0, Removed 1, Changed 1, and upon confirmation the altered rule returns to its former definition and the rule
created since is removed. Should the restore itself prove to have been a mistake, restoring the Before import snapshot
it left behind puts the reworked rules back.

Restoring is guarded by its own permission, permission 63, Import Preservation Snapshot, separate from the permission
that allows taking snapshots and exporting. Taking a snapshot records state, whereas restoring one replaces the whole
tenant's configuration, and the two are not the same risk. On upgrade the permission is granted to the Administrator
role alone and must be granted deliberately to any other role. Where a role does not hold it, the page states Restoring
a snapshot needs the import permission, which this account does not have, and the restore is disabled rather than merely
refused on use.

### Why JSON rather than the encrypted package

The body could have been stored as the same compressed, encrypted MessagePack an Export produces. It is stored as JSON
so that snapshots can be queried: the column is `jsonb` with a GIN index, so the estate as it stood at a given moment
can be interrogated directly, which an opaque encrypted blob could not support.

That choice has a consequence worth stating plainly. A snapshot body is the tenant's configuration in the clear, inside
the database. It is confined to the tenant that took it and reading it needs the Preservation permission, but it is not
encrypted at rest in the manner of an exported file.

## Consistency

Encryption goes a long way to ensure the integrity of the exported data for import, as described in the Encryption
Scheme below. Furthermore, assuming decompression and deserialisation are also valid, the file import happens inside a
database transaction, and so has consistency guarantees. In the event of import failure, it can be assured that data is
not left in a partial state and that the existing data is not corrupted (which is to say all, or nothing at all, is
imported).

An import identifier will have been created, outside a transaction and before any attempt at decryption, decompression
or deserialisation.

The import process follows the following steps, assuming deserialisation has taken place:

* The Privilege limit is checked, and the import is refused where it is exceeded.
* Every process definition version that could be approved is inspected by the process definition guard. The import is
  refused where one fails, naming the definition and the finding code, unless Skip definitions that fail validation was
  chosen, in which case the failing definitions are set aside and listed in the result.
* The safety snapshot of the configuration about to be replaced is taken.
* A database transaction is opened, and a lock is taken for the tenant, such that a second import into the same tenant
  waits for the first.
* The first thing done inside the transaction, when the package carries a process section, is the logical clearing of
  the tenant's process configuration, described under Processes below. It is restorable by the safety snapshot and by
  the transaction rolling back.
* For each entity (which is to say table) and for the tenant that the user is switched into, not the tenant of
  origination, all data is deleted logically (subject to audit). The import identifier is used to identify the import
  event that brought about the logical delete, such that it can be rolled back conceptually. This includes the approval
  history, which carries the import identifier in the same way, and the exhaustive instance datasets: a dataset is
  marked deleted and its rows, which are only ever read through a live dataset, are left in place rather than removed,
  because the application database role has no delete rights.
* The export model will be wholly iterated and data inserted, the graph registries before the models and case workflows
  that refer to them.
* Users left without a Role are recovered, as described under Role Import and Orphaned Users below.
* Assuming no errors the database transaction is committed. The import record is updated to confirm success.
* On error the database transaction is rolled back. The import record is updated to signal failure, and the error
  messages stored alongside it. Very little information is communicated for the reason of an import failure to the end
  user, although it is comprehensively stored in audit.

A transaction cannot be committed unless all inserts have occurred without error. Given that data is only updated in a
transaction, it is not possible to have a partial import, nor lose existing data as deletes happen in the same
transaction, and any exception, anywhere, brings about a transaction rollback.

## Approval History

Every entity under maker checker governance carries its approval history in the export: the full set of approval,
rejection, retraction and resubmission records for each exported entity, exactly as the checkers left them. On import
the history is replayed identically. Each imported entity keeps the version number it had at export, its history records
are re-pointed at the entity's new identifier in the importing tenant, and nothing else about them changes, so an entity
whose current version was approved at export is live the moment the import commits, under the approval of the checker
who originally approved it, while an entity that was awaiting approval imports still awaiting approval. The import never
approves anything on its own authority when the file carries a history.

A file having no such records is the exception, and for that file alone the import falls back to the earlier behaviour:
every imported entity is stamped approved at its current version, attributed to the importing user. The preview warns of
this beforehand.

One boundary is deliberate, in that the superseded row copies in the Version tables are audit history and are not
exported, so an entity that was awaiting approval of a pending change imports with its pending change as the current row
and its last approved version recorded in the history but not substitutable. Approving or retracting the pending change
in the importing tenant resolves it, exactly as it would have in the tenant of origin.

## Processes

The process feature's configuration travels in every package, in a section of its own, so that a process designed and
approved in a lower environment is promoted to a higher one by the same atomic import as the models and case workflows
it acts on. It is not a switch, because a binding names a case workflow status by identity and would be meaningless
without them.

Carried: the process definitions (BPMN processes and DMN decision tables), every version of each with the approval
history written on the version, the processes offered for a case status or workflow, the process bindings, the case
events, and the tenant's working calendar with its working periods and holidays. Never carried, with the reason: process
instances, the step ledger, the outbox, emissions, task claims, task completions, task emails and case decision
requests, all of which are the running state of one environment, keyed by its own cases and by engine task ids that
exist nowhere else.

On import every draft, pending or approved version is inspected by the process definition guard of the importing
environment before the safety snapshot is taken, and a package holding a version that the guard refuses, or whose
recorded key or hash does not match its document, is refused whole with the definition key and the finding code named to
the user and recorded in the audit log, unless the importer chose to skip definitions that fail validation, in which
case those definitions are left out and listed. A snapshot restore that fails the guard, because the guard has become
stricter since the snapshot was taken, is answered in the same way and no longer as an unexpected error. An approved
version keeps its approval history verbatim and arrives with its deployment cleared, so that the catalogue reconciler
deploys it to the engine of the importing environment immediately after the import commits, and at the latest on its
next pass. References from bindings, offers and case events to case entities and workflows are remapped to the entities
the same import created, and one that cannot be resolved is dropped. The import is a merge in effect, in two steps
inside the transaction. The first step is the logical clearing of the tenant's process configuration: its bindings,
offers, case events and working calendar (with its periods and holidays) are marked deleted, and so is every definition
version that no process instance refers to, and with it a definition left with no version. Marking is the only kind of
removal the application ever does, because the database login it runs as holds no DELETE right: each such row keeps its
place in its table with Deleted set, the time and user, and the id of the import that cleared it, and no read sees it. A
version an instance refers to is not even marked: it is marked deleted and kept, and its definition stays. The second
step inserts the package, matching a retained definition by kind and key. The Operator's Guide, under Moving processes
between environments, sets out the detail and what is left to do by hand (the run-as user, which the preview now warns
of).

The same section is part of every snapshot, so restoring a snapshot puts the process configuration back as it was, and
the safety snapshot taken before an import can undo a process import.

## Graphs

The graph configuration travels in every package, so that the case workflows and the model graph recalls that name a
graph registry still find it after an import into another environment. It is not a switch, for the same reason as
processes: the references to it are carried with the Models and Case Workflows, which are always included.

Carried: the graph registries, their edge definitions, and the role grants on each registry (which, like the other role
grants, are kept only where the package also carries the Role they name, so they travel with the Roles switch). Never
carried: the nodes, edges, edge events, communities, patterns and entity matches that the graph jobs derive from the
archive, the build state that records how far those jobs have read, and the explorations that individual users saved.
They belong to one environment's transactions and are rebuilt from them.

On import the tenant's registries, edges and grants are logically deleted, under the import identifier, and the
package's inserted. A registry or edge whose guid already exists in another tenant is given a new guid, as the other
entities are, and the Case Workflow and model graph recall references to it are remapped to the same new guid, so none
is left dangling. A grant that names a registry or a Role not in the package is discarded. Because the edge build keeps
its position per edge guid, the build state of the event edges the package carries is reset by the import, so the build
derives them again from the definition as imported; the edge that counts the cases of a registry is left alone, since
counting its cases a second time would double them. A package made before graphs were carried has no graph section, and
importing it leaves the target's graph configuration as it was.

## Role Import and Orphaned Users

When Roles are carried by the file, every existing Role and Role Permission belonging to the tenant is logically deleted
and replaced wholesale by the Roles contained in the imported file, in the same manner as other entities described
above.

Users are never included in an export or import (see Production Data above), and a User's allocation to a Role is by the
Role's GUID, not its database identity. If the .jemp file did not originate from the same environment, the Roles it
contains will carry different GUIDs to the Roles they replace. A Role in the file whose GUID is already used by a Role
of another tenant of the same environment is given a new GUID, as are its Role Permissions, and the Users of the
importing tenant then follow the same orphan rule. Role names may be the same in different tenants. Any User of the
tenant whose Role GUID matches no Role once the import has been applied becomes orphaned: they no longer resolve to any
Role, and since permission and login checks join through the Role, an orphaned User is functionally unable to use the
system at all. A User whose Role belongs to another tenant is not orphaned.

There is no way to automatically determine which imported Role an orphaned User should be reallocated to, since that
mapping does not exist anywhere in the imported file, so this cannot be resolved automatically as a data migration
concern. Instead, as the final step of every import, all Users in the tenant are checked for orphaning as a consequence
of the import. If any are found, a single Role named Orphaned Preservation Import is created and granted only the
permissions held by the User performing the import (every permission when that User is a landlord), and every orphaned
User in the tenant, not only the User who performed the import, is reallocated to it. The role therefore never carries a
permission the importer lacks. This is performed inside the same transaction as the rest of the import, so it either
succeeds alongside the import or rolls back with it.

With one exception, every User reallocated to the Orphaned Preservation Import role is also deactivated (Active = 0),
since a User silently gaining the permissions of the importer is not a safe default to leave standing. The exception is
the User performing the import: they are reallocated to the same temporary role but left active, so the import does not
lock out the person who just performed it.

This guarantees that the importing User is never locked out of the tenant after an import from a foreign environment,
but it is a deliberately broad, temporary measure for everybody else. Following such an import, an administrator should
review the membership of the Orphaned Preservation Import role via Administration, then Platform, then Security,
reallocate each User to the appropriate Role for their function, reactivate them, and then remove the temporary role.

## Compression Scheme

Serialisation happens using the MessagePack Library, which is a high performance binary serialiser:

https://github.com/MessagePack-CSharp/MessagePack-CSharp

The compression is provided for by the MessagePack Library and the compression scheme is Lz4BlockArray.

## Encryption Scheme

Serialisation of the export model containing all data is performed by MessagePack, and the result is a byte array that
is then encrypted with AES-256 in Galois/Counter Mode (AES-GCM), which both encrypts and authenticates.

The only secret is the password supplied during export and import. It must be at least 12 characters, the server refuses
to export with a shorter one, and there is no way to export without a password. The key is derived from the password
with PBKDF2 (HMAC-SHA256, 600,000 iterations) and a random 16 byte salt generated afresh for every file. The salt is not
secret, and is stored in the file, so that the same password gives a different key for every file and precomputed tables
of keys are of no use. No environment variable is involved in a file written now, so it can be imported into any Jube
environment given only its password.

The layout of a file is a header, the cipher text and the authentication tag:

| Bytes | Content                                                                 |
|-------|-------------------------------------------------------------------------|
| 4     | The marker `JEMP`.                                                      |
| 1     | The format version, currently 3.                                        |
| 4     | The PBKDF2 iteration count, big-endian, held so it can be raised later. |
| 16    | The random PBKDF2 salt.                                                 |
| 12    | The random AES-GCM nonce.                                               |
| n     | The cipher text, the same length as the compressed MessagePack.         |
| 16    | The AES-GCM authentication tag.                                         |

The header is authenticated as associated data, so altering any byte of the file, the header included, makes decryption
fail. Decryption cannot tell a wrong password from a damaged file and reports the same failure for both, so a file
reveals nothing about the password.

On import, the iteration count held in the header is accepted only where it is between 100,000 and 1,000,000, and a file
stating a count outside of that range is refused as not being a supported package.

Such is the strength of the scheme that there is no means to recover a file should the password become lost. It is
however possible to recover the unencrypted bytes from the export auditing, but only on the same instance of Jube that
created it.

### Compatibility

This format replaced earlier ones, and files written now cannot be imported by an earlier release. A `.jemp` file
exported by an earlier release can still be imported, and is read in the layout it was written in, so nothing exported
before the upgrade has to be exported again.

Import tells the layout from the file itself. A file that begins with the `JEMP` marker and format version 3 is read as
described above. Any other file is read as one written by an earlier release, which derived its key from the password
and a salt that the deployment held in the `PreservationSalt` Environment Variable, and which protected it with AES-256
in CBC mode and an HMAC-SHA256 of the contents. Two earlier layouts exist: one with a random initialisation vector per
file, and one with a fixed initialisation vector derived from the password, written before that was hardened. Import
tries the first and, when `JempFileLegacyEncryptionFallback` is True, which is the default, the second.

To import such a file the deployment therefore needs `PreservationSalt` set to the value the exporting deployment had,
and the file's password; where the exporting deployment had no `PreservationSalt`, leave it unset. A wrong password, a
wrong salt, a damaged file and a file that is no package at all are all refused with the same failure, without saying
which. The read is one way: Jube never writes the earlier layouts, and an imported file is held and exported afterwards
in the layout above.

Set `JempFileLegacyEncryptionFallback` to False when no file from the earliest releases remains in use, to remove the
second attempt. Both variables are described on
the [Environment Variables](../../Concepts/EnvironmentVariables/index.html) page.

## Auditing

There are several audit tables available for the Preservation functionality.

The Export table details all instances of an export, and includes unencrypted and encrypted bytes of the export model:

```sql
select *
from "Export"
```

Returning, for each export, its Guid (being the name of the file), the CreatedDate, the CompletedDate, the Version of
the export model, the Bytes and EncryptedBytes, and InError alongside the ErrorStack where the export failed.

The Import table details all imports of .jemp files, or rather bytes:

```sql
select *
from "Import"
```

Returning, for each import, its Guid, the CreatedDate, the CompletedDate, the Bytes of the file as uploaded, the
ExportGuid and ExportVersion of the package imported, and InError alongside the ErrorStack where the import failed. The
restore of a snapshot is recorded in the same table, without bytes.

For both tables the CreatedDate is the time at which the operation started, the row being written beforehand, and the
CompletedDate is the time at which it finished.

The PreservationDiff table details every comparison and preview, whether of a package against the live configuration, of
a snapshot against the live configuration, or of two snapshots, with the counts of what was added, removed and changed
and the human-readable result held in a jsonb column named Json:

```sql
select "Id",
       "DiffKindId",
       "LeftSnapshotId",
       "RightSnapshotId",
       "RightLabel",
       "AddedCount",
       "RemovedCount",
       "ChangedCount"
from "PreservationDiff"
```

The PreservationSnapshot table holds the snapshots, including those taken before an import.

## Permissions and security

| Permission | Name                                 | Allows                                                                                                                                         |
|------------|--------------------------------------|------------------------------------------------------------------------------------------------------------------------------------------------|
| 38         | Allow Preservation Import and Export | The Preservation menu item, exporting, previewing and importing a package, and taking, listing, comparing, downloading and deleting snapshots. |
| 63         | Import Preservation Snapshot         | Restoring a snapshot.                                                                                                                          |

A user without the permission receives 403, and an unauthenticated request receives 401. Every operation is confined to
the tenant that the user is switched into.

Holding permission 38 is not of itself sufficient to import, keeping in mind the Privilege limit described above, which
ensures that an import can never be used to obtain permissions the importing user does not already hold.
