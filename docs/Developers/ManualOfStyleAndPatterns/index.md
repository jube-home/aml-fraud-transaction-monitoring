---
layout: default
title: Manual of Style and Patterns
nav_order: 10
parent: Developers
---

# Manual of Style and Patterns

How code in this solution is laid out and written. Structure comes first, because it is the same everywhere: where the
parts of a feature live, how the database is reached, where a type is filed and what it is called. Style inside a file
follows, and that is settled project by project. Each rule has one example from the code and, where there is one, its
reason.

Two rules stand over the rest. The nearest sibling is the reference: a file is written as the files beside it are. And
the standard, textbook form of a pattern is used before anything home-made: a design starts from the established pattern
its tools exist for, and adds to it only what a stated requirement forces.

This page says where things go and how they are written. What the layers are for is
on [Service Layer and DTO Model](../ServiceLayer/index.md), the names of the patterns
on [Enterprise Application Patterns](../DesignPatterns/index.md), how a request is validated
on [Validation Patterns](../SoftwareValidations/index.md), and the projects of the solution
on [Architecture](../../Concepts/Architecture/index.md). The checks that hold a change to this manual are
on [Code Review Pipeline](../CodeReviewPipeline/index.md).

## The vertical slice

A request goes from an endpoint to a service, from the service to a repository or a query, and from there to the
database. A feature is one slice through those layers, and it is complete when every layer has its part.

An area is one entity or one read, and it takes one of two forms. The Repository form is the create, read, update and
delete of one table. The Query form is a read or a report that spans tables. Each layer has a folder for each form, and
`CaseNote` is an example of the first and `CaseNoteByCaseKeyValue` of the second.

| Part                 | Repository form                                                                                                    | Query form                                                                       |
|----------------------|--------------------------------------------------------------------------------------------------------------------|----------------------------------------------------------------------------------|
| Table mapping        | `Jube.Data/Poco/CaseNote.cs`                                                                                       | The mappings of the tables it reads                                              |
| Data access          | `Jube.Data/Repository/CaseNoteRepository.cs`                                                                       | `Jube.Data/Query/GetCaseNoteByCaseKeyValueQuery/`, holding the query and its DTO |
| DTO                  | `Jube.Dto/Repository/CaseNote/CaseNoteDto.cs`                                                                      | `Jube.Dto/Query/CaseNoteByCaseKeyValue/`                                         |
| Validator            | `Jube.Validations/Repository/CaseNote/CaseNoteDtoValidator.cs`                                                     | Only where the read takes a validated body                                       |
| Service and mapper   | `Jube.Service/Repository/CaseNote/CaseNoteService.cs` and `CaseNoteMapper.cs`                                      | `Jube.Service/Query/CaseNoteByCaseKeyValue/`                                     |
| Exceptions           | `Jube.Service/Exceptions/Repository/CaseNote/`                                                                     | `Jube.Service/Exceptions/Query/` and the area beneath it                         |
| Resources            | `Jube.Resources/CaseNoteResources.cs`, `CaseNoteResources.resx` and one file for each language shipped             | The same                                                                         |
| Tool catalogue entry | `Jube.Service/Agent/ServiceToolCatalogue/ServiceToolCatalogue.CaseNote.cs`                                         | `ServiceToolCatalogue.CaseNoteByCaseKeyValue.cs`                                 |
| Endpoint             | `Jube.App/Endpoints/Repository/CaseNoteEndpoints.cs`                                                               | `Jube.App/Endpoints/Query/`                                                      |
| Tests                | `Jube.Tests/Service/Repository/CaseNote/CaseNoteServiceTests.cs` and `Jube.Tests/Security/Case/PenTestCaseNote.cs` | `Jube.Tests/Service/Query/` and a penetration test in the same family            |
| Documentation        | A page under `docs/`, and the rows of its tests under [Testing](../Testing/index.md)                               | The same                                                                         |

The namespaces follow the folders: `Jube.Service.Repository.CaseNote`, `Jube.Dto.Repository.CaseNote`,
`Jube.Validations.Repository.CaseNote`, `Jube.Service.Exceptions.Repository.CaseNote`, `Jube.App.Endpoints.Repository`
and `Jube.Test.Service.Repository.CaseNote`, with `Query` in place of `Repository` for the other form. The root
namespace of the tests is `Jube.Test`, in the singular.

