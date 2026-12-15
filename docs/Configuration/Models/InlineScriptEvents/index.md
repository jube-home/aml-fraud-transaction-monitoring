---
layout: default
title: Inline Script Events
nav_order: 4.5
parent: Models
grand_parent: Configuration
---

# Inline Script Events

An [Inline Script](../InlineScripts/index.html) can take part in almost every step of an invocation. A method of the
Inline Script is decorated with an event attribute, the engine calls the method when the invocation reaches that event,
and the method may read what the engine has just worked out, replace it, or stop the engine from doing something it was
about to do. This is how a model is extended without changing the engine.

Every event on this page has an example in the Jube.Sandbox project, under `Examples`, and the listings on this page are
those files. Running the project compiles each example with the compiler the engine uses, raises every event against it
and prints what the example changed:

```text
dotnet run --project Jube.Sandbox
```

```text
Event                               Item                        Before                                        After                                         Script
AbstractionRule After               VolumeIn24h                 75                                            50                                            AbstractionRuleCapExample.Cap
CreateCase After                    VelocityDecline             AccountId = GRP7-000123                       CustomerGroupId = GRP7                        CreateCaseRekeyExample.OneCasePerCustomerGroup
Process Before                      VelocityDecline             start at elevation 3                          cancelled, start at elevation 3               ProcessThresholdExample.OnlyStartForHighElevation
```

## The demonstration model

A model named **Inline Script Events (Demonstration)** is created by the migration `SeedDemonstration`, in the tenant of
the example model. Every example on this page is in the EntityAnalysisInlineScript table under a name beginning
`Event example:`, and every one is registered on that model, active and approved, with a description saying which event
it handles. The model has its own Request XPaths, rules, counter, ranges and case workflow, named as the examples
expect, so the events can be watched on a real invocation. Nothing else uses the model, and the example model is not
changed.

The Guid of the model is `48a58c49-e820-73f8-0cef-8aa325e47965`. Open **Models**, choose the model, and open **Inline
Scripts** to see the registrations. To watch the events, post this request to
`/api/Invoke/EntityAnalysisModel/48a58c49-e820-73f8-0cef-8aa325e47965`, with a new `TxnId` and the current time each
time:

```json
{
  "TxnId": "0001",
  "TxnDateTime": "2026-11-23T10:00:00.000Z",
  "AccountId": "GRP7-000123",
  "AccountType": "Personal",
  "Currency": "usd",
  "CurrencyAmount": 2500,
  "Channel": "CardNotPresent",
  "Trusted": false,
  "IP": "10.1.2.3",
  "BusinessName": "Robert Mugabe Trading Limited",
  "PrecomputedScore": 0.42,
  "RelationshipManagerEmail": "manager@example.com",
  "Region": "EMEA",
  "AccountLatitude": 51.5074,
  "AccountLongitude": -0.1278
}
```

| In the response or the archive                                                                                                                           | The example that did it                                                 |
|----------------------------------------------------------------------------------------------------------------------------------------------------------|-------------------------------------------------------------------------|
| `Payload.Currency` is `USD`, although `usd` was sent.                                                                                                    | ParsedCurrencyExample                                                   |
| `Svirfd.IP` is empty, since the address is private.                                                                                                      | SvirfdPrivateRangeExample                                               |
| `Sanction` is empty, since the business name is on the cleared list of the example.                                                                      | SanctionAllowListExample                                                |
| `ResponseElevation.Content` is `Declined by VelocityDecline. Call the number on the back of the card.` and `Redirect` is `https://example.com/declined`. | ResponseElevationContentExample                                         |
| `CreateCase.CaseKey` is `CustomerGroupId` and `CaseKeyValue` is `GRP7`, and the case is opened on that key.                                              | CustomerGroupCaseKeyExample and CreateCaseRekeyExample                  |
| `TtlCounter.DeclinesByAccount` rises by 2 for each such payment.                                                                                         | TtlCounterIncrementWeightExample                                        |
| The archive of the transaction carries `CustomerGroupId`, `GatewayMilliseconds` and `RulesetVersion`.                                                    | CustomerGroupCaseKeyExample, StageTimingExample and ArchiveStampExample |
| The Watcher shows the activation at 51.5, -0.1.                                                                                                          | ActivationWatcherCoarseLocationExample                                  |
| The log has a line beginning `Invocation` and ending with the number of activations, the elevation and the time taken.                                   | CompletedAuditExample                                                   |

Changing one value of the request shows the vetoes:

| Change                                                        | What happens                                                                                                                                  | The example that did it                                    |
|---------------------------------------------------------------|-----------------------------------------------------------------------------------------------------------------------------------------------|------------------------------------------------------------|
| `AccountType` is `Staff`                                      | VelocityDecline is not among the activations, the elevation is 2, and no case is created.                                                     | ActivationRuleStaffVetoExample and CreateCaseRekeyExample  |
| `CurrencyAmount` is `4.5`                                     | `HttpAdaptation.DeviceRisk` is 0.01 and no HTTP call is made. The elevation is in the Review range, which holds, but the archive has no hold. | HttpAdaptationLocalScoreExample and HoldSmallAmountExample |
| `Channel` is `Internal`                                       | There are no activations, since the Gateway Rule match was turned off.                                                                        | GatewayRuleChannelExample                                  |
| `Trusted` is `true`                                           | The Sanctions stage does not run.                                                                                                             | SkipSanctionsForTrustedExample                             |
| The whole request is wrapped as `{"envelope":{"body":{...}}}` | The response is the same as for the request on its own.                                                                                       | RequestEnvelopeExample                                     |

With Enable Response Trace on for the model, the time taken by each event method is in
`invokeTaskPerformance.stages.inlineScriptEvents`.

Some things to know about the model:

* The Decline range notifies `fraud-team@example.com` and calls `https://example.com/hooks/decline`. Both are
  placeholders. Nothing is sent unless notifications are enabled for the installation, and the addresses should be
  changed before they are.
* The DeviceRisk HTTP Adaptation calls the mock scoring endpoint of the application. Where the mock endpoints are
  switched off the value is empty and the invocation continues.
* Three examples are registered but have nothing to fire on until it is added: ExhaustiveAdaptationClampExample and
  AdvancedAnalyticsPrecomputedExample need a trained model promoted on this model, and ProcessThresholdExample needs an
  Activation Rule that starts a process.
* On a database that already exists, the migration adds the model and the scripts and changes nothing else. It does
  nothing where a model of that name is already there, and it does not bring the model back once it has been deleted.

## An event method

An Inline Script is a class implementing `IInlineScript`, as described in [Inline Scripts](../InlineScripts/index.html).
Any public method of that class may carry event attributes, provided that it returns `Task<bool>` and takes the
invocation context, optionally followed by the event:

```csharp
[AbstractionRuleEvent(Name = "VolumeIn24h")]
public Task<bool> CapAsync(Context context, InlineScriptEvent<double> e)
{
    e.Value = Math.Min(e.Value, 50);

    return Task.FromResult(true);
}
```

One class may have any number of such methods, and one method may carry several attributes. `ExecuteAsync` is still
required by the interface, and returns false where the class has nothing to do on the events described
in [Inline Scripts](../InlineScripts/index.html). A method whose signature does not fit its attribute stops the Inline
Script from loading, with the reason written to the CompileError field of the catalogue, in the same manner as a compile
error.

The event passed to the method has the following members:

| Member               | Description                                                                                                          |
|----------------------|----------------------------------------------------------------------------------------------------------------------|
| `Kind`               | The event, a value of `InlineScriptEventKind`.                                                                       |
| `Phase`              | `Before` or `After`.                                                                                                 |
| `Stage`              | The stage, for StageEvent.                                                                                           |
| `Id`, `Guid`, `Name` | The item the event is raised for: the rule, counter, model or range. `Guid` is null for an item that has none.       |
| `Reprocessing`       | True when the transaction is being reprocessed.                                                                      |
| `Value`              | What the engine has worked out, or is about to use, of the type given for the event. Only on `InlineScriptEvent<T>`. |
| `Cancel`             | Set to true to skip or veto, as described for the event.                                                             |

The attributes take the following parameters:

| Parameter  | Description                                                                                                                                                 |
|------------|-------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `Phase`    | `EventPhase.Before` or `EventPhase.After`. After is the default. It is ignored by an event that has only one phase.                                         |
| `Name`     | The method is called only for the item of this name.                                                                                                        |
| `Guid`     | The method is called only for the item of this Guid. Where both Name and Guid are given both must match. With neither, the method is called for every item. |
| `Priority` | The methods on one event are called in order of priority, lowest first, and then in the order in which their Inline Scripts were registered in the model.   |
| `Stage`    | For StageEvent only, the stage.                                                                                                                             |

