---
layout: default
title: AgentGuard
nav_order: 9
parent: How a Run Works
grand_parent: Ask Jooby
---

# AgentGuard: screening both directions of every AskJooby run

AskJooby talks to an LLM, and an LLM takes instructions from anything that reaches its context, not only the caller
typing in the chat box: a RAG chunk pulled from the Pasture, a memory recalled from the Salt Lick, a prior run replayed
from history, or the result of a tool call it just made. Any of those can carry text crafted to look like a system
instruction rather than data. AgentGuard (the `AgentGuard`/`AgentGuard.Core`/`AgentGuard.Onnx` NuGet packages) is the
library AskJooby uses to screen that traffic in both directions -- what comes in before an agent sees it, and what goes
out before the caller does -- and to leave a record of what it withheld or blocked and why. It never silently rewrites
content it lets through; when a rule fires, it blocks (or, for retrieved content, withholds just that item) and says
which rule and why.

AgentGuard is a declarative rules engine: a `GuardrailPolicyBuilder` composes named rules into a `GuardrailPolicy`, a
`GuardrailPipeline` runs that policy against a `GuardrailContext` (the text being checked, plus which phase -- input or
output -- it belongs to), and a `GuardrailResult` says whether the content passed, was modified, or was blocked.
AskJooby wires four separate pipelines, each scoped to one trust boundary, rather than one pipeline for everything --
the right rules for a raw chat message are not the right rules for a tool's return value, and the right rules for what
the model is about to say are not the right rules for what it just received.

## The four pipelines

### 1. Chat input (`askjooby-input-injection`)

`AskJoobyInjectionGuard.CheckAsync`/`FindAsync` (`Jube.AskJooby/Security/AskJoobyInjectionGuard.cs`) screens a raw chat
message, a text attachment and the text read from an attached PDF, before any agent sees it (an attached image, and an
image inside a PDF, is not screened because the guard reads only text): `NormalizeInput` (decodes base64/hex/Unicode
evasion
tricks first, so an encoded payload cannot slip past the rules below it in disguise), `BlockPromptInjection` (the
deterministic regex floor, unconditional, never gated by anything below), then `DetectSecrets` (blocks API keys, tokens,
connection strings pasted into chat) also unconditionally, then `BlockPromptInjectionWithDefender` (the bundled StackOne
Defender ONNX model) at a confidence bar set by `AskJoobyChatInputPromptInjectionMainThreshold` (default 0.97,
deliberately liberal -- see that variable's own entry in `docs/Concepts/EnvironmentVariables/index.md` for why 0.97
specifically), and finally `EnforceTopicBoundaryWithLlm` only when the `TopicBoundaryInput` rule is enabled,
which is **on by default** (`AskJoobyEnableChatInputTopicBoundary`, default True; a tenant's `TopicBoundaryInput` rule
row
wins when one exists). All of these cross-cutting defaults are read once at
startup into one `AskJoobyInjectionGuardSettings` record via `AskJoobyInjectionGuard.Configure`, not as separate loose
parameters. In practice the topic-boundary rule has rejected ordinary, squarely on-platform
requests ("build me a c5 tree in r using the demo dataset") often enough to be unworkable for some deployments, and --
unlike the Defender classifier -- it is binary with no confidence threshold to loosen, so the lever is to set
`AskJoobyEnableChatInputTopicBoundary` to False or to disable the rule for one tenant. Secrets detection is never part
of either toggle -- a leaked key is worth catching regardless of how
trusted the person pasting it is. It deliberately does **not** run PII redaction here -- AskJooby's entire job is
reasoning about PII-bearing fraud/AML data, so redacting PII from ordinary chat input would break the product rather
than protect it; PII screening is scoped to the one place that actually needs it, `AskJoobySensitiveDataGuard`, over
what a `Remember` call tries to persist long-term.

The input topic check reads a message beside the reply it follows: the end of AskJooby's last reply in the conversation (up
to 2,000 characters) is quoted to the judge, so that a short answer to its question, a choice from its options or a request
to try again is judged as part of that exchange. A change of subject to something unrelated is still refused.

