---
layout: default
title: Names as Tokens
nav_order: 13
parent: Developers
---

# Names as Tokens

Many names typed by a user are later used as a token: a key in a dictionary or a JSON document, a word in rule code such as `Payload.Amount` or `Abstraction.CountTransactions1Day`, or a parameter such as `@from_date` in the SQL of a visualisation tile. The rule is that such a name is stored in the form the token takes. It is escaped once, when it is written, and not refused for its characters and not escaped again each time it is read.

## The grammar and the helper

The one helper is `Jube.Data/Naming/TokenName.cs`, with a mirror in the Vue application at `Jube.App/Vue/src/naming/tokenName.ts`. A token begins with a letter or `_` and continues with letters, decimal digits, `_` or combining marks. A combining mark (Unicode category Mn or Mc, such as the vowel signs of Devanagari, Tamil and Thai) is kept only directly after a letter or another mark, never at the start, after `_` or after a digit. Letters are letters of any alphabet, because rule code and SQL parameters accept them.

| Method | What it does |
|---|---|
| `TokenName.Escape(text)` | Drops surrounding spaces, turns every other character outside the grammar into one `_`, and puts `_` in front of a name that starts with a digit. `From Date` becomes `From_Date`, `a-b` becomes `a_b`, `1st` becomes `_1st`. |
| `TokenName.IsToken(text)` | True when the text is not empty and the escape leaves it unchanged. |
| `TokenName.Grammar` | The grammar as a regular expression, which `Jube.Data/Reporting/ParameterReference.cs` uses to find `@token` in SQL. |

The escape is one for one, so a name that only had spaces gives exactly the token the engine has always made by reading a space as `_`. It loses information: `a b`, `a-b` and `a_b` give the same token, and two of them cannot both be saved where the name must be unique. Applying it twice gives the same result as applying it once. `तारीख`, `தேதி` and `วันที่` are kept whole. A mark that does not follow a letter, a character outside the Basic Multilingual Plane such as an emoji, and invisible joiners become `_`. The rule compiler accepts every name the helper can emit: its identifier test, the Postgres parser's `@token` reading and the pattern that finds the name of an inline function all treat the marks as part of the word.

Where the rule applies, the service escapes the name, and any field of the same record that refers to another name, as the first act of insert, update and validate, before the validator runs, so the check for a duplicate name is made on the stored form and the record returned carries it. Import from an export package escapes the same fields. The parameter editor of a visualisation shows a hint under the name, "Will be saved as from_date", only when the saved name will differ from what was typed. A generic form does the same for a field whose DTO property carries `[FormField(Token = true)]`, which the form model passes on as `token`.

## Where it applies

Every name that is used as a token, where it is escaped, whether import from an export package escapes it, and where a form shows the saved form as it is typed. The service escapes in insert, update and validate, before the validator runs.

| Record | Fields escaped | Written by | On import | Form hint |
|---|---|---|---|---|
| Visualisation Parameter | Name | `VisualisationRegistryParameterService`; a rename rewrites the tiles' SQL in the same transaction | Yes | The inline parameter editor |
| Request XPath | Name | `EntityAnalysisModelRequestXPathService` | Yes | Yes |
| Abstraction Rule | Name, Search Key | `EntityAnalysisModelAbstractionRuleService` | Yes | Yes, both |
| Abstraction Calculation | Name | `EntityAnalysisModelAbstractionCalculationService` | Yes | Yes |
| Activation Rule | Name, Override Key, Case Key, Response Elevation Key | `EntityAnalysisModelActivationRuleService` | Yes | Yes, all four |
| Inline Function | Name | `EntityAnalysisModelInlineFunctionService` | Yes | Yes |
| Tag | Name | `EntityAnalysisModelTagService` | Yes | Yes |
| TTL Counter | Name, Data Name, Data Value | `EntityAnalysisModelTtlCounterService` | Yes | Yes, all three |
| Sanction | Name, Multi Part String Data Name | `EntityAnalysisModelSanctionService` | Yes | Yes, both |
| HTTP Adaptation | Name | `EntityAnalysisModelHttpAdaptationService` | Yes | Yes |
| List | Name | `EntityAnalysisModelListService` | Yes | Yes |
| Dictionary | Name, Data Name | `EntityAnalysisModelDictionaryService` | Yes | Yes, both |
| Exhaustive Adaptation | Name | `ExhaustiveSearchInstanceService` | Yes | Yes |
| Graph Recall | Name, request field, Paired with | `EntityAnalysisModelGraphRecallService` | Yes | Yes, all three |
| Svirfd | Name, request field | `EntityAnalysisModelSvirfdService` | Yes | Yes, both |
| Release Hook | Source Field | `EntityAnalysisModelReleaseHookService`; the validator also requires a token | Yes | Yes |
| Case Workflow XPath | Name | `CaseWorkflowXPathService` | Yes | Yes |
| Override, Activation Rule Override | Override Key, and for the rule override the Activation Rule Name | `EntityAnalysisModelOverrideService`, `EntityAnalysisModelActivationRuleOverrideService`, including the key lookups that change an expiry or a kind | Not exported | No |
| Case suppression | Override Key | `CaseSuppressionService`, on the request | Not exported | No |
| Trained model of AskJooby Analytics | Name | The training services under `Jube.Service/Repository/AdvancedAnalyticsTrainingRun` | Yes, by the AskJooby Analytics part of the package | No |

