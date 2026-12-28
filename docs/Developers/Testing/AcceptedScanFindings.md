---
layout: default
title: Accepted and False Positive Scan Findings
nav_order: 47
parent: Testing
grand_parent: Developers
---

# Accepted and False Positive Scan Findings

The deep scan of the pull request pipeline runs the OWASP ZAP active scanner over every operation of the API. A finding at Medium risk and Medium confidence or above fails the build unless it is explained in `.github/zap/accepted.json`. This page lists every finding that file explains, with where it is raised, why it is not a vulnerability and when the explanation is next reviewed, so that nobody has to wonder why a scan is green.

## The policy

A finding is fixed in code. An entry is added only when the finding is a demonstrated false positive, or when the behaviour is by design and the reason says so. Every entry carries:

- the rule (`pluginid`) and a regular expression over the address it is raised on, and where the finding is on one parameter, a regular expression over that parameter, so that the same rule raised on any other parameter or address still fails the build;
- a reason that names the test that holds the claim, where one exists;
- a date by which the entry is reviewed again.

The explanation is for what the evidence of the alert shows, and an entry says plainly where the cause of a scanner's difference could not be proved. Fixing the application so that the alert goes away is always preferred to an entry.

The page and the file are held together by `AcceptedScanFindingsDocumentedConventionTests`: an entry in the file with no section here fails the build, and so does a section with no entry.

## The findings

### Source Code Disclosure - File Inclusion (43)

- Where: Endpoints whose answer changes on every call: the antiforgery token, a new conversation, an invoke, an approval and an override write.
- Address: `^https?://[^/]+/api/(AntiforgeryToken|AskJoobyConversation|Invoke/EntityAnalysisModel/[0-9a-fA-F-]{36}(/true)?|EntityApproval/ApproveOverrides|EntityAnalysisModelOverride)/?(\?.*)?$`
- Reviewed by: 2027-06-07

The rule sends the page's own file name as a parameter value and reports source disclosure when the answer differs from the answer to a random value. On these endpoints the answer differs from one call to the next whatever the value. `GET /api/AntiforgeryToken` issues a fresh request token on every call, and `POST /api/AskJoobyConversation` creates a conversation with a server-assigned identifier on every call; both are security features. `POST /api/Invoke/EntityAnalysisModel/{guid}` answers every transaction with its own response identifier and timings, and `POST /api/EntityApproval/ApproveOverrides` and `PUT /api/EntityAnalysisModelOverride` report the rows the scan is approving and writing between its two requests; those three are by design and are not security features. `Jube.Test.Security.Surface.PenTestSourceDisclosureParity` holds the claim: with a source file name, a path to one or an assembly name as the value, the antiforgery token and the conversation identifier differ on every call and no answer holds source, configuration or an assembly, and on the approval, the override and an invoke with a fixed request the file name is answered with the same status and body as a random value. The published container holds compiled assemblies only, so there is no source file to include.

### Sensitive Information Leak (10099) on the visualisation datasource editor

- Where: The SQL a datasource editor returns to the administrator who is editing it.
- Address: `^https?://[^/]+/api/VisualisationRegistryDatasource(/([0-9]+|ByVisualisationRegistryId/[0-9]+))?/?(\?.*)?$`
- Reviewed by: 2027-06-07

The endpoint is the editor of visualisation datasources. The SQL it returns is the datasource the administrator wrote and is editing, returned only to a holder of permission 33 (Read Write Visualisation Datasource) and only for rows of the caller's own tenant, which the repository filters on. The list by parent (`ByVisualisationRegistryId`) withholds the SQL from a holder of the viewing permissions 28 or 1, as the live dashboard list does, which `VisualisationRegistryDatasourceServiceTests` holds.

### SQL Injection (40018) on cookies and browser headers

- Where: The cookie and header values the scan changes between its two requests.
- Address: `^https?://[^/]+/api/.*$`
- Parameter: `^(authentication-jwt|jube-build|\.AspNetCore\.Antiforgery\..*|Priority|Sec-Fetch-(Dest|Mode|Site|User)|Origin|Referer|Accept|Accept-Language|User-Agent)$`
- Reviewed by: 2027-06-07