## What the return value means

The rules are the same for every event:

* A return of true applies what the method did to the event: the engine carries on with `e.Value` and `e.Cancel` as the
  method left them.
* A return of false leaves the invocation as if the method had not been called. `e.Value` and `e.Cancel` are put back to
  what they were. Where the value is an object that the method changed in place, such as a `CreateCase`, the object is
  not restored, and a method that may return false should decide before it changes anything.
* An exception is logged at the ERROR level against the model, the invocation, the Inline Script and the method, and is
  then treated as a return of false. An event method cannot stop an invocation by failing.
* In the Before phase, `e.Cancel = true` means that the engine does not do the work, and takes `e.Value` as the result
  where the event has a value. In the After phase the engine has done the work and `e.Value` replaces what it produced.
* Where several methods are called for one event, each sees what the one before it left.

An event method runs inside the invocation and its time is part of the response time. There is no time limit on it.

## Properties

The public properties of an Inline Script are payload elements of the model, as described
in [Inline Scripts](../InlineScripts/index.html), and that remains so for an event method: on a return of true the
properties that have a value are added to the payload. A property is added once, by the first method that returns true
with the property set, so the properties of a class with several methods should be nullable, as an `int` that has not
been set is zero and would be added as zero. A property is seen only by the stages after the one that set it: one set
after the Gateway stage is not stored in the cache, and one set after the response is written is not archived.

The methods of SanctionEvent, TtlCounterEvent and AbstractionRuleEvent are called from stages that run at the same time
as one another, and the properties of their class are not added to the payload. Such a method works through `e` alone
and must not change the payload.

## The events