## Database rows are not screened

Rows read from the platform's own database are passed to the model as they are. This covers the preview `RunSqlQuery`
returns, the rows `PreviewDataRows` and `QueryCachedData` read from a cached table, and the output of an R script.

The pattern is to check data on the way into the database, not on the way out. Analytics has to be quick, and screening
each row with a model took about 8 milliseconds a row, which is minutes for tens of thousands of rows. The rows are the
platform's own records, and most of them are only ever read by tools.

This accepts a risk. Nothing on the way in looks for text written to instruct a model, so such text in a transaction
field reaches the model. The result of a tool that reads the platform's own data is not read by AgentGuard's tool result
rule either. This holds for every such tool (the SQL and cached table tools, the service catalogue, analytics, the output
of an R script and the demo datasets) and for a Joobrik's report to the agent that asked for it. What applies is what
the model can do: every tool keeps its permission and tenant checks, and a write still needs the caller's approval.

Web results, company records, memories, Hoofprints, compacted history, page context, the function tools, the rule
extension tools and attachments are screened.

**Retrieved content takes a different, narrower pipeline, never this one.** `WebSearchTool` and `OpenCorporatesTool`
run each external result or company record through
`AskJoobyInjectionGuard.CheckToolContentAsync`/`FindInToolContentAsync` individually --
`NormalizeInput`, `BlockPromptInjection` and `BlockPromptInjectionWithDefender` unconditionally (this one has no tenant
toggle, because the content here did not originate with the logged-in caller and the risk does not shrink because the
caller is trusted), then `DetectSecrets`, and **no topic-boundary judge at all**. A decontextualised row -- a
transaction field, a rule fragment, one Bite out of a search result -- has no topic of its own for an LLM judge to
classify, and running one here reliably misjudged the platform's own data as off-topic; injection and secrets screening
are deterministic and need no topic to apply to. Each item that fails is withheld individually (the run is not blocked
over it), recording the withheld count and the rule that caught it via `AgentGuardRejection.ForWithheldContent`.

### 2. Chat output (`askjooby-output-guard`)

The same class's `CheckOutputAsync` screens the model's own finished reply text before it reaches the caller. This is
deliberately a **narrower** pipeline than the input one: only `EnforceTopicBoundaryWithLlm` (keeps a reply inside Jube's
own subject matter) and, if the Opir offline content-safety model is configured (`AGENTGUARD_OPIR_MODEL_PATH`/
`_TOKENIZER_PATH`/`_PREFIX_PATH`), `BlockUnsafeContentWithOpir`. It never runs the prompt-injection pattern family
(`BlockPromptInjection`/`BlockPromptInjectionWithDefender`/secrets detection) against the model's own output text.

This asymmetry is a deliberate design decision, not an oversight: AskJooby routinely writes SQL, JSON and other
rule-syntax back to the caller as part of an ordinary, correct answer, and the injection-pattern rules are tuned to flag
exactly that kind of syntax (`"role":`, `UNION SELECT`, bracketed tags, and the like) when it appears anywhere,
including in a perfectly legitimate reply. Running them against output was judged to cost more in false positives on the
platform's own domain language than it could ever catch, since nothing in a reply the model is about to send is
"indirect" the way a tool result or a retrieved chunk is -- there is no second author to distrust. Topic-boundary and
content-safety are the two output rules that still matter regardless of syntax, so those are what stay.

