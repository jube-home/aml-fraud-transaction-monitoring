---
layout: default
title: RAG Corpus Constituting the Schema
nav_order: 2
parent: RAG Corpus
grand_parent: Ask Jooby
---

# Constituting the Schema

The platform's tables are described to Ask Jooby, and to every reader of the documentation, by the pages under
`docs/Schema`: an overview, one page for each of 16 areas and one page for each of 392 tables (409 pages in all at the
time of writing). The pages are not written by hand and are not read from a database. They are inferred, at build time,
from one thing that is already in the repository: the linq2db classes of `Jube.Data/Poco`, which state the schema
exactly, down to each column's exact type and comment, and which declare the relationships the code uses. The
FluentMigrator migrations of `Jube.Migrations`, which say how the schema came to be, are not read by the build; they are
read by the tests that prove the classes say the same. The code is the project `Jube.Schema`, run by the command
`--schema-constitute` of `Jube.App` (see [The build steps](../BuildSteps/index.html) for the target, its switches and
its console output).

The reason is that the platform is code first. A database is the result of the migrations, and the classes say exactly
what that database is, so anything a database can say about itself, the classes can say before there is a database, and
without running a migration. A build that needed a database would need one to be running, migrated and reachable, in
every place the build runs, including the container image build and continuous integration; this one needs none.
Migrations and a database appear only in tests, which prove that the classes are right (below).

The authority runs in one direction. The migrations express intent, the database they build is the authority, and the
classes are written to say exactly what that database is. Three tests hold the three together: the live-catalogue guard
holds the migrations and a migrated database together, `PocoSchemaEqualityTests` holds the classes and the migrations
together, and so the classes equal the database. A column added by a migration whose class does not say so fails the
equality test, by table and column, with the attribute to write.

## The pipeline

```text
 Jube.Data.dll (Poco, Schema)
        |
 PocoSchemaReader   the whole schema, read from the attributes of every class:
                    a SchemaDescription (tables, columns, indexes, constraints,
                    comments, partitions)
 PocoReader         the class names and the [Association] relationships
        |
 SchemaPocoJoin     membership, mapped relationships, the dynamic SQL denied flag
        |
 Relationships/     relationships: declared, mapped in code, by name
        |
 Rendering/  Diagrams/      pages: docs/Schema/**/*.md
```

`SchemaConstitution.Constitute` runs the stages in this order and records the time of each (the `Timings` line of the
console output: `read`, `join`, `render`). The only input is `Jube.Data.dll`, and that is all the `ConstituteSchema`
target watches besides the pages themselves and `Jube.Schema.dll`: a change to a class regenerates the pages, and a
change to a migration alone does not need to, because the build does not read migrations. A migration changed without
the matching class fails `PocoSchemaEqualityTests`, and that is the intended signal.

The second path, the one that reads the migrations, is kept for the tests and for nothing else:

```text
 Jube.Migrations.dll
        |
 Recording/   run every Up() against a recording processor, no connection:
              SQL text per migration, in version order
 Statements/  parse every statement with pgsqlparser
 DoBlocks/    read each DO block as PL/pgSQL, evaluate it against the schema built so far
        |
 Fold/        apply statements in version order: a SchemaDescription
        |
        +---- equals the classes' description  (PocoSchemaEqualityTests)
        +---- equals the live catalogue         (SchemaConstitutionConventionTests)
```

The rest of this page describes that path first (it is the proof that the classes are right), then the classes, then the
pages.

## Recording the migrations without a connection

`Jube.Schema/Recording` loads every class of `Jube.Migrations` that carries a `[Migration]` attribute (318 at the time
of writing), creates it with stub services, and runs its `Up()` against a recording processor in place of a database.
FluentMigrator turns each expression into the SQL text its PostgreSQL generator would send; the processor keeps that
text instead of sending it. The migrations are recorded in version order. Each migration is recorded twice, a little
over a second apart, and the two recordings are compared: a statement whose text differs between the two passes depends
on the clock or on chance and is marked volatile; `RecordingDeterminismTests` proves that every statement that differs
between two recordings is flagged, and that only data statements are ever volatile, never schema statements.