Escaping at write and import makes a name with a space, or with any other character outside the grammar, into the token the engine looks for. The records above that refer to another name hold the token of the name they refer to.

Names that are not escaped:

| Name | Why |
|---|---|
| Gateway Rule name | A gateway rule's name is only the key of its performance counters, never a word of rule code, and is stored as typed. The seeded gateway rule is named `CurrencyAmountAllGreaterThan0_`, a token, and the migration renames the one in an upgraded example model. |
| The name of a field in a case form, in the form template dialect | It is a word of the template markup, `name="..."`, not a column; the form compiler refuses a name that is not an ASCII letter followed by up to 63 ASCII letters, digits or `_`. A template in the version 1 dialect is read with its field names made to fit that rule. See [Case Workflow Form](../../Configuration/CaseManagement/CreatingCaseWorkflowForm/index.md). |
| The process variables a user task writes, such as `<activity id>_outcome` | `Jube.Process/Abstractions/ProcessVariableNames.cs` turns the activity id into the prefix, ASCII only, and is the one C# rule: the process worker, the process guard and the services all call it. The process editor keeps one mirror, `process/editor/conditions.ts`, held to it by the shared fixture `processVariablePrefixFixture.json`, so the conditions the editor writes name the variables the process engine sets. |
| The name of a model, a release hook, a response elevation range, a reprocessing rule, an inline script registration or an AskJooby Analytics instance, and the names of a case workflow's statuses, macros, displays, filters, forms, checklists and actions | Labels, shown to people and never used as a key, and stored as typed. |

## Escapes when a name is read

A database upgraded in place has the names it already had rewritten once by the last step of the migration `DatabaseMigration` (`StoredTokenNameData.EscapeStoredNames`), which escapes every name column above and the fields that name them, so the stored form is the token. The engine still passes a stored name through `TokenName.Escape` when it reads it, as the net for a name written by anything but the application. It is the same helper as the write, so it leaves a name that already is a token as the same string without allocating, and it costs nothing on a name that is read once at model sync.

| Where | What it escapes |
|---|---|
| The engine's model sync, `Jube.Engine/EntityAnalysisModelManager/EntityAnalysisModel/Context/Extensions` (the `Sync*Extensions` files) | The name of a request field, abstraction rule, abstraction calculation, activation rule, inline function, tag, TTL counter and its data name and value, sanction and its data name, HTTP adaptation, list, dictionary and its data name, exhaustive adaptation and trained model |
| `GraphRecallPlan` and `SvirfdPlan` | The request field, when the plan is built |
| `AbstractionAggregationSimulator` | The abstraction name, as the model sync does |
| `ArchiveKeyKindDescriptor.KeyOf` | The name of an archive key, for the engine's model state, the archive key paths, the reindex and the case search and key paths. It is cold (model sync and the building of a lookup) and, for a token, allocation free |
| The run of a visualisation tile (`VisualisationRegistryDatasourceCommandExecutionService`, `GetByVisualisationRegistryDatasourceCommandExecutionQuery`, `ExecuteVisualisationRegistryDatasourceCardQuery`, `DatasourceParameterDefaults`) | A parameter name |