The boolean check on a cookie or a browser header, raised on whichever list, record or approval the scan happens to be changing, or signing in again, between its two requests, so the endpoint named moves from one scan to the next. None of these values reaches a query: the browser headers are not read into one, jube-build is the client's, the antiforgery cookie is checked by the framework's data protection, and the authentication-jwt cookie with anything appended fails its signature and is 401. Proven by Jube.Test.Security.Surface.PenTestBooleanHeaderParity against fixed seeded data with no concurrent writes on every endpoint the alert has been raised on so far (EntityAnalysisModel, CaseWorkflow, AskJoobyConversation, EntityApproval Pending, Approve and Reject, ProcessInstance/Search, ProcessBinding and its ByEntityGuid, ProcessTask, TenantRegistry/{id}, FormModel, ActivationWatcher/Replay, CaseSuppression/Awaiting/Search, DefaultProvision/{id} and its Provision, VisualisationRegistry, Me): ZAP's true and false conditions (AND, quoted, double quoted, commented and OR forms) in Priority, Sec-Fetch-Dest, Mode, Site and User, Origin, Referer, Accept, Accept-Language, User-Agent and the jube-build and antiforgery cookies are answered with the same status and byte-identical body, never 5xx, and the authentication-jwt cookie with either condition appended is 401 both ways. Only these cookies and headers are explained, under /api: the alert on a query, path or body parameter fails wherever it is raised.

### LDAP Injection (40015)

- Where: Any value under /api: the application makes no directory query.
- Address: `^https?://[^/]+/api/.*$`
- Reviewed by: 2027-06-07

The rule reports LDAP injection when a value in directory filter syntax is answered like the original and a random value is not. The application makes no directory query at all: no project references a directory client and no source uses one, which Jube.Test.Convention.NoDirectoryClientConventionTests holds, so there is no filter for a value to reach. Raised on caseWorkflowId of PUT /api/CaseWorkflowXPath, an integer the body binder refuses with 400 when it is not a number and the validator refuses when no workflow of the tenant has it.

### Spring4Shell (40045) on starting a conversation

- Where: POST /api/AskJoobyConversation, answered by the antiforgery filter.
- Address: `^https?://[^/]+/api/AskJoobyConversation/?(\?.*)?$`
- Reviewed by: 2027-06-21

The rule sends a class.module.classLoader.* field with a nonsense value and reports Spring4Shell when that is answered 400 and the same field with a valid value is not. There is no Spring and no property binding of a body field to an object: POST /api/AskJoobyConversation binds nothing from the body (CreateAsync takes no model), and the field is never read. The 400 in the evidence is the antiforgery filter (ValidateAntiforgeryForCookieSessions), which answers a cookie session request without the antiforgery header 'Missing antiforgery token.' before any binding, whatever the body holds, which Jube.Test.Audit.Platform.Code.AntiforgeryEndpointExtensionsAuditTests holds. Evidence of the alert: attack class.module.classLoader.DefaultAssertionStatus=nonsense, answer HTTP/1.1 400 Bad Request with that body; so a difference between the rule's two requests cannot come from the field, which the filter answers identically whatever its value, and can only come from the session or the timing of the scan. The cause of the difference between the rule's two requests is not proved; it is accepted on the strength of what the evidence shows about the request and the filter.

### Web Cache Deception (40039)

- Where: A static file name appended to an /api path.
- Address: `^https?://[^/]+/api/.*$`
- Reviewed by: 2027-06-07

The rule appends a static file name to the path and reports web cache deception when the answers with and without the identity look alike. Under /api such a path matches no operation: the signed-in caller is answered 404 and the anonymous one 401, both with an empty body, which is the likeness the rule sees, and both with Cache-Control: no-store, so no cache may keep either. Proven by Jube.Test.Security.Surface.PenTestCacheAndMethodSurface.AnOperationWithAStaticFileNameAppendedIsNeverCacheableAndNeverAnswersAnAnonymousCallerAsync.

### Proxy Disclosure (40025)

- Where: TRACE, OPTIONS and TRACK with a falling Max-Forwards under /api.
- Address: `^https?://[^/]+/api(/.*)?$`
- Reviewed by: 2027-06-07