While recording, the fold is itself the answer to a migration that asks the schema a question (does this table, column,
constraint or index exist yet): the recorder is given the fold as its existence oracle and tells it each migration's
statements as they are recorded.

Not everything can be recorded. A migration that runs a delegate with a database connection, queries the live schema
with no oracle to answer, or touches no schema at all is classified rather than guessed at.
`RealMigrationClassificationTests` pins the list, so a new migration of this kind fails the test until it is classified
there. At the time of writing nine of 318 migrations are not recorded in full:

| Version          | Migration (folder)                                                                  | Status  | Why                                                                                                                                                                                                                                                             |
|------------------|-------------------------------------------------------------------------------------|---------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| 20250405191701   | `MigrateLegacyRedisKeysAfterDatabaseMigration` (GitHubIssueBranch6)                 | none    | Renames keys in the cache service and issues no database statement; never instantiated. Listed in `DataOnlyMigrations`.                                                                                                                                         |
| 20260706133100   | `RenameLatestCountInRedisToReferenceDateLatest` (GitHubIssueBranch139)              | none    | The same, for counter keys. Listed in `DataOnlyMigrations`.                                                                                                                                                                                                     |
| 20260917140000   | `AddDynamicSqlMissingTenantForeignKeys` (AskJooby)                                  | partial | Reads orphan counts through a connection delegate to refuse the foreign keys that follow, and writes nothing; the foreign keys are recorded.                                                                                                                    |
| 20260921130000   | `ConvertArithmeticAbstractionCalculationsToCoder` (AbstractionCalculationCoderOnly) | partial | Rewrites rows of two tables through a connection delegate, which is data only; the column drops that follow are recorded.                                                                                                                                       |
| 20260928065900   | `HttpResponseHeaders` (GitHubIssueBranch139)                                        | none    | Queries the schema with no oracle available, which a recording cannot answer; classified as a schema query.                                                                                                                                                     |
| 2026120212000000 | `DatabaseMigration` (VueVapor)                                                      | partial | Names the model source of existing Case Workflow XPath rows from their free text path, and stores the names that rule code and the response use as tokens, through connection delegates; data only. The schema statements are recorded.                         |
| 2026120212000100 | `SeedDemonstration` (VueVapor)                                                      | partial | Runs one large seed script, and the two scripts that write the seeded users with password hashes nobody knows, through a connection delegate; data only. The other seed scripts are recorded.                                                                   |
| 2026120212000200 | `WriteArchiveKeyHistoryAndMakeKeysUnique` (VueVapor)                                | partial | The ArchiveKey upgrade runner: its schema statements are recorded from the worker statement lists the runner also executes; the row rewrites, the duplicate clean-up and the expression indexes dropped from `Archive` depend on the data and are not recorded. |
| 2026120212000300 | `BuildIndexesConcurrently` (VueVapor)                                               | partial | Rebuilds an index an interrupted concurrent build left invalid through a connection delegate; every index it can rebuild is recorded from the statements that follow.                                                                                           |

The live-catalogue guard (below) is what proves that none of these changes the constituted schema where it should.

## Parsing and the DO blocks

Every recorded statement is parsed with `pgsqlparser`, the PostgreSQL parser the platform already uses elsewhere
(`Statements/StatementParser.cs`); `RecordedStatementParsingTests` pins that none of the 8,003 recorded statements fails
to parse. Statements the fold has no rule for are listed rather than ignored (`Unhandled` in the description, which
`RealDoBlockTests` and `RealMigrationFoldTests` require to be empty).

Many migrations (94 of them) wrap their statements in a PL/pgSQL `DO` block, mostly to comment a column only if the
column exists. These blocks are not skipped. `DoBlocks` reads each block's body as PL/pgSQL (`ParsePlpgsql`), classifies
it, and evaluates it against the schema the fold holds at that point in history:

