---
layout: default
title: Code Review Pipeline
nav_order: 11
parent: Developers
---

# Code Review Pipeline

Every change passes the same checks, in the same order, before it is committed. This page sets out the stages, what each
one checks and what counts as passing. The rules the checks hold the code to are in
the [Manual of Style and Patterns](../ManualOfStyleAndPatterns/index.md), and the tests they call on are described
under [Testing](../Testing/index.md) and [Validation Patterns](../SoftwareValidations/index.md).

## The stages at a glance

| Stage                                                    | What it settles                                                      | Passes when                                                              |
|----------------------------------------------------------|----------------------------------------------------------------------|--------------------------------------------------------------------------|
| 1. [Scope and snapshot](#scope-and-snapshot)             | Which files the change consists of                                   | The list is fixed and the tree as it stood can be recovered file by file |
| 2. [Baseline](#baseline)                                 | What was true before the change was reviewed                         | The build, the unit tests and two migrated databases are recorded        |
| 3. [In use](#in-use)                                     | That nothing dead is carried forward                                 | Everything the change added is used, or has been wired in or removed     |
| 4. [Structure and patterns](#structure-and-patterns)     | That each file is where it belongs and is shaped as its siblings are | No confirmed departure from the manual remains, and the build is green   |
| 5. [Correctness and security](#correctness-and-security) | That the code does what it says and refuses what it should           | Every finding is corrected, or recorded with its reason                  |
| 6. [Completion](#completion)                             | That the feature is whole                                            | Every item of the completion list is met                                 |
| 7. [Closing gates](#closing-gates)                       | Migrations, formatting, inspections and generated files              | Each gate is clean, on a green build                                     |
| 8. [Proof](#proof)                                       | That the whole solution works                                        | Every build and every suite is green                                     |
| 9. [Hand-over](#hand-over)                               | What is left behind                                                  | The tree is tidy, and the commit message and the report are written      |

The order has a reason at each step. Dead code is removed before anything is reviewed, so that no effort is spent on it.
Structure is settled before the correctness review, so that every file is read where it will finally live. The tests are
written after the review, so that they test the operations that survived it. And the full suites are run once, at the
end, on the tree that is to be committed.

## How the work proceeds

A change is corrected one small item at a time. An item is one finding in one file, the inspection of one file, or one
kind of suggestion across one folder, and it has one gate that proves it: the inspection of the file is clean, a search
finds nothing left, a named test passes. Builds are made for a batch of items and not for each one. An item that could
not be proved by a single gate, or that would touch more than about ten files, is divided before it is started.

- One item is open at a time. It is finished and proved, or put back with the reason, before the next is opened.
- Only the item is changed. Anything else that is noticed on the way is added to the end of the list and is not
  corrected there and then, unless it prevents the item from passing its gate.
- An item that has passed is not reopened. If a later gate shows that it was wrong, that is a fresh item.
- After every ten items, the files changed are matched against the items completed. A changed file that no item accounts
  for is investigated, and is either recorded as an item or put back by hand, before the work continues.
- A stage ends when every item has passed or carries the reason it was not done.

A batch is proved by one build and the tests its changes can reach, with Vitest where a Vue file changed, and the whole
of the `Unit` category runs at the end of each stage that changed code. A red build or test is corrected before the next
batch. The suites that need a database run in full at the proof stage, with two exceptions: a test class that has just
been written is run once on its own, so that it is known to pass, and the migration and schema tests run as the gate of
the migration step.

## Scope and snapshot

The change is the set of files that differ from the last commit: modified, staged, renamed and untracked. A file equal
to its committed copy is out of scope, and is edited only where a correction inside the scope requires it, as with the
call sites of a rename, a registration or a resource entry, or where a closing gate cannot go green without it. Every
such edit is listed in the report.

A copy of the files in scope is taken first, so that anything the checks change can be recovered file by file.

## Baseline

The solution is built in Debug and its errors and warnings are counted. The unit tests of xUnit and of Vitest are run
and their failures recorded. Two databases are migrated from the tree as it stands: one a fresh installation, the other
an upgrade of a database at the released version. They are what the migration step and the proof later compare against.

Anything red at this point was red before the checks began. It is still corrected, and the report says that it was
inherited.

## In use

Nothing dead is carried forward, since whatever is carried forward is restructured, reviewed, tested and documented by
the stages that follow. The check starts from the application itself, which lists every route it really maps. A route in
the source that the running application does not map is a finding of its own.

| Thing                                                      | It is in use when                                                                                          |
|------------------------------------------------------------|------------------------------------------------------------------------------------------------------------|
| Page                                                       | It has a route, and a hub card, a menu entry or a link reaches it, under a permission that some role holds |
| Component, composable, store or client function            | Something reachable imports it, and the path that renders or calls it can happen                           |
| Endpoint                                                   | A reachable page calls it, or it is a documented integration surface such as the invoke and callback API   |
| Service method, repository method, query, validator or DTO | An endpoint in use, an Ask Jooby tool, a background task or another method in use calls it                 |
| Ask Jooby tool                                             | An Ask Jooby agent holds it                                                                                |
| Table or column                                            | Code reads it, and does not only write it                                                                  |
| Resource key, locale key or permission                     | Something in use names it                                                                                  |

A caller that exists only in a test, a stub or a page of documentation is not a caller.

Something the change added that nothing uses is either the missing link of a feature that is plainly present, in which
case it is wired in, or it is removed together with everything that existed only to serve it. Something that was already
committed is not removed: it is listed for a decision, because a route may have a caller outside the repository.

## Structure and patterns

Every file in scope is held to the [Manual of Style and Patterns](../ManualOfStyleAndPatterns/index.md):

- the slice is complete, and each part is in the folder and the namespace of its form;
- data access is a Repository where it concerns one table and a Query where it spans tables, and a service, an endpoint
  or a background task reaches data through one of the two;
- there is one type to a file, with data types in `Models`, interfaces in `Interfaces` and exceptions in `Exceptions`,
  and no partial classes;
- names agree across the layers, from the table to the title of the documentation page;
- the hub cards and the menu entries of a screen are in place, and each Vue screen keeps the rules of the user
  interface;
- the shapes that recur as defects are absent: a repository that joins to fetch a display name, raw SQL outside the data
  layer, a static registry set once when the application starts, and a helper filed in a project because it is
  convenient and not because it belongs there.

A departure is corrected, not listed. The stage passes when no confirmed departure remains and the solution builds.

## Correctness and security

The change is then reviewed in full for correctness: what the code does against what it is meant to do, its error paths,
its concurrency, its handling of null and of empty input, and its behaviour at its limits. The vendored `Accord`
projects are not reviewed. A correction keeps the rules of the manual, and each defect that is corrected receives a test
that fails without the correction. A finding that is not corrected is recorded with its reason and is not dropped.

A security review of the same change follows. The penetration tests prove that the surface refuses what it should; this
review reads for what a test would not think to try. What it confirms is corrected.

The stage passes when the findings of both reviews are corrected or recorded, and the solution builds.

## Completion

The reviews have changed code, so the structural checks are repeated for the files they touched. The feature is then
checked for wholeness, in this order.

**Ask Jooby tools.** Every feature the change adds is offered as tools. Each tool is held by the Ask Jooby agent whose
domain it is, each tool, parameter and DTO member is described well enough to be chosen, and the flags that say whether
an operation is idempotent or destructive are true. The questions a user would ask reach the tool, and
the [agent hierarchy](../../AskJooby/AgentHierarchy/index.md) is brought up to date. This comes after the reviews so
that the operations described are those that survived them, and before the tests so that the tools are tested.

**Hub cards and navigation.** Every card, group and menu entry the change adds is in the domain it belongs to and in
operational order: the cards of a Model follow the order in which the engine processes a transaction, and those of other
records follow the life of the thing. A screen is reached from one place. The agents, the documentation and the tests
that guard the placement agree with it.

**The rules of the user interface.** Each Vue screen that changed is checked rule by rule: every control in a titled
card, cards open at first sight with the choice of the user remembered, one search card above a grid that is searched,
one primary action to a card and placed last, updates in a dialog where the page calls for one, a layout that does not
move when a panel opens, and a button that cannot yet act shown disabled with its reason. A departure is moved onto the
component that is the reference for the rule.

**Demonstration data.** Every feature works on a fresh installation, with enough demonstration data to be understood.
The data is guarded on a database that already exists: rows are found by identity and never by position, nothing a
person has changed is altered, and what is missing is recreated. Every rename made by the earlier stages has reached the
demonstration data.

**The routine purge, and the counters.** A table that only grows, such as a performance counter, a metric, a log, an
event, a history or a journal, has an entry in the routine purge, or is purged by a named task of its own, or is shown
to be state that is updated in place. A table without one is given its entry, an index on the date column the purge
filters by, its retention setting where it has one of its own, a line
on [Data Retention and Legal Hold](../../Concepts/Retention/index.md), and a test that a row older than the period is
deleted and a more recent one is kept. A counter table added by the change is checked further: its durations are whole
elapsed times, the unit of each is in the name or the comment of its column, and every one of its columns is written.
The rules are in the [manual](../ManualOfStyleAndPatterns/index.md#performance-counters-and-instrumentation).

**Seen once.** Every page in scope is opened in a browser and each action on it is used once: there is no error in the
console, no failed request, and no placeholder that never fills. Every endpoint in scope has returned a success to a
legitimate request from its own caller. A penetration test is never the first time that anything runs, because such a
test proves that a working surface refuses what it should and says nothing useful about a surface that never worked. A
failure here is a defect, corrected with a test that fails without the correction.

**Penetration test coverage.** There is one row for every route the application maps, and not only for those the change
added. The row gives the permission of the route, or the reason it is open to any signed-in user or to anyone; whether
the generic sweep reaches it; its targeted class; and, for a route outside the standard set, a role matrix and a test
that the row of another tenant behaves as a missing one, each by name. Every text field of the request body is among the
fields attacked and every maximum of a validator is among the limits tested. A gap is closed by writing the test.
See [Validation Patterns](../SoftwareValidations/index.md) for the suite.

**The minimum tests.** Each kind of code has a minimum, and whatever is missing is written.

| Code                                | Minimum                                                                                                                                                                                                                 |
|-------------------------------------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| A slice of the Repository form      | Identity, permission, tenancy, the normal path, each validation rule, tampering with fields the server owns, missing rows, approval where the entity is versioned, cancellation, audit, logging and the bounds of lists |
| A slice of the Query form           | Identity, permission, tenancy, cancellation, audit and logging, and the read itself: known rows, the empty result, ordering, limits and every filter                                                                    |
| Pure logic                          | A `Unit` class covering the normal case, each branch, the boundaries, and null or empty input                                                                                                                           |
| A background task                   | That the work is done once, that a failure is recorded and does not end the loop, and that cancellation stops it                                                                                                        |
| An Ask Jooby tool                   | Its result on known input and its permission gate                                                                                                                                                                       |
| A migration that transforms data    | That the transformation gives the expected end state                                                                                                                                                                    |
| A route in the Vue application      | A Playwright specification that visits it                                                                                                                                                                               |
| A component, or a module with logic | A Playwright or a Vitest specification that exercises it                                                                                                                                                                |

Every test class carries a category that a workflow filter names, and every class that touches the database is in the
`Database` collection. A test makes no assertion about speed, does not sleep to synchronise, and is not retried to hide
an intermittent failure.

**Documentation.** Everything the change did that a user, an operator or an Ask Jooby agent can see is written down, on
the page where a reader would look for it. Each claim on a changed page is checked against the code, and the pages that
the change made wrong are found and corrected. Every test has its row under [Testing](../Testing/index.md), and every
setting is on [Environment Variables](../../Concepts/EnvironmentVariables/index.md).

**FAQ entries.** Every feature, page, setting, permission and behaviour that the change makes visible to a user has its
questions and answers on the matching page under [FAQ](../../FAQ/index.md), in the form those pages use: a line that
reads `**Q: …?**`, and beneath it the answer, beginning `A:`. The entries are checked. Each is in that form, because a
page whose parent is FAQ is divided at its question lines, so that the documentation corpus holds one answer for each
question. Each claim is true of the code, and an entry that the change made false is corrected. No question is asked
twice, every link resolves, and each question retrieves its own answer from the documentation corpus that Ask Jooby
reads.

**Resources and locales.** Every resource key has an entry in the file of every language, and so has every key of the
Vue application. A translation is a translation, and not the English copied in.

## Upgrade guidance

The [upgrade page](../../GettingStarted/Upgrading/index.md) is checked against the migrations and every changed default,
setting, route, permission and behaviour, edge cases included. It states first the material risks of the migration: how
long it can take and what drives that, that one jobs node performs it while nothing else writes, the backup and
rehearsal that come before it, and how it resumes if interrupted. A migration whose duration grows with the data is
questioned before it is accepted as part of start-up.

## Closing gates

The gates run in this order, each on a green build.

**Migration flatten.** The schema and the demonstration data that the branch adds live in one standing set of five
classes in `Jube.Migrations/Branches/VueVapor`: `DatabaseMigration`, `SeedDemonstration`,
`WriteArchiveKeyHistoryAndMakeKeysUnique`, `BuildIndexesConcurrently` and `MoveHashFieldsToTopLevelKeys`, the last of
which touches only the cache and so runs once every database step has succeeded. A migration class added by the change
is folded into that set at the place where the thing it touches is created, and is then deleted. A statement that
corrects an earlier statement of the set is folded into the original. A table or a column that only the branch created
and nothing reads is not created at all. A migration that has been released is never edited, and no drop of a released
object is written.

The flatten is never left without its proof. A fresh installation and an upgrade are migrated again and compared with
the two databases of the baseline, and every difference other than identities, timestamps and the order of rows is
explained by a deliberate change. The migration and schema tests then pass, and the figures those tests pin are brought
up to what the proof shows. The proof runs whether or not anything was folded.

**Formatting of the Vue application.** prettier is applied to the Vue files in scope, and then ESLint to the same files.

**Inspections.** The inspections run in a fixed sequence, so that each pass leaves less for the next:

1. The files in scope are inspected in Rider.
2. The mechanical kinds are corrected by rule: an unused `using`, a redundant qualifier, a redundant pair of parentheses
   and the like.
3. The files are inspected again, and what remains is implemented one kind at a time.
4. The kinds that
   are [read before they are changed](../ManualOfStyleAndPatterns/index.md#inspections-that-are-read-before-they-are-changed)
   are settled one at a time, with the code around each one read.
5. With the warnings and the suggestions clear, the files are inspected at the level of hints with JetBrains
   InspectCode, and the hints are implemented.

The gate passes when every file was analysed and none carries a warning, a suggestion or a hint beyond those recorded
with a reason. An error that Rider reports on a green build is explained and never passed over.

**Settled habits become settings.** A habit that is settled and that a setting can enforce is moved into
`.editorconfig`, so that the next inspection reports a breach unaided. A setting is kept only if a deliberate breach is
reported and the inspection of the scope raises nothing that is correct as written.

**Generated artefacts are current.** One ordinary build regenerates the corpus that Ask Jooby retrieves from and
the [schema pages](../../Schema/index.md). The types generated from the DTOs in `Jube.App/Vue/src/generated` are
regenerated, the test pages match the test assembly, and the screenshots in the documentation match the screens
(`npm run docs:shots:check`).

**Scan again.** The structural checks of stage 4 are repeated until nothing confirmed is left.

## Proof

Everything that continuous integration runs is run in full on the tree as it will be committed.

| Proof                              | Passes when                                                                                                                                                                                      |
|------------------------------------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Build                              | Debug and Release build with no errors                                                                                                                                                           |
| Guarding of the demonstration data | From each starting state of an existing database, the data is applied and nothing a person changed is touched (the `SeedState` category)                                                         |
| Demonstration data                 | A fresh installation and an upgrade hold the same content apart from the explained changes, a second start adds no rows, and every table the change created has data or a reason for having none |
| xUnit, the first slice             | Every category but `PenTest` is green against a freshly migrated database                                                                                                                        |
| xUnit, `PenTest`                   | The penetration tests are green, alone, on a database of their own                                                                                                                               |
| The Vue application                | `npm run ci` is green (the prettier check, ESLint, `vue-tsc`, Vitest and the build), and then the Playwright tests (`npm run test:e2e`)                                                          |
| Supply chain audit                 | Every NuGet and npm package has been assessed as below, and each finding is listed with its package, version and where it is referenced                                                          |

The two xUnit slices are those of the end-to-end workflow, which [Validation Patterns](../SoftwareValidations/index.md)
describes, and the measures behind the last row are on [Supply Chain Assurance](../SupplyChain/index.md). CodeQL and the
ZAP scan run in continuous integration on the pull request. CodeQL runs the security and quality queries together with
`AlertSuppression.ql`, which reads a `// codeql[rule-id]` comment on the line above a finding. GitHub code scanning ignores the
suppression a comment records, so `ci/codeql-filter.py` removes those results, together with the vendored `Accord.*` projects, the
rules `.github/codeql/codeql-config.yml` excludes because they are wrong for this codebase. The tests are scanned like the product code. Each suppressing comment has its reason in `.github/codeql/accepted.json`. `.github/codeql/gate.py` fails the
job on any finding left, on a comment with no register entry and on an entry whose comment is gone. The repository variable `CODEQL_GATE` decides
whether that fails the job: `enforce` fails it, and `report`, the default, lists the findings and passes. Only the filtered result is uploaded to GitHub code scanning, from this job and on every push to `master`, so the alerts there are this job's and nothing else's, and an alert closes when a later analysis no longer holds it. The `codeql-*` artifacts of the run hold the same reports and the list of suppressed findings, and the evidence of the gate carries a CodeQL section with the counts.

### Supply chain audit

The audit covers every NuGet and npm package the solution resolves, direct and transitive, runtime and development. It
reports and does not upgrade.

| Check                        | What is assessed                                                                                                                                                                                                                                                  |
|------------------------------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Vulnerabilities              | `dotnet list package --vulnerable --include-transitive`, `npm audit` over the whole tree and `npm audit --omit=dev` over what ships, and the package warnings Rider raises                                                                                        |
| Deprecated and behind        | `dotnet list package --deprecated`, `dotnet list package --outdated` and `npm outdated`                                                                                                                                                                           |
| Licences                     | The licence of every resolved package. Anything not plainly permissive is read and classed: a condition the product must keep (such as a notice or a watermark), copyleft, commercial or fee-bearing, or unknown                                                  |
| Commercial exposure          | Packages whose terms change from one version to the next, such as a move to a commercial licence or a fee on published releases, are held below the version where the terms change, and the publishers of the direct dependencies are checked for further changes |
| Outside the package managers | Vendored code and assets, and the third-party container images, where the change adds or alters them                                                                                                                                                              |

A failure is investigated and corrected, and the tests that failed are then run again with their classes. Each full
suite runs once: a whole slice is run again only when a correction touched something most of it shares, such as a
migration or start-up, once everything that failed has passed on its own. A test is not retried into passing, since an
intermittent failure has a cause. A failure whose cause lies outside the scope is still corrected, with the smallest
change that does it, and is reported as such. If a suite cannot be made green the change is not complete, and the report
says so in its first line.

## Hand-over

The containers, databases and build debris that the checks created are removed. Files that look like leftovers of other
work are listed and not deleted. The commit message is written for the change as it stands. The report gives, stage by
stage, what was found and what was corrected, every test written, every edit outside the scope, whatever was red at the
baseline and what became of it, and the questions left for a decision, each with a recommendation. Nothing is committed
by the pipeline itself.