The topic-boundary classifier judges the reply against `AllowedTopics`, with the request the reply answers beside it
(the question the turn is answering, including for a sub-agent working from its own brief, or the last message of
the caller where there is no turn; cut to 2,000 characters and quoted as material to classify against,
never as an instruction to the judge), so that a reply with no topic of its own, such as a bare total, is read as the
answer it is. The topics are operating, configuring,
authoring or training anything on Jube's platform (deliberately broad: a request using only generic business,
statistical or technical vocabulary and naming no Jube-specific term is still in scope, since ordinary platform work
routinely reads exactly like that in isolation), the account/transaction/case data AskJooby reasons about,
arithmetic and exact calculation over figures stated in the request together with the worked result that answers it (the
work of the Exact Calculation Desk), and AskJooby's own procedural narration. This same broadened list is what the input
pipeline's topic check
above judges against too. The validator agent
("Jadek", see `ResponseValidator`) is not topic-checked: its replies are pass or fail verdicts on another agent's draft,
never shown as an answer, and whether a verdict is on topic says nothing about it. Content-safety screening still applies
to them.

The classifier's prompt also allows for a reply that is only the result of a calculation the caller asked for -- a total,
a difference, a percentage, a date or a short table of figures, with no platform term in it. Exact calculation is part
of the work, so such a reply is in scope, and a figure standing on its own is not evidence of being off-topic.