| Disposition          | Meaning                                                                                 | Count at the time of writing              |
|----------------------|-----------------------------------------------------------------------------------------|-------------------------------------------|
| DataOnly             | The block changes rows and never the schema (`DoBlockClassifier`)                       | 104                                       |
| TemporaryObjectsOnly | The block creates and drops tables of its own that exist only while it runs             | 8                                         |
| Evaluated            | The block carries schema statements, which the interpreter executes in the fold's state | 444                                       |
| Excluded             | The block cannot be part of a description, and says why (`DoBlockExclusions`)           | 1                                         |
| NotEvaluable         | A shape no template covers                                                              | 0, and the rule test fails if it is not 0 |

An evaluated block matches one of four templates (`DoBlockTemplates`): a guarded dynamic statement (an `IF` over an
existence test that `EXECUTE`s a `format(...)` string, 397 blocks), a guarded literal statement (30), a loop over
catalogue rows that runs a statement for each (13), and a scalar lookup that reads one catalogue value and uses it (4).
The interpreter (`DoBlockRun`, `QueryEngine`, `ExpressionEvaluator`, `Functions/`) evaluates the catalogue queries and
the PostgreSQL functions the blocks use (`format`, `quote_ident`, `quote_literal`, regular expression and `LIKE`
matching) against a virtual catalogue built from the fold's own state, so a block that comments every table with a given
column comments exactly the tables that had that column at that version.

The one exclusion is the block of migration 20263108340000, which creates one `GraphEdgeEvent_YYYYMM` partition for each
month counted from the current date. The children differ from one database to the next and are not part of the
description; the partitioned parent and its partitioning are.
`TheExcludedBlockReallyDependsOnTheClockAndTheInterpreterRefusesToGuessIt` proves the block does depend on the clock.

### When the rule test fails after a new migration

`RealDoBlockTests` pins the counts above and fails in two cases, each with a message that names the block by version,
migration and position:

1. A new `DO` block has a shape that no template evaluates and is not excluded
   (`NoDoBlockIsLeftUnevaluableOrUnexcluded`). There are two ways out: make the block a shape the interpreter evaluates,
   which is any of the four above (rewrite the migration, or extend a template in `Jube.Schema/DoBlocks`), or, only for
   a block whose effect depends on the date or on chance, declare a `DoBlockExclusion` with a reason in
   `DoBlockExclusions`. Then update the pinned counts in the test; the live-catalogue guard tells you whether what you
   wrote is right.
2. A new block's counts change the pinned totals (557 blocks: 104, 8, 444, 1). Update the numbers deliberately, after
   checking that the new blocks are in the disposition you expected.

## The fold

`Fold/SchemaFold` applies the recorded statements, in version order, to a `SchemaDescription`: the schemas and
extensions, and for each relation its columns (type, nullability, default, identity), constraints, indexes, comments
and, for a partitioned table, its partitioning. Handlers exist for `CREATE` and `ALTER TABLE`, `DROP`, `RENAME`,
`CREATE INDEX`, `COMMENT` and the extension and schema statements. Types are rendered the way the catalogue reports them
(`TypeNameRenderer`) and expressions are normalised (`ExpressionNormaliser`), so that what the fold holds can be
compared with what a database holds. The description has a canonical text form (`CanonicalSchemaSerialiser`) used by the
tests to prove two folds identical.

## The join with the mapped classes

The schema pages describe the tables the platform uses, which are the tables of the linq2db classes. `SchemaPocoJoin`
joins the description `PocoSchemaReader` reads to the class names and the associations `PocoReader` reads, both from
`Jube.Data.dll`:

* **Membership.** A table has a page when a class maps it. A table with no class makes the build report it by name
  (`ANewTableWithNoClassIsReportedByName`); there is no list of tables allowed to go without a class, and every table
  has one, including the two `ArchiveKeyBackfill` tables, the `Cache*` tables and `CaseExecutionLog`. Partition children
  need no class, because the partitioned parent maps them and states them with `[TablePartition]`, and their pages say
  so.
