---
layout: default
title: Abstraction Calculations
nav_order: 11
parent: Models
grand_parent: Configuration
---

# Abstraction Calculation

An Abstraction Calculation applies a VB .Net code fragment to the values available in an invocation, and produces one
named number. Its most common use is a ratio, for example the ratio of declined spend to total spend. The result is
stored under the name of the calculation, such that any later stage can read it as `AbstractionCalculation.Name`.

Every Abstraction Calculation is written as a function fragment. There are no Add, Subtract, Divide or Multiply types,
as the fluent calculation methods achieve the same in one line and reach every value in the invocation.

## Where it lives

Navigate through the menu to Models, open the model, then the Abstraction Calculation hub card. Creating, changing,
approving and deleting an Abstraction Calculation follows the common manner described
in [Child Objects](../../../Navigation/ChildObjects/index.html).

The function is written in the Coder only, there being no Builder for an Abstraction Calculation, and the Coder reports
the function as Compiled, or lists its Errors, as it is typed.

{% comment %}SHOT id=models-abstraction-calculations-record
     route=/models
     steps=open-default-model, open-hub:Abstraction Calculation, open-first-row
     frame=record
     state=an Abstraction Calculation of the default model opened, with the Calculation group showing a one line function in the Coder reported as Compiled, and the Output group beneath
     conveys=an Abstraction Calculation is a single function fragment in the Coder, with no Builder
     alt=An Abstraction Calculation opened beneath its model, showing the function in the Coder with its Compiled status and the Archive Key and Response payload switches{% endcomment %}

![An Abstraction Calculation opened beneath its model, showing the function in the Coder with its Compiled status and the Archive Key and Response payload switches](models-abstraction-calculations-record.png)

## Values Available to a Calculation

A calculation runs after everything it can read has been produced in the invocation, so it can use any of:

| Source                             | Token                          | Notes                                                                                                        |
|------------------------------------|--------------------------------|--------------------------------------------------------------------------------------------------------------|
| Payload field                      | `Payload.Amount`               | Numeric and Boolean fields. A Boolean is read as 1 or 0                                                      |
| Inline Script property             | `Payload.ScriptScore`          | Inline Script output is added to the payload before the calculation runs                                     |
| Inline Function                    | `Payload.FunctionScore`        | As above                                                                                                     |
| TTL Counter                        | `TTLCounter.Declined`          |                                                                                                              |
| Abstraction Rule                   | `Abstraction.Velocity`         |                                                                                                              |
| Sanction                           | `Sanction.PartyName`           | Throws when there is no match; an uncaught exception leaves the function's result at zero                    |
| Dictionary                         | `Dictionary.CountryRisk`       |                                                                                                              |
| An earlier Abstraction Calculation | `AbstractionCalculation.First` | Only if it has already run in this invocation. Calculations run oldest first, in the order they were created |

Http and Exhaustive Adaptations, and Activations, run after Abstraction Calculations, henceforth a calculation cannot
read them.