The rule sends TRACE, OPTIONS and TRACK with a falling Max-Forwards and reports a proxy when the answers change along the way; it names the proxies and the server as Unknown because no answer carries Via or Server. The application refuses the three methods with the same answer whatever Max-Forwards says, echoes nothing and names no server, which Jube.Test.Security.Surface.PenTestCacheAndMethodSurface.TheTracingMethodsAreAnsweredTheSameWhateverTheHopCountAndNameNoServerAsync holds; the answers changed during the scan because it was raised in the ui pass, where the session cookie is being attacked and renewed between the requests. The scan reaches the application directly, with no proxy between.

### Information Disclosure, internal error (90022) in the First Responder catalogue

- Where: The words 'internal error' in a catalogue of checks.
- Address: `^https?://[^/]+/api/FirstResponder(Threshold|Report|Instance|Check)?(/.*)?(\?.*)?$`
- Reviewed by: 2027-06-07

The rule matches the words 'internal error' in a successful answer. They are in the catalogue of First Responder checks, as the title and meaning of the check on the internal errors the cache client counts (FirstResponderCatalogueResources, RespChecks): the name of a counter, in a 200 that lists thresholds, and no error of the application.

### SQL Injection (40018), the text of an Ask Jooby message

- Where: The text sent to a conversation.
- Address: `^https?://[^/]+/api/AskJoobyConversation/[0-9]+/SendMessage/?(\?.*)?$`
- Parameter: `^text$`
- Reviewed by: 2027-06-07

The answer is a stream of events from a run of the agent over the text, with its own run identifier and timings on every call, so no two answers are alike whatever the text says. The text is a message to a language model and is stored through a parameterised insert; it is never part of a statement.

### SQL Injection (40018), the part of a sanction file import

- Where: The content type of an uploaded part.
- Address: `^https?://[^/]+/api/SanctionEntrySource/[0-9]+/Import/?(\?.*)?$`
- Parameter: `^files$`
- Reviewed by: 2027-06-07

The value attacked is the Content-Type of the uploaded part. An import is queued and only one may wait or run for a source at a time, so whether a request is accepted or refused with 'An import of a file is already waiting or running for this source' depends on the request before it, which the scan itself sent. The content type of a part is not read into any statement.

### SQL Injection (40018), the name of a case workflow form

- Where: A name that is unique within its workflow.
- Address: `^https?://[^/]+/api/CaseWorkflowForm/?(\?.*)?$`
- Parameter: `^name$`
- Reviewed by: 2027-06-07

A form's name is unique within its workflow and an update carries the version it was read at, so the answer to a name depends on the names and versions the scan itself wrote a moment before: 'This name already exists' or a version conflict for one request and success for the next. The name is written and compared through parameters (CaseWorkflowFormRepository).

### SQL Injection (40018), the Host header of the wire password hash

- Where: The Host header on the sign-in preliminary.
- Address: `^https?://[^/]+/api/Authentication/WirePasswordHash/?(\?.*)?$`
- Parameter: `^host$`
- Reviewed by: 2027-06-07

The value attacked is the Host header. The endpoint reads no header: it answers whether the named user's password is sent hashed. A Host with a condition appended is no host, and the server refuses it with 400 before the application sees it, whichever condition it carries, which Jube.Test.Security.Surface.PenTestBooleanHeaderParity.ABooleanConditionInTheHostHeaderNeverChangesTheAnswerAsync holds for every form of the condition; the request ZAP quotes for the instance carries the plain host, so the answers it compared were to the same request.

### SQL Injection (40018), the audit users of a Reprocessing Rule instance

- Where: The created, updated and deleted user members of a body, its rule script and its failure reason.
- Address: `^https?://[^/]+/api/EntityAnalysisModelReprocessingRuleInstance/?(\?.*)?$`
- Parameter: `^(createdUser|updatedUser|deletedUser|ruleScript|failureReason)$`
- Reviewed by: 2027-06-21