Some of the older areas, the `EntityAnalysisModel` family among them, sit one level higher, as
`Jube.Service/EntityAnalysisModelTag` does. They stay where they are, and an area that is added goes under `Repository`
or `Query`.

A part is left out only for a reason: a read with no body has no validator, and a service that is not offered to Ask
Jooby has no catalogue entry. The same operation agrees across the layers, in the name on its `[ServiceOperation]`, in
its descriptor in the tool catalogue, in the name of its route and in its permissions.

### Services

A service is a `public sealed class`, named for its area, with a private constructor and a public static `CreateAsync`
that refuses a caller who is not signed in or has no tenant. The permissions it needs are one private array, published
as `RequiredPermissions`. Every operation opens an `OperationScope`, checks the permission before it does anything else,
calls a repository or a query, and maps the result through the mapper of the area:

```csharp
using var op = OperationScope.Start("CaseNote", "Insert", userName, tenantRegistryId, auditLog, log,
```

The user and the tenant are fixed when the service is created and are never arguments of an operation, so that a caller,
an Ask Jooby tool included, cannot set them. A service reaches data only through a repository or a query. The text of a
database error is logged on the server and is not returned to a caller.

### Endpoints

An endpoint group is a thin static class for each area, such as `CaseNoteEndpoints` with its `MapCaseNoteEndpoints`
method, a base route of `/api/CaseNote`, and a name on every route (`CaseNoteCreate`). Each handler is a named private
static method that resolves the user, creates the service, calls one operation and turns a typed exception into a status
code. It holds no business logic and no data access.

Data travels as the DTO in the body of the request and of the response, as JSON or MessagePack. It is not carried in
form fields or in the query string. A read made by GET, which has no body, names its key in the route, as in
`ByEntityAnalysisModelId/{entityAnalysisModelId:int}`. The upload of a file is the one exception.

### DTOs, validators and resources

A DTO is pure data in `Jube.Dto`, one class to a file, and every property carries a `[Description]`, which is both the
help text of the form and the description an Ask Jooby tool gives of the argument. Each DTO has one validator, a
`public sealed class` such as `CaseNoteDtoValidator`, and every rule takes its message from the resources of the area
and carries an error code:

```csharp
.WithMessage(_ => localiser[CaseNoteResources.NoteRequired])
.WithErrorCode("NoteNotEmpty");
```

No text that a person reads is written as a literal. A resources class holds constants only
(`public const string PermissionDenied = nameof(PermissionDenied);`), and every key has an entry in the file of every
language.

Categorical data is never a string. It is an integer column whose name ends in `Id`, backed by an enum such as
`AskJoobyMemoryKind` in `Jube.Data/Repository/Models`, with the meaning of each value in the comment of the column.
Timestamps are stored in UTC.

## The data layer: Repository and Query

`Jube.Data` reaches the database in exactly two ways.