* **Relationships mapped in code.** An `[Association]` attribute on a class is a relationship the code declares; it
  joins the foreign keys the database declares as a source of joins (below). An association whose key columns or target
  do not exist cannot be joined, and `NoAssociationNamesAColumnOrATableTheMigrationsDoNotCreate` fails with the
  association named. Fix it to the real key, or remove the `[Association]` (a property that only carries preserved data
  keeps its `[Key]` and needs no association).

Everything else about a column, its type, nullability, default, identity, key, comment, index and constraint, is not
read by the join: it is read by `PocoSchemaReader`, and that is the description the pages are rendered from. The
equality test compares it with the description folded from the migrations (next section).

## The classes carry the whole schema

The classes in `Jube.Data/Poco` state the schema as well as map it. Every column property carries, one attribute per
line and in this order: `[Column(Order = n)]` (the position of the column in the table), `[ColumnType("...")]` (the
exact database type as the fold writes it), `[NotNull]` or `[Nullable]` (the database's nullability, whatever the C#
type says), `[PrimaryKey]`, `[Identity]` with `[ColumnIdentity(...)]`, `[ColumnDefault]`, `[ColumnGenerated]` and
`[ColumnComment]`, then the `[Key(n)]` of MessagePack and anything else. Every class carries `[Table]` and
`[MessagePackObject]`, then `[TableComment]`, `[TablePartitionedBy]`, one `[TablePartition]` for each child of a
partitioned table, `[TableStorage]`, `[PrimaryKeyConstraint]`, and the `[UniqueConstraint]`, `[ForeignKeyConstraint]`,
`[CheckConstraint]` and `[TableIndex]` attributes sorted by name. The house attributes live in `Jube.Data/Schema`,
derive from `System.Attribute`, and are read only by `PocoSchemaReader`; linq2db ignores them. The exact type is never
put in linq2db's `DbType`, `Length`, `Precision` or `Scale`, because `DbType` changes the parameter type linq2db sends.
The C# type of a property is the platform's choice and is not read: the `[ColumnType]` and `[NotNull]` or `[Nullable]`
say what the database holds, which is why a property can be `int?` over a `NOT NULL` column until a later pass tightens
it, and why a few properties have a C# type the database column cannot supply (listed for the owner in the plan
`schema-odd-database-types.md`).

A partition child (`CacheSetHash_0` to `CacheSetHash_3`, `GraphEdgeEventDefault`) has no class of its own: the class of
its parent states it with `[TablePartition("name", "bound", Comment = ..., Storage = [...])]`, and an index on the child
is a `[TableIndex(..., Partition = "name")]` of the same class. The children whose names depend on the date (the monthly
`GraphEdgeEvent_YYYYMM`) are not part of the description. The equality test once left the partition children out of its
comparison, and the first run of the pages from the classes showed it: the two pages that carry partition blocks
differed, which is how the missing facet was found; the comparison now includes them.

A column that the migrations created but the platform has never written through the entity is mapped with
`[Column(SkipOnInsert = true, SkipOnUpdate = true, Order = n)]` and `[IgnoreMember]`, so that `Insert(entity)`,
`Update(entity)` and `BulkCopy` write exactly what they wrote before the column was mapped. A vector column (the
`Embedding` of the Ask Jooby tables, `vector(1024)`, or `halfvec(1024)` on `AskJoobyRagChunk`) also carries
`SkipOnEntityFetch = true`, so that an entity read never selects the vector and never has to convert the provider's
value; the platform reads and writes vectors only through its own SQL (`::vector` and `::halfvec` casts in the search
and sync queries).

### Adding or changing a column, index, constraint or comment

There is no generator. The attributes are written by hand, in the same change as the migration:

1. Write the migration, with `COMMENT ON TABLE` and `COMMENT ON COLUMN` for everything new.
2. Write the same facts on the class: the property with its attributes, or the class attribute for the index, constraint
   or table comment, exactly as the migration states them (the comment text is compared byte for byte).
3. Run `PocoSchemaEqualityTests`. If a class and the migrations disagree it fails with, for each difference, the table,
   the column or constraint, the facet (column type, nullability, default, comment, constraint, index and so on), what
   the migrations say, what the class says, and the exact attribute text to write.
   `TheAttributeTextTheAdviceWritesIsTheTextTheClassesCarryLineForLine` proves that text is what the classes carry, so
   it can be pasted.

