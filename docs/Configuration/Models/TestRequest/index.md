---
layout: default
title: Test Request
nav_order: 26
parent: Models
grand_parent: Configuration
---

# Test Request

Test request is a POST tool inside the model. It builds an example body from the model's own configuration, sends it to
the model's invoke endpoint, and shows the request and the response as HTTP, so that no separate program has to be
installed to see how an integration works.

A test request is a real invocation. The transaction is processed and stored exactly as one from an integrating system
would be, it counts towards TTL counters and abstractions, and it can raise cases.

## Where it lives

Navigate through the menu to Models, open the model, then the Test request card, which is presented among the cards of
the model. The card needs permission 97, Send Model Test Request, which is granted to the Administrator role when the
migration runs, and is carried by the Process Reviewer and Process Supervisor default roles. A tenant that already has
those roles gets it on them with **Reset default roles**. See
[Permissions](../../Administration/Permissions/index.html) and [Roles](../../Administration/Roles/index.html).

{% comment %}SHOT id=models-test-request-tile
     route=/models
     steps=open-default-model, scroll-to:Test request
     frame=page
     state=the default model opened, its cards showing with Test request beside Sample and Integrity
     conveys=Test request is a card of the model that is open, not an item in the menu
     alt=The cards of a model, with the Test request card between Sample and Integrity{% endcomment %}

![The cards of a model, with the Test request card between Sample and Integrity](models-test-request-tile.png)

## Before the first send

Permission 97 shows the card. Invoking the model is a separate matter, governed as it is for any caller of the API, and
the answer is 403 unless the user's role is allocated to the model. Open the model, and in the Roles panel move the role
to Assigned roles and save.

With My session no API key is needed. To authenticate by API key instead, navigate through the menu to Administration,
then Platform, then Security, then Users, open the user, then the API keys card, and generate a key. The key is shown
only once, so copy it then.