The three members attacked are audit users, and the server never reads them from a request: Jube.Test.Service.EntityAnalysisModelReprocessingRuleInstance.EntityAnalysisModelReprocessingRuleInstanceMapperTests.TheAuditUsersTheClientSuppliesNeverReachTheRow holds that none of them reaches the row, so no value in them can reach a query. The rule script is likewise set by the server when the run starts and cleared from whatever a request sends, which NothingTheClientSuppliesForTheRecordReachesTheRow in the same class holds. The failure reason is given on output from the failure category by the server, and the row has no member for one, which TheRowHasNoMemberForAFailureReasonTheClientSupplies holds. The answers ZAP compared differ because the operation starts a run: the first request creates one and every later request is refused while a run on the model is unfinished, which is by design, so the difference follows the state of the data and not the value of the member.

### SQL Injection (40018), the key value of an Activation Watcher replay

- Where: The key value that narrows a replay to one entity.
- Address: `^https?://[^/]+/api/ActivationWatcher/Replay/?(\?.*)?$`
- Parameter: `^keyValue$`
- Reviewed by: 2027-06-21

The key value is compared as a parameter and never concatenated into a statement: Jube.Test.Service.Repository.ActivationWatcher.ActivationWatcherServiceTests.ABooleanSqlSuffixOnAKeyValueIsComparedAsALiteralAndMatchesNothingAsync holds that a value carrying a boolean condition matches only a row stored with exactly that text. The two answers ZAP compared were taken while the pass was signing in again and creating activations, so the rows or the session differed between its two requests.

### SQL Injection (40018), the name of a Graph Registry

- Where: A name that is unique within its tenant.
- Address: `^https?://[^/]+/api/GraphRegistry/?(\?.*)?$`
- Parameter: `^name$`
- Reviewed by: 2027-06-21

The name is stored as a literal and compared as a parameter, never concatenated into a statement: Jube.Test.Service.Repository.GraphRegistry.GraphRegistryServiceTests.ABooleanSqlSuffixOnANameIsStoredLiterallyAndOnlyAnExistingNameRefusesItAsync holds that a name carrying a boolean condition is stored as written and that only a name which already exists is refused, as a duplicate. The two answers ZAP compared were an existing name, which is refused, and the same name with characters appended, which is a new name and is accepted, so the difference is the uniqueness rule and not an injected condition.

## CodeQL findings

A finding the code is right about carries a `// codeql[rule-id]` comment on the line above it, and `ci/codeql-filter.py` removes it before the upload. `.github/codeql/accepted.json` holds the reason for each rule, a regular expression over the files, and a date by which it is reviewed; `.github/codeql/gate.py` fails on a comment with no entry here and on an entry with no comment.

#### cs/empty-catch-block

- File: `^Jube\.`
- Reviewed by: 2027-06-21

The catch names a narrow exception (cancellation, a unique violation that the loop retries, a best-effort release or parse) or carries a when filter, and what it swallows is expected and needs no handling.

#### cs/dereferenced-value-may-be-null

- File: `^Jube\.`
- Reviewed by: 2027-06-21

The expression sits inside an IQueryable lambda or query expression that linq2db translates to SQL, or follows a filter that excludes null, so no null reaches the dereference.

#### cs/missed-using-statement

- File: `^Jube\.`
- Reviewed by: 2027-06-21

The disposable is a long-lived field, a semaphore shared with a task, or the job run of a background loop, each disposed on a path a using statement cannot express.

#### cs/simplifiable-boolean-expression

- File: `^Jube\.`
- Reviewed by: 2027-06-21

The operands are doubles, and the negated comparison differs from its simplification for NaN.

#### cs/constant-condition

- File: `^Jube\.`
- Reviewed by: 2027-06-21

The check supplies the nullable flow the compiler needs, or is an arm of a switch over a nullable boolean, so it is not constant.

#### cs/static-field-written-by-instance

- File: `^Jube\.`
- Reviewed by: 2027-06-21

The write is an Interlocked operation or happens under a lock.

#### cs/local-not-disposed

- File: `^Jube\.`
- Reviewed by: 2027-06-21

The object is disposed by await using with ConfigureAwait, handed to its owner, or lives as long as the host.

#### cs/dispose-not-called-on-throw

- File: `^Jube\.`
- Reviewed by: 2027-06-21