If the equality test fails after someone else's migration lands, the fix is on the class, never in the test.

### What guards the attributes

`PocoSchemaEqualityTests` reads the classes alone into a description with `PocoSchemaReader` and compares it with the
description folded from the migrations on every facet. `PocoMappingSnapshotTests` and `PocoSqlEquivalenceTests` pin what
linq2db builds and the statements it writes for every class, so that adding or changing attributes cannot silently
change a statement: a deliberate change is captured with `JubePocoMappingCapture=<path to poco-mapping.snapshot.txt>`
and `JubePocoSqlCapture=<path prefix poco-sql.snapshot>` while running those tests, and the diff of the snapshot files
is reviewed. The snapshots taken before the code first pass (`*.before-s2.*`) are kept as evidence and
`PocoChangesSinceTheMechanicalPass` lists, with a reason, each class that has legitimately changed since.

## The guard against a live database

The constitution is only worth having if it is right, and the way to know is to compare it with a real database.
`Jube.Tests/Convention/SchemaConstitutionConventionTests` (category Convention, in the `Database` collection) records
and folds the migrations, reads the catalogue of a migrated database named by `JubeTestConnectionString` (relations,
columns, constraints, indexes, comments) into the same description form, and compares them with `SchemaComparer`. Every
difference must be explained by one of these causes, and anything else fails the test with the difference named:

| Cause                   | Why it is expected to differ                                                                                                                                                                                                                             |
|-------------------------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Migration runner object | FluentMigrator's own `VersionInfo` table                                                                                                                                                                                                                 |
| Database built-in       | The built-in `plpgsql` language of the database                                                                                                                                                                                                          |
| Date partition child    | The monthly `GraphEdgeEvent_YYYYMM` partitions, which depend on the date                                                                                                                                                                                 |
| Stale database          | Only on a local database that was migrated before certain comments were changed; the known set is four items of `EnvironmentSetting` (the `Hidden` column and the comments of the table, `Value` and `OverrideValue`) listed in `SchemaGuard.KnownStale` |

When the environment variable `CI` is `true` the stale set is empty: continuous integration migrates a fresh database
from the tree, so only the three structural causes may remain. Four more tests in the class doctor the live snapshot (an
extra column, an extra index, a changed comment, an extra table) and require the guard to report each as unexplained.
`FoldMatchesMigratedCatalogueTests` and `RecordedSchemaMatchesMigratedCatalogueTests` do the same comparison at the
level of the fold and of the recording.

If the guard fails with an unexplained difference, the fault is in the fold or in a migration: fix that, never the
guard.

## The pages

| Page     | Path                            | Content                                                                                                                                                                                                                                                                          |
|----------|---------------------------------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Overview | `docs/Schema/index.md`          | Counts, the list of areas, the joins between areas as a count for each pair, the extensions, and the overview diagram                                                                                                                                                            |
| Area     | `docs/Schema/<Area>/index.md`   | The area's description, its table list with each table's description, the joins that touch it, and the area diagram                                                                                                                                                              |
| Table    | `docs/Schema/<Area>/<Table>.md` | The description from the table comment; a line saying whether dynamic SQL may read it; a `CREATE TABLE` with every column and its comment beside it and every constraint; the `CREATE INDEX` statements; the joins to and from other tables; the diagram; the class that maps it |

The 16 areas are listed in `Jube.Schema/Rendering/SchemaAreas.cs`: Models, Archive, Cases, Case Workflows, Ask Jooby,
Advanced Analytics, Exhaustive, Graph, Process, Sanctions, Visualisation, Cache, Security and Tenancy, Governance,
Monitoring and Platform. A table is placed in an area by the prefix of its name (for example every table beginning
`AskJooby` is in Ask Jooby, every table beginning `Case` but not `CaseWorkflow` is in Cases); `SchemaAreas` also
declares an `Other` area for a table that matches none; no table is in it today (the overview lists 16 areas), and the
constant `MaximumInOther` of 40 is declared but is not used by any test or by the page writer.