|              | Repository                                                          | Query                                                                                        |
|--------------|---------------------------------------------------------------------|----------------------------------------------------------------------------------------------|
| Covers       | One table                                                           | A read or a write that spans tables, or raw SQL                                              |
| Lives in     | `Jube.Data/Repository`, one class for each table                    | `Jube.Data/Query`, one folder for each query                                                 |
| Named        | For the table, exactly as the mapped class is: `CaseNoteRepository` | For what it asks, the folder, the file and the class alike: `GetCaseNoteByCaseKeyValueQuery` |
| Entry points | Methods named by the verbs under [Naming](#naming)                  | One public `ExecuteAsync`                                                                    |
| Returns      | The mapped entity, which the caller maps to a DTO                   | Its own DTO, in its own file beside it: `GetCaseNoteByCaseKeyValueQueryDto`                  |

A query with several public methods is several queries. The types that serve one query alone go in a `Models` folder
inside the folder of the query, and those shared by several queries in `Jube.Data/Query/Models`. Code that issues no SQL
does not belong in `Jube.Data`, other than a helper used only by the data layer, which goes in `Jube.Data/Helpers`.

Reading the parent of a row to confine it to a tenant is not a second table, and nor is the version table of a versioned
entity. A small number of hot paths, permission checks among them, keep a read across tables inside a repository for
speed.

Every read and write is confined to the tenant of the caller, which reaches a repository through its constructor
together with the user. A read leaves out logically deleted rows unless its name says otherwise, and the application
does not delete rows physically.

## Where a type is filed

### One type to a file

A file declares one class, interface, enum or struct and is named for it. Records may share a file with other records
and with nothing else. The rule covers the cases that are easiest to miss: a request or a row class written beneath the
class that uses it, an enum above the class that switches on it, a private nested helper class, and a tuple standing in
for a type. A tuple that describes a thing is given a name and a file, as `IconKeyWords` is in
`Jube.Charting/Diagrams/Icons/Models`. The tests follow the same rule.

### Models, Interfaces and Exceptions

| Folder       | Holds                                                                                    | Namespace                            | Example                                                         |
|--------------|------------------------------------------------------------------------------------------|--------------------------------------|-----------------------------------------------------------------|
| `Models`     | Pure data that serves the code beside it: a record, a class of properties only, an enum  | That of the parent, ending `.Models` | `Jube.Data/Repository/Models/AskJoobyMemoryKind.cs`             |
| `Interfaces` | An interface, in the directory where it is used, not beside the class that implements it | Ending `.Interfaces`                 | `Jube.Service/Authentication/Interfaces/IMfaVerifier.cs`        |
| `Exceptions` | An exception, in the directory of the code that throws it                                | Ending `.Exceptions`                 | `Jube.Cache/Orchestrator/Exceptions/LeadershipLostException.cs` |

A `Models` folder belongs to its directory and is shared by every file there. It holds data only, and a type with an
algorithm of its own sits beside the code that uses it. An interface with many implementations goes in the lowest
directory that contains every use of it. DTOs, the DTOs of queries, the table mappings and the resources already have
their own places and take no `Models` folder on top.

`Jube.Service` keeps its exceptions in one tree, `Jube.Service/Exceptions`, by form and area. The usual names repeat for
each area without a prefix, and the namespace tells them apart:

```csharp
namespace Jube.Service.Exceptions.Repository.CaseNote
{
    public sealed class NotFoundException(string message) : ServiceException(message)
    {
        public override string Code => "NotFound";
    }
}
```

### No partial classes

A type is not split across files, whatever its length. There are three exceptions: a partial that a source generator
requires, as `[GeneratedRegex]` does; the tool catalogue, `Jube.Service/Agent/ServiceToolCatalogue`, which has one file
for each area; and `Jube.Dictionary/Extensions`, which has one file for each extension.

### The ReSharper block on mapping types

A DTO, and a plain mapping type in a `Models` folder, is written and read by serialisers and by the database mapper in
ways that static analysis cannot see. Each carries the same four lines, set off by a blank line above and below, between
the last `using` and the namespace, as in `Jube.Dto/Repository/CaseNote/CaseNoteDto.cs`:

```csharp
// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty
```

All four are written, always. A type whose members are only ever written and read by ordinary code does not need the
block.

## Naming

### The area name is carried through every layer

The area is spelled once, in PascalCase and in the singular, as the table is, and that spelling is used unchanged in
every layer.

| Thing              | Name                                                                                          | Example                               |
|--------------------|-----------------------------------------------------------------------------------------------|---------------------------------------|
| Table mapping      | The table                                                                                     | `CaseNote`                            |
| Repository         | The table and `Repository`                                                                    | `CaseNoteRepository`                  |
| Service and mapper | The area and `Service` or `Mapper`; the mapper is `internal static` with `ToDto` and `ToPoco` | `CaseNoteService`, `CaseNoteMapper`   |
| DTO and validator  | The area and `Dto` or `DtoValidator`                                                          | `CaseNoteDto`, `CaseNoteDtoValidator` |
| Resources          | The area and `Resources`                                                                      | `CaseNoteResources`                   |
| Endpoints          | The area and `Endpoints`, with a method named `Map`, the area and `Endpoints`                 | `MapCaseNoteEndpoints`                |
| Tool catalogue     | A method named `Add` and the area                                                             | `AddCaseNote`                         |
| Tests              | The subject and `Tests`                                                                       | `CaseNoteServiceTests`                |

An area of the Query form is named for what it returns and how it is keyed, as `CaseJournal` and
`CaseNoteByCaseKeyValue` are. It carries neither `Get` nor `Query`, which belong to the class in the data layer. An
abbreviation, a plural or a synonym in one layer is a fault, because a wrong name still compiles.

### The data layer

| Kind             | Rule                                                                                                                                                                                                         | Example                                                   |
|------------------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|-----------------------------------------------------------|
| Repository verbs | `Get`, `Insert`, `Update`, `Delete`, `Exists`, `Count`, `List`, `Upsert` and `Bulk`                                                                                                                          | `ExistsFindingByCaseIdAsync`                              |
| A read           | Spells out its filter and its order, with the fields joined by no `And`: `Get`, then `By` and the fields, then `OrderBy`, then `ActiveOnly`, then `Async`                                                    | `GetByEntityAnalysisModelIdOrderByNameActiveOnlyAsync`    |
| Parameters       | The fields in the name come first and in the same order; `CancellationToken token` is last                                                                                                                   | `GetByIdAsync(int id, CancellationToken token = default)` |
| Query            | Named `Get`, what it returns and its key, then `Query`; the entry point is `ExecuteAsync`                                                                                                                    | `GetCaseNoteByCaseKeyValueQuery`                          |
| Columns          | A foreign key is the table and `Id`; the flags are `Active`, `Locked` and `Deleted`; the audit columns are `CreatedUser`, `CreatedDate` and their `Updated` and `Deleted` counterparts, `Version` and `Guid` | `CaseId`                                                  |

### The service layer

Operations keep the verbs of the repository: `GetByIdAsync`, `InsertAsync`, `UpdateAsync`, `DeleteAsync` and the rest.
The name on `[ServiceOperation]` is the area followed by the operation, in PascalCase with no underscores, and is unique
across the platform, as `CaseNoteInsert` is. The name of a route is formed in the same way, as `CaseNoteCreate` is. The
segments of a route are in PascalCase and name the key. A resource key says the field and the fault (`NoteRequired`,
`NoteMaxLength`), and an error code is short PascalCase (`NoteNotEmpty`).

### Members, parameters and locals

| Kind                 | Rule                                                                                                    | Example                                            |
|----------------------|---------------------------------------------------------------------------------------------------------|----------------------------------------------------|
| Fields               | Plain camelCase, with no underscore, `static readonly` included                                         | `private static readonly int[] permissions = [1];` |
| Constants            | PascalCase                                                                                              | `private const string Base = "/api/CaseNote";`     |
| Asynchronous methods | End in `Async`                                                                                          | `InsertAsync`                                      |
| Standing names       | `dbContext`, `userName`, `tenantRegistryId`, `log`, `auditLog`, `token`, and `localiser` in a validator |                                                    |
| Lambda parameters    | One letter that matches the operator                                                                    | `w` in `Where`, `o` in `OrderBy`, `s` in `Select`  |
| Types in `Models`    | The suffix the neighbours use for the same role                                                         | `Result`, `Row`, `Snapshot`, `Kind`, `Summary`     |

### Tests

A test class is its subject followed by `Tests`, and the classes of the penetration tests begin `PenTest`. The name of a
method is one PascalCase sentence that gives the subject, the condition and the outcome, without underscores, and it is
true of the body, as `InsertWithBlankNoteThrowsValidationFailedAsync` is. The page of the test
under [Testing](../Testing/index.md) is drawn from that sentence.

### British English and vocabulary

Identifiers and prose are in British English: `localiser`, `Jube.Tokenisation`, `ServiceToolCatalogue`. American
spelling appears only where a framework owns the name. Abbreviations are not introduced, so `EntityAnalysisModel` is
written in full everywhere, and an acronym is written as a word in PascalCase (`Ttl`, `Http`, `Sql`).

| Say                         | Not                                                             | Why                                                          |
|-----------------------------|-----------------------------------------------------------------|--------------------------------------------------------------|
| `AdvancedAnalytics`         | The name of the vendored library, outside the `Accord` projects | That name belongs to the library                             |
| Process                     | Workflow, for the BPMN feature                                  | Workflow means the Case Workflow                             |
| Case Workflow               | Case Type                                                       | It is the term of the product                                |
| `Resp`                      | `Redis`                                                         | The cache is spoken to by protocol, whichever server answers |
| Model, Tag, Activation Rule | Synonyms of them                                                | The documentation and the Ask Jooby tools read these words   |

## Layout inside a file

| Rule            | Detail                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                               |
|-----------------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Access grouping | Members are grouped by access and are not interleaved: fields, constructors, public members, then private helpers. A private constructor first, then the public members, then the private helpers is the normal shape of a service, as in `CaseNoteService`. A private twin whose name ends `InternalAsync`, directly beneath the public method it serves, is accepted, as `CreateInternalAsync` is in `CaseWorkflowActionVersionHistoryService`. In `Jube.Tests` a private helper may sit beside the tests that use it, where the neighbouring classes do the same. |
| Fields          | Together at the top of the class.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                    |
| Blank lines     | A member that spans more than one line has a blank line above and below it. Members of one line each run together, so a run of properties is tight. The same holds for the statements of a method. There is no blank line straight after `{` or before `}`, and never two together. `.editorconfig` holds this through `csharp_keep_blank_lines_in_declarations` and the settings beside it.                                                                                                                                                                         |
| `return`        | Has a blank line above it, unless it is the first statement of its block.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                            |
| Attributes      | Sit directly on what they decorate, with no blank line between.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                      |
| Braces          | On every `if`, `for`, `foreach`, `while`, `using` and `lock`, even around one statement (`csharp_prefer_braces`).                                                                                                                                                                                                                                                                                                                                                                                                                                                    |
| Namespaces      | Block-scoped (`csharp_style_namespace_declarations`). A `using` for another project is written in full from `Jube`, and a table mapping whose name collides with its namespace is given an alias, as `TagPoco` is in `EntityAnalysisModelTagService`.                                                                                                                                                                                                                                                                                                                |
| Comments        | None: no `//`, no XML documentation, no `#region`, in source or in tests. An explanation belongs in the commit message and in the documentation. The licence header and the ReSharper directives are not comments in this sense.                                                                                                                                                                                                                                                                                                                                     |
| Line length     | About 120 columns.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                   |
| Locals          | `var`, with the type written out only where the right-hand side does not show it.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                    |
| Disposal        | `using var` and `await using`, not a `using` block.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                  |

A line of `CaseNoteRepository` shows several of these at once, in the name that states its filter, the token in last
place and the single-letter lambda parameter:

```csharp
public Task<bool> ExistsFindingByCaseIdAsync(int caseId, CancellationToken token = default)
{
    return dbContext.CaseNote.AnyAsync(w => w.CaseId == caseId && w.IsFinding, token);
}
```

## Style settled by project

Structure is the same across the solution. A small number of habits inside a file are settled project by project, and a
file is held to the habit of the project it lives in, never to one carried over from another project. Where a project is
listed under "Follows the file", the file being edited and then its folder decide.

| Habit                                     | Always                                                                                  | Never                                                                                      | Follows the file                                                |
|-------------------------------------------|-----------------------------------------------------------------------------------------|--------------------------------------------------------------------------------------------|-----------------------------------------------------------------|
| `.ConfigureAwait(false)` on every `await` | `Jube.Service`, `Jube.Engine`, `Jube.Analytics`, `Jube.CLI`, `Jube.UploadScan`          | `Jube.Tests`, `Jube.App`, `Jube.Validations`                                               | `Jube.Data`, `Jube.Cache`, `Jube.Preservation`, `Jube.AskJooby` |
| Null tested with `== null` and `!= null`  | `Jube.Data`, `Jube.Engine`, `Jube.Tests`, `Jube.App`, `Jube.Validations`, `Jube.Parser` | `Jube.AskJooby`, `Jube.Charting`, `Jube.Dictionary`, which use `is null` and `is not null` | `Jube.Service`                                                  |
| `string.Empty` for the empty string       | `Jube.Dto`, `Jube.Charting`, `Jube.Service`                                             | `Jube.Dictionary`, `Jube.App`, which use `""`                                              | `Jube.Tests`, `Jube.Data`, `Jube.Engine`                        |
| `{ get; set; }` on properties             | Table mappings and DTOs: `Jube.Data`, `Jube.Dto`, `Jube.Engine`                         | `Jube.Charting`, which uses `{ get; init; }`                                               | The models of `Jube.Service`, which lean to `init`              |
| `sealed`                                  | Resources classes, validators, services that are not static, test classes               | Table mappings, repositories, DTOs                                                         | `Jube.Engine`                                                   |
| Block-scoped namespace                    | Every project but the tests                                                             |                                                                                            | `Jube.Tests`, where the folder decides                          |

The null test in the data layer has a reason beyond habit: a LINQ to DB expression tree cannot hold a pattern, so a
filter there is written with `==`:

```csharp
w.Case.CaseWorkflow.EntityAnalysisModel.Deleted == null
```

## IDE inspections

Rider reads its settings from `.editorconfig`, so what it reports is the configured style of the solution. Every warning
and every suggestion that Rider raises in a file is implemented, and so is every hint. A file is finished when its
inspection is clean.

The hints are implemented with the rest:

| Inspection                       | In the code                                                                                                   |
|----------------------------------|---------------------------------------------------------------------------------------------------------------|
| Convert to a primary constructor | `public class GetCaseNoteByCaseKeyValueQuery(DbContext dbContext, string userName)`                           |
| Use a collection expression      | `private static readonly int[] permissions = [1];`                                                            |
| Convert an `if` to `?:`          | `public static CaseNoteDto? ToDto(RulePoco? rulePoco) => rulePoco is null` and the two results that follow it |
| Invert an `if` to return early   | The guard at the head of `AggregateRaw`, which returns before the work begins                                 |
| Convert to a `switch` expression | `method switch` in `ClassImbalanceTools`                                                                      |

A fix that reshapes code keeps the order of evaluation, the side effects, the exceptions thrown and the handling of null
exactly as they were. A fix that changes a name seen outside the file is made with the rename refactoring, not by search
and replace. Where an inspection and a habit in the table above disagree, the inspection decides for that file, since
the table says what to write when Rider is silent. The purely mechanical kinds, such as an unused `using`, a redundant
qualifier or a redundant pair of parentheses, are applied by rule across the files concerned before the rest are taken
one kind at a time.

### Inspections that are read before they are changed

Some of what Rider reports is not style. Each of these is read with the code around it, and a question is settled,
before anything is changed.

| Inspection                                                                                                     | The question to settle                                                                                                                                                                                   |
|----------------------------------------------------------------------------------------------------------------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| A call that is culture-sensitive, such as the conversion, parsing, formatting, case change or ordering of text | Whether the value is data (an amount, a key, a name compared for identity), which is handled invariantly or ordinally and says so, or text shown to a person, for which the culture of the user is right |
| A synchronous wait on a task                                                                                   | Whether the caller can be made asynchronous, and where it cannot, as in a constructor, why the wait cannot deadlock                                                                                      |
| A captured variable that is disposed or modified in the outer scope                                            | Whether the lambda can run after the scope has ended                                                                                                                                                     |
| An equality comparison of floating point numbers                                                               | Whether exact equality is meant, as with a sentinel or a value copied unchanged, or a tolerance is needed                                                                                                |
| A field used both inside a synchronised block and outside one                                                  | Whether the unsynchronised use is a race                                                                                                                                                                 |
| A possible multiple enumeration, a possible loss of fraction, or a value assigned and not used                 | Whether it is a defect or a harmless shape                                                                                                                                                               |
| An empty general catch clause                                                                                  | Whether swallowing the exception is deliberate, and whether it should at least be logged                                                                                                                 |
| An error from the analyser while the build is green                                                            | Which of the analyser and the compiler is right; an error is never left unexplained                                                                                                                      |

Sometimes the code as written is the right choice, and then it stays exactly as it is, with its reason recorded. Where
the inspection is right the code is corrected, and a correction that changes behaviour comes with a test that fails
without it. Nothing is silenced by a suppression comment for convenience.

An inspection is not implemented in vendored code (the `Accord` projects and `Jube.Svirfd/Library`), nor where its fix
would change behaviour, nor where it cannot apply, as with a pattern inside a LINQ to DB expression tree. Rider does not
inspect the Vue application, which has its own policy [below](#the-vue-application).

## Performance counters and instrumentation

The platform measures itself, and the rules for doing so are few.

**Where the numbers are recorded.** Counters and metrics are tables like any other, mapped in `Jube.Data/Poco` and named
for what they hold, as `EntityAnalysisModelStagePerformanceCounter` and `DotNetRuntimeMetric` are. The code that does
the work counts in memory, and the background tasks of the engine write the counts to the database, once a minute:
`ManageCountersStarter` for the counters of each model and `InfrastructureHealthMetricsStarter` for those of the node,
both in `Jube.Engine/BackgroundTasks/TaskStarters`.

**A table that only grows is purged.** A counter, a metric, a log, an event or a journal is only ever inserted into, so
it is emptied on a schedule. The routine purge is `InfrastructureHealthMetricsPurgeStarter.cs` in the same folder: it
has one entry for each table, removes the rows older than the retention period by the date column of the table, in
chunks, and runs while `EnableInfrastructureHealthMetricsPurge` is True. A table with a retention setting of its own has
that setting listed in `RetentionSettings` in the same class and described
on [Data Retention and Legal Hold](../../Concepts/Retention/index.md), which is the home of the periods and their
settings.

**A duration is the whole elapsed time.** It is taken from `Elapsed.TotalMilliseconds`, or from the ticks of the
stopwatch where microseconds are wanted, and never from `Elapsed.Milliseconds`, which is only the part of the time under
one second:

```csharp
DurationMicroseconds = (long)(stopwatch.ElapsedTicks * (1_000_000.0 / Stopwatch.Frequency)),
```

**The unit is in the name.** A column that holds a duration or a size says its unit in its name, as `TotalMicroseconds`
does in `EntityAnalysisModelStagePerformanceCounter` and `RunningMilliseconds` in `BackgroundJobPerformanceCounter`, and
the comment of the column states what is counted.

**Allocation is measured for the request, not for the thread.** A request moves from thread to thread at every `await`,
so the bytes allocated by one thread say nothing about one request. `AllocationMeter`, in
`Jube.TaskCancellation/TaskHelper`, follows the request across threads: `Begin` starts the measure where the request is
first read, `AllocatedBytes` is read before and after a step and the difference is the cost of the step, and `Isolate`
gives a background task a measure of its own so that its allocation is not charged to the request that started it.

**An exception is not control flow on the request path.** An empty window or a missing item is an ordinary case and is
guarded, not caught and swallowed, because an exception thrown for every request is paid for by every request.
`AggregateRaw` returns before it reads the last element of an empty list:

```csharp
if (cacheDocumentsList.Count == 0)
{
    return 0;
}
```

## The Vue application

The application in `Jube.App/Vue` is not held to the Rider settings. Its policy is three tools, and a file is finished
when all three pass.

| Tool      | What it holds                                                                                                                                        |
|-----------|------------------------------------------------------------------------------------------------------------------------------------------------------|
| prettier  | Formatting, as `.prettierrc.json` sets it: no semicolons, single quotes, a width of 100                                                              |
| ESLint    | The rules in `eslint.config.ts`: no `v-html`, no bare text in a template, and no call to the server outside `src/api`. No rule is disabled in a file |
| `vue-tsc` | The types                                                                                                                                            |

A component has its licence header, then `<script setup vapor lang="ts">`, then its template, and no style block, since
styling is by Tailwind and daisyUI classes. In brief:

- Props and emits are declared by type, and there is one component to a file.
- All text goes through `useI18n`, and a key added to `en.json` is added, translated, to the file of every other
  language.
- Data from the server is read through TanStack Query over `useApi`, with keys from `src/api/queryKeys.ts` or from the
  api module of the feature, and is not copied into a store.
- A feature lives in its own folder under `src`, and `src/components` holds what more than one feature shares.
- Colour comes from the tokens of the theme, and spacing uses logical classes so that right-to-left languages are laid
  out correctly.
- Dates and numbers are formatted through `useFormat`, and interactive elements carry a `data-testid`.

The patterns of a screen are reused, not reinvented. A list is `DataGrid.vue`, with Create as a button at the top of the
grid and the row buttons in one Actions column. A plain create, edit and delete form is `CrudPanel.vue`, drawn from the
form model that the server derives from the DTO, so fields are not described in Vue and nothing is validated in the
browser: the validation result of the server is shown against the field. A record is the story spine, with the things
beneath it as hub cards, declared by `[FormChild]` on the parent DTO and placed in the domain they belong to and in the
order in which they are used. Every control sits in a titled card (`PanelCard.vue`), each card has one primary action,
placed last, a destructive action is confirmed through `ConfirmDialog.vue`, and a button that cannot yet act is shown
disabled with its reason. How the types and models reach the browser is on [Vue Protocols](../VueProtocols/index.md),
and how the screens are used is under [Navigation](../../Navigation/index.md).