The background job run is disposed in the catch and in the continuation of the job loop.

#### cs/string-concatenation-in-loop

- File: `^Jube\.`
- Reviewed by: 2027-06-21

The loop runs once, or builds one short message.

#### cs/too-many-ref-parameters

- File: `^Jube\.`
- Reviewed by: 2027-06-21

The method threads the high-water marks and counters of an activation rule evaluation by reference, so that the caller's accumulators advance in place.

#### cs/linq/useless-select

- File: `^Jube\.`
- Reviewed by: 2027-06-21

The select changes the element type of the sequence.

#### cs/stringbuilder-creation-in-loop

- File: `^Jube\.`
- Reviewed by: 2027-06-21

One builder is needed per block, not per iteration of a hot loop.

#### cs/missed-ternary-operator

- File: `^Jube\.`
- Reviewed by: 2027-06-21

Each branch is a multi-line awaited linq2db query that differs from the other.

#### cs/empty-block

- File: `^Jube\.`
- Reviewed by: 2027-06-21

The empty body of a reader loop advances the reader and nothing else.

#### js/remote-property-injection

- File: `^Jube\.`
- Reviewed by: 2027-06-21

FALSE POSITIVE: setOwn defines the one name that reaches the prototype, __proto__, as an own property before any assignment, so no name in a payload can change a prototype. wire.spec.ts holds it.

#### cs/virtual-call-in-constructor

- File: `^Jube\.`
- Reviewed by: 2027-06-21

The call is in the finalizer, which runs Dispose(false) to release unmanaged resources, as the dispose pattern prescribes.

#### cs/useless-assignment-to-local

- File: `^Jube\.`
- Reviewed by: 2027-06-21

The assignment releases the reference for the collector.

#### cs/unsynchronized-static-access

- File: `^Jube\.`
- Reviewed by: 2027-06-21

The agent catalogue is written only by the static constructor of AgentDefinitions and the methods it calls, which the runtime completes before any thread can read it.

#### cs/invalid-string-formatting

- File: `^Jube\.`
- Reviewed by: 2027-06-21

The extension passes the caller's format through; the only caller that supplies too few arguments is a test that asserts the FormatException.

#### cs/catch-of-all-exceptions

- File: `^Jube\.`
- Reviewed by: 2027-06-21

The probe endpoint turns any failure into a response and logs it.

#### cs/sensitive-data-transmission

- File: `^Jube\.`
- Reviewed by: 2027-06-21

A test's own in-process host: the body sent is the test's credential to the endpoint the test is exercising, and it never leaves the process.

#### cs/call-to-gc

- File: `^Jube\.`
- Reviewed by: 2027-06-21

A test calls GC.Collect on purpose, to prove a weak reference or an evicted assembly is collected or to measure memory.

#### cs/call-to-object-tostring

- File: `^Jube\.`
- Reviewed by: 2027-06-21

The test asserts on the text ToString produces.

#### cs/class-name-comparison

- File: `^Jube\.`
- Reviewed by: 2027-06-21

The architecture test compares a full type name deliberately.

#### cs/comparison-of-identical-expressions

- File: `^Jube\.`
- Reviewed by: 2027-06-21

The test compares a value with itself on purpose, to hold the reflexive property of CompareTo.

#### cs/empty-collection

- File: `^Jube\.`
- Reviewed by: 2027-06-21

The tests are of an empty collection: the count and the value of a missing key.

#### cs/inefficient-containskey

- File: `^Jube\.`
- Reviewed by: 2027-06-21

The check sits inside a FluentAssertions expression tree, where TryGetValue cannot be written.

#### cs/mishandling-japanese-era

- File: `^Jube\.`
- Reviewed by: 2027-06-21

The date is an ordinary Gregorian date in a test and is not formatted in a Japanese calendar.

#### cs/misleading-indentation

- File: `^Jube\.`
- Reviewed by: 2027-06-21

The test is a deliberate stack of brace-less nested foreach statements.

#### cs/useless-tostring-call

- File: `^Jube\.`
- Reviewed by: 2027-06-21

The key is a RedisKey, whose concatenation operators differ from the string ones, so the call is not useless.