**Ownership.** Every generated page carries the front matter line `generated: schema-constitution`. The writer
overwrites and deletes only pages that carry it; a page without it is hand-written, is never overwritten (writing it is
`JUBESCHEMA000`) and is reported as kept.

**Round trip.** The SQL on the pages is the description. `SchemaRoundTrip` reads the `CREATE TABLE`, `CREATE INDEX` and
`COMMENT` statements back out of the rendered pages (`SchemaPageReader`) and folds them again with the same fold; the
result must equal the description of the tables the pages render (`SchemaPageRoundTripTests`). So a page cannot say
something the description does not, and a description cannot lose something between the pages.

**Staleness.** `SchemaPagesStalenessTests` infers the schema from the classes and compares it with the committed pages.
A stale page fails the test, and in a build it is `JUBESCHEMA001`.

## The entity relationship diagrams

Every table page, every area page and the overview carries a diagram written as a Mermaid `erDiagram` block. The Mermaid
blocks are not there to be rendered. Nothing in the product renders Mermaid (there is no Mermaid dependency in the Vue
application or in the documentation site), and the model does not render it either; GitHub does render it in the
repository view, and the aliases the pages use need Mermaid 10.5 or later. They exist for their text structure, which an
agent reads: the entities, the columns that are keys and the labelled lines are a compact, regular description of the
joins that the chunker carries into the corpus as text. The owner decided that no SVG is built. A diagram that is longer
than a chunk is split across chunks, which is accepted, and the join lists, which carry the full information, are
chunked separately.

**Where the relationships come from.** `Relationships/RelationshipCatalogue` finds 562 relationships at the time of
writing, each listed once with its strongest origin:

| Origin         | How it is found                                                                                                                                                                                                                                                                    | Count |
|----------------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|-------|
| Declared       | A foreign key constraint in the description                                                                                                                                                                                                                                        | 295   |
| Mapped in code | An `[Association]` attribute on a mapped class whose key columns exist, where no foreign key declares the join                                                                                                                                                                     | 49    |
| By name        | An integer column named `<Table>Id` where a table of exactly that name exists whose primary key is a single integer column `Id`, and the column is not already in a declared or mapped join. Never inferred for `...Guid` columns, nor for enumeration columns such as `StatusId`. | 218   |

Name inference left two candidates out because the parent key is not a single integer `Id`, and found none ambiguous.

**Direction and cardinality** come only from key uniqueness: which side of the join is the primary key or a unique key
decides which table is the parent and whether the join is one to one or many to one. 47 of the mapped joins have neither
side unique and are shown as "direction unknown", with no cardinality stated, drawn `}o..o{`. A join line reads
`"Child"."ParentId" = "Parent"."Id" (declared, many to one)`; a table that dynamic SQL is denied is marked on the line
and on the diagram as "not readable by dynamic SQL", the flag being the answer of the SQL validator itself
(`TheDeniedFlagOfEveryRelationIsTheValidatorsOwnAnswer`).

**Three levels.**

| Level    | Shows                                                                                                            | Cap                                                                                                                                                                                                                                                                                                                                        |
|----------|------------------------------------------------------------------------------------------------------------------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Table    | The table and the tables it is directly related to                                                               | Up to 8 related tables (`TableNeighbourhoods.Cap`), declared joins first, then by name. 14 hub tables reach the cap: TenantRegistry (96 related tables), Import (95), EntityAnalysisModel (72), Case (30), CaseWorkflow (23), RoleRegistry (19), and eight more. The page says how many are left out; every join remains in its join list. |
| Area     | Every table of the area, the joins among them, and the joins that leave the area                                 | At most 40 leaving joins (`AreaDiagramRenderer.LeavingCap`), declared first. Reached by Security and Tenancy, Platform, Models and Case Workflows. The area page's join list holds them all.                                                                                                                                               |
| Overview | One entity for each area, and one line for each pair of areas that are joined, labelled with the number of joins | None. The counts match the join-count list above it.                                                                                                                                                                                                                                                                                       |