A name saved before version 2 with a space and no other odd character gives the same token as it always did. A name with leading or trailing spaces now loses them, as the write does.

Escapes that stay as they were, each listed in the convention test with its reason:

| Where | What it escapes | Why it stays |
|---|---|---|
| `SyncEntityAnalysisModelGatewayRulesExtensions` | A space as `_` in the name of a gateway rule | A gateway rule's name is a label stored as typed, and the key of its performance counters; the helper would also replace a hyphen or a dot and rename the counter of an existing rule. |
| `EntityAnalysisModelRecordMapper` | A space as `_` in the name of the model | The model's name is a label stored as typed; the helper would rename a model whose name has a hyphen or a dot in the engine's own state. |

### The properties of an inline script

A public property of an inline script is named by its identifier in the script's C# or Visual Basic code, so it cannot be escaped at write: the script's author refers to the property by that identifier, and renaming it silently would break the rules that read it. `KeyOf` is the `TokenName.Escape` of the name, so a property whose identifier is outside the token grammar (a connector punctuation other than `_`, a letter number, a formatting character, a letter outside the Basic Multilingual Plane, or the `@` of a verbatim identifier) would be keyed under a different name from the one the script gives it. Every identifier of letters, digits and `_` is a token, so this is a corner; the Roslyn parser the platform uses does not take a letter outside the Basic Multilingual Plane as the start of a C# identifier at all, so that case cannot arise.

The guard is a refusal. `InlineScriptPropertyNames.ThatAreNotTokens` lists the public properties of a script whose name `TokenName.Escape` would change, and the validator of an Inline Script registration (`EntityAnalysisModelInlineScriptDtoValidator`) refuses to attach a script that has one, with `InlineScriptPropertyNameNotToken` naming the properties, in nine languages. A registration that already holds the script can still be edited. That step of `DatabaseMigration` ends with a report-only check that counts the properties of the scripts attached to a model that `KeyOf` would rename and writes only the counts to the log; it rewrites nothing.

## Tests that hold the rule

| Test | What it proves |
|---|---|
| `Jube.Tests/Naming/TokenNameTests.cs` | The grammar, the escape of each kind of character including combining marks, idempotence, and agreement with the Vue mirror over a shared fixture. |
| `Jube.Tests/Naming/TokenNameReadTimeSitesTests.cs` | The read-time sites give what the replace gave for an ASCII name with spaces and for every stored token, including `KeyOf` over the shared fixture and every short ASCII string. |
| `Jube.Tests/Naming/InlineScriptPropertyNamesTests.cs` | A script property is reported exactly when `KeyOf` of its name would change, in C# and Visual Basic. |
| `Jube.Tests/Process/ProcessVariableNamesTests.cs` | The process variable prefix agrees with the editor mirror over the shared fixture `processVariablePrefixFixture.json`. |
| `Jube.Tests/Naming/TokenNameRuleCompilerTests.cs` | The rule compiler and the Postgres parser accept a name in any alphabet that the grammar accepts, under every named root of rule code, including names in Hindi, Tamil and Thai with combining marks. |
| `Jube.Tests/DefaultTemplates/SeedIntegrity/SeededTokenNameTests.cs` | Every seeded name that is used as a token is seeded in its escaped form. |
| `Jube.Tests/Migrations/StoredTokenNameDataTests.cs` | The upgrade step stores a stored reference as the token the shared fixture gives it, stores names and the fields that name them as tokens, keeps a name that already is the token and gives a later name with the same token the escaped duplicate suffix, never compares across scopes or with a soft-deleted row, respects a case insensitive unique index, leaves rule code alone, is idempotent, renames the seeded gateway rule of the example model only, and runs in the migration that builds the schema, before the seeds. |
| `Jube.Tests/Convention/TokenNameEscapeConventionTests.cs` | No new code replaces spaces or other characters in a name outside the helper. Each place allowed to do so is listed in the test with the reason it stays: the gateway rule and model names, the archive key kinds, the one process variable prefix rule and its editor mirror, the version 1 template reader, an internal key of Ask Jooby planning and a migration helper. The list only shrinks. |
