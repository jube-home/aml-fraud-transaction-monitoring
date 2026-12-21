---
layout: default
title: Wire Format
nav_order: 6
parent: API and Ingestion
grand_parent: Concepts
---

# Wire Format

The browser user interface does not, by default, speak plain JSON to the Jube API. It instead negotiates a compact wire
format, being MessagePack, to which compression and a second layer of encryption may be added. The format is negotiated
by the caller, which is to say that a caller not asking for it (a script, the Swagger page, an integration) is always
served JSON, whatever the settings below. The `/api/invoke` endpoints write their responses as JSON directly and are
never transcoded, henceforth the public API remains JSON, as described
in [HTTP API Concepts](../HTTPAPIConcepts/index.html).

The mechanism is a filter applied at the root of the API, which transcodes a successful response to the format asked
for, together with middleware which transcodes a MessagePack request body to the equivalent JSON before it reaches the
endpoint. It follows that no endpoint is aware of the wire format, and that the data rides the serialisation alone.

## What each layer is for

The wire is several layers, each of which may be turned off, and each of which is set out below with the reason for it,
what it costs and where it stops. None of them is an access control: authentication, permissions, tenancy, the
antiforgery token and validation are decided by the endpoint and its service exactly as they are for a JSON caller.

| Layer                                  | Why it exists                                                                                                   | What it costs                                                                                                             | Where it stops                                                                                                        |
|----------------------------------------|-----------------------------------------------------------------------------------------------------------------|---------------------------------------------------------------------------------------------------------------------------|-----------------------------------------------------------------------------------------------------------------------|
| MessagePack responses                  | A record is written as a positional list, so no field name travels and the browser reads binary numbers and dates. | The browser cannot read a response without the wire schema, and a decoder is needed to turn positions back into names.    | It is a saving of size and of decoding time and nothing else. A device that inspects JSON cannot read it.             |
| MessagePack request bodies             | The interface writes in the format it reads.                                                                    | The route table and `Defaults` of the schema, the `X-Wire-Schema` check and one conversion to JSON on the server.         | The endpoint still binds JSON, so the body is parsed twice. A caller sending JSON is unaffected.                      |
| Columnar rows                          | A list of rows whose columns are only known when it is read names each column once and not once for every row.  | A second shape of the same data, which the browser turns back into rows.                                                  | Only `List<Dictionary<string, T>>` members; a packed request holds at most 1,000,000 rows.                                                   |
| The wire schema and its hash           | The positional layout is only safe when both sides hold the same one.                                           | One request for each page load, and a refusal with one repeat when the two differ.                                        | The hash detects a difference; it is not a signature and proves nothing about who sent the schema.                    |
| The compiled decoders                  | Decoding a long list by walking the schema is slow.                                                             | A step of the build, and a second way of decoding which must agree with the first.                                        | Used only when their hash equals that of the server; otherwise the schema is walked.                                  |
| Entity tags on the bundles             | What is constant for a build, a language or a set of permissions need not travel on every page load.            | The browser keeps the answers in its own HTTP cache, upon the disk of the workstation.                                    | Turned off entirely by envelope encryption.                                                                           |
| HTTP compression                       | Every response is smaller.                                                                                      | Processor time for each response, and the length of a compressed response says something of its content.                  | Does nothing for a sealed response.                                                                                   |
| LZ4 inside MessagePack                 | A sealed response cannot be compressed by HTTP, so it is compressed before it is sealed.                        | A decompressor in the browser.                                                                                            | MessagePack responses of 1,024 bytes or more only.                                                                    |
| Envelope encryption                    | A device that ends TLS before Jube, and keeps what passes, keeps only ciphertext for the bodies.                | An RSA operation and a call to the cache for every request, every response held in memory, and no HTTP caching.           | The bodies alone, and against a device that observes alone; see [Envelope encryption](#envelope-encryption) below.    |

An installation that wishes its own inspection devices to read the traffic of the interface sets
`WireSerialisationMode` to `Json` and leaves `WireEnvelopeEncryption` at `False`, whereupon every request and response
of the interface is JSON, rows being columnar JSON, and of the layers above only the wire schema, the columnar rows, the
entity tags and HTTP compression remain in use.

## Negotiation

The browser sends `Accept: application/x-msgpack, application/vnd.jube.columnar+json;q=0.95, application/json;q=0.9` on
every authenticated call, and `Accept-Language` set to the interface language (`en`, `pl`, `ar`, `ka`, `id`, `sv`, `ur`,
`hi`, `fr` or `es`). Anonymous calls, such as sign-in, are always JSON.

| Setting                                           | Default           | Effect                                                                                                                                                                             |
|---------------------------------------------------|-------------------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `WireSerialisationMode`                           | `MessagePack`     | `Json`, `Mixed` or `MessagePack`. The server enforces it: in `Json` and `Mixed` a MessagePack request body is refused with 415.                                                                |
| `WireMessagePackCompression`                      | `None`            | `Lz4` is optional: responses of 1,024 bytes or more are then one LZ4 block, named in `X-Wire-Compression`. Request bodies are never decompressed: a compressed request is refused. |
| `WireGeneratedDecoders`                           | `True`            | The decoders compiled into the client application are used when their hash equals the server's types hash; `False` always decodes from the schema.                                 |
| `WireEnvelopeEncryption`                          | `False`           | Per-request AES-256-GCM key wrapped with RSA-OAEP-SHA256, bound to method, URL and timestamp.                                                                                      |
| `WireHttpCompression`, `WireHttpCompressionLevel` | `Gzip`, `Fastest` | HTTP compression of the responses the LZ4 setting does not cover.                                                                                                                  |

In the `Mixed` mode only those responses that carry rows are written as MessagePack, with all else remaining JSON. A
caller asking for `application/vnd.jube.columnar+json` is served such row-carrying responses as columnar JSON where
MessagePack is not served.

The full text of each setting is on the [Environment Variables](../../EnvironmentVariables/index.html) page.

## The wire schema

`GET /api/WireSchema` (authenticated) returns every payload type with its positional field list, the route table that
says which request bodies are written as MessagePack, the values of request members that are left out (`Defaults`), a
hash and, when encryption is on, the public key. The response header `X-Wire-Schema` carries the hash against which a
MessagePack response was written, and `X-Wire-Shape` names its type. How the interface loads the schema once, how the
compiled decoders and the form models are loaded, and what replaces them, is set out on
the [Vue Protocols](../../../Developers/VueProtocols/index.html) page and not repeated here.

The hash is the first sixteen hexadecimal characters of a SHA-256 over the serialisation mode, the generated decoders
setting, the encryption setting and its public key, the types, the routes and the defaults. The LZ4 setting is not part
of it, since a compressed response names its compression in a header of its own. The hash exists to detect that two
sides hold different layouts, and is not a secret, a signature or a credential.

The schema is the same for every signed-in user whatever their permissions, and describes the name and members of every
payload type and the route of every request body. It holds no row of any tenant. It is not treated as confidential,
as the same names are to be found in the script of the client application, which is served to anyone.

A packed request body which names no schema in `X-Wire-Schema` is not checked against the layout of the server, and is
read by position as it stands. The interface always names the schema; a caller that packs bodies of its own accord and
leaves the header out carries that risk itself, and is better served by sending JSON, which is read by name.

## Rows

A member that is a list of rows keyed by column name (`List<Dictionary<string, T>>`), which is how the result of a
query whose columns are not known in advance is carried, is written column by column: the count of rows, the names of
the columns once, one list of cells for each column, the cells that were absent from a row as distinct from null, and
the rows that were themselves null. In MessagePack this is a list of those five parts, and in columnar JSON an object of
`count`, `keys`, `columns`, `missing` and `nulls`. The browser turns either back into the rows the endpoint returned.
Every other member, including a list of typed records, is written record by record.

## Compression

There are two compressions and a response is given at most one of them. `WireHttpCompression` is the compression of
HTTP, applied by the server to whatever the browser says it accepts, and decoded by the browser itself.
`WireMessagePackCompression` set to `Lz4` compresses a MessagePack response of 1,024 bytes or more as one LZ4 block
before anything else is done to it, and HTTP compression then leaves MessagePack alone. The second exists for one case
only, which is envelope encryption, as ciphertext does not compress and a sealed response would otherwise travel at its
full size. The browser refuses a block which declares more than 256 MB when inflated. Request bodies are never
compressed.

HTTP compression is applied over HTTPS. The length of a compressed response depends upon its content, which is the
basis of the BREACH family of attacks upon a response that holds both a secret and text chosen by an attacker. Setting
`WireHttpCompression` to `None` removes that at the price of larger responses.

## Envelope encryption

`WireEnvelopeEncryption` seals the body of a request and of its response inside TLS. For each request the browser makes
a fresh AES-256 key, seals the body with AES-GCM, wraps the key with the RSA public key that came with the wire schema
(RSA-OAEP with SHA-256) and sends the wrapped key in `X-Wire-Key` and the time in `X-Wire-Time`. The server unwraps the
key, opens the body, runs the request as it would any other, and seals the response with the same key. The sealed body
of a request is bound to its method, its path and query, the time and the type of the body within, and that of a
response to the time, the status and the type within, so that a body cannot be moved to another request.

**What it is for.** Where TLS is ended by a load balancer, a reverse proxy or an inspection device before the request
reaches Jube, that device sees every body in the clear and may log or keep it. With the envelope it sees, and so keeps,
ciphertext for the bodies. That is the whole of the claim.

**What it is not.** It is not a replacement for TLS and adds nothing against an attacker who can alter the traffic:

* The public key reaches the browser in the wire schema, and the script that does the sealing reaches it from the same
  server, both over the TLS connection the envelope is meant to supplement. Whoever can alter that connection can
  replace either.
* The server does not demand the envelope. An authenticated request without `X-Wire-Key` is answered in the clear, as
  it must be for scripts and integrations, and the browser reads an answer in the clear to a sealed request. The
  envelope is therefore a property of the traffic of the interface and not something the server enforces upon a caller.
* The session cookie, the antiforgery token, every other header, the path and the query string are not sealed. A query
  string may hold a search term or an account identifier. A device that sees the cookie holds the session for as long
  as the session lasts, and may ask for any response without the envelope.
* Sign-in, file uploads, downloads and event streams are not sealed, which includes the password at sign-in (for which
  see `PasswordAsymmetricEncryption`) and whatever is exported as a file.
* The headers `X-Wire-Shape`, `X-Wire-Schema`, `X-Wire-Compression` and `X-Wire-Inner` of a sealed response travel in
  the clear, and of these only the last is bound to the sealed body.
* There is no forward secrecy. One RSA key, held by every node as an Environment Variable, unwraps the key of every
  request, so that whoever obtains it can open every sealed body recorded before or after.
* The firewalls and data loss prevention of the installation can no longer read a body. The firewall within Jube is not
  affected, as the body is opened before it.

**What it costs.** Each sealed request is one RSA private key operation and one write to the Resp cache, where the
fingerprint of the wrapped key is held for ten minutes so that the same envelope is refused if it is sent again to any
node; when the cache cannot be reached the request is refused with 503, hence the interface depends upon the cache for
every call while encryption is on. The time of a request must be within five minutes of the clock of the server. The
whole of a sealed request and of its response is held in memory, a sealed request must declare its length, and a sealed
event stream would arrive only when it ended, which is why the interface does not seal streams. A sealed response is
sent `Cache-Control: no-store` without an `ETag`, hence nothing set out under
[Conditional requests](#conditional-requests-and-what-the-browser-keeps) applies while encryption is on, other than to
the wire schema itself, which the interface fetches unsealed. HTTP compression does nothing for a sealed response,
which is the reason for the LZ4 setting. A proxy which rewrites the path or the query string of a request breaks the
binding of a sealed body to its address, and every such request is then refused with 400.

**Operating it.** The limits below are those of the current build and are to be weighed before the setting is turned on:

* A refused envelope is answered with no body: 415 when the request key cannot be unwrapped, and 400 when the headers,
  the time or the body are at fault or the envelope is a repeat. Each refusal is written to the application log as a
  warning with the reason, the user, the method and the caller's address, and not to an audit table.
* The request rate limit is applied before the envelope is opened, so it bounds the number of RSA operations.
* A repeat is refused for reads as much as for writes, although only a repeated write could do harm. The check also
  gives no protection against a holder of the session, who can write a new request without any envelope.
* After the key pair is changed a tab is answered 415, loads the wire schema again and sends the request once more
  under the new public key. Nodes that are given different key pairs refuse one another's requests, so all nodes are to
  hold one pair.
* An open tab learns that the setting has been turned on only when it next loads the wire schema, and sends in the
  clear until then, which the server accepts.

## Conditional requests and what the browser keeps

Four answers are the same from one page load to the next and are sent with an `ETag` and
`Cache-Control: private, no-cache`, which is to say that the browser keeps them in its own HTTP cache, that no shared
cache may, and that the browser asks whether its copy is current every time and never uses it unasked. A request whose
`If-None-Match` names the current tag is answered `304 Not Modified` with no body.

| Request                               | The tag is made from                                                                   | The answer differs by                                  |
|---------------------------------------|----------------------------------------------------------------------------------------|--------------------------------------------------------|
| `GET /api/WireSchema`                 | the schema hash                                                                        | the build and the wire settings                        |
| `GET /api/FormModel`                  | a hash of the form models in the language asked for, and the schema hash               | the build and the language                             |
| `GET /api/GridModel/All`              | a hash of the language and of the grid models the caller may read, and the schema hash | the build, the language and the permissions            |
| `GET /api/VisualisationDashboard/All` | a SHA-256 of the dashboards returned, and the schema hash                              | the tenant, what the caller may see, and every edit    |

The schema hash is part of each tag so that a body written against one layout is never taken as current by a server
holding another. The caller is authenticated, and what it may see is worked out, before the tag is compared, hence a tag
learned by one user is answered `304` to another only where the server would have sent that other user the very same
bytes. The tag is the same whichever representation is sent (JSON, MessagePack or either compressed), the
representations being kept apart by `Vary: Accept, Accept-Language`, and the comparison is the weak comparison of HTTP.

A `304` saves the transfer and not the work: the server reads and hashes the dashboards for every such request, and
works out the permissions of the caller for the grid models, before it can say that nothing has changed.

It follows that these four answers lie in the HTTP cache of the browser profile after the user has signed out. The first
three describe shapes alone. The fourth is configuration of the tenant: the names, parameters and layout of its
dashboards and the definition of each tile, including the text of the query behind it. Another user of the same browser
profile is not served it by the interface, as the server decides afresh each time, but it is upon the disk. An
installation for which that is not acceptable may turn on envelope encryption, which stores nothing, or clear the cache
of the browser by policy.

## Errors

A MessagePack response is only used for a successful (2xx) body. An error is always JSON, even when MessagePack was
asked for, so that the interface can read its reasons; where the request was sealed, the error of the endpoint is sealed
too. The interface turns an error into text in the
following order: field errors (`errors` as a list of `propertyName` and `errorMessage`, or as a map of field to
messages), then `reasons`, then `message`, then its own translated fallback from the `errors` group (`unexpected`,
`forbidden`, `conflict`, `network`, `notFound`, `server`).

| HTTP status     | Interface meaning                         | Retried                 |
|-----------------|-------------------------------------------|-------------------------|
| 0 (no response) | network                                   | reads up to three times |
| 401             | unauthorized: the user is sent to sign in | no                      |
| 403             | forbidden                                 | no                      |
| 404             | notFound                                  | no                      |
| 409             | conflict (the record changed)             | no                      |
| 412             | the record changed, or the wire schema did | once, for the schema   |
| 400, 422        | validation                                | no                      |
| other           | server                                    | reads up to three times |

A packed request names the schema it was written against in `X-Wire-Schema`. A server holding another schema answers 412
before the body is decoded, naming its own in the same header to an authenticated caller, whereupon the interface loads
the schema again, encodes the body afresh and sends it once more. A 415 to a packed or sealed request is treated in the
same way, as the serialisation mode or the encryption setting will have changed. Nothing has been written in either case.

Writes are otherwise never retried.

A sealed response is sent `Cache-Control: no-store` and without an `ETag`, since a stored copy could be opened by no
later request, and the conditional headers of a sealed request are ignored.

## While a build is being replaced

Two nodes on different builds hold different schemas, and neither reads the layout of the other. Where the load
balancer does not keep a browser upon one node the following holds until every node is on the new build:

* A packed write that reaches a node holding another schema is refused with 412 before anything is decoded, and the
  interface loads the schema and sends it once more. If that also reaches a node holding another schema the write
  fails, and is shown as a conflict; nothing was written.
* A MessagePack read names the schema it was written against. If the interface holds another it loads the schema once,
  and if what it is then given still differs the read fails. A read is never decoded against a layout other than the
  one it names.
* A body in JSON is read by name and is accepted by either node.
* The entity tags of the form models, the grid models and the dashboards end in the schema hash, so a copy kept from
  one node is never confirmed as current by the other.

A tab that is open across the change is told the new build number by the event stream, loads the next screen the user
opens as a full page, and reloads itself until it runs that build or has made five attempts, as set out on
the [Client Service Worker](../../../Developers/VueProtocols/ClientServiceWorker/index.html) page. It follows
that the change is cleanest where a browser is kept upon one node while it lasts, or where the nodes are replaced
together.

## Language

The language picked by the user in the interface is sent as `Accept-Language`. The server maps it to a resource culture
from `en`, `pl`, `ar`, `ka`, `id`, `sv`, `ur`, `hi`, `fr` and `es`, and falls back to English for anything else (for
example `de`), while the formatting culture stays English whatever is asked. Validation messages, form labels and tool
text come from the server in that language.

## Hardening

A MessagePack body is deserialised with the untrusted-data security of MessagePack and a maximum object-graph depth of
64, converted to the equivalent JSON, and only then passes the same null-literal check,
the [Web Application Firewall](../../WebApplicationFirewall/index.html) and the validators as a JSON body. It follows
that the same attack in JSON and in MessagePack is given the same verdict.

Malformed MessagePack is answered 400, never 500, and so is a body that holds NaN or Infinity, and a MessagePack body to
an endpoint that does not take a body is answered 415. An explicit null in a member that cannot be null (a number, a
boolean, a date, a Guid or a character) is sent by the browser as nil and refused with 400, as it is in JSON; a member
that is left out takes the value the server gives it when nothing is sent, as it does in JSON. The browser learns those
values from the `Defaults` member of the wire schema, which lists, for each request type, the members whose value is not
simply the default of their type.

With encryption on, a clock difference of more than five minutes between the stamp of a request and the server is
refused, though the browser stamps each request with the time the server reported in the Date header of its last
response, so a workstation whose own clock is wrong still works, and only a server whose own clock is wrong does not, a
repeated request is refused by every node (the fingerprint of the wrapped key being held in the cache for ten minutes),
a cache failure refuses the request with 503 and no body, and is not reported as a replay, an unauthenticated caller
never causes a decryption attempt, and a sealed body must declare its length (at most 64 MB, or the larger limit of an endpoint that sets one, and never
more than the web server accepts) and an inner type of JSON or MessagePack.

A columnar row set in a packed request body is limited to 1,000,000 rows.

The opening of a sealed body and the conversion of a MessagePack body take place after authentication and before the
firewall, so that it sees the body as JSON, and after the request rate limit. The opening is attempted for
authenticated callers alone; the conversion is attempted for any caller the endpoint admits, within the limit upon the
size of a body set out below.

No limit of its own is set upon the size of a request body in general, henceforth the default of ASP.NET, of about 28.6
MB, applies to the endpoints that do not set one for themselves. A proxy or load balancer in front of Kestrel may impose
a smaller limit, and it is then the smallest limit of every layer between the caller and the application that applies.

## Regenerating the decoders

`Jube.App/Vue/src/generated/wire.generated.ts` and `wireTypes.generated.json` are generated from the DTOs when
`Jube.App` is built, by the `GenerateWireDecoders` target of the project, which may be skipped with
`-p:WireGenerate=false`, and are never to be edited by hand.
The [Vue Protocols](../../../Developers/VueProtocols/index.html) page describes the generator and when the decoders are
used.