See [Authentication](../../../Concepts/Authentication/index.html) and
[Roles and Model invocation access](../../Administration/Roles/index.html#roles-and-model-invocation-access). A new key
or allocation can take up to a minute to reach every instance.

## From example body to response

The step is laid out as an HTTP tool: the request line across the top, the Request card on the left and the Response
card on the right. On a narrow screen the Response card is beneath the Request card.

### The request line

Above the line, Synchronous and Asynchronous choose how the request is sent, with an information button beside them. The
method is always POST and the URL ends `/api/Invoke/EntityAnalysisModel/` followed by the model's Guid, and by `/Async`
when Asynchronous is chosen. Send is at the end of the line. Beneath it are a badge that says whether the request is sent
Direct from the browser or Relayed by the server, with an information button that explains which, and the reminder that
the request is a real invocation.

Everything that belongs to the request is on the Request card and everything that belongs to the answer is on the
Response card. The Request card has four tabs: Body, Request headers, Raw HTTP and curl.

{% comment %}SHOT id=models-test-request-filled
     route=/models?path=EntityAnalysisModel:1,~test-request
     steps=wait-for:bytes
     frame=page
     state=the Test request step of the default model as it opens, with the example body built, My session chosen and nothing sent yet
     conveys=the request is ready to send as soon as the step opens, with the request on the left and the place for the response on the right
     alt=The Test request step, showing the Synchronous and Asynchronous choice above the POST request line with Send, the Direct badge and the real invocation reminder, the Request card with Authorization set to My session and the example JSON coloured in the Body tab, and the empty Response card{% endcomment %}

![The Test request step, showing the Synchronous and Asynchronous choice above the POST request line with Send, the Direct badge and the real invocation reminder, the Request card with Authorization set to My session and the example JSON coloured in the Body tab, and the empty Response card](models-test-request-filled.png)

### Authorization

Authorization is at the top of the Request card and is always in view:

* **My session**, which is the default and uses the sign-in of the current user. Outside the browser the same token is
  sent as `Authorization: Bearer`, which is how the requests shown write it.
* **API key**, which is how an integrating system authenticates. Paste the key, which is sent in the `X-API-KEY` header
  with no cookie. It is held by the page only and is gone when the page is left. While the field is empty the card says
  that the request carries no credential and that the answer will be 401. The requests shown write a placeholder for the
  key unless the button in the field, Show the key in the requests, is pressed.

{% comment %}SHOT id=models-test-request-authorization
     route=/models?path=EntityAnalysisModel:1,~test-request
     steps=open-tab:API key
     frame=page
     state=the Request card of the Test request step with API key chosen and no key entered
     conveys=the two ways to authenticate are chosen in the Request card, and a missing key is said plainly
     alt=The Request card of the Test request step with Authorization set to API key, showing the field for the key, the button to show the key in the requests, and the warning that with no key the answer will be 401{% endcomment %}

![The Request card of the Test request step with Authorization set to API key, showing the field for the key, the button to show the key in the requests, and the warning that with no key the answer will be 401](models-test-request-authorization.png)

### The body

The example is JSON or XML to match the model's payload format. It is built from:

* The path of the entry identifier, given a new value each time the example is built.
* The path of the reference date, where the reference date is taken from the payload, given the current time in UTC.
* Every active [Request XPath](../RequestXPath/index.html), given its default value where it has one, and otherwise a
  value suiting its data type. The default of a date is a number of days before now.

The body is edited in the same code editor as rules, with line numbers and the JSON or XML coloured. Format the body
lays it out with indentation, and Regenerate builds it again. A path that cannot be turned back into a document, such
as one with a wildcard, a filter or a descendant search, is listed under Could not place, and its value is added by
hand.

The number of bytes is shown against the largest request the platform accepts, set by the
MaxInvokeControllerRequestBytes [environment variable](../../../Concepts/EnvironmentVariables/index.html), 4,000 by
default.

### Request headers

The Request headers tab, which carries the number of headers, lists each header the request will carry as a name and a
value:

* `Content-Type`, which is set by the model's payload format.
* The credential, `Authorization` or `X-API-KEY`, which is set by Authorization above the tabs.
* `Idempotency-Key`, which is present only when it has been added here.

The first two are read only. The browser adds `Origin`, `User-Agent` and `Content-Length` of its own accord.

### Idempotency-Key

No `Idempotency-Key` is sent until Add Idempotency-Key is pressed, so each Send is processed as a new request. Adding the
header fills in a value, which stays while the body stays the same, so pressing Send again is a retry. A change to the
body, including Format the body and Regenerate, gives a new value. A value can also be typed over, and a typed value is
kept when the body changes, which is how to see the 422 that answers one key used for two bodies. The button beside the
value removes the header, and an emptied value is not sent either.

Where the answer is the first one given again, the Response card says Replayed: the first answer given again, the model
did not run again. That happens within five minutes of the first answer, by default, after which the answer to a retry is
409. See [Invoke Idempotency](../../../Concepts/API/InvokeIdempotency/index.html).

{% comment %}SHOT id=models-test-request-headers
     route=/models?path=EntityAnalysisModel:1,~test-request
     steps=open-tab:Request headers, add-idempotency-key
     frame=page
     state=the Request headers tab with the Idempotency-Key added and its value filled in
     conveys=the headers are shown as names and values, and the Idempotency-Key is added and removed by the user
     alt=The Request card of the Test request step with the Request headers tab chosen, showing Content-Type and Authorization read only with what sets them, and an added Idempotency-Key with its value and the button that removes it{% endcomment %}

![The Request card of the Test request step with the Request headers tab chosen, showing Content-Type and Authorization read only with what sets them, and an added Idempotency-Key with its value and the button that removes it](models-test-request-headers.png)

{% comment %}SHOT id=models-test-request-replayed
     route=/models?path=EntityAnalysisModel:1,~test-request
     steps=open-tab:Request headers, add-idempotency-key, send-test-request, send-test-request, wait-for:Replayed
     frame=page
     state=the same request sent twice with an Idempotency-Key added, the Response card saying that the first answer was given again
     conveys=a replayed answer is told apart from a new one at a glance
     alt=The Test request step after sending the same request twice, the Response card answered 200 OK with the message that the first answer was given again and the model did not run again{% endcomment %}

![The Test request step after sending the same request twice, the Response card answered 200 OK with the message that the first answer was given again and the model did not run again](models-test-request-replayed.png)

### Raw HTTP and curl

Raw HTTP shows the request line, the headers and the body as they go over the wire, and can be saved as a `.http` file.
curl shows the same request as a `curl` command. Both are written from the request as it stands, so they can be copied
before anything has been sent, and each has a Copy button. Once an asynchronous request has its two exchanges, the two
tabs show the request of the exchange chosen on the Response card, and say which it is.

{% comment %}SHOT id=models-test-request-raw-http
     route=/models?path=EntityAnalysisModel:1,~test-request
     steps=open-tab:Raw HTTP
     frame=page
     state=the Raw HTTP tab of the Request card, before anything has been sent
     conveys=the request is shown exactly as it will go over the wire, request line, headers and body
     alt=The Request card of a test request with the Raw HTTP tab chosen, showing the POST request line, the Host, Content-Type and Authorization headers and the JSON body{% endcomment %}

![The Request card of a test request with the Raw HTTP tab chosen, showing the POST request line, the Host, Content-Type and Authorization headers and the JSON body](models-test-request-raw-http.png)

{% comment %}SHOT id=models-test-request-curl
     route=/models?path=EntityAnalysisModel:1,~test-request
     steps=open-tab:curl
     frame=page
     state=the curl tab of the Request card
     conveys=the request can be taken away and run from a terminal
     alt=The Request card of a test request with the curl tab chosen, showing a curl command with the URL, the headers and the body, and a Copy button{% endcomment %}

![The Request card of a test request with the curl tab chosen, showing a curl command with the URL, the headers and the body, and a Copy button](models-test-request-curl.png)

### Send, and reading the response

Send fills the Response card. At its top are the status, the time taken and the size, then the method and URL of the
request, with a hint beneath for 400, 401, 403, 404, 408, 409, 422, 429 and 503. Two tabs follow, each coloured and each
with a Copy button:

* **Body**, the response body, formatted unless Format the body is switched off. Members longer than ten lines start
  folded; a fold is opened with the arrow beside its line, and Expand all and Collapse open and close them together.
* **Response headers**, the status line and the response headers.

The API key and the `Idempotency-Key` travel in headers, which take only plain letters, digits, punctuation and spaces.
Where either holds anything else, such as a smart quote or a zero-width space picked up by copying from a document,
nothing is sent, and the page says which of the two to type or copy again.

{% comment %}SHOT id=models-test-request-response
     route=/models?path=EntityAnalysisModel:1,~test-request
     steps=send-test-request
     frame=page
     state=a test request sent with My session and answered 200, the Response card showing the status and the formatted response body beside the request
     conveys=the response is read beside the request that produced it, with the status first
     alt=The Test request step after Send, the Request card on the left and the Response card on the right headed 200 OK with the time and size, the POST line, and the formatted JSON response body{% endcomment %}

![The Test request step after Send, the Request card on the left and the Response card on the right headed 200 OK with the time and size, the POST line, and the formatted JSON response body](models-test-request-response.png)

### Asynchronous invocation

With Asynchronous chosen, `/Async` is added to the URL and the response carries only the entry Guid. The page then
collects the result at once, without being asked, by sending:

```http
GET /api/Invoke/EntityAnalysisModel/Callback/{entry Guid}?timeout=10
```

The two exchanges are numbered in the heading of the Response card, each with its method and status, for example
`1 · POST 200` and `2 · GET 200`. The second is shown as soon as it arrives, and the first is a press away. The callback
is sent once: the page does not poll. Where that attempt did not bring the result back, Try collecting again is shown at
the foot of the Response card and sends it again.

{% comment %}SHOT id=models-test-request-async-post
     route=/models?path=EntityAnalysisModel:1,~test-request
     steps=open-tab:Asynchronous, send-test-request, wait-for:Callback, open-tab:1 · POST
     frame=page
     state=a test request sent with Asynchronous chosen, the first exchange chosen in the Response card, its body carrying only the entry Guid
     conveys=the first of the two asynchronous exchanges answers with a Guid and nothing else
     alt=The Response card of an asynchronous test request with the first exchange chosen, the URL ending in Async, the response body holding only the entry Guid{% endcomment %}

![The Response card of an asynchronous test request with the first exchange chosen, the URL ending in Async, the response body holding only the entry Guid](models-test-request-async-post.png)

{% comment %}SHOT id=models-test-request-async-callback
     route=/models?path=EntityAnalysisModel:1,~test-request
     steps=open-tab:Asynchronous, send-test-request, wait-for:Callback
     frame=page
     state=the result of the asynchronous request collected by the page itself, shown as the second exchange
     conveys=the second exchange is a GET to the callback address with the entry Guid, and it returns the full response
     alt=The Response card of an asynchronous test request with the second exchange chosen, a GET to the Callback address with the entry Guid, answered 200 OK with the full response body{% endcomment %}

![The Response card of an asynchronous test request with the second exchange chosen, a GET to the Callback address with the entry Guid, answered 200 OK with the full response body](models-test-request-async-callback.png)

A callback can be collected only once, and an uncollected one is discarded once it is older than the
CallbackTimeout [environment variable](../../../Concepts/EnvironmentVariables/index.html), in milliseconds, 1000 by
default, which is why the page collects it at once. A 408 means that the result was not ready in time or has gone, so
collecting a result that has already been collected, or some time after it was sent, answers 408. The same
automatic collection happens where a model has Implicit Async enabled and an ordinary send answers with
`ImplicitAsyncTimedOut` set to true. See [HTTP API Asynchronous Model Invocation](../../../Concepts/API/HTTPAsynchronousModelInvocation/index.html).

## Status codes and what to do

| Status | Meaning                                       | What to do                                                                                             |
|--------|-----------------------------------------------|--------------------------------------------------------------------------------------------------------|
| 200    | The model answered                            | Read the response body, or collect the result if it was asynchronous.                                  |
| 400    | The body or a header could not be read        | Check that the body is well formed, matches the model's format, carries the entry ID and is not large. |
| 401    | The credential is missing or not accepted     | Check the API key, or sign in again.                                                                   |
| 403    | The caller may not invoke this model          | Check that the role of the user is allocated to the model.                                             |
| 404    | Nothing is at this address                    | Check that the model is active and synchronised, and that the URL is right.                            |
| 408    | A callback was not available                  | It was not ready in time, or has already been collected.                                               |
| 409    | This body has already been received           | Wait if the first send is still running, otherwise Regenerate and use a new key.                       |
| 422    | The Idempotency-Key was used for another body | Use a new key, or send the original body.                                                              |
| 429    | Too many requests                             | Wait for the time in the `Retry-After` header and send again.                                          |
| 503    | The platform cannot take the request just now | Wait and send again.                                                                                   |

{% comment %}SHOT id=models-test-request-unauthorized
     route=/models?path=EntityAnalysisModel:1,~test-request
     steps=open-tab:API key, send-test-request
     frame=page
     state=a test request sent with API key chosen and no key entered, answered 401 with its hint
     conveys=a refusal is shown as plainly as a success, with what to check
     alt=The Test request step with Authorization set to API key and no key entered, the Response card answered 401 Unauthorized with the hint to check the API key or sign in again{% endcomment %}

![The Test request step with Authorization set to API key and no key entered, the Response card answered 401 Unauthorized with the hint to check the API key or sign in again](models-test-request-unauthorized.png)

## Direct or relayed

The card takes the example body from the invoke example endpoint, `/api/EntityAnalysisModelInvokeExample/{model id}`,
which needs the same permission as the card.

By default the browser posts straight to the invoke endpoint of the host it is signed in to, and the server takes no part
in the send. Where the browser cannot reach that endpoint, for example where the user interface and the API are served by
different instances, two [environment variables](../../../Concepts/EnvironmentVariables/index.html) make the server relay
the request:

| Variable                    | Default | Meaning                                                                                    |
|-----------------------------|---------|--------------------------------------------------------------------------------------------|
| EnableModelTestRequestProxy | False   | True relays the POST and the callback GET through the server.                              |
| ModelTestRequestProxyStub   | null    | The front of the URL relayed to, for example `http://host:5002`; the usual path is added. |

With the relay on and no usable stub, the card says that it is not configured and Send is disabled. The stub must be an
`http` or `https` URL with no user name, query or fragment.

The relay sends only to the configured address, on a path the server builds from a model of the user's tenant. It
forwards the content type, the credential and the `Idempotency-Key` and nothing else, neither logs nor stores the
credential, does not follow redirects, gives up after 60 seconds, and shows at most 1 MB of a response. The requests
shown on the page are the invocation itself, at the relayed address, and not the call between the browser and the server.

The API instances receiving a relayed request must accept the host name of the stub in `AllowedHosts`. The cluster
Compose file sets the relay to the HAProxy API frontend and allows that name.