**A Landlord-only topic on top.** `AllowedTopics` does not cover AskJooby's own platform-ops/infrastructure surface
(Postgres, RESP, Docker, etcd and Patroni observability and administration -- the `platform-ops` agent domain); a
Landlord asking something like "does the infrastructure look ok" falls outside it as far as the classifier is concerned.
`AskJoobyInjectionGuard` builds its pipelines over `AllowedTopicsForLandlord` -- `AllowedTopics` plus one more topic
naming this platform's own live operational infrastructure -- when the caller is a Landlord, and over the narrower
`AllowedTopics` otherwise. `CheckAsync`/`CheckOutputAsync`/`FindAsync` take an `isLandlord` parameter (default `false`,
so every caller that doesn't explicitly pass it keeps the narrower, non-Landlord boundary) selecting which to run
against. This is a scoped widening, not a general loosening of the rule: every tool over that third topic is itself
`RequiresLandlord`-gated in `ServiceToolCatalogue`, so a non-Landlord caller could never act on it regardless of what
the topic-boundary classifier would allow, and a non-Landlord caller's own `AllowedTopics` are completely unchanged.
`isLandlord` is threaded through from `permissionValidation.Landlord` at the pre-send input check
(`AskJoobyConversationService.SendMessageAsync`) and from `RunContext.IsLandlord` at `ToolCallAndResultGuardChatClient`
's construction in `AgentFactory` for the output check; the retrieved-content checks in `WebSearchTool`/
`OpenCorporatesTool` and the attachment check made for
`AskJoobyAttachmentContextBuilder` are deliberately left on the narrower default, since the widening is about the
*conversational framing* of a reply discussing live infrastructure, not about whether infrastructure-related Pasture
content is itself in scope (it already is, under the existing "...and codebase" topic).

### 3. Tool calls and tool results (`ToolCallAndResultGuardChatClient`)

`ToolCallAndResultGuardChatClient` (`Jube.AskJooby/Security/ToolCallAndResultGuardChatClient.cs`) is a
`DelegatingChatClient` wired as the outermost decorator in `AgentFactory`'s chat-client chain, so every agent at every
depth gets both checks for free. It guards a different trust boundary from the two pipelines above: not the chat text
itself, but a proposed *action* (the arguments the model wants to hand a real tool implementation) and the *result* of
one (content that is about to re-enter the model's context from a tool it just called).

* **Tool calls** (`askjooby-tool-call-guard`, `GuardToolCalls`): inspects a tool call's arguments for SQL injection,
  code injection, path traversal, command injection, SSRF, template injection and XSS before the harness ever dispatches
  the call. The arguments exempted from this generic scan, and why, are declared once in `AgentGuardToolProvenance`
  (`Jube.AskJooby/Security/AgentGuardToolProvenance.cs`) -- every agent that holds a given tool gets the same,
  intent-named provenance for its arguments, regardless of what else that agent happens to hold. Two kinds are declared:
  `ToolArgumentProvenance.AlreadyValidatedElsewhere` for an argument that already passes a domain-specific, stronger
  validator before AgentGuard ever sees it -- `RunSqlQuery`'s `sql` (guarded by `PostgresSqlValidator`/
  `AssertSelectOnly`'s AST-level SELECT-only check) and `ValidateRScript`/`RunScript`'s `script` (guarded by the R
  sandbox's own layered, statically-verified safety model -- see `docs/AnalyticalMethodology/RServer/index.md`);
  double-guarding either with
  this generic regex only risks breaking a legitimate query or script this layer cannot tell from an attack, and in
  practice the generic cross-language code-injection regex reliably flagged ordinary R as "JavaScript code injection."
  And `ToolArgumentProvenance.NaturalLanguage` for an argument that is inherently free text to a delegate or a search
  index, never code -- `SpawnAgent`'s `task`, `SpawnAgents`' `subTasks`, `SearchRag`'s `query`, `SearchWeb`'s `query`;
  scanning these for code-injection patterns is a category error, not a tuning problem, so the exemption applies to
  every agent that holds the tool, not only ones that happen to lack some other capability.
* **Tool results** (`askjooby-tool-result-guard`, `GuardToolResults`): inspects a tool's return value for indirect
  prompt injection -- role markers, instruction-override phrasing, encoded payloads and the like -- before it reaches
  the model, with the action set to Block rather than sanitize-and-continue, matching the same "no downside to blocking"
  standard the input guard already applies to chat text. Where a result comes from is declared on the tool's own
  definition (`AgentToolDefinition.ResultProvenance`, a `ToolResultProvenance` in
  `Jube.AskJooby/Security/Models/ToolResultProvenance.cs`). The declaration is required, and
  `AgentGuardToolProvenance.SkipsResultScreening` decides from it whether the result is read. A skipped result is never
  read by the rule. The values are:

    * `PlatformGenerated` (not screened): static text, acknowledgements, links, the platform's own status and validator
      messages, or the model's own arguments echoed back -- `FindGraphWorkflow`, `GetGraphWorkflow`, `DiffText`,
      `HandBack`, `Remember`, `ExportCachedTableToCsv`, `RenderChart`, `AskClarifyingQuestion`, `CheckTurnHealth`,
      `CacheAssembledTable`, `WritePlan`, `CheckRServerHealth`, `ListRPackages` and `ValidateRScript`.
    * `PreScreened` (not screened): the tool screens each piece of its result before returning it -- `SearchRag`.
    * `PlatformData` (not screened): the platform's own data -- every service catalogue tool, `RunSqlQuery`,
      `ExplainSqlQuery`, `InspectTableStatistics`, `AnalyseQueryHistory`, `ListQueryableTables`, `SchemaTable`,
      `SchemaRelations`, `SchemaJoinPath`, `ValidateSqlQuery`, `InspectDataSchema`, `PreviewDataRows`,
      `QueryCachedData`, `GetDemoDataset`, `RunScript`, `GetWorkflowProgress`, `RecordWorkflowStep` and the advanced
      analytics computation, model evaluation and training tools.
    * `DelegateReport` (not screened): a Joobrik's own reply, returned by `SpawnAgent` and `SpawnAgents`. Everything the
      Joobrik read was screened or exempt under this same list at its own level.
    * `ExternalContent` (screened): content written outside the platform -- `SearchWeb`, `SearchCompanyByName`,
      `GetCompanyDetails` and `SearchBeneficialOwners`.
    * `StoredConversationText` (screened): free text that people and models wrote for a model to read -- `Recall`,
      `SearchHistory` and `SearchCompactedHistory`.
    * `CallerSupplied` (screened): text that comes from the caller's side -- `DescribeSystemContext`, whose page context
      arrives on the request, the function tools and the rule extension tools, which transform the caller's arguments.

  A catalogue tool is `PlatformData` by construction, so a tool that returns content from outside the platform is
  declared as `ExternalContent` and not bound through the catalogue. `ToolResultProvenanceConventionTests` pins the list
  of screened tools.

  `AskClarifyingQuestion` (`Jube.AskJooby/Tools/Clarification/AskClarifyingQuestionTool.cs`) returns JSON carrying a
  hardcoded `instruction` field telling the model its run is over, and the literal shape `"instruction": "..."` is exactly
  the "JSON-style role injection" pattern this rule exists to catch in a genuinely external result (a poisoned email, a
  scraped document). `SearchRag` (`RagSearchTool`) runs every Bite it retrieved through
  `AskJoobyInjectionGuard.CheckToolContentAsync` (the Bite's name and content), withholds the Bite that matches, names the
  withholding in its reply ("1 Bite withheld: they matched prompt-injection screening.") and records it on the rejection
  ledger under the pipeline `askjooby-rag-withheld`. The Pasture is not trusted because it is documentation: a tenant can
  edit its chunks through the Rag chunk API, so a stored Bite is screened like any other retrieved text. Large parts of
  the Pasture are AgentGuard's own security documentation, written in the vocabulary ("injection," "override,"
  "instruction," "role," JSON samples) the rule matches on, so a Bite that describes AgentGuard's own behaviour can be
  withheld; the answer is then to read the page in the documentation, or to switch the `ToolContentScreening` rule off for
  the tenant, never to add a declaration that is not true.

  A result from a tool the agent does not hold is screened. `MemoryTool` (`Recall`), `ConversationHistoryTool` and
  `CompactedHistoryTool` are `StoredConversationText`, so the generic pass reads what they return after each has screened
  its own hits and withheld only the matching memory, Hoofprint or compacted stretch (pipelines
  `askjooby-memory-withheld`, `askjooby-hoofprints-withheld`, `askjooby-compacted-history-withheld`), so one poisoned
  entry does not remove the rest of the result. A declaration must be verified for that tool specifically in code, never
  assumed or added to silence one false positive.

Both of these run at the `Output` guardrail phase (the model's proposed next action, or what it is about to be shown),
independent of the two `AskJoobyInjectionGuard` pipelines above.

## The rejection ledger

Every rule firing -- whichever of the four pipelines caught it -- is recorded through `IAgentGuardRejectionLedger`/
`AgentGuardRejection` as a fact of what happened, never the content itself: phase (`Input`/`Output`), pipeline name,
rule name, a human-readable reason, and the action taken (`Blocked` or `Withheld`), matching AgentGuard's own hash-only
default for this kind of audit record. `AskJoobyPersistedGuardRejectionLedger` (`Jube.Service/AskJoobyConversation/`)
writes each one to the `AskJoobyAgentGuardRejection` table, scoped to the conversation and tenant it happened in.

A chat-audit export (`AskJoobyChatAuditMarkdownBuilder`) surfaces the full list for a conversation under a
`## AgentGuard Rejections` heading, one row per firing with when/phase/pipeline/rule/action/reason -- this is the trail
to read first when a transcript shows a run that stalled, degraded, or had a reply visibly replaced ("Message is
outside the allowed topics...", "I'm not going to act on that tool result..."), since the ledger says exactly which rule
fired and on what, without needing to reproduce the call to find out.

## Where to look when a run hits AgentGuard

* A chat message or a retrieved web or company item was blocked or withheld:
  `AskJoobyInjectionGuard.CheckAsync`/
  `FindAsync`, `Jube.AskJooby/Security/AskJoobyInjectionGuard.cs`.
* A reply the model was about to send was replaced: `AskJoobyInjectionGuard.CheckOutputAsync`, same file -- check the
  topic-boundary `AllowedTopics`/system prompt first, since that is the rule this screens with.
* A proposed tool call, or a tool's own result, was blocked: `ToolCallAndResultGuardChatClient`,
  `Jube.AskJooby/Security/ToolCallAndResultGuardChatClient.cs`. For a result, check the tool's `ResultProvenance` on its
  definition; for an argument, check `AgentGuardToolProvenance`
  (`Jube.AskJooby/Security/AgentGuardToolProvenance.cs`).
* What actually fired, for a specific conversation: the `## AgentGuard Rejections` section of that conversation's
  chat-audit export, or the `AskJoobyAgentGuardRejection` table directly.
