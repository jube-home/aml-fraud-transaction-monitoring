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

## Negotiation

The browser sends `Accept: application/x-msgpack, application/vnd.jube.columnar+json;q=0.95, application/json;q=0.9` on
every authenticated call, and `Accept-Language` set to the interface language (`en`, `pl`, `ar`, `ka`, `id`, `sv`, `ur`,
`hi`, `fr` or `es`). Anonymous calls, such as sign-in, are always JSON.

| Setting                                           | Default           | Effect                                                                                                                                                                             |
|---------------------------------------------------|-------------------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `WireSerialisationMode`                           | `MessagePack`     | `Json`, `Mixed` or `MessagePack`. The server enforces it: in `Json` a MessagePack request body is refused with 415.                                                                |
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

## Errors

A MessagePack response is only used for a successful (2xx) body. An error always comes back as JSON, even when
MessagePack was asked for, so that the interface can read its reasons. The interface turns an error into text in the
following order: field errors (`errors` as a list of `propertyName` and `errorMessage`, or as a map of field to
messages), then `reasons`, then `message`, then its own translated fallback from the `errors` group (`unexpected`,
`forbidden`, `conflict`, `network`, `notFound`, `server`).

| HTTP status     | Interface meaning                         | Retried                 |
|-----------------|-------------------------------------------|-------------------------|
| 0 (no response) | network                                   | reads up to three times |
| 401             | unauthorized: the user is sent to sign in | no                      |
| 403             | forbidden                                 | no                      |
| 404             | notFound                                  | no                      |
| 409, 412        | conflict (the record changed)             | no                      |
| 400, 422        | validation                                | no                      |
| other           | server                                    | reads up to three times |

Writes are never retried.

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
never causes a decryption attempt, and a sealed body must declare its length (at most 64 MB) and an inner type of JSON
or MessagePack.

Columnar row sets are limited to 1,000,000 rows.

No limit of its own is set upon the size of a request body in general, henceforth the default of ASP.NET, of about 28.6
MB, applies to the endpoints that do not set one for themselves. A proxy or load balancer in front of Kestrel may impose
a smaller limit, and it is then the smallest limit of every layer between the caller and the application that applies.

## Regenerating the decoders

`Jube.App/Vue/src/generated/wire.generated.ts` and `wireTypes.generated.json` are generated from the DTOs when
`Jube.App` is built, by the `GenerateWireDecoders` target of the project, which may be skipped with
`-p:WireGenerate=false`, and are never to be edited by hand.
The [Vue Protocols](../../../Developers/VueProtocols/index.html) page describes the generator and when the decoders are
used.