The fluent calculation methods apply, for example `Matched = TTLCounter.DeclinedSpend.RatioOf(Payload.Amount)`.
See [Calculations on continuous values](../../../RuleTaxonomy/RulePipelineReference.html#calculations-on-continuous-values)
for the full list and a table of recipes.

## Fields

The form is arranged in the groups Identity, Calculation, Output and Audit.

| Value            | Description                                                                                                                                                                                                                                                                                                      | Example                                                   |
|------------------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|-----------------------------------------------------------|
| Name             | The name the result is stored under, and read by as `AbstractionCalculation.Name`. Unique within the Model. Stored as a token: each character other than a letter, a digit or `_` becomes `_`, so `Decline Rate` is saved as `Decline_Rate` (see [Names as Tokens](../../../Developers/NamesAsTokens/index.md)). | DeclineRate24h                                            |
| Description      | An optional free text description of what the Abstraction Calculation is for, of up to 500 characters, shown to investigators and read by Ask Jooby.                                                                                                                                                             | The share of payments declined in the day                 |
| Active           | Whether the calculation runs on invocation. Active is off for a new Abstraction Calculation and must be switched on.                                                                                                                                                                                             | True                                                      |
| Locked           | Prevents the calculation being edited or deleted.                                                                                                                                                                                                                                                                | False                                                     |
| Function script  | A VB .Net function fragment that assigns the result to `Matched`, and can read any of the values in [Values Available to a Calculation](#values-available-to-a-calculation). Required.                                                                                                                           | `Matched = TTLCounter.Declined.RatioOf(TTLCounter.Total)` |
| Archive Key      | Archives the value for SQL reporting and threshold analysis.                                                                                                                                                                                                                                                     | True                                                      |
| Response payload | Returns the value in the response payload under `AbstractionCalculation`.                                                                                                                                                                                                                                        | True                                                      |

## Validation

An Abstraction Calculation is validated in the server, and is rejected where:

* The Name is empty, longer than 256 characters, or already in use by another Abstraction Calculation of the Model,
  without regard to case.
* The Function script is empty, is longer than 65,536 characters, or does not compile.
* The Model does not exist in the tenant of the caller, or has been deleted.

Each failure is written beneath the field it relates to and counted in the summary at the head of the form, as described
in [Child Objects](../../../Navigation/ChildObjects/index.html), with the messages as follows:

| Field           | Message                                                                                                                                                                     |
|-----------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Name            | A name is required. The name must be 256 characters or fewer. This name already exists.                                                                                     |
| Description     | The description must be 500 characters or fewer.                                                                                                                            |
| Function script | A function script is required. The function script must be 65536 characters or fewer. Where the function does not compile, the errors of the compiler with their positions. |

A new Abstraction Calculation is presented with Active, Archive Key and Response payload off, such that its value is
computed only upon Active being switched on and the change approved, and returned in the response only upon Response
payload being switched on. An Abstraction Calculation named in the text of an Activation Rule or of a later calculation
cannot be deleted while it is so used, as described under Deleting an entity that is in use
in [Child Objects](../../../Navigation/ChildObjects/index.html).

## Example

For example, to provide the square of an Abstraction Rule named Sum, an Abstraction Calculation named SumSquared is
created with Response payload on and the function below:

```vb calculation
Matched = Abstraction.Sum.Times(Abstraction.Sum)
```

Upon the Abstraction Calculation being approved, and taken up by the engine at its next cycle, repeating the HTTP POST
to the
endpoint [https://localhost:5001/api/invoke/EntityAnalysisModel/90c425fd-101a-420b-91d1-cb7a24a969cc](https://localhost:5001/api/invoke/EntityAnalysisModel/90c425fd-101a-420b-91d1-cb7a24a969cc)
returns a response in which the result of the Abstraction Rule has been squared and presented in the
AbstractionCalculation element, the values here being illustrative:

```json
"Abstraction": {
  "Sum": 12.0
},
"AbstractionCalculation": {
  "SumSquared": 144.0
}
```

Far more complex functions can be embedded, indeed anything supported by the fluent methods, and the Abstraction
Calculation can be used in later Activation Rules and models.

## Abstraction Calculations as the Preferred Way to Create a Ratio

A ratio can be written inline in an Activation Rule, for example
`TTLCounter.DeclinedSpend.RatioOf(TTLCounter.TotalSpend)`, and that remains fully supported, yet as a standard an
Abstraction Calculation is the preferred construction, for the reasons as follows:

| Reason to use an Abstraction Calculation | What it means in practice                                                                                                                                                                                                               |
|------------------------------------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Reuse                                    | The ratio is defined once and named. Ten Activation Rules read `AbstractionCalculation.DeclineRate`, and changing how the ratio is built changes it in one place.                                                                       |
| One meaning                              | Every rule that reads the ratio agrees what it is, so thresholds on it can be compared and tuned.                                                                                                                                       |
| It reaches models                        | Abstraction Calculations run before Exhaustive, HTTP and other model recall, so the ratio can be a model input as well as a rule input (see [Where a Calculation Runs in the Invocation](#where-a-calculation-runs-in-the-invocation)). |
| It is reportable                         | With Archive Key enabled, the value is archived for SQL reporting and threshold analysis.                                                                                                                                               |
| Organised concerns                       | The calculation defines the number, and the Activation Rule makes the decision, so each can be read, tested and changed on its own.                                                                                                     |
| It is auditable                          | The value is recorded in the payload and response under its name, so a case shows what the ratio was when the rule fired.                                                                                                               |

As a standard, endeavour to put every ratio, and every other derived number, that an Activation Rule reads in an
Abstraction Calculation, whether or not a second rule or a model uses it today, keeping in mind that the cost is one
function and the value is then defined, visible and reportable, with the Activation Rule thereafter only comparing it.
The number is worked out in the rule only where a calculation is not available, which is to say in a Gateway Rule, which
runs before calculations, or where the number involves a model score, which is recalled after them.
See [Derived Values: Use an Abstraction Calculation](../../../RuleTaxonomy/RuleAuthoringMethodology.html#derived-values-use-an-abstraction-calculation).

### Creating a Ratio for Activation Rules

To create a ratio of declined spend to total spend over one day:

1. Create the two TTL Counters (`DeclinedSpend24h`, `TotalSpend24h`), or Abstraction Rules, that hold the parts.
   See [TTL Counters](../TTLCounters/index.html) and [Abstraction Rules](../AbstractionRules/index.html).
2. Create an Abstraction Calculation named `DeclineRate24h` with the function:

```vb calculation
Matched = TTLCounter.DeclinedSpend24h.RatioOf(TTLCounter.TotalSpend24h).ZeroIfUndefined()
```

3. Upon approval, the calculation is taken up by the engine at its next cycle, and the result is read in any Activation
   Rule as `AbstractionCalculation.DeclineRate24h`:

```vb
Matched = AbstractionCalculation.DeclineRate24h.MatchGreater(0.3)
```

More complex ratios, such as a ratio of ratios, are built from the same values:

```vb calculation
Matched = TTLCounter.DeclinedCount.RatioOfRatios(TTLCounter.TotalCount, TTLCounter.DeclinedSpend, TTLCounter.TotalSpend).ZeroIfUndefined()
```

A calculation can be built from an earlier calculation, provided it was created after it (calculations run oldest
first), for example a `DeclineRateVersusNorm` that divides `AbstractionCalculation.DeclineRate24h` by an average decline
rate Abstraction Rule.

## Where a Calculation Runs in the Invocation

Abstraction Calculations run after every value they can read has been produced, and before any model is recalled and
before Activation Rules are evaluated:

| Order | Stage                                                   | Reads or produces                                         |
|-------|---------------------------------------------------------|-----------------------------------------------------------|
| 1     | Inline Functions, Inline Scripts, Gateway Rules         | Adds derived values to the payload                        |
| 2     | Sanctions, TTL Counters, Abstraction Rules              | Produces the counters, aggregates and sanction distances  |
| 3     | **Abstraction Calculations**                            | Produces the ratios and other derived numbers             |
| 4     | Exhaustive Adaptation and Advanced Analytics Adaptation | Recalls the in-process models                             |
| 5     | HTTP Adaptations                                        | Recalls remote models, in ascending Priority              |
| 6     | Activation Rules                                        | Evaluates rules, in Priority order, over everything above |

It follows that a calculation can read a payload field, a TTL Counter, an Abstraction Rule, a Sanction, a Dictionary and
an earlier calculation, but cannot read a model score, and that a model can read a calculation. A ratio is therefore the
natural way to give a model a well-formed input, and the same ratio can then be thresholded directly by a rule.
See [Generalisation, Adaptation and Model Thresholds](../../../RuleTaxonomy/GeneralisationAdaptationAndModelThresholds.html).

## An Undefined Result

A fluent calculation that cannot produce a number, such as a `RatioOf` with a zero denominator, returns `NaN`. The
result of the function is stored as it is returned, so a `NaN` is stored as `NaN`. A `NaN` fails every comparison in an
Activation Rule, so a rule fails closed, yet it is not a usable model input and it does not report cleanly.

Adding `.ZeroIfUndefined()` stores zero for a result that is not a number or is infinite, as the removed arithmetic
types did:

```vb calculation
Matched = TTLCounter.DeclinedSpend24h.RatioOf(TTLCounter.TotalSpend24h).ZeroIfUndefined()
```

An error in the fragment, such as reading a Sanction that has no match, leaves the result at zero.

The consequence of storing zero is that it means "low" and also "unknown", so a rule that fires on a low ratio fires on
an entity with no history:

```vb
Matched = AbstractionCalculation.DeclineRate24h.MatchLess(0.05)
```

Any rule that reads a ratio from below should be guarded with a count that proves the ratio is real, using `Require` so
that an entity with too little history is rejected first:

```vb
Matched = TTLCounter.Payments24h.RequireGreaterOrEqual(10).Against(AbstractionCalculation.DeclineRate24h).MatchLess(0.05)
```

A rule that fires on a high ratio is safe from this, as an undefined ratio stored as zero does not exceed the threshold.
Where the difference between "zero" and "undefined" matters, `ZeroIfUndefined()` is left off and the result allowed to
be `NaN`, which fails every comparison.

Calculations saved by version 1 with an Add, Subtract, Divide or Multiply type are converted to functions on upgrade, as
described in [Upgrading](../../../GettingStarted/Upgrading/index.html#arithmetic-abstraction-calculations).

## Abstraction Calculation Faults

Symptoms of a misbuilt Abstraction Calculation, with the likely cause:

| Symptom of an Abstraction Calculation        | Likely cause                                                                                                                                                                |
|----------------------------------------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| The value is always zero                     | A source is missing (name misspelt, or the source did not run), a source is a string field, the denominator is zero and `ZeroIfUndefined()` is used, or the fragment threw. |
| The value is `NaN`                           | An undefined result (a zero denominator) with no `ZeroIfUndefined()`.                                                                                                       |
| A ratio built on another calculation is zero | The other calculation was created later, so it has not run yet. Recreate them in dependency order.                                                                          |
| A low-ratio rule fires on new customers      | An undefined ratio is stored as zero. Add a `Require` guard on a count, or drop `ZeroIfUndefined()`.                                                                        |
| A calculation cannot read a model score      | Models are recalled after calculations. Threshold the score in the Activation Rule instead.                                                                                 |
| A migrated calculation is inactive           | Its Left or Right name could not be written as a token, and its function is a comment describing what it was. Rewrite it as a function. See the query above.                |

## Permissions and security

Reading and writing Abstraction Calculations requires permission 14, Read Write Abstraction Calculation. A user without
it receives 403, and an unauthenticated request receives 401. Every mutation also needs the antiforgery token for cookie
sessions. Abstraction Calculations are scoped to the tenant of the caller through the parent Model.

The function is user supplied code, and is compiled against the same allow-list of tokens as every other rule, with
names and constructs outside it being refused when the calculation is saved and again when the engine loads it.
