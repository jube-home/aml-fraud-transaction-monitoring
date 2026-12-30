---
layout: default
title: Model Configuration
nav_order: 1
parent: Models
grand_parent: Configuration
---

# Model Configuration

Jube does not have a fixed model specification nor integration API, instead, Models are configured via the user
interface assuming the availability of JSON on integration. A model can instead be configured to receive and answer XML,
which is the one place in the documentation where XML appears: it is described, with its own example,
under [JSON and XML payloads](#json-and-xml-payloads) below, and the rest of this page, and of the guide, is written for
JSON. Changing the format of a model that already has Request XPaths is guarded by a check, and has a procedure, which
are given under [Changing the payload format of a model](#changing-the-payload-format-of-a-model).

The default and example models are built around the following JSON object:

```json
{
  "AccountId": "Test1",
  "TxnId": "0987654321",
  "TxnDateTime": "2018-08-19T21:41:37.247",
  "Currency": "826",
  "ResponseCode": "0",
  "CurrencyAmount": "123.45",
  "SettlementAmount": "100000",
  "AccountCurrency": "566",
  "IP": "8.8.8.8",
  "DeviceId": "OlaRoseGoldPhone6",
  "ChannelId": "1",
  "AppVersionCode": "12.34",
  "ServiceCode": "DID",
  "System": "Android",
  "Brand": "ZTE",
  "Model": "Barby",
  "AccountLongitude": "36.1408",
  "AccountLatitude": "5.3536",
  "OS": "Lollypop",
  "Resolution": "720*1280",
  "DebuggerAttached": "True",
  "SimulatorAttached": "True",
  "Jailbreak": "True",
  "MAC": "94:23:44f:2:d3",
  "ToAccountId": "MTN",
  "ToAccountExternalRef": "ChurchmanR",
  "TwoFATypeId": "SMS",
  "TwoFAResponseId": "1",
  "TransactionExternalResponseId": "0",
  "Storage": "True",
  "FingerprintHash": "jhjkhjkhsjh2hjhjkhj2k",
  "IndustryName": "GAMING",
  "BusinessModel": "Sports betting",
  "AmountEUR": "100.0000",
  "AmountEURRate": "1.0000000000",
  "AmountUSD": "113.0550",
  "AmountUSDRate": "1.1305502954",
  "AmountGBP": "86.5866",
  "AmountGBPRate": "0.8658658602",
  "Is3D": "False",
  "OriginalAmount": "100.0000",
  "OriginalCurrency": "EUR",
  "Email": "please@hash.me",
  "CreditCardHash": "0xDA39A3EE5E6B4B0JJJ1890AFD80709",
  "AcquirerBankName": "Caixa",
  "ActionDate": "2019-04-17 01:18:15Z",
  "APMAccountId": "",
  "BankId": "57",
  "BillingAddress": "Address Line 1",
  "BillingCity": "Address Line 2",
  "BillingCountry": "DE",
  "BillingFirstName": "Robert",
  "BillingLastName": "Mugabe",
  "BillingPhone": "1234567890",
  "BillingState": "",
  "BillingZip": "123456",
  "IsAPM": "True",
  "IsCascaded": "False",
  "IsCredited": "False",
  "IsCurrencyConverted": "False",
  "IsModification": "False",
  "IsModified": "False",
  "IsRebill": "False",
  "OrderId": "10607324128",
  "TransactionTypeId": "1000",
  "TransactionResultId": "1006"
}
```

The example JSON is used extensively throughout this documentation, however naming elements aside, it is a highly
generic format. Jube can handle any correctly formed JSON, seeking to be directed to the data elements via JSONPath.
JSONPath is a query language for JSON and has the effect of allowing for the support of any existing interfaces that set
forth the POST body as JSON.

In this guide a rudimentary HTTP request tool called Cartero (https://cartero.danirod.es/) is used, for which the
request is provided as `Http/Transaction.cartero`, alongside `Http/Transaction.http` for the tools within most IDE's,
such as Jetbrains. Many other HTTP testing tools are available, such as Postman. For completeness, the above example
JSON would represent a POST body for HTTP invocation:

```http
POST https://localhost:5001/api/invoke/EntityAnalysisModel/90c425fd-101a-420b-91d1-cb7a24a969cc
Content-Type: application/json
X-API-KEY: <an API key>

{
  "AccountId": "Test1",
  "TxnId": "0987654321",
  "TxnDateTime": "2018-08-19T21:41:37.247",
  "...": "the remainder of the example JSON"
}
```

Invocation is explained in more depth elsewhere in the documentation, and it is suffice to draw attention in the above
to the HTTP verb as being of type POST, the JSON comprising the POST body, and the url slug
api/invoke/EntityAnalysisModel/<Guid> (whereby the Guid is the model identifier). It follows that a Model is an endpoint
in practice.

The documentation will proceed on the basis of reconstructing the default or example model, installed by Migration also.

## Where it lives

Navigate through the menu to Models (the route being `/models`). The Models page is a single story: it starts as a table
of every model in the tenant and grows step by step as a model is opened, then an area under it, and then a record in
that area, in the manner described in [Child Objects](../../../Navigation/ChildObjects/index.html). The Models page is
where a model is first defined and allocated a GUID (Globally Unique Identifier) for recall.

A new model is created with New above the table, the creation being refused by the server where the user does not hold
permission 6, Read Write Model, and an existing model is opened with Open on its row, whereupon the parameters of the
model are presented as the Properties form towards the bottom half of the page, beneath the cards. Creating, changing,
approving and deleting a model thereafter follows the common manner
of [Child Objects](../../../Navigation/ChildObjects/index.html), a model being subject to approval as a child object is.

{% comment %}SHOT id=models-models-table
     route=/models
     steps=none
     frame=page
     state=the Models page showing the table of models with the Detailed Account Financial Transactions model, its version, Active status, Editable lock, Approved approval state and None awaiting
     conveys=the Models page starts as a table of the models of the tenant, from which a model is opened
     alt=The Models page with a search box and a table listing each model alongside its version, status, lock, approval state, changes awaiting, and when and by whom it was last changed{% endcomment %}

![The Models page with a search box and a table listing each model alongside its version, status, lock, approval state, changes awaiting, and when and by whom it was last changed](models-models-table.png)

## The Models story page

The Models page at `/models` is one continuous story rather than a set of separate screens. Each step stays on the page,
collapsed to a single line, until it is returned to, and the steps are as follows:

1. **The Models table.** Lists the models of the tenant with their Version, Status (Active or Inactive), Lock (Locked or
   Editable), Approval state, the number of Changes awaiting approval, and when and by whom each was last changed. The
   search box filters by name and the badge shows how many models match. New starts a new model, as described
   in [Parent Objects](../../../Navigation/ParentObjects/index.html), and Synchronise all models is offered only to a
   user holding permission 5.
2. **A model.** Opening a model shows a status line (version, Active or Inactive, Locked, approval state and changes
   awaiting approval), then hub cards, then the model properties as a form below them. The cards are the child areas of
   the model. A card titled References holds what the pipeline reads or stamps: Response Elevation Ranges, Release Hooks
   and Tags. Beneath it a card titled Invocation pipeline holds the stages in the order in which the engine runs them:
   Request XPath, Svirfd, Inline Functions, Inline Scripts, Lists, Dictionary, Gateway Rules, Sanctions, TTL Counters,
   Graph Recall, Abstraction Rules, Abstraction Calculation, Exhaustive Adaptation, AskJooby Analytics (to users holding
   the matching permission), HTTP Adaptation, Activation Rules and Cases Workflows. Reprocessing is among the operate
   cards. Each card shows how many records exist, how many are active and locked, and a badge when changes await
   approval, and carries a shortcut that opens a new record for that area.
3. **Operate cards.** Sample (the download of a random sample of archived transactions, permission 40, described in
   [Sampling](../Sampling/index.html)), Test request (an example invocation of the model sent and shown as HTTP,
   permission 97, described in [Test Request](../TestRequest/index.html)), Integrity (findings, engine state,
   dependencies and synchronisation, permission 60 to view and 5 to synchronise, described in [Model
   Integrity](../ModelIntegrity/index.html)) appear above the References card only to users who hold the matching
   permission, with Reprocessing and Processes (the process bindings of the model, described in the [Designer's
   Guide](../Processes/DesignersGuide/index.html)) beside them, and [AskJooby
   Analytics](../AskJoobyAnalytics/index.html) (the statistical and machine learning models trained for the model) is
   drawn among the pipeline cards where the engine runs it, showing how many are active. Each is a step of its own with
   the model fixed.
4. **An area, then a record, then its children.** Drilling down replaces the list by the record, one line per level, and
   Back returns one level. If a form has unsaved edits, leaving it asks first (Keep editing or Discard changes).

{% comment %}SHOT id=models-models-model-opened
     route=/models
     steps=open-default-model
     frame=page
     state=the default model opened, showing the collapsed Models step, the status line, the hub cards in the order the engine runs them, the Sample, Integrity and Processes cards, the References card, the Invocation pipeline card from Request XPath, Svirfd and Inline Functions to Cases Workflows, and the top of the Properties form
     conveys=a model is a status line, a card for each of its areas, and its own properties beneath
     alt=The Detailed Account Financial Transactions model opened on the Models page, with grouped hub cards for its child areas, the operate cards, and the Identity group of the model Properties form{% endcomment %}

![The Detailed Account Financial Transactions model opened on the Models page, with grouped hub cards for its child areas, the operate cards, and the Identity group of the model Properties form](models-models-model-opened.png)

### Address and deep links

The story is kept in the address as `?path=`, for example `EntityAnalysisModel:12,CaseWorkflow:5,CaseWorkflowXPath:9` or
`EntityAnalysisModel:12,~integrity`. Opening such a link rebuilds the story. Identifiers must be plain positive decimal
numbers, and anything else (hexadecimal, exponent, fraction, padding, negative) is ignored and the page starts at the
table. The link carries no authority: the model is looked up in the list the server returns for the tenant, and every
record is read through the same permission and tenant checks as a click would be, so a link to a model of another tenant
shows the table.

## Fields

The table as follows gives an introduction to each parameter of a model. The form is arranged in the groups Identity and
Entry & Reference Date, followed by the groups Cache, Response Elevation Limit, Activation Watcher, Archiving &
Counters, Implicit Async, Logs and Response Trace, and the Audit group. Where a switch governs further parameters, those
parameters are presented upon the switch being on. There is no setting for how a request is read: where the entry,
reference date and every request path are simple dotted or indexed paths the engine reads only those values in a single
streaming pass, and otherwise it parses the whole request, with identical results either way.

| Value                                | Description                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                       | Example                                 |
|--------------------------------------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|-----------------------------------------|
| Name                                 | The name of the model, which must be unique within the tenant without regard to case.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                             | Detailed Account Financial Transactions |
| Description                          | Optional free text, up to 500 characters, saying what the model is for. It is shown to investigators and returned to Ask Jooby tools.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                             | Card transaction fraud                  |
| Guid                                 | When a Model is created it is allocated a GUID (Globally Unique Identifier) which will be the key to the model upon it being recalled via the HTTP Endpoint.  For example,  the GUID is used in recalling the model via this endpoint as: [https://localhost:5001/api/invoke/EntityAnalysisModel/90c425fd-101a-420b-91d1-cb7a24a969cc](https://localhost:5001/api/invoke/EntityAnalysisModel/90c425fd-101a-420b-91d1-cb7a24a969cc). It is allocated by the server and cannot be changed.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                          | 90c425fd-101a-420b-91d1-cb7a24a969cc    |
| Active                               | Whether the model takes part in invocation and synchronisation. Active is off for a new model and must be switched on.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                            | True                                    |
| Locked                               | Whether the model is protected from change.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                       | False                                   |
| Payload format                       | The format of the HTTP POST body the model receives and of the response it answers with, being either JSON or XML. It is a property of the model and not of the request: the Content-Type and Accept headers are ignored. The Entry path, Reference date path and every Request XPath of the model are JSONPath for JSON and XPath for XML, and everything inside the engine remains JSON for either format. See JSON and XML payloads, below, and, for changing the format of a model that is in use, Changing the payload format of a model.                                                                                                                                                                                                                                                                                                                                                                                                                                                    |
| Entry name                           | The name of the field,  as extracted from the HTTP POST Body,  that represents the entry identifier or key.  An example of an Entry might be an Transaction identifier in the processing of financial transactions.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                               | TxnId                                   |
| Entry path                           | The JSONPath (JSON payload format) or XPath (XML payload format) specifying the location of the Entity in the HTTP Post Body.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                     | $.TxnId                                 |
| Reference date name                  | The name of the field,  as extracted from the HTTP POST Body or using the current time,  that represents the Reference Date.  An example of a Reference Date might be the date time as of Now taken from the API endpoints system time.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                           | TxnDateTime                             |
| Reference date payload location type | Where the Reference Date is read from, being either Body, in which case it is extracted via the Reference date path (JSONPath or XPath according to the Payload format), or Now, in which case it is the current UTC time of the server.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                          | Body                                    |
| Reference date path                  | Subject to Now not having been specified for the Payload Location, the XPath or JSONPath specifying the location of the Reference Date in the HTTP Post Body.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                     | $.TxnDateTime                           |
| Enable cache                         | A flag that indicates if entry data is to be stored in the Cache for the purposes of backing Abstraction Rules.  In ultra high throughput environments it is sometimes more manageable to store TTL Counters instead.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                             | True                                    |
| Cache fetch limit                    | A limit applied on the retrieval of data from the cache set in order to avoid the real-time transaction processing being flooded by a very active entities (i.e. Accounts with an implausibly high number of transactions,  such as test accounts).  When retrieval is made from the Cache it is done so by selecting all records where there is a match on a search key,  hence there is the potential for denial of service events without such a constraint. The return of large amounts of data from the cache can degrade response times and affect response times in a linear fashion.  The maximum number of records to be returned from the index,  and then fetched from the heap \ payload key value pair. In the case of both Resp and Postgres Database the limit is pushed down and limited in the server to avoid redundant data coming across the wire.  Fetch limits do not have any effect on the deletion of data which will defer to the reference date to determine deletion. | 100                                     |
| Cache TTL interval                   | For the calculation of offsetting the current reference date for creation of a deletion threshold, the interval to be used in the calculation of the threshold.  For example Days,  when used in conjunction with the value 1,  would imply payload or latest entries older than 1 day offset before the current reference date will be deleted from the cache.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                   | Days                                    |
| Cache TTL interval value             | For the calculation of offsetting the current reference date for creation of a deletion threshold, the interval value to be used in the calculation of the threshold.  For example 1,  when used in conjunction with the interval Days,  would imply payload or latest entries older than 1 day offset before the current reference date will be deleted.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                         | 1                                       |
| Enable sanction cache                | A flag indicating if the requests to the computationally expensive Levenshtein Distance algorithm for the Sanctions checking should first refer to a time limited cache.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                          | True                                    |
| Max response elevation               | The maximum Response Elevation allowed in response payload model.  In the event a Response Elevation is specified to exceed this value,  it is clipped to this maximum.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                           | 10                                      |
| Enable response elevation limit      | A flag indicating that the number of transactions given a Response Elevation within a rolling period is limited, on each engine instance, as follows.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                             | True                                    |
| Max response elevation interval      | Given Enable response elevation limit, the unit of the rolling period, measured from the time each transaction was elevated (e.g. Hours).                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                         | Hours                                   |
| Max response elevation value         | Given Enable response elevation limit, the length of the rolling period in units of the interval, measured from the time each transaction was elevated (e.g. 1).                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                  | 1                                       |
| Max response elevation threshold     | Given Enable response elevation limit, the maximum number of transactions that may be given a Response Elevation within the period. A transaction that arrives once that number has been reached has its Activation Rules withheld and returns a Response Elevation of 0. A threshold of 0 withholds every transaction.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                           | 1000                                    |
| Enable activation watcher            | A flag indicating that activations for the model are streamed to the Activation Watcher, subject to the sample and, in a similar manner to Enable response elevation limit, to a time bound threshold beyond which further activations are withheld.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                              | True                                    |
| Max activation watcher interval      | Given Enable activation watcher, the time interval type in which the number of activations sent to the Activation Watcher will be counted (e.g. Hours).                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                           | Hours                                   |
| Max activation watcher value         | Given Enable activation watcher, the time value to be used in conjunction with the interval in which the number of activations will be counted (e.g. 1).                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                          | 1                                       |
| Max activation watcher threshold     | Given Enable activation watcher, the maximum number of activations streamed to the Activation Watcher within the time period, beyond which further activations are withheld from the stream.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                      | 1000                                    |
| Activation watcher sample            | The Activation Watcher is intended to provide for a streaming overview of the proportions of risk. Given Enable activation watcher, a random sample determining the selection to the Activation Watcher.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                          | 100%                                    |
| Enable TTL counter                   | A flag that indicates if the TTL counter entries are to be stored in the Cache for the purposes of backing TTL Counters.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                          | True                                    |
| Enable RDBMS archive                 | A flag to indicate if model data should be stored in the Archive table of Postgres.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                               | True                                    |
| Enable implicit async                | A flag indicating that a plain synchronous invocation (no Async switch on the URL) should still wait inline for the Model to finish processing, up to the Timeout Milliseconds value below, before falling back to a same-shape response populated with only the fields known before processing began. See [HTTP API Asynchronous Model Invocation](../../../Concepts/API/HTTPAsynchronousModelInvocation/index.html) for the full behaviour and how to monitor it.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                               | True                                    |
| Implicit async timeout milliseconds  | Given Enable implicit async, the number of milliseconds a synchronous invocation waits inline before falling back to the same-shape, not-yet-complete response described above.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                   | 5000                                    |
| Enable logs                          | The master switch for the capture of invocation logs for the model, in that Enable logs info and Enable logs warn threshold below only capture when this is also on. Switching it off disables both immediately, without losing their own settings underneath.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                    | False                                   |
| Enable logs info                     | Captures the same step-by-step trace normally only visible via log4net INFO logging into a `logs` array on the invocation payload instead, for a sampled subset of invocations (see Enable sampling below), so it can be pulled from the Archive (and, optionally, the direct response) without needing backend log access. Independent of Enable logs warn threshold below, the two being separate monitors, not mutually exclusive levels of one switch, and can be on together, individually, or not at all. Does not affect log4net's own INFO logging, which remains controlled separately by the logging configuration. See [HTTP API Invocation Trace Log](../../../Concepts/API/InvocationTraceLog/index.html).                                                                                                                                                                                                                                                                           | False                                   |
| Enable sampling                      | Given Enable logs info is on, only capture a random sample of invocations (see Sample percentage below) rather than every one, so Info-level detail can run continuously in production at a small fraction of its normal cost. Has no effect on Enable logs warn threshold, which always evaluates every invocation regardless of this switch. Also gates the always-on Response Time Pipeline and Task Performance Counter capture for this Model, so a report can correlate a sampled invocation's log with its own timing/memory data. See [HTTP API Invocation Trace Log](../../../Concepts/API/InvocationTraceLog/index.html).                                                                                                                                                                                                                                                                                                                                                               | False                                   |
| Sample percentage                    | Given Enable sampling is on, the percentage (0-100) of invocations captured at Info level, e.g. `0.02` for roughly 1 in 5000 invocations.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                         | 100                                     |
| Enable logs warn threshold           | Captures a trace point into the same `logs` array as Enable logs info, but only when the gap since the previous captured entry exceeds Logs warn threshold milliseconds below, being an always-on anomaly watch (every invocation, never sampled) rather than a representative sample. Independent of Enable logs info above. See [HTTP API Invocation Trace Log](../../../Concepts/API/InvocationTraceLog/index.html).                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                           | False                                   |
| Logs warn threshold milliseconds     | Given Enable logs warn threshold is on, the number of milliseconds a trace point's gap since the last captured entry must exceed to be captured.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                  | 250                                     |
| Enable logs in response              | A flag indicating that invocation responses for this Model should include the captured `logs` array, in addition to it always being included in the Archive payload whenever either Enable logs info or Enable logs warn threshold is on.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                         | True                                    |
| Enable trace                         | A flag indicating that invocation responses for this Model should echo the full per-stage and per-rule performance breakdown (Stages), already captured to the Archive regardless of this switch, into the direct response too, in addition to the always-present task wrapper stats. See [HTTP API Performance Trace](../../../Concepts/API/PerformanceTrace/index.html) for the full shape and how it differs from what always reaches the Archive.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                             | True                                    |

A new model is presented with the following values already in place, each of which may be altered before Create is
clicked, and every switch not listed is off:

| Value                                | For a new model |
|--------------------------------------|-----------------|
| Active                               | Off             |
| Payload format                       | JSON            |
| Reference date payload location type | Body            |
| Cache fetch limit                    | 100             |
| Cache TTL interval                   | Hours           |
| Cache TTL interval value             | 3               |
| Max response elevation               | 10              |
| Max response elevation interval      | Days            |
| Max response elevation value         | 1               |
| Max response elevation threshold     | 100             |
| Max activation watcher interval      | Days            |
| Max activation watcher value         | 1               |
| Max activation watcher threshold     | 100             |
| Activation watcher sample            | 100%            |
| Implicit async timeout milliseconds  | 5000            |
| Sample percentage                    | 100             |
| Logs warn threshold milliseconds     | 250             |

It follows that a model created with nothing but a name and the entry and reference date parameters neither stores data
in the cache, keeps TTL Counters, nor archives anything, and Enable cache, Enable TTL counter and Enable RDBMS archive
are to be switched on where Abstraction Rules, TTL Counters and the Archive are to be relied upon. Reference date path
is presented only while Reference date payload location type is Body, and the parameters governed by a switch (the
interval, value and threshold of the Response Elevation Limit and of the Activation Watcher, the timeout of Implicit
Async, the parameters beneath Enable logs, and the Sample percentage beneath Enable sampling) are presented only while
that switch is on. The Guid is blank until the model has been created, being allocated by the server.

The form also presents Entry payload location type, in the Entry & Reference Date group, which is shown for information
only, cannot be set, and is not retained.

## Validation

A model is validated in the server, as follows:

* Name, Entry name and Reference date name are required and limited to 256 characters.
* Entry path and Reference date path are required, must be valid JSONPath (valid XPath for an XML model), and are
  limited to 1024 characters, except that Reference date path is not required when Reference date payload location type
  is set to Now.
* Payload format must be JSON or XML; a value that is not supplied is JSON.
* Where the Payload format is XML, the Entry path and the Reference date path (unless the reference date is Now) must
  each be a valid XPath expression, and so must the path of every Request XPath of the model. A JSON model, being the
  default, must have each of those paths a valid JSONPath expression instead. A save that changes the Payload format is
  also refused while any active Request XPath of the model is not valid for the new format, which is described
  under [Changing the payload format of a model](#changing-the-payload-format-of-a-model).
* Reference date payload location type must be Body or Now.
* Cache TTL interval, and (only when their respective Enable switch is on) Max response elevation interval and Max
  activation watcher interval, must be one of Seconds, Minutes, Hours or Days.
* Activation watcher sample must be between 0 and 1, and is only validated when Enable activation watcher is on.
* Implicit async timeout milliseconds must be greater than zero, and is only validated when Enable implicit async is on.
* Sample percentage must be greater than 0 and no more than 100, and is only validated when Enable logs info and Enable
  sampling are both on.
* Logs warn threshold milliseconds must be greater than zero, and is only validated when Enable logs warn threshold is
  on.
* Cache fetch limit, Cache TTL interval value and Max response elevation must be zero or greater, as must (only when
  their respective Enable switch is on) Max response elevation value, Max response elevation threshold, Max activation
  watcher value and Max activation watcher threshold.
* Entry path and Reference date path must not use the regular expression operator of JSONPath, being `=~`.

Each failure is written beneath the field it relates to and counted in the summary at the head of the form, as described
in [Child Objects](../../../Navigation/ChildObjects/index.html), with the messages as follows:

| Field                                | Message                                                                                                                                                                                                                         |
|--------------------------------------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Name                                 | A name is required. The name must be 256 characters or fewer. This name already exists.                                                                                                                                         |
| Entry name                           | An entry name is required. The entry name must be 256 characters or fewer.                                                                                                                                                      |
| Entry path                           | An entry XPath (JSONPath) is required. The entry XPath must be 1024 characters or fewer. The XPath must not use the regular expression operator (=~).                                                                           |
| Reference date name                  | A reference date name is required. The reference date name must be 256 characters or fewer.                                                                                                                                     |
| Reference date payload location type | The reference date payload location must be Body or Now.                                                                                                                                                                        |
| Reference date path                  | A reference date XPath (JSONPath) is required unless the reference date payload location is set to Now. The reference date XPath must be 1024 characters or fewer. The XPath must not use the regular expression operator (=~). |
| Cache fetch limit                    | The cache fetch limit must be zero or greater.                                                                                                                                                                                  |
| Cache TTL interval                   | The cache TTL interval must be Seconds, Minutes, Hours or Days.                                                                                                                                                                 |
| Cache TTL interval value             | The cache TTL interval value must be zero or greater.                                                                                                                                                                           |
| Max response elevation               | The maximum response elevation must be zero or greater.                                                                                                                                                                         |
| Max response elevation interval      | The response elevation limit interval must be Seconds, Minutes, Hours or Days.                                                                                                                                                  |
| Max response elevation value         | The response elevation limit value must be zero or greater.                                                                                                                                                                     |
| Max response elevation threshold     | The response elevation limit threshold must be zero or greater.                                                                                                                                                                 |
| Max activation watcher interval      | The Activation Watcher limit interval must be Seconds, Minutes, Hours or Days.                                                                                                                                                  |
| Max activation watcher value         | The Activation Watcher limit value must be zero or greater.                                                                                                                                                                     |
| Max activation watcher threshold     | The Activation Watcher limit threshold must be zero or greater.                                                                                                                                                                 |
| Activation watcher sample            | The Activation Watcher sample rate must be between 0 and 1.                                                                                                                                                                     |
| Implicit async timeout milliseconds  | The Implicit Async timeout must be greater than zero milliseconds.                                                                                                                                                              |
| Sample percentage                    | The Sample Percentage must be greater than 0 and no more than 100.                                                                                                                                                              |
| Logs warn threshold milliseconds     | The Logs Warn threshold must be greater than zero milliseconds.                                                                                                                                                                 |

The incorrect configuration of Response Elevation and Limits is one of the more common reasons why Response Elevations
may be zero, even though they are set to a value in an Activation Rule.

## Synchronisation

The architecture of Jube is such that the real-time processing is separated from the configurations, which require
synchronisation into the engine. Without synchronisation, the endpoint would return HTTP status Not Found (404). A
change, upon being approved, is taken up by the engine at its next cycle, yet all of the models of the tenant can also
be synchronised by hand.

### What causes a model to be synchronised

The engine does not load what has been saved; it loads what has been approved. A model, or a change to a model, that has
not yet been approved is invisible to the engine, and a model that has never been approved is not loaded at all, so its
endpoint answers Not Found (404) however many times synchronisation is requested. It follows that a new model does not
need a first synchronisation by hand before its approval: the approval is the trigger. This holds for a new tenant as
well. The engine visits every tenant that is active and not deleted and that holds at least one model that is not
deleted, or has a row in the synchronisation schedule, so a tenant needs no schedule row of its own, and a tenant that
is inactive or deleted is not visited at all. Approval of a model, the creation of the first key of a user and the grant
of the model to the role of that user are each taken up within about one cycle (10 seconds by default), at the end of
which the key is admitted for the model: until then the endpoint answers Not Found (404) while the model is not yet
loaded, and Forbidden (403) while it is loaded but the key of the user is not yet admitted for it.

The cycle is as follows:

1. Creating a model, or editing one, writes no approval record. The engine sees no change, and nothing is synchronised.
   Continue to run the version that was last approved.
2. A second user, holding an approval permission, approves the version. The maker cannot approve their own change (a
   landlord excepted). Each approval is recorded as a new row in the approval history, which with the number of
   approvals required (one, unless the model or the installation says otherwise) decides when a version takes effect.
3. About every 10 seconds (the ModelSynchronisationWait setting, 10000 milliseconds by default) the engine on each
   instance compares a fingerprint of the tenant with the one from its last synchronisation. The fingerprint is made up
   of the approval history, overrides, activation rule overrides, promoted Exhaustive trials, API keys, the users and roles of
   models, list values and dictionary key value pairs. A new approval changes it, and the engine then reloads every
   model in the tenant, with no action by a user.
4. The model is loaded only if its effective version is approved and it is Active. An approved model that is not Active
   is not loaded, and a model later made inactive, once that change is approved, is removed from the engine.
5. The fingerprint is also checked against the expiry of overrides, so that an override expiring causes a reload by
   itself. A restart of the engine always synchronises the whole tenant.

### Approvals required

Each model states how many approvals a change to each kind of its records needs, under Approvals required among the
tiles of the model, which is offered to a user who may edit the model. Every kind of record is listed, with either
Installation default or a number from 0 to 10:

| Setting              | Meaning                                                                                                 |
|----------------------|---------------------------------------------------------------------------------------------------------|
| Installation default | The number set for the installation applies, which is 1 unless the Environment Variables say otherwise. |
| 0                    | A change of that kind is approved as it is saved, in the name of its maker.                             |
| 1 to 10              | That many different users, none of them the maker, must approve a change of that kind.                  |

The numbers are part of the model record. Saving them is a change to the model, which itself waits for the approval the
model needs, and they are in force only once that version of the model is approved. A number cannot be lowered while
changes of that kind are awaiting approval on the model. The rules are set out
in [Maker Checker](../../../Concepts/MakerChecker/index.html).

A rejection is recorded in the same manner as an approval and causes a reload, though it leaves the running version as
it was. Retracting or resubmitting a rejected change only marks the existing row, which is not a change to the
fingerprint, so neither causes a reload; a resubmitted change is loaded upon its approval, as any other.

Synchronise all models and Synchronise this model are therefore needed only to avoid waiting for the next cycle, to
schedule a reload for a date and time, or when an engine instance has been seen to be out of step, and not as a step in
bringing a new model into service. The bringing of a new model into service is as follows: create it with Active on,
have another user approve it, and wait for the next cycle (or request a synchronisation), after which the instance shows
Synchronised and the endpoint answers.

Synchronise all models, above the table of models, is shown only to a user holding permission 5, and presents the
synchronisation pane. The pane shows the instances running the engine and their status, be that when the last Heartbeat
or the last model synchronisation took place, alongside the following:

| Element                       | Description                                                                                                          |
|-------------------------------|----------------------------------------------------------------------------------------------------------------------|
| Synchronisation date and time | A date and time at which the synchronisation is to take place, for use with Schedule all models.                     |
| Schedule all models           | Schedules the reload of every model in the tenant, on every engine instance, for the date and time given.            |
| Synchronise all models now    | Reloads every model in the tenant on every engine instance straight away.                                            |
| State                         | For each instance, Pending while the synchronisation is awaited, Synchronised once it has completed, or Unavailable. |

The list of instances moves by itself. Each engine instance announces when it starts and when it finishes synchronising
the tenant, the page reads the list again upon the announcement, and the line above the grid, read out by a screen
reader as it changes, states how many instances are Synchronised of those listed. It follows that upon requesting a
synchronisation each instance shows Pending, and Synchronised once the synchronisation has completed, with no button to
press. Where the announcements are not being delivered (the event stream is off, or the connection has dropped), or
while an instance is Pending, the page reads the list again every 10 seconds. A single model is synchronised in the same
manner from its Integrity card, using Synchronise this model.

{% comment %}SHOT id=models-models-synchronise-all
     route=/models
     steps=click:Synchronise all models
     frame=page
     state=the synchronisation pane open above the table of models, showing the date and time field, the Schedule all models and Synchronise all models now buttons, and one engine instance with its Heartbeat, Synchronised time and a Synchronised state
     conveys=synchronisation is requested for every instance of the engine, each of which reports its own state
     alt=The Synchronise all models pane on the Models page, listing an engine instance alongside its heartbeat, the time it last synchronised and a Synchronised state badge{% endcomment %}

![The Synchronise all models pane on the Models page, listing an engine instance alongside its heartbeat, the time it last synchronised and a Synchronised state badge](models-models-synchronise-all.png)

## JSON and XML payloads

A model receives and answers in one of two formats, set by Payload format in the Entry & Reference Date group of the
model: JSON, which is the default, or XML. The format is a property of the model and not of the request. The endpoint is
the same for either, the Content-Type and Accept headers are never consulted, and a body that is not in the format of
the model is refused as malformed. Everything inside the engine is JSON in both cases: the Payload, abstraction, rules,
cache, archive, cases and reprocessing are untouched by the choice, and the transaction is archived as JSON, so a
transaction received as XML is reported, queried and replayed exactly as one received as JSON.

The XML format touches three things only:

* **Reading the request.** Each path is evaluated against the XML document, and the paths are XPath instead of JSONPath.
  This applies to the Entry path, the Reference date path and the path of
  every [Request XPath](../RequestXPath/index.html) of the model. The value of the first node selected is used, which
  for an element is its text, for an attribute its value, and for an expression such as `count(//Line)` or
  `normalize-space(/Transaction/Name)` its result. Typing, defaults and date handling are those of JSON, applied to the
  text found: a Request XPath of data type Integer reads `42`, of Boolean reads `true` or `1`, and of Date reads an ISO
  8601 date time, in every case with the same default and fallback rules. A path that selects nothing is a missing
  value, as is a JSON path that finds nothing. An element that is present and empty is an empty value, which is
  different from missing.
* **Inline scripts.** An XmlDocument is held on the payload beside the JObject that JSON models carry. For an XML model
  the JObject is null and the XmlDocument is the request as received, and for a JSON model it is the reverse, so a
  script can infer the format from which of the two is not null, for example
  `if (payload.XmlDocument != null) { Iban = payload.XmlDocument.SelectSingleNode("/Transaction/Iban")?.InnerText; } else if (payload.JObject != null) { Iban = (string)payload.JObject["Iban"]; }`,
  where `payload` is `context.EntityAnalysisModelInstanceEntryPayload`. The XmlDocument is the document the Request
  XPaths were evaluated against, it cannot load a DOCTYPE or an external resource, and it is cleared in the same place
  as the JObject, once the inline scripts of the payload event have run, so that it can be collected; it is therefore
  not available to later events and is not part of the archive.
* **Writing the response.** The response the engine builds is JSON, as ever, and is written to the wire as XML: the HTTP
  response of a synchronous invocation, the token and the callback of an asynchronous invocation, the implicit
  asynchronous timeout response and the message published to the outbound exchange all carry the Content-Type
  `application/xml`. An error answered after the model is known, such as a malformed body, an empty body or a body over
  the maximum length, is likewise XML. A [Response Inline Script](../InlineScripts/index.html#response-inline-scripts)
  may replace the body and content type of a successful response, in either format, for a caller that expects something
  other than the platform specification.

The mapping from the JSON response to XML is mechanical and contains nothing that can be configured:

| JSON                                                                        | XML                                                                                                                                              |
|-----------------------------------------------------------------------------|--------------------------------------------------------------------------------------------------------------------------------------------------|
| The response object                                                         | The root element `Response`                                                                                                                      |
| An object property                                                          | A child element of the same name, in the same order                                                                                              |
| An array property                                                           | One element of that name for each item, repeated as siblings; a single item is therefore the same as a scalar, and an empty array writes nothing |
| An array at the root, or an array of arrays                                 | Items inside the root are `Item` elements, and a nested array repeats the element of the outer name                                              |
| A string, number or boolean                                                 | The text of the element, with numbers in the invariant culture at the precision received and booleans as `true` and `false`                      |
| null                                                                        | The element is omitted, so that a null reads back as missing                                                                                     |
| An empty string                                                             | A present, empty element                                                                                                                         |
| A property name that is not a legal element name, such as `Rule A` or `1st` | The name encoded in the manner of XML, so that `Rule A` is `Rule_x0020_A`; an empty name is `_`                                                  |
| A character that XML cannot carry, such as a control character              | The Unicode replacement character                                                                                                                |
| A plain message, as in an error                                             | The text of the `Response` element, so that `"Empty POST body."` is `<Response>Empty POST body.</Response>`                                      |

The request is parsed as follows. A DOCTYPE is refused outright, so that an external entity, an external DTD and an
entity expansion attack, such as the billion laughs, can neither read a file nor reach the network nor consume memory,
and are answered as Bad Request (400) with no detail of the parser. The encoding of the document is detected from its
byte order mark or declaration, so UTF-8, UTF-16 and ISO-8859-1 documents are accepted, and the response is UTF-8 with
an XML declaration and no byte order mark. XPath is evaluated explicitly and nothing is inferred on behalf of the author
of the path, but the document is read without namespaces: every element and attribute is addressed by its local name
whatever namespace it is in, and the `xmlns` declarations are not attributes. A plain path therefore reads a message
that declares a default namespace, for example `/Document/FIToFICstmrCdtTrf/GrpHdr/MsgId` on an ISO 20022 pacs.008
message with `xmlns="urn:iso:std:iso:20022:tech:xsd:pacs.008.001.08"`, and one that uses prefixes (`<h:Hdr>` is `Hdr`),
and a path written with `local-name()`, such as
`/*[local-name()='Document']/*[local-name()='FIToFICstmrCdtTrf']/*[local-name()='GrpHdr']/*[local-name()='MsgId']`,
keeps working unchanged. Three limits follow. A path that names a prefix, such as `/h:Hdr`, cannot work because there is
no prefix map to resolve it, so it is reported in the log as a failure to read that field, leaving the field missing or
defaulted. `namespace-uri()` always returns an empty string. And where the same local name occurs in two namespaces, a
path selects the first in document order and cannot tell them apart; anything more complex than that is done in an
inline script. Comments and processing instructions are ignored.

### Changing the payload format of a model

The Payload format can be changed on a model that already has Request XPaths, in either direction, but the change is
guarded, because it is the one edit that can make paths invalid without anyone editing them. The Entry path and the
Reference date path belong to the model and are rewritten in the same save as the format. The path of every Request
XPath belongs to a Request XPath of its own, which is validated against the format of its model when it is saved and is
not saved again when the format of the model changes. Left alone, a model switched to XML would therefore keep 65
JSONPath strings that no XPath engine can read, and the engine, which can only log the failure of each field, would
answer with those fields missing or at their defaults.

The guard is a check made when the model is saved. A save that changes the Payload format is refused when any active
Request XPath of the model has a path that is not valid for the new format, with the message below, which gives the
number of such Request XPaths and the names of the first ten, in the order in which they were created:

> The payload format cannot be changed while 3 active request path(s) are not valid for the new format: AccountId,
> Amount, Currency. Deactivate them, or rewrite them, first.

The rules of the check are as follows:

* It is made only when the format actually changes. A save that leaves the format as it is, including a save that sends
  no format for a model that is JSON, never examines the Request XPaths.
* It looks at the active Request XPaths of this model only. A Request XPath that is not Active is not loaded by the
  engine and so cannot misfire, one that has been deleted is gone, and the Request XPaths of other models, and of other
  tenants, are never read.
* A path is valid for XML when it is a valid XPath expression, and valid for JSON when it is a valid JSONPath
  expression, by the same tests as are made when a Request XPath is saved (see Validation above).
* It is made with the rest of the validation, so that the same save is also refused for any other reason, such as an
  Entry path that is not valid in the new format, and each reason is reported.
* It is a check on the save and not on approval. Every save of a model, and of a Request XPath, is a new version, which
  is validated as it is saved, so the engine is never given a version that failed it. The version that is running until
  the new one is approved is unchanged.

A Request XPath is validated against the format its model has at the moment it is saved, so a Request XPath cannot be
rewritten in the new format while the model is still in the old one, and a model cannot be switched while its active
Request XPaths are in the old one. The way through is to take the Request XPaths out of the check for the length of the
switch, which is the order below, and it is the reason the check looks only at active ones:

1. Note the Request XPaths of the model, which is easiest from the Request XPath table of the model, and which of them
   are active.
2. Deactivate each active Request XPath that is not already valid for the new format, and approve each, as every change
   is a new version. Their paths are untouched, so each is still valid for the old format and each save is allowed.
3. Open the model, change the Payload format, and rewrite the Entry path and the Reference date path in the same save,
   as the new format. The save is allowed because no active Request XPath is left to be invalid, and is approved in the
   usual way.
4. Open each deactivated Request XPath, write its path in the new format, which is now the format of its model so that
   the path is checked as such, switch it Active, and approve it.

The running model changes only as each version is approved and synchronised, so the model answers in the old format
until the version of step 3 is approved, and for the interval between steps 3 and 4 the fields concerned are missing
from the payload. For that reason a change of format is a coordinated one: the callers of the model have to change what
they send at the same time, as the format of the request changes with it, and, where the model is in service, it is
usually the better course to create a second model in the new format, with its own endpoint, and to move callers across
at their own pace, which is what the demonstration pair of models of this page is. The check works the same way in the
other direction, from XML to JSON.

The demonstration model Detailed Account Financial Transactions (XML) is the XML twin of the demonstration JSON model,
with the GUID 5a1c0b7e-2f4d-4c63-9e1a-7d3b2c4f8a91. It has the same request fields, inline script and function, gateway
rule, sanction, TTL counter, abstraction rules, abstraction calculation, activation rules, tags, list and dictionary,
with every request path written as XPath under a root element named `Transaction` (for example
`/Transaction/AccountId`), and it is approved and assigned to the same role. It differs from the JSON model in what it
leaves out, which is the case workflow of its activation rules, the Exhaustive Adaptation and the AskJooby Analytics,
since those are trained or governed artefacts that belong to one model and are not copied.

### An XML example

The demonstration model Detailed Account Financial Transactions (XML) takes the same transaction as the JSON object at
the top of this page, with each value as the text of an element of the same name under a `Transaction` root. The
Content-Type of the request is not consulted, so any value, or none, may be sent:

```http
POST https://localhost:5001/api/invoke/EntityAnalysisModel/5a1c0b7e-2f4d-4c63-9e1a-7d3b2c4f8a91
Content-Type: application/xml
X-API-KEY: <an API key>

<?xml version="1.0" encoding="utf-8"?>
<Transaction>
  <AccountId>Test1</AccountId>
  <TxnId>0987654321</TxnId>
  <TxnDateTime>2018-08-19T21:41:37.247</TxnDateTime>
  <Currency>826</Currency>
  <ResponseCode>0</ResponseCode>
  <CurrencyAmount>123.45</CurrencyAmount>
  <SettlementAmount>100000</SettlementAmount>
  <AccountCurrency>566</AccountCurrency>
  <IP>8.8.8.8</IP>
  <DeviceId>OlaRoseGoldPhone6</DeviceId>
  <ChannelId>1</ChannelId>
  <AppVersionCode>12.34</AppVersionCode>
  <ServiceCode>DID</ServiceCode>
  <System>Android</System>
  <Brand>ZTE</Brand>
  <Model>Barby</Model>
  <AccountLongitude>36.1408</AccountLongitude>
  <AccountLatitude>5.3536</AccountLatitude>
  <OS>Lollypop</OS>
  <Resolution>720*1280</Resolution>
  <DebuggerAttached>True</DebuggerAttached>
  <SimulatorAttached>True</SimulatorAttached>
  <Jailbreak>True</Jailbreak>
  <MAC>94:23:44f:2:d3</MAC>
  <ToAccountId>MTN</ToAccountId>
  <ToAccountExternalRef>ChurchmanR</ToAccountExternalRef>
  <TwoFATypeId>SMS</TwoFATypeId>
  <TwoFAResponseId>1</TwoFAResponseId>
  <TransactionExternalResponseId>0</TransactionExternalResponseId>
  <Storage>True</Storage>
  <FingerprintHash>jhjkhjkhsjh2hjhjkhj2k</FingerprintHash>
  <IndustryName>GAMING</IndustryName>
  <BusinessModel>Sports betting</BusinessModel>
  <AmountEUR>100.0000</AmountEUR>
  <AmountEURRate>1.0000000000</AmountEURRate>
  <AmountUSD>113.0550</AmountUSD>
  <AmountUSDRate>1.1305502954</AmountUSDRate>
  <AmountGBP>86.5866</AmountGBP>
  <AmountGBPRate>0.8658658602</AmountGBPRate>
  <Is3D>False</Is3D>
  <OriginalAmount>100.0000</OriginalAmount>
  <OriginalCurrency>EUR</OriginalCurrency>
  <Email>please@hash.me</Email>
  <CreditCardHash>0xDA39A3EE5E6B4B0JJJ1890AFD80709</CreditCardHash>
  <AcquirerBankName>Caixa</AcquirerBankName>
  <ActionDate>2019-04-17 01:18:15Z</ActionDate>
  <APMAccountId></APMAccountId>
  <BankId>57</BankId>
  <BillingAddress>Address Line 1</BillingAddress>
  <BillingCity>Address Line 2</BillingCity>
  <BillingCountry>DE</BillingCountry>
  <BillingFirstName>Robert</BillingFirstName>
  <BillingLastName>Mugabe</BillingLastName>
  <BillingPhone>1234567890</BillingPhone>
  <BillingState></BillingState>
  <BillingZip>123456</BillingZip>
  <IsAPM>True</IsAPM>
  <IsCascaded>False</IsCascaded>
  <IsCredited>False</IsCredited>
  <IsCurrencyConverted>False</IsCurrencyConverted>
  <IsModification>False</IsModification>
  <IsModified>False</IsModified>
  <IsRebill>False</IsRebill>
  <OrderId>10607324128</OrderId>
  <TransactionTypeId>1000</TransactionTypeId>
  <TransactionResultId>1006</TransactionResultId>
</Transaction>
```

The response is the response shown in the Example section below written by the mapping above, with Content-Type
`application/xml`, and is abbreviated in the same way (the elements elided as `...` are the ones the JSON example
elides):

```xml
<?xml version="1.0" encoding="utf-8"?>
<Response>
  <CreatedDate>...</CreatedDate>
  <EntityAnalysisModelInstanceEntryGuid>...</EntityAnalysisModelInstanceEntryGuid>
  <EntityInstanceEntryId>0987654321</EntityInstanceEntryId>
  <ReferenceDate>2018-08-19T21:41:37.247Z</ReferenceDate>
  <ResponseElevation />
  <Payload>
    <TxnId>0987654321</TxnId>
    <JoinedName>Robert Mugabe</JoinedName>
  </Payload>
  <Dictionary>
    <VolumeThresholdByAccountId>1000</VolumeThresholdByAccountId>
  </Dictionary>
  <TtlCounter>
    <TtlCounterAll>2</TtlCounterAll>
  </TtlCounter>
  <Sanction>
    <FuzzyMatchDistance2JoinedName>0</FuzzyMatchDistance2JoinedName>
  </Sanction>
  <Abstraction>
    <ResponseCodeEqual0Volume>246.9</ResponseCodeEqual0Volume>
    <NotResponseCodeEqual0Volume>0.0</NotResponseCodeEqual0Volume>
  </Abstraction>
  <AbstractionCalculation>
    <ResponseCodeVolumeRatio>0.0</ResponseCodeVolumeRatio>
  </AbstractionCalculation>
</Response>
```

A body that is not XML for this model is refused with Bad Request (400) in the format of the model, so that a JSON body
sent to the XML model is answered `<Response>Malformed XML in POST body.</Response>`, and an XML body sent to a JSON
model is answered `"Malformed JSON in POST body."`.

A caller that expects something other than the platform response in XML, a SOAP envelope for example, is not served by
any setting of the model, which has no explicit support for such a form: it is left to
a [Response Inline Script](../InlineScripts/index.html#response-inline-scripts), which is given the platform response as
`ResponseJObject` and the format of the model as `ResponseFormat`, and writes whatever body and content type are needed
with `SetResponse`.

## Example

The GUID is in this example 90c425fd-101a-420b-91d1-cb7a24a969cc. It follows that the HTTP endpoint will
be https://localhost:5001/api/invoke/EntityAnalysisModel/90c425fd-101a-420b-91d1-cb7a24a969cc.

In the case of AMQP integration, a header key value a pair of EntityAnalysisModelGuid =
90c425fd-101a-420b-91d1-cb7a24a969cc would be used.

The invoke endpoint is an authenticated endpoint and requires the creation of an X-API-KEY header, as documented in
the [Authentication](../../../Concepts/Authentication/index.html) section of the documentation. Upon synchronisation and
the embedding of the X-API-KEY header in the request, proceed to POST the example JSON to the endpoint, as set out at
the head of this page, and observe the response, abbreviated here:

```json
{
  "CreatedDate": "...",
  "EntityAnalysisModelInstanceEntryGuid": "...",
  "EntityInstanceEntryId": "...",
  "ReferenceDate": "...",
  "ResponseElevation": { },
  "ImplicitAsyncTimedOut": false,
  "Payload": {
    "TxnId": "0987654321",
    "JoinedName": "Robert Mugabe"
  },
  "Dictionary": {
    "VolumeThresholdByAccountId": 1000.0
  },
  "TtlCounter": {
    "TtlCounterAll": 2.0
  },
  "Sanction": {
    "FuzzyMatchDistance2JoinedName": 0.0
  },
  "Abstraction": {
    "ResponseCodeEqual0Volume": 246.9,
    "NotResponseCodeEqual0Volume": 0.0
  },
  "AbstractionCalculation": {
    "ResponseCodeVolumeRatio": 0.0
  }
}
```

The response is abbreviated: the values marked with an ellipsis are those of the transaction, and a section follows the
header only where the model has something to return in it, being an element with Response payload switched on. The
sections follow the order in which the engine writes them, which is Payload, Dictionary, TtlCounter, Sanction,
Abstraction and AbstractionCalculation among those shown.

It can be observed that the HTTP response status is of 200, which means that there was no error in processing. In the
event that there is an error in processing it will be communicated by HTTP status code:

* Bad Request (400) in the event that a head check fails for the JSON, the JSON does not parse, is of invalid length or
  is subject other constraints.
* Service Unavailable (503) in the event the engine is not ready to respond to requests from the model, which may happen
  when an instance is starting.
* Not Found (404) in the event a bad Guid has been provided or the Guid cannot be matched to a synchronised model.
* Internal Error (500) in the event of other unspecified processing error available to the logs.

## Isolation, lock, deletion and approval

The manner in which a model is protected is as follows:

* Every read, update and delete is scoped to the tenant of the caller. A model of another tenant behaves exactly like a
  model that does not exist. Fields the client may send but that the server owns (identifier, GUID, tenant, created and
  updated user and date, soft-delete markers, version bump) are ignored on create and update.
* Name must be unique within the tenant, compared without regard to case.
* A stale Version on update is refused as a conflict instead of overwriting the change of another user, although a
  Version of zero skips the check.
* Deleting a model is a soft delete that keeps its history. A deleted model is hidden from the table but is still
  reachable by its numeric identifier, and updating a deleted model brings it back.
* A Locked model cannot be updated or deleted (the server answers as if it were not found). A user holding permission 6
  can unlock it with Unlock, beside the back arrow on the model step (`POST /api/EntityAnalysisModel/{id}/Unlock`), and
  the unlock is recorded in the version history like an edit.
  Ask Jooby can unlock a model on request through the `EntityAnalysisModelUnlock` tool, held by the model Author, under
  the same permission 6 and with the same refusals: a model that is not locked, or is in another tenant, is answered as
  not found. It is a write, so the person is asked to confirm first, and it is the person's own permission that is used,
  never a wider one.
* Models take part in maker-checker approval: a rejected change can be resubmitted unchanged or retracted back to the
  last approved version, each with an optional note, for which
  see [Maker Checker](../../../Concepts/MakerChecker/index.html) for the cycle.

## Roles

Which roles may invoke or see a model is set in the Roles panel of the model, which is the allocation of roles to rules
and not to users. A role can only be allocated if it belongs to the same tenant as the model.

The Roles panel is presented beneath the Properties form and the Approval section of a model that has been created,
under the title Roles, and it is not presented for a new model. It takes the form of two lists side by side, Available
roles and Assigned roles, with the buttons Assign selected, Assign all, Unassign selected and Unassign all moving roles
between them, an empty list reading Nothing here. Nothing is stored as roles are moved: the panel has its own Save
changes and Discard changes, separate from those of the Properties form, with a badge stating the number of changes not
yet saved (for example 2 unsaved), and neither button is available until a role has been moved. Upon Save changes,
confirmation is returned as a notice reading Roles saved. While the roles are being fetched the panel reads Loading
roles, and should they not be fetched, The roles could not be loaded. Refresh the page to try again.

## Permissions and security

| Action                                                                                                         | Permission                              |
|----------------------------------------------------------------------------------------------------------------|-----------------------------------------|
| Read one model, create, update, delete, resubmit or retract a rejected change                                  | 6, Read Write Model                     |
| List models (the table, and the bounded list, filter and count operations used by other pages and agent tools) | any of 6 to 26, 37, 3, 4, 1 or 40       |
| Synchronise all models or one model                                                                            | 5, Allow Synchronisation                |
| Sample                                                                                                         | 40, View Entity Analysis Model Sampling |
| Test request                                                                                                   | 97, Send Model Test Request             |
| Integrity view                                                                                                 | 60, View Model Integrity                |

A user holding only a list permission (for example Read Write Activation Rule) can see the table but cannot open the
properties of a model for editing, and the server answers a read, create, update or delete without permission 6 with a
refusal and writes nothing.