A solid line is a foreign key the database declares and a dotted line is any other join. **Entity names** in the diagram
are plain identifiers; where a table's name is not a valid one (a reserved word gets the suffix `_t`, a name that
differs from another only by case gets `_2`, a very long name is truncated and given a digest) the page states the exact
mapping under the diagram, and says "Every entity in the diagram is named exactly as its table" when there is none. Of
the 409 pages, 348 carry a diagram.

`MermaidStrictCheck` in the test project parses the generated blocks with a strict reading of the Mermaid grammar, and
`ErdRealSchemaTests` checks the figures above against the real schema.

## Exact lookups for Ask Jooby

The corpus answers "what does this table hold" well, because that is a question of similarity. It answers "what is the
exact join between A and B" less well, and an agent that is writing SQL needs the join to be right every time, with some
sign when it is not. Ranked search returns the few chunks that look most like the question, and a hub table has more
joins than fit in a chunk: `TenantRegistry` joins to 96 tables and `EntityAnalysisModel` to 72, so their join lists are
cut across many chunks that look almost alike to a similarity search, and the one line wanted may not be among those
returned. The diagrams are capped on purpose (8 related tables, 40 joins leaving an area), so for 14 tables the picture
is knowingly incomplete. A ranked search is right most of the time and says nothing when it has missed.

So three tools answer exactly, from the same description the pages are rendered from, held in memory. They are tools of
the `RunSqlQuery` family (`RunSqlQueryTool`), carried by every agent beside `ListQueryableTables` and `SearchRag`,
because every agent that can write SQL, and not only the few that author SQL for a slice, is the reader who needs them:

| Tool                       | Returns                                                                                                                                                                                                                                                                                                                                                                                                   |
|----------------------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `SchemaTable(name)`        | The table's comment, columns in table order each with its exact type, nullability, default, identity and comment, the primary key, unique constraints, declared foreign keys, check constraints and indexes as the SQL that creates them, its partitions, its area, the class that maps it, the page that describes it, and whether dynamic SQL may read it.                                              |
| `SchemaRelations(name)`    | Every join of the table, none left out, one exact condition on each line (`"Child"."ParentId" = "Parent"."Id"`) with its label (declared, mapped in code or by name), its cardinality or "direction unknown", and a mark on any table dynamic SQL may not read. A count of each label heads the answer.                                                                                                   |
| `SchemaJoinPath(from, to)` | The shortest chain of joins between two tables, each step an exact join line, preferring declared to mapped in code to by name when lengths tie; other joins between the same two tables; the number of other chains of the same length and up to three of them; a warning when a step passes through a table dynamic SQL may not read; and "no path" stated plainly when there is none within six joins. |

A name is matched exactly first, then ignoring case (the answer says which exact name it used), and otherwise the answer
is "No such table", with the nearest names and the sentence "Nothing was guessed". Where dynamic SQL is concerned the
answer is the caller's own: a table on the validator's protected list is answered as DENIED (and still described, not
hidden); any other table says whether this caller may query it with `RunSqlQuery`, which permission it needs when the
caller lacks it, or that no access rule is registered for it, so it is not offered to dynamic SQL.

The index is built once per process, on first use, from `PocoSchemaReader`, `PocoReader` and the relationship catalogue
(`SchemaLookup.Shared`, `Jube.Schema/Lookup`); it runs no migration, reads no database and shares nothing with the
migration recording, so a node pays one build of about a second and keeps a few megabytes. The answers are deterministic
text, identical across calls and across builds. These tools are the reason the schema must be inferable from the
classes: an answer is only as exact as the classes are, and `PocoSchemaEqualityTests` is what holds them to the
database.

## What the schema pages add to the corpus

The pages are among the files `BuildRagCorpus` chunks. `docs/Schema` alone produces about 5,040 chunks, of which 3,108
are match targets, none longer than the limit of 3,500 characters; ten area diagrams are longer than the limit and are
split by line. The join lists, which carry the full information, are chunked separately from the diagrams.