| Attribute                                                             | Called                                                                                                                                                                                               | Phases                                               | `Value`                                                                    | Thread                                                                             |
|-----------------------------------------------------------------------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|------------------------------------------------------|----------------------------------------------------------------------------|------------------------------------------------------------------------------------|
| [RequestEvent](#requestevent)                                         | Before the request body is parsed, on the HTTP, inbound queue and AMQP entry paths. It does not run on reprocessing, which has no body.                                                              | Before only                                          | `byte[]`, the body as received.                                            | Request thread                                                                     |
| [StageEvent](#stageevent)                                             | Around each stage of the pipeline, named by the `Stage` parameter, which takes a value of `InvokeStage`.                                                                                             | Before and After, except Parse, which has After only | None. The method takes `InlineScriptEvent`, or only the context.           | Request thread                                                                     |
| [SvirfdEvent](#svirfdevent)                                           | Around the lookup of each Svirfd entry.                                                                                                                                                              | Before and After                                     | `IpResponse`, the record found for the address, or null.                   | Request thread                                                                     |
| [InlineFunctionEvent](#inlinefunctionevent)                           | Around each Inline Function.                                                                                                                                                                         | Before and After                                     | `object`, the value the function returned.                                 | Request thread                                                                     |
| [GatewayRuleEvent](#gatewayruleevent)                                 | Around each Gateway Rule, in priority order, until one matches.                                                                                                                                      | Before and After                                     | `bool`, whether the rule matched.                                          | Request thread                                                                     |
| [SanctionEvent](#sanctionevent)                                       | Around each Sanctions check.                                                                                                                                                                         | Before and After                                     | `double?`, the distance of the match, or null where there is none.         | Parallel read task                                                                 |
| [TtlCounterEvent](#ttlcounterevent)                                   | Around the reading of each TTL Counter.                                                                                                                                                              | Before and After                                     | `double`, the value of the counter.                                        | Parallel read task                                                                 |
| [AbstractionRuleEvent](#abstractionruleevent)                         | Around each Abstraction Rule, whether or not it has a search key.                                                                                                                                    | Before and After                                     | `double`, the aggregated value, or 1 or 0 for a rule without a search key. | Parallel read task for a rule with a search key, request thread for a rule without |
| [AbstractionCalculationEvent](#abstractioncalculationevent)           | Around each Abstraction Calculation.                                                                                                                                                                 | Before and After                                     | `double`, the result.                                                      | Request thread                                                                     |
| [ExhaustiveAdaptationEvent](#exhaustiveadaptationevent)               | Around the recall of each Exhaustive model.                                                                                                                                                          | Before and After                                     | `double`, the score.                                                       | Request thread                                                                     |
| [AdvancedAnalyticsAdaptationEvent](#advancedanalyticsadaptationevent) | Around the recall of each Advanced Analytics model.                                                                                                                                                  | Before and After                                     | `double`, the score.                                                       | Request thread                                                                     |
| [HttpAdaptationEvent](#httpadaptationevent)                           | Around the call of each HTTP Adaptation.                                                                                                                                                             | Before and After                                     | `Adaptation`, the response of the endpoint.                                | Request thread                                                                     |
| [ActivationRuleEvent](#activationruleevent)                           | Around each Activation Rule, after sampling.                                                                                                                                                         | Before and After                                     | `bool`, whether the rule matched.                                          | Request thread                                                                     |
| [ResponseElevationEvent](#responseelevationevent)                     | Around the response elevation of each matched Activation Rule that applies one: the rule has response elevation enabled, is not suppressed, and its elevation is not below the one already standing. | Before and After                                     | `ResponseElevation`, the elevation of the invocation as it stands.         | Request thread                                                                     |
| [ResponseElevationRangeEvent](#responseelevationrangeevent)           | Once the Response Elevation Range for the final elevation has been found.                                                                                                                            | After only                                           | `EntityAnalysisModelResponseElevationRange`, the range.                    | Request thread                                                                     |
| [HoldEvent](#holdevent)                                               | When a range that holds or declines has produced a hold, before its notification and web hook are queued.                                                                                            | After only                                           | `ResponseHold`, the hold.                                                  | Request thread                                                                     |
| [NotificationEvent](#notificationevent)                               | Before the notification of a range is queued.                                                                                                                                                        | Before only                                          | `Notification`, with the tokens already replaced.                          | Request thread                                                                     |
| [WebhookEvent](#webhookevent)                                         | Before the web hook of a range is queued, once its address has passed the outbound host policy.                                                                                                      | Before only                                          | `Webhook`.                                                                 | Request thread                                                                     |
| [ActivationWatcherEvent](#activationwatcherevent)                     | Before an activation is dispatched to the Activation Watcher, after the threshold and sampling have let it through.                                                                                  | Before only                                          | `ActivationWatcher`, the dispatch.                                         | Request thread                                                                     |
| [CreateCaseEvent](#createcaseevent)                                   | When an Activation Rule has built the case of the invocation.                                                                                                                                        | After only                                           | `CreateCase`.                                                              | Request thread                                                                     |
| [TtlCounterIncrementEvent](#ttlcounterincrementevent)                 | Before an Activation Rule increments a TTL Counter.                                                                                                                                                  | Before only                                          | `double`, the amount.                                                      | Request thread                                                                     |
| [ProcessEvent](#processevent)                                         | Before the process of an Activation Rule is queued.                                                                                                                                                  | Before only                                          | `ActivationProcess`.                                                       | Request thread                                                                     |
| [ErrorEvent](#errorevent)                                             | When an exception has stopped the invocation.                                                                                                                                                        | After only                                           | `Exception`. `e.Name` is the name of its type.                             | Request thread                                                                     |

PayloadEvent, ActivationRuleOverrideEvent and ResponseEvent, which are declared on `ExecuteAsync`, are described
in [Inline Scripts](../InlineScripts/index.html) and are unchanged.

The following are deliberately not offered as events:

| Not an event                                                                              | Reason                                                                 | Use instead                             |
|-------------------------------------------------------------------------------------------|------------------------------------------------------------------------|-----------------------------------------|
| Each Request XPath                                                                        | The extraction of the request is the tightest loop of the engine.      | RequestEvent, or StageEvent after Parse |
| Each cached transaction matched by an Abstraction Rule                                    | The matching runs many times for each invocation, on several threads.  | AbstractionRuleEvent                    |
| Each Graph Recall entry                                                                   | The entries are evaluated together.                                    | StageEvent after Graph                  |
| Each write to the cache                                                                   | The writes are queued and joined, and are not steps of the invocation. | StageEvent around CacheDbStorage        |
| The token of an asynchronous request and the response of an implicit asynchronous timeout | They are produced while the invocation is still running.               | ResponseEvent, for the response proper  |
| The status code of the response                                                           | The status code is the engine's, as it is for ResponseEvent.           |                                         |

## The request and the stages

The first group works on the invocation as a whole: the body as it arrived, and the boundary of each stage of the
pipeline.

### RequestEvent

|                |                                                                                                                                         |
|----------------|-----------------------------------------------------------------------------------------------------------------------------------------|
| Called         | Before the request body is parsed, on the HTTP, inbound queue and AMQP entry paths. It does not run on reprocessing, which has no body. |
| Phases         | Before only                                                                                                                             |
| Matched on     | Nothing; it runs for every request to the model.                                                                                        |
| Value          | `byte[]`, the body as received.                                                                                                         |
| What it can do | Assign `e.Value` to replace the body. The size limits are applied again to the replacement.                                             |
| Thread         | Request thread                                                                                                                          |

A model can be fed by a system that does not send the shape the Request XPaths expect: an envelope, an encrypted body, a
fixed width record. RequestEvent hands the method the bytes before anything has read them, and whatever it leaves in
`e.Value` is what the engine parses. The invocation has not been created at this point, so
`context.EntityAnalysisModelInstanceEntryPayload` is null; the model, its configuration, the log and the environment are
available.

The example removes an envelope and passes the inner document on. Where the body is not an envelope it returns false,
and the body is parsed as it arrived. The example is `Jube.Sandbox/Examples/Request/RequestEnvelopeExample.cs`:

```csharp
using System.Text;
using System.Threading.Tasks;
using Jube.Engine.Attributes.Events;
using Jube.Engine.EntityAnalysisModelInvoke.Context;
using Jube.Engine.InlineScriptEvents;
using Jube.Engine.Interfaces;
using Newtonsoft.Json.Linq;

namespace Jube.Sandbox.Examples.Request
{
    public class RequestEnvelopeExample : IInlineScript
    {
        [RequestEvent]
        public Task<bool> UnwrapAsync(Context context, InlineScriptEvent<byte[]> e)
        {
            var envelope = JObject.Parse(Encoding.UTF8.GetString(e.Value));

            if (envelope["envelope"]?["body"] is not JObject body)
            {
                return Task.FromResult(false);
            }

            e.Value = Encoding.UTF8.GetBytes(body.ToString(Newtonsoft.Json.Formatting.None));

            return Task.FromResult(true);
        }

        public Task<bool> ExecuteAsync(Context context)
        {
            return Task.FromResult(false);
        }
    }
}
```

### StageEvent

|                |                                                                                                                                                                       |
|----------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Called         | Around each stage of the pipeline, named by the `Stage` parameter, which takes a value of `InvokeStage`.                                                              |
| Phases         | Before and After, except Parse, which has After only                                                                                                                  |
| Matched on     | The stage.                                                                                                                                                            |
| Value          | None. The method takes `InlineScriptEvent`, or only the context.                                                                                                      |
| What it can do | In the Before phase, `e.Cancel = true` skips the stage, for the stages that may be skipped. In either phase the method may change the invocation through the context. |
| Thread         | Request thread                                                                                                                                                        |

StageEvent is the general purpose event. It carries no value of its own, because the method has the whole invocation in
the context and the stage it brackets is known. The stages are Parse, Idempotency, CheckIntegrityAndUpsert, Svirfd,
InlineFunctions, InlineScripts, Gateway, CacheDbStorage, Sanctions, TtlCounters, Graph, AbstractionRulesWithSearchKeys,
JoinReadTasks, AbstractionRulesWithoutSearchKeys, AbstractionCalculations, ExhaustiveAdaptation,
AdvancedAnalyticsAdaptation, HttpAdaptation, Activation, JoinWriteTasks, WriteResponse and BuildArchivePayload, raised
in that order. Sanctions, TtlCounters, Graph and AbstractionRulesWithSearchKeys run at the same time as one another, so
their Before events are raised together before any of them starts, and their After events together once all have
finished.

A stage that is skipped is not run at all, and the method that skipped it is responsible for whatever the stage would
have produced. Idempotency, CheckIntegrityAndUpsert, JoinReadTasks, JoinWriteTasks, WriteResponse and
BuildArchivePayload cannot be skipped: a request to skip one is ignored and a warning is logged. A StageEvent for the
Before phase of Parse is refused when the Inline Script is loaded, since RequestEvent is the event for that moment.

After Parse the Request XPath values are in the payload and nothing has used them yet, which makes it the place to
correct them. The example makes the currency upper case before any rule reads it. The example is
`Jube.Sandbox/Examples/Request/ParsedCurrencyExample.cs`:

```csharp
using System.Threading.Tasks;
using Jube.Data.Repository.Models;
using Jube.Dictionary;
using Jube.Engine.Attributes.Events;
using Jube.Engine.EntityAnalysisModelInvoke.Context;
using Jube.Engine.InlineScriptEvents;
using Jube.Engine.Interfaces;

namespace Jube.Sandbox.Examples.Request
{
    public class ParsedCurrencyExample : IInlineScript
    {
        [StageEvent(Stage = InvokeStage.Parse)]
        public Task<bool> UpperCaseCurrencyAsync(Context context, InlineScriptEvent e)
        {
            var payload = context.EntityAnalysisModelInstanceEntryPayload.Payload;

            if (!payload.TryGetValue("Currency", out var currency))
            {
                return Task.FromResult(false);
            }

            payload["Currency"] = new InternalValue(currency.AsString().ToUpperInvariant());

            return Task.FromResult(true);
        }

        public Task<bool> ExecuteAsync(Context context)
        {
            return Task.FromResult(false);
        }
    }
}
```

Two methods of one class can bracket a stage. A new instance of the class is created for every call, so state is passed
from one method to the other in `context.Bag`, which lives for the invocation. The example measures the Gateway stage
and exposes the result as a payload property. The example is `Jube.Sandbox/Examples/Request/StageTimingExample.cs`:

```csharp
using System.Diagnostics;
using System.Threading.Tasks;
using Jube.Data.Repository.Models;
using Jube.Engine.Attributes.Events;
using Jube.Engine.EntityAnalysisModelInvoke.Context;
using Jube.Engine.InlineScriptEvents;
using Jube.Engine.Interfaces;

namespace Jube.Sandbox.Examples.Request
{
    public class StageTimingExample : IInlineScript
    {
        public double? GatewayMilliseconds { get; set; }

        [StageEvent(Stage = InvokeStage.Gateway, Phase = EventPhase.Before)]
        public Task<bool> StartAsync(Context context, InlineScriptEvent e)
        {
            context.Bag["GatewayStarted"] = Stopwatch.GetTimestamp();

            return Task.FromResult(true);
        }

        [StageEvent(Stage = InvokeStage.Gateway, Phase = EventPhase.After)]
        public Task<bool> StopAsync(Context context, InlineScriptEvent e)
        {
            if (!context.Bag.TryGetValue("GatewayStarted", out var started))
            {
                return Task.FromResult(false);
            }

            GatewayMilliseconds = Stopwatch.GetElapsedTime((long)started).TotalMilliseconds;

            return Task.FromResult(true);
        }

        public Task<bool> ExecuteAsync(Context context)
        {
            return Task.FromResult(false);
        }
    }
}
```

The example skips the Sanctions stage for a request flagged as trusted. The example is
`Jube.Sandbox/Examples/Request/SkipSanctionsForTrustedExample.cs`:

```csharp
using System.Threading.Tasks;
using Jube.Data.Repository.Models;
using Jube.Engine.Attributes.Events;
using Jube.Engine.EntityAnalysisModelInvoke.Context;
using Jube.Engine.InlineScriptEvents;
using Jube.Engine.Interfaces;

namespace Jube.Sandbox.Examples.Request
{
    public class SkipSanctionsForTrustedExample : IInlineScript
    {
        [StageEvent(Stage = InvokeStage.Sanctions, Phase = EventPhase.Before)]
        public Task<bool> SkipWhenTrustedAsync(Context context, InlineScriptEvent e)
        {
            var payload = context.EntityAnalysisModelInstanceEntryPayload.Payload;

            e.Cancel = payload.TryGetValue("Trusted", out var trusted) && trusted.AsBool();

            return Task.FromResult(true);
        }

        public Task<bool> ExecuteAsync(Context context)
        {
            return Task.FromResult(false);
        }
    }
}
```

The Before phase of WriteResponse is the last moment at which a change to the payload reaches the archive, the response
and everything that later reads the transaction. The example stamps the version of the ruleset on every transaction. The
example is `Jube.Sandbox/Examples/Response/ArchiveStampExample.cs`:

```csharp
using System.Threading.Tasks;
using Jube.Data.Repository.Models;
using Jube.Engine.Attributes.Events;
using Jube.Engine.EntityAnalysisModelInvoke.Context;
using Jube.Engine.InlineScriptEvents;
using Jube.Engine.Interfaces;

namespace Jube.Sandbox.Examples.Response
{
    public class ArchiveStampExample : IInlineScript
    {
        public string? RulesetVersion { get; set; }

        [StageEvent(Stage = InvokeStage.WriteResponse, Phase = EventPhase.Before)]
        public Task<bool> StampBeforeTheArchiveIsWrittenAsync(Context context, InlineScriptEvent e)
        {
            RulesetVersion = "2026.11";

            return Task.FromResult(true);
        }

        public Task<bool> ExecuteAsync(Context context)
        {
            return Task.FromResult(false);
        }
    }
}
```

The After phase of BuildArchivePayload is the end of the invocation. The example writes one line to the log with the
outcome. The example is `Jube.Sandbox/Examples/Response/CompletedAuditExample.cs`:

```csharp
using System.Threading.Tasks;
using Jube.Data.Repository.Models;
using Jube.Engine.Attributes.Events;
using Jube.Engine.EntityAnalysisModelInvoke.Context;
using Jube.Engine.InlineScriptEvents;
using Jube.Engine.Interfaces;

namespace Jube.Sandbox.Examples.Response
{
    public class CompletedAuditExample : IInlineScript
    {
        [StageEvent(Stage = InvokeStage.BuildArchivePayload)]
        public Task<bool> LogTheOutcomeAsync(Context context, InlineScriptEvent e)
        {
            var payload = context.EntityAnalysisModelInstanceEntryPayload;

            context.Log.Info(
                $"Invocation {payload.EntityAnalysisModelInstanceEntryGuid} finished with {payload.Activation.Count} activations and a response elevation of {payload.ResponseElevation.Value} in {context.Stopwatch.ElapsedMilliseconds} ms.");

            return Task.FromResult(true);
        }

        public Task<bool> ExecuteAsync(Context context)
        {
            return Task.FromResult(false);
        }
    }
}
```

## Enrichment

These events sit on the stages that add to the payload before the rules are evaluated.

### SvirfdEvent

|                |                                                                                                                    |
|----------------|--------------------------------------------------------------------------------------------------------------------|
| Called         | Around the lookup of each Svirfd entry.                                                                            |
| Phases         | Before and After                                                                                                   |
| Matched on     | The Name of the Svirfd entry.                                                                                      |
| Value          | `IpResponse`, the record found for the address, or null.                                                           |
| What it can do | Before with `e.Cancel = true` skips the lookup and stores `e.Value`, which may be null. After replaces the record. |
| Thread         | Request thread                                                                                                     |

The example does not look up an address in a private range, where there is nothing to find. The example is
`Jube.Sandbox/Examples/Enrichment/SvirfdPrivateRangeExample.cs`:

```csharp
using System;
using System.Threading.Tasks;
using Jube.Engine.Attributes.Events;
using Jube.Engine.EntityAnalysisModelInvoke.Context;
using Jube.Engine.InlineScriptEvents;
using Jube.Engine.Interfaces;
using Svirfd;

namespace Jube.Sandbox.Examples.Enrichment
{
    public class SvirfdPrivateRangeExample : IInlineScript
    {
        [SvirfdEvent(Phase = EventPhase.Before)]
        public Task<bool> SkipPrivateAddressesAsync(Context context, InlineScriptEvent<IpResponse> e)
        {
            var payload = context.EntityAnalysisModelInstanceEntryPayload.Payload;
            var address = payload.TryGetValue("IP", out var value) ? value.AsString() : string.Empty;

            e.Cancel = address.StartsWith("10.", StringComparison.Ordinal) ||
                       address.StartsWith("192.168.", StringComparison.Ordinal);

            return Task.FromResult(true);
        }

        public Task<bool> ExecuteAsync(Context context)
        {
            return Task.FromResult(false);
        }
    }
}
```

### InlineFunctionEvent

|                |                                                                                                                                                                        |
|----------------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Called         | Around each Inline Function.                                                                                                                                           |
| Phases         | Before and After                                                                                                                                                       |
| Matched on     | The Name of the Inline Function.                                                                                                                                       |
| Value          | `object`, the value the function returned.                                                                                                                             |
| What it can do | Before with `e.Cancel = true` skips the function and takes `e.Value` as its result. After replaces the result, before it is typed, encrypted and added to the payload. |
| Thread         | Request thread                                                                                                                                                         |

The example gives a function that returned nothing a value of zero, so that the rules that read it always find a number.
The example is `Jube.Sandbox/Examples/Enrichment/InlineFunctionFallbackExample.cs`:

```csharp
using System.Threading.Tasks;
using Jube.Engine.Attributes.Events;
using Jube.Engine.EntityAnalysisModelInvoke.Context;
using Jube.Engine.InlineScriptEvents;
using Jube.Engine.Interfaces;

namespace Jube.Sandbox.Examples.Enrichment
{
    public class InlineFunctionFallbackExample : IInlineScript
    {
        [InlineFunctionEvent(Name = "AmountUsd")]
        public Task<bool> ZeroWhenMissingAsync(Context context, InlineScriptEvent<object> e)
        {
            if (e.Value != null)
            {
                return Task.FromResult(false);
            }

            e.Value = 0d;

            return Task.FromResult(true);
        }

        public Task<bool> ExecuteAsync(Context context)
        {
            return Task.FromResult(false);
        }
    }
}
```

### GatewayRuleEvent

|                |                                                                                                                                                            |
|----------------|------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Called         | Around each Gateway Rule, in priority order, until one matches.                                                                                            |
| Phases         | Before and After                                                                                                                                           |
| Matched on     | The Name of the Gateway Rule.                                                                                                                              |
| Value          | `bool`, whether the rule matched.                                                                                                                          |
| What it can do | Before with `e.Cancel = true` does not evaluate the rule and takes `e.Value` as the outcome. After replaces the outcome, so a match can be vetoed or made. |
| Thread         | Request thread                                                                                                                                             |

A Gateway Rule that is skipped by sampling raises no event. An outcome of matched, however it was reached, sets the
response elevation limit of the rule and ends the stage, as it always has.

The example keeps internal transfers out of the model whichever Gateway Rule would have matched them. The example is
`Jube.Sandbox/Examples/Enrichment/GatewayRuleChannelExample.cs`:

```csharp
using System.Threading.Tasks;
using Jube.Engine.Attributes.Events;
using Jube.Engine.EntityAnalysisModelInvoke.Context;
using Jube.Engine.InlineScriptEvents;
using Jube.Engine.Interfaces;

namespace Jube.Sandbox.Examples.Enrichment
{
    public class GatewayRuleChannelExample : IInlineScript
    {
        [GatewayRuleEvent]
        public Task<bool> NeverScoreInternalTransfersAsync(Context context, InlineScriptEvent<bool> e)
        {
            var payload = context.EntityAnalysisModelInstanceEntryPayload.Payload;

            if (!payload.TryGetValue("Channel", out var channel) || channel.AsString() != "Internal")
            {
                return Task.FromResult(false);
            }

            e.Value = false;

            return Task.FromResult(true);
        }

        public Task<bool> ExecuteAsync(Context context)
        {
            return Task.FromResult(false);
        }
    }
}
```

### SanctionEvent

|                |                                                                                                                                                                                 |
|----------------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Called         | Around each Sanctions check.                                                                                                                                                    |
| Phases         | Before and After                                                                                                                                                                |
| Matched on     | The Name of the Sanctions check.                                                                                                                                                |
| Value          | `double?`, the distance of the match, or null where there is none.                                                                                                              |
| What it can do | Before with `e.Cancel = true` skips the check and stores `e.Value` where it has one. After replaces the distance; null, or `e.Cancel = true`, removes the match and its detail. |
| Thread         | Parallel read task                                                                                                                                                              |

A distance supplied or replaced by a method is used for the invocation and is not written to the Sanctions cache, which
continues to hold what the check itself found.

The example clears the match of a name that has been investigated and found to be a false positive. The example is
`Jube.Sandbox/Examples/Enrichment/SanctionAllowListExample.cs`:

```csharp
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Jube.Engine.Attributes.Events;
using Jube.Engine.EntityAnalysisModelInvoke.Context;
using Jube.Engine.InlineScriptEvents;
using Jube.Engine.Interfaces;

namespace Jube.Sandbox.Examples.Enrichment
{
    public class SanctionAllowListExample : IInlineScript
    {
        private static readonly HashSet<string> cleared = new(StringComparer.OrdinalIgnoreCase)
        {
            "Robert Mugabe Trading Limited"
        };

        [SanctionEvent]
        public Task<bool> ClearKnownFalsePositivesAsync(Context context, InlineScriptEvent<double?> e)
        {
            var payload = context.EntityAnalysisModelInstanceEntryPayload.Payload;

            if (!payload.TryGetValue("BusinessName", out var name) || !cleared.Contains(name.AsString()))
            {
                return Task.FromResult(false);
            }

            e.Value = null;

            return Task.FromResult(true);
        }

        public Task<bool> ExecuteAsync(Context context)
        {
            return Task.FromResult(false);
        }
    }
}
```

### TtlCounterEvent

|                |                                                                                                        |
|----------------|--------------------------------------------------------------------------------------------------------|
| Called         | Around the reading of each TTL Counter.                                                                |
| Phases         | Before and After                                                                                       |
| Matched on     | The Guid and the Name of the TTL Counter.                                                              |
| Value          | `double`, the value of the counter.                                                                    |
| What it can do | Before with `e.Cancel = true` does not read the counter and takes `e.Value`. After replaces the value. |
| Thread         | Parallel read task                                                                                     |

The example puts a ceiling on one counter, so that a rule comparing it to a threshold is not distorted by an account
that has run away. The example is `Jube.Sandbox/Examples/Enrichment/TtlCounterCeilingExample.cs`:

```csharp
using System;
using System.Threading.Tasks;
using Jube.Engine.Attributes.Events;
using Jube.Engine.EntityAnalysisModelInvoke.Context;
using Jube.Engine.InlineScriptEvents;
using Jube.Engine.Interfaces;

namespace Jube.Sandbox.Examples.Enrichment
{
    public class TtlCounterCeilingExample : IInlineScript
    {
        [TtlCounterEvent(Name = "DeclinesByAccount")]
        public Task<bool> CeilingAsync(Context context, InlineScriptEvent<double> e)
        {
            e.Value = Math.Min(e.Value, 1000);

            return Task.FromResult(true);
        }

        public Task<bool> ExecuteAsync(Context context)
        {
            return Task.FromResult(false);
        }
    }
}
```

## Abstraction and scores

These events sit on the values the Activation Rules are written against.

### AbstractionRuleEvent

|                |                                                                                                                                                               |
|----------------|---------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Called         | Around each Abstraction Rule, whether or not it has a search key.                                                                                             |
| Phases         | Before and After                                                                                                                                              |
| Matched on     | The Name of the Abstraction Rule.                                                                                                                             |
| Value          | `double`, the aggregated value, or 1 or 0 for a rule without a search key.                                                                                    |
| What it can do | Before with `e.Cancel = true` does not aggregate and takes `e.Value`. After replaces the value, which is also the value archived for a rule that is reported. |
| Thread         | Parallel read task for a rule with a search key, request thread for a rule without                                                                            |

For a rule with a search key the event is raised at the point of aggregation, after the matching against cached
transactions. The individual cached transactions are not offered to an event.

The example caps one aggregate. The example is `Jube.Sandbox/Examples/Scores/AbstractionRuleCapExample.cs`:

```csharp
using System;
using System.Threading.Tasks;
using Jube.Engine.Attributes.Events;
using Jube.Engine.EntityAnalysisModelInvoke.Context;
using Jube.Engine.InlineScriptEvents;
using Jube.Engine.Interfaces;

namespace Jube.Sandbox.Examples.Scores
{
    public class AbstractionRuleCapExample : IInlineScript
    {
        [AbstractionRuleEvent(Name = "VolumeIn24h")]
        public Task<bool> CapAsync(Context context, InlineScriptEvent<double> e)
        {
            e.Value = Math.Min(e.Value, 50);

            return Task.FromResult(true);
        }

        public Task<bool> ExecuteAsync(Context context)
        {
            return Task.FromResult(false);
        }
    }
}
```

### AbstractionCalculationEvent

|                |                                                                                                                                                |
|----------------|------------------------------------------------------------------------------------------------------------------------------------------------|
| Called         | Around each Abstraction Calculation.                                                                                                           |
| Phases         | Before and After                                                                                                                               |
| Matched on     | The Name of the Abstraction Calculation.                                                                                                       |
| Value          | `double`, the result.                                                                                                                          |
| What it can do | Before with `e.Cancel = true` does not run the calculation and takes `e.Value`. After replaces the result, which later calculations then read. |
| Thread         | Request thread                                                                                                                                 |

The example replaces a result that is not a finite number, as a ratio with nothing beneath it is, with zero. The example
is `Jube.Sandbox/Examples/Scores/AbstractionCalculationGuardExample.cs`:

```csharp
using System.Threading.Tasks;
using Jube.Engine.Attributes.Events;
using Jube.Engine.EntityAnalysisModelInvoke.Context;
using Jube.Engine.InlineScriptEvents;
using Jube.Engine.Interfaces;

namespace Jube.Sandbox.Examples.Scores
{
    public class AbstractionCalculationGuardExample : IInlineScript
    {
        [AbstractionCalculationEvent]
        public Task<bool> ZeroWhenNotFiniteAsync(Context context, InlineScriptEvent<double> e)
        {
            if (double.IsFinite(e.Value))
            {
                return Task.FromResult(false);
            }

            e.Value = 0;

            return Task.FromResult(true);
        }

        public Task<bool> ExecuteAsync(Context context)
        {
            return Task.FromResult(false);
        }
    }
}
```

### ExhaustiveAdaptationEvent

|                |                                                                                                                                                                                   |
|----------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Called         | Around the recall of each Exhaustive model.                                                                                                                                       |
| Phases         | Before and After                                                                                                                                                                  |
| Matched on     | The Guid and the Name of the model.                                                                                                                                               |
| Value          | `double`, the score.                                                                                                                                                              |
| What it can do | Before with `e.Cancel = true` does not recall the model and takes `e.Value` as the score, with no explanation detail. After replaces the score before it is stored and explained. |
| Thread         | Request thread                                                                                                                                                                    |

A model that is incomplete, or that the stage has run out of time for, raises no event.

The example holds the score between zero and one. The example is
`Jube.Sandbox/Examples/Scores/ExhaustiveAdaptationClampExample.cs`:

```csharp
using System;
using System.Threading.Tasks;
using Jube.Engine.Attributes.Events;
using Jube.Engine.EntityAnalysisModelInvoke.Context;
using Jube.Engine.InlineScriptEvents;
using Jube.Engine.Interfaces;

namespace Jube.Sandbox.Examples.Scores
{
    public class ExhaustiveAdaptationClampExample : IInlineScript
    {
        [ExhaustiveAdaptationEvent]
        public Task<bool> ClampAsync(Context context, InlineScriptEvent<double> e)
        {
            e.Value = Math.Clamp(e.Value, 0, 1);

            return Task.FromResult(true);
        }

        public Task<bool> ExecuteAsync(Context context)
        {
            return Task.FromResult(false);
        }
    }
}
```

### AdvancedAnalyticsAdaptationEvent

|                |                                                     |
|----------------|-----------------------------------------------------|
| Called         | Around the recall of each Advanced Analytics model. |
| Phases         | Before and After                                    |
| Matched on     | The Guid and the Name of the model.                 |
| Value          | `double`, the score.                                |
| What it can do | As ExhaustiveAdaptationEvent.                       |
| Thread         | Request thread                                      |

The example uses a score the caller has already computed and sent, in place of recalling the model. The example is
`Jube.Sandbox/Examples/Scores/AdvancedAnalyticsPrecomputedExample.cs`:

```csharp
using System.Threading.Tasks;
using Jube.Engine.Attributes.Events;
using Jube.Engine.EntityAnalysisModelInvoke.Context;
using Jube.Engine.InlineScriptEvents;
using Jube.Engine.Interfaces;

namespace Jube.Sandbox.Examples.Scores
{
    public class AdvancedAnalyticsPrecomputedExample : IInlineScript
    {
        [AdvancedAnalyticsAdaptationEvent(Phase = EventPhase.Before)]
        public Task<bool> UseTheScoreTheCallerSentAsync(Context context, InlineScriptEvent<double> e)
        {
            var payload = context.EntityAnalysisModelInstanceEntryPayload.Payload;

            if (!payload.TryGetValue("PrecomputedScore", out var score))
            {
                return Task.FromResult(false);
            }

            e.Value = score.AsDouble();
            e.Cancel = true;

            return Task.FromResult(true);
        }

        public Task<bool> ExecuteAsync(Context context)
        {
            return Task.FromResult(false);
        }
    }
}
```

### HttpAdaptationEvent

|                |                                                                                                                                                  |
|----------------|--------------------------------------------------------------------------------------------------------------------------------------------------|
| Called         | Around the call of each HTTP Adaptation.                                                                                                         |
| Phases         | Before and After                                                                                                                                 |
| Matched on     | The Name of the HTTP Adaptation.                                                                                                                 |
| Value          | `Adaptation`, the response of the endpoint.                                                                                                      |
| What it can do | Before with `e.Cancel = true` does not call the endpoint and takes `e.Value`; where that is null nothing is stored. After replaces the response. |
| Thread         | Request thread                                                                                                                                   |

`Adaptation` cannot be changed once made, so a method assigns a new one.

The example answers for a low value transaction itself and saves the call to the remote model. The example is
`Jube.Sandbox/Examples/Scores/HttpAdaptationLocalScoreExample.cs`:

```csharp
using System.Threading.Tasks;
using Jube.Engine.Attributes.Events;
using Jube.Engine.EntityAnalysisModelInvoke.Context;
using Jube.Engine.InlineScriptEvents;
using Jube.Engine.Interfaces;
using Jube.HttpAdaptationProtocol;

namespace Jube.Sandbox.Examples.Scores
{
    public class HttpAdaptationLocalScoreExample : IInlineScript
    {
        [HttpAdaptationEvent(Name = "DeviceRisk", Phase = EventPhase.Before)]
        public Task<bool> ScoreLowValueLocallyAsync(Context context, InlineScriptEvent<Adaptation> e)
        {
            var payload = context.EntityAnalysisModelInstanceEntryPayload.Payload;

            if (!payload.TryGetValue("CurrencyAmount", out var amount) || amount.AsDouble() >= 10)
            {
                return Task.FromResult(false);
            }

            e.Value = new Adaptation { Value = 0.01 };
            e.Cancel = true;

            return Task.FromResult(true);
        }

        public Task<bool> ExecuteAsync(Context context)
        {
            return Task.FromResult(false);
        }
    }
}
```

## Activation

These events sit on the Activation Rules and on what a match sets in motion.

### ActivationRuleEvent

|                |                                                                                                                                             |
|----------------|---------------------------------------------------------------------------------------------------------------------------------------------|
| Called         | Around each Activation Rule, after sampling.                                                                                                |
| Phases         | Before and After                                                                                                                            |
| Matched on     | The Guid and the Name of the Activation Rule.                                                                                               |
| Value          | `bool`, whether the rule matched.                                                                                                           |
| What it can do | Before with `e.Cancel = true` does not evaluate the rule and takes `e.Value`. After replaces the outcome, so a match can be vetoed or made. |
| Thread         | Request thread                                                                                                                              |

The After phase is raised after ActivationRuleOverrideEvent, which is unchanged and can only make a match, so a method
on ActivationRuleEvent has the final say.

The example vetoes one rule for the accounts of staff. The example is
`Jube.Sandbox/Examples/Activation/ActivationRuleStaffVetoExample.cs`:

```csharp
using System.Threading.Tasks;
using Jube.Engine.Attributes.Events;
using Jube.Engine.EntityAnalysisModelInvoke.Context;
using Jube.Engine.InlineScriptEvents;
using Jube.Engine.Interfaces;

namespace Jube.Sandbox.Examples.Activation
{
    public class ActivationRuleStaffVetoExample : IInlineScript
    {
        [ActivationRuleEvent(Name = "VelocityDecline")]
        public Task<bool> NeverDeclineStaffAsync(Context context, InlineScriptEvent<bool> e)
        {
            var payload = context.EntityAnalysisModelInstanceEntryPayload.Payload;

            if (!e.Value || !payload.TryGetValue("AccountType", out var type) || type.AsString() != "Staff")
            {
                return Task.FromResult(false);
            }

            e.Value = false;

            return Task.FromResult(true);
        }

        public Task<bool> ExecuteAsync(Context context)
        {
            return Task.FromResult(false);
        }
    }
}
```

`e.Reprocessing` is true while the transaction is being reprocessed. Reprocessing does not stop a script from doing what
it is written to do: a script that calls an outside system calls it again for every transaction replayed, unless it
tests `e.Reprocessing`, and guarding that is for the author of the script. The example does not evaluate any Activation
Rule on reprocessing. The example is `Jube.Sandbox/Examples/Activation/ActivationRuleSkipExample.cs`:

```csharp
using System.Threading.Tasks;
using Jube.Engine.Attributes.Events;
using Jube.Engine.EntityAnalysisModelInvoke.Context;
using Jube.Engine.InlineScriptEvents;
using Jube.Engine.Interfaces;

namespace Jube.Sandbox.Examples.Activation
{
    public class ActivationRuleSkipExample : IInlineScript
    {
        [ActivationRuleEvent(Phase = EventPhase.Before)]
        public Task<bool> DoNotEvaluateOnReprocessingAsync(Context context, InlineScriptEvent<bool> e)
        {
            if (!e.Reprocessing)
            {
                return Task.FromResult(false);
            }

            e.Value = false;
            e.Cancel = true;

            return Task.FromResult(true);
        }

        public Task<bool> ExecuteAsync(Context context)
        {
            return Task.FromResult(false);
        }
    }
}
```

### ResponseElevationEvent

|                |                                                                                                                                                                                                      |
|----------------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Called         | Around the response elevation of each matched Activation Rule that applies one: the rule has response elevation enabled, is not suppressed, and its elevation is not below the one already standing. |
| Phases         | Before and After                                                                                                                                                                                     |
| Matched on     | The Guid and the Name of the Activation Rule.                                                                                                                                                        |
| Value          | `ResponseElevation`, the elevation of the invocation as it stands.                                                                                                                                   |
| What it can do | Before with `e.Cancel = true` leaves the elevation as it was for this rule. After may change the value, content, redirect and colours, in place or by assigning another.                             |
| Thread         | Request thread                                                                                                                                                                                       |

The example writes the content shown for a decline. The example is
`Jube.Sandbox/Examples/Activation/ResponseElevationContentExample.cs`:

```csharp
using System.Threading.Tasks;
using Jube.Engine.Attributes.Events;
using Jube.Engine.EntityAnalysisModelInvoke.Context;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Jube.Engine.InlineScriptEvents;
using Jube.Engine.Interfaces;

namespace Jube.Sandbox.Examples.Activation
{
    public class ResponseElevationContentExample : IInlineScript
    {
        [ResponseElevationEvent]
        public Task<bool> ExplainTheDeclineAsync(Context context, InlineScriptEvent<ResponseElevation> e)
        {
            if (e.Value.Value < 5)
            {
                return Task.FromResult(false);
            }

            e.Value.Content = $"Declined by {e.Name}. Call the number on the back of the card.";
            e.Value.Redirect = "https://example.com/declined";

            return Task.FromResult(true);
        }

        public Task<bool> ExecuteAsync(Context context)
        {
            return Task.FromResult(false);
        }
    }
}
```

### ResponseElevationRangeEvent

|                |                                                                                                                                                                       |
|----------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Called         | Once the Response Elevation Range for the final elevation has been found.                                                                                             |
| Phases         | After only                                                                                                                                                            |
| Matched on     | The Guid and the Name of the range.                                                                                                                                   |
| Value          | `EntityAnalysisModelResponseElevationRange`, the range.                                                                                                               |
| What it can do | `e.Cancel = true` names the elevation after the range and takes none of its actions: no hold, no notification and no web hook. Assigning another range uses that one. |
| Thread         | Request thread                                                                                                                                                        |

The range is the configuration of the model, shared by every invocation, and must not be changed in place.

The example takes no action for a test account. The example is
`Jube.Sandbox/Examples/Activation/ResponseElevationRangeTestAccountExample.cs`:

```csharp
using System.Threading.Tasks;
using Jube.Engine.Attributes.Events;
using Jube.Engine.EntityAnalysisModelInvoke.Context;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models;
using Jube.Engine.InlineScriptEvents;
using Jube.Engine.Interfaces;

namespace Jube.Sandbox.Examples.Activation
{
    public class ResponseElevationRangeTestAccountExample : IInlineScript
    {
        [ResponseElevationRangeEvent]
        public Task<bool> NoActionsForTestAccountsAsync(Context context,
            InlineScriptEvent<EntityAnalysisModelResponseElevationRange> e)
        {
            var payload = context.EntityAnalysisModelInstanceEntryPayload.Payload;

            e.Cancel = payload.TryGetValue("AccountType", out var type) && type.AsString() == "Test";

            return Task.FromResult(true);
        }

        public Task<bool> ExecuteAsync(Context context)
        {
            return Task.FromResult(false);
        }
    }
}
```

### HoldEvent

|                |                                                                                                                            |
|----------------|----------------------------------------------------------------------------------------------------------------------------|
| Called         | When a range that holds or declines has produced a hold, before its notification and web hook are queued.                  |
| Phases         | After only                                                                                                                 |
| Matched on     | The Guid and the Name of the range.                                                                                        |
| Value          | `ResponseHold`, the hold.                                                                                                  |
| What it can do | `e.Cancel = true` stamps no hold; the notification and web hook of the range are still queued, without a hold to refer to. |
| Thread         | Request thread                                                                                                             |

The example does not hold a small amount. The example is `Jube.Sandbox/Examples/Activation/HoldSmallAmountExample.cs`:

```csharp
using System.Threading.Tasks;
using Jube.Dto.Hold;
using Jube.Engine.Attributes.Events;
using Jube.Engine.EntityAnalysisModelInvoke.Context;
using Jube.Engine.InlineScriptEvents;
using Jube.Engine.Interfaces;

namespace Jube.Sandbox.Examples.Activation
{
    public class HoldSmallAmountExample : IInlineScript
    {
        [HoldEvent]
        public Task<bool> DoNotHoldSmallAmountsAsync(Context context, InlineScriptEvent<ResponseHold> e)
        {
            var payload = context.EntityAnalysisModelInstanceEntryPayload.Payload;

            e.Cancel = payload.TryGetValue("CurrencyAmount", out var amount) && amount.AsDouble() < 5;

            return Task.FromResult(true);
        }

        public Task<bool> ExecuteAsync(Context context)
        {
            return Task.FromResult(false);
        }
    }
}
```

## Side effects

These events sit on what leaves the invocation: messages, dispatches, cases and counters. Each is raised before the side
effect is queued, and `e.Cancel = true` prevents it.

### NotificationEvent

|                |                                                                                                                  |
|----------------|------------------------------------------------------------------------------------------------------------------|
| Called         | Before the notification of a range is queued.                                                                    |
| Phases         | Before only                                                                                                      |
| Matched on     | The Guid and the Name of the range.                                                                              |
| Value          | `Notification`, with the tokens already replaced.                                                                |
| What it can do | `e.Cancel = true` queues nothing. Assigning a new `Notification` changes the subject, body, destination or type. |
| Thread         | Request thread                                                                                                   |

The example sends the notification to the relationship manager named in the request. The example is
`Jube.Sandbox/Examples/SideEffects/NotificationRerouteExample.cs`:

```csharp
using System.Threading.Tasks;
using Jube.Engine.Attributes.Events;
using Jube.Engine.EntityAnalysisModelInvoke.Context;
using Jube.Engine.EntityAnalysisModelInvoke.Models;
using Jube.Engine.InlineScriptEvents;
using Jube.Engine.Interfaces;

namespace Jube.Sandbox.Examples.SideEffects
{
    public class NotificationRerouteExample : IInlineScript
    {
        [NotificationEvent]
        public Task<bool> SendToTheRelationshipManagerAsync(Context context, InlineScriptEvent<Notification> e)
        {
            var payload = context.EntityAnalysisModelInstanceEntryPayload.Payload;

            if (!payload.TryGetValue("RelationshipManagerEmail", out var manager))
            {
                return Task.FromResult(false);
            }

            e.Value = new Notification
            {
                NotificationSubject = e.Value.NotificationSubject,
                NotificationBody = e.Value.NotificationBody,
                NotificationDestination = manager.AsString(),
                NotificationTypeId = e.Value.NotificationTypeId,
                EntityAnalysisModelInstanceEntryGuid = e.Value.EntityAnalysisModelInstanceEntryGuid
            };

            return Task.FromResult(true);
        }

        public Task<bool> ExecuteAsync(Context context)
        {
            return Task.FromResult(false);
        }
    }
}
```

### WebhookEvent

|                |                                                                                                 |
|----------------|-------------------------------------------------------------------------------------------------|
| Called         | Before the web hook of a range is queued, once its address has passed the outbound host policy. |
| Phases         | Before only                                                                                     |
| Matched on     | The Guid and the Name of the range.                                                             |
| Value          | `Webhook`.                                                                                      |
| What it can do | `e.Cancel = true` queues nothing. Assigning a new `Webhook` changes the address or body.        |
| Thread         | Request thread                                                                                  |

An address changed by a method is checked against the outbound host policy again, and a web hook to an address the
policy refuses is not queued.

The example adds the region of the transaction to the address. The example is
`Jube.Sandbox/Examples/SideEffects/WebhookRegionExample.cs`:

```csharp
using System;
using System.Threading.Tasks;
using Jube.Engine.Attributes.Events;
using Jube.Engine.EntityAnalysisModelInvoke.Context;
using Jube.Engine.EntityAnalysisModelInvoke.Models;
using Jube.Engine.InlineScriptEvents;
using Jube.Engine.Interfaces;

namespace Jube.Sandbox.Examples.SideEffects
{
    public class WebhookRegionExample : IInlineScript
    {
        [WebhookEvent]
        public Task<bool> AddTheRegionAsync(Context context, InlineScriptEvent<Webhook> e)
        {
            var payload = context.EntityAnalysisModelInstanceEntryPayload.Payload;

            if (!payload.TryGetValue("Region", out var region))
            {
                return Task.FromResult(false);
            }

            var separator = e.Value.Url.Contains('?') ? "&" : "?";

            e.Value = new Webhook
            {
                Url = $"{e.Value.Url}{separator}region={Uri.EscapeDataString(region.AsString())}",
                HttpEndpointTypeId = e.Value.HttpEndpointTypeId,
                Body = e.Value.Body,
                HeaderName = e.Value.HeaderName,
                SecretEnvironmentVariable = e.Value.SecretEnvironmentVariable,
                EntityAnalysisModelInstanceEntryGuid = e.Value.EntityAnalysisModelInstanceEntryGuid
            };

            return Task.FromResult(true);
        }

        public Task<bool> ExecuteAsync(Context context)
        {
            return Task.FromResult(false);
        }
    }
}
```

### ActivationWatcherEvent

|                |                                                                                                                     |
|----------------|---------------------------------------------------------------------------------------------------------------------|
| Called         | Before an activation is dispatched to the Activation Watcher, after the threshold and sampling have let it through. |
| Phases         | Before only                                                                                                         |
| Matched on     | The Guid and the Name of the Activation Rule.                                                                       |
| Value          | `ActivationWatcher`, the dispatch.                                                                                  |
| What it can do | `e.Cancel = true` dispatches nothing. The position and content may be changed in place.                             |
| Thread         | Request thread                                                                                                      |

The example rounds the position, so that the map does not place a customer more precisely than is needed. The example is
`Jube.Sandbox/Examples/SideEffects/ActivationWatcherCoarseLocationExample.cs`:

```csharp
using System;
using System.Threading.Tasks;
using Jube.Data.Poco;
using Jube.Engine.Attributes.Events;
using Jube.Engine.EntityAnalysisModelInvoke.Context;
using Jube.Engine.InlineScriptEvents;
using Jube.Engine.Interfaces;

namespace Jube.Sandbox.Examples.SideEffects
{
    public class ActivationWatcherCoarseLocationExample : IInlineScript
    {
        [ActivationWatcherEvent]
        public Task<bool> RoundThePositionAsync(Context context, InlineScriptEvent<ActivationWatcher> e)
        {
            if (!e.Value.Latitude.HasValue || !e.Value.Longitude.HasValue)
            {
                return Task.FromResult(false);
            }

            e.Value.Latitude = Math.Round(e.Value.Latitude.Value, 1);
            e.Value.Longitude = Math.Round(e.Value.Longitude.Value, 1);

            return Task.FromResult(true);
        }

        public Task<bool> ExecuteAsync(Context context)
        {
            return Task.FromResult(false);
        }
    }
}
```

### CreateCaseEvent

|                |                                                                                                                                                                          |
|----------------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Called         | When an Activation Rule has built the case of the invocation.                                                                                                            |
| Phases         | After only                                                                                                                                                               |
| Matched on     | The Guid and the Name of the Activation Rule.                                                                                                                            |
| Value          | `CreateCase`.                                                                                                                                                            |
| What it can do | `e.Cancel = true` creates no case from this rule, and a later rule may then create one. The Case Key, the Case Key Value and the suspend bypass may be changed in place. |
| Thread         | Request thread                                                                                                                                                           |

The example creates no case for the accounts of staff and keys every other case on the customer group, so that the
accounts of one customer are worked together. The example is
`Jube.Sandbox/Examples/SideEffects/CreateCaseRekeyExample.cs`:

```csharp
using System.Threading.Tasks;
using Jube.Engine.Attributes.Events;
using Jube.Engine.EntityAnalysisModelInvoke.Context;
using Jube.Engine.EntityAnalysisModelInvoke.Models.CaseManagement;
using Jube.Engine.InlineScriptEvents;
using Jube.Engine.Interfaces;

namespace Jube.Sandbox.Examples.SideEffects
{
    public class CreateCaseRekeyExample : IInlineScript
    {
        [CreateCaseEvent]
        public Task<bool> OneCasePerCustomerGroupAsync(Context context, InlineScriptEvent<CreateCase> e)
        {
            var payload = context.EntityAnalysisModelInstanceEntryPayload.Payload;

            if (payload.TryGetValue("AccountType", out var type) && type.AsString() == "Staff")
            {
                e.Cancel = true;

                return Task.FromResult(true);
            }

            if (!payload.TryGetValue("CustomerGroupId", out var group))
            {
                return Task.FromResult(false);
            }

            e.Value.CaseKey = "CustomerGroupId";
            e.Value.CaseKeyValue = group.AsString();

            return Task.FromResult(true);
        }

        public Task<bool> ExecuteAsync(Context context)
        {
            return Task.FromResult(false);
        }
    }
}
```

### TtlCounterIncrementEvent

|                |                                                                                                                                                                        |
|----------------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Called         | Before an Activation Rule increments a TTL Counter.                                                                                                                    |
| Phases         | Before only                                                                                                                                                            |
| Matched on     | The Guid and the Name of the Activation Rule.                                                                                                                          |
| Value          | `double`, the amount.                                                                                                                                                  |
| What it can do | `e.Cancel = true` does not increment. Assigning `e.Value` changes the amount, which is still refused when the counter sums and the amount is negative or not a number. |
| Thread         | Request thread                                                                                                                                                         |

The example counts a card not present transaction twice. The example is
`Jube.Sandbox/Examples/SideEffects/TtlCounterIncrementWeightExample.cs`:

```csharp
using System.Threading.Tasks;
using Jube.Engine.Attributes.Events;
using Jube.Engine.EntityAnalysisModelInvoke.Context;
using Jube.Engine.InlineScriptEvents;
using Jube.Engine.Interfaces;

namespace Jube.Sandbox.Examples.SideEffects
{
    public class TtlCounterIncrementWeightExample : IInlineScript
    {
        [TtlCounterIncrementEvent]
        public Task<bool> CountCardNotPresentTwiceAsync(Context context, InlineScriptEvent<double> e)
        {
            var payload = context.EntityAnalysisModelInstanceEntryPayload.Payload;

            if (!payload.TryGetValue("Channel", out var channel) || channel.AsString() != "CardNotPresent")
            {
                return Task.FromResult(false);
            }

            e.Value *= 2;

            return Task.FromResult(true);
        }

        public Task<bool> ExecuteAsync(Context context)
        {
            return Task.FromResult(false);
        }
    }
}
```

### ProcessEvent

|                |                                                     |
|----------------|-----------------------------------------------------|
| Called         | Before the process of an Activation Rule is queued. |
| Phases         | Before only                                         |
| Matched on     | The Guid and the Name of the Activation Rule.       |
| Value          | `ActivationProcess`.                                |
| What it can do | `e.Cancel = true` starts no process.                |
| Thread         | Request thread                                      |

The example starts a process only at a high elevation. The example is
`Jube.Sandbox/Examples/SideEffects/ProcessThresholdExample.cs`:

```csharp
using System.Threading.Tasks;
using Jube.Engine.Attributes.Events;
using Jube.Engine.EntityAnalysisModelInvoke.Context;
using Jube.Engine.EntityAnalysisModelInvoke.Models;
using Jube.Engine.InlineScriptEvents;
using Jube.Engine.Interfaces;

namespace Jube.Sandbox.Examples.SideEffects
{
    public class ProcessThresholdExample : IInlineScript
    {
        [ProcessEvent]
        public Task<bool> OnlyStartForHighElevationAsync(Context context, InlineScriptEvent<ActivationProcess> e)
        {
            e.Cancel = e.Value.ResponseElevation < 5;

            return Task.FromResult(true);
        }

        public Task<bool> ExecuteAsync(Context context)
        {
            return Task.FromResult(false);
        }
    }
}
```

## Errors

### ErrorEvent

|                |                                                |
|----------------|------------------------------------------------|
| Called         | When an exception has stopped the invocation.  |
| Phases         | After only                                     |
| Matched on     | Nothing.                                       |
| Value          | `Exception`. `e.Name` is the name of its type. |
| What it can do | Nothing; the event observes.                   |
| Thread         | Request thread                                 |

The engine has logged the exception before the event is raised, and the response is whatever it would have been without
the event.

The example writes its own line to the log, which a monitoring system can be pointed at. The example is
`Jube.Sandbox/Examples/Response/ErrorAlertExample.cs`:

```csharp
using System;
using System.Threading.Tasks;
using Jube.Engine.Attributes.Events;
using Jube.Engine.EntityAnalysisModelInvoke.Context;
using Jube.Engine.InlineScriptEvents;
using Jube.Engine.Interfaces;

namespace Jube.Sandbox.Examples.Response
{
    public class ErrorAlertExample : IInlineScript
    {
        [ErrorEvent]
        public Task<bool> RaiseTheAlarmAsync(Context context, InlineScriptEvent<Exception> e)
        {
            context.Bag["LastError"] = e.Value.Message;

            context.Log.Error(
                $"Invocation {context.EntityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid} failed with {e.Name}: {e.Value.Message}");

            return Task.FromResult(true);
        }

        public Task<bool> ExecuteAsync(Context context)
        {
            return Task.FromResult(false);
        }
    }
}
```

## Using an Inline Script value as a Case Key

A property of an Inline Script, and the value of an Inline Function, can be the Case Key of an Activation Rule, as a
Request XPath can. A String property of an active Inline Script registration is offered in the Case Key list of the
Activation Rule, and in the lists of the Sanctions and Dictionary forms that offer the same names. For the Case page to
follow the key through the Journal the property must also be decorated with ReportTable, which is what writes it to the
ArchiveKey table. The example is `Jube.Sandbox/Examples/Enrichment/CustomerGroupCaseKeyExample.cs`:

```csharp
using System.Threading.Tasks;
using Jube.Engine.Attributes.Events;
using Jube.Engine.Attributes.Properties;
using Jube.Engine.EntityAnalysisModelInvoke.Context;
using Jube.Engine.Interfaces;

namespace Jube.Sandbox.Examples.Enrichment
{
    public class CustomerGroupCaseKeyExample : IInlineScript
    {
        [ReportTable]
        public string? CustomerGroupId { get; set; }

        [PayloadEvent]
        public Task<bool> ExecuteAsync(Context context)
        {
            var payload = context.EntityAnalysisModelInstanceEntryPayload.Payload;

            if (!payload.TryGetValue("AccountId", out var account))
            {
                return Task.FromResult(false);
            }

            CustomerGroupId = account.AsString().Split('-')[0];

            return Task.FromResult(true);
        }
    }
}
```

With that Inline Script registered, CustomerGroupId is chosen as the Case Key of the Activation Rule. An Inline Function
is offered in the same list when it returns a String, and is followed through the Journal when Report Table is set on
it. CreateCaseEvent, above, changes the key of a case as it is created, where the choice of key depends on the
transaction.

## Performance and the switch

A model with no event methods is not slowed by the events: at each event the engine makes one check and carries on. The
methods that are called are timed on a sampled invocation, and the times are returned in the `inlineScriptEvents`
element of the stages of the [Performance Trace](../../../Concepts/API/PerformanceTrace/index.html), keyed by event,
phase, Inline Script and method, each being the total for the invocation:

```json
"inlineScriptEvents": {
  "AbstractionRule.After:Cap Aggregates.Cap": { "computeTimeMicroseconds": 14, "memory": 96 }
}
```

The Environment Variable EnableInlineScriptEvents, True by default, switches every event on this page off when set to
False, which is useful in establishing whether an Inline Script is the cause of a problem. PayloadEvent,
ActivationRuleOverrideEvent and ResponseEvent are not affected by it.

## Testing an event method

An event method is most easily written and tested in the Jube.Sandbox project. A class added under `Examples` is
compiled by the project, so that the editor checks it, and is compiled again from its text when the project is run, so
that what is promoted to the EntityAnalysisInlineScript table is known to load. The first table printed by the project
lists each file with the events found on it, and a file that would not load is shown with the reason.

The Execute operation described in [Inline Scripts](../InlineScripts/index.html) calls `ExecuteAsync` only and does not
raise the events on this page.
