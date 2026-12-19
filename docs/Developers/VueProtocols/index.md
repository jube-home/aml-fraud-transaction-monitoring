---
layout: default
title: Vue Protocols
nav_order: 5
has_children: true
parent: Developers
---

# Vue Protocols

This page sets out how the Vue interface obtains the client application, its types and its form descriptions from the
server, in the order in which it happens when a page is loaded, and names the code that does each part so that the page
can be read beside it. The rule throughout is that anything constant for a build is loaded once and kept: it is never
fetched again because a screen was opened, a tab regained focus or time passed.

## What is loaded once

| What                                                                                                                                      | Request                                               | Varies by                                               | How often it travels                                                                                     |
|-------------------------------------------------------------------------------------------------------------------------------------------|-------------------------------------------------------|---------------------------------------------------------|----------------------------------------------------------------------------------------------------------|
| The client application: one script of about 10 MB (about 2 MB compressed) and one stylesheet                                              | `/assets/index-<hash>.js`, `/assets/index-<hash>.css` | the build                                               | Once per build; afterwards no request at all.                                                            |
| The wire schema: every DTO as a positional list of fields, the route table of request bodies, the wire settings and a hash over all of it | `GET /api/WireSchema`                                 | the build and the wire settings                         | Once per build (about 63 KB compressed); on each later page load one conditional request answered `304`. |
| The decoders compiled from the same DTOs                                                                                                  | none: they are part of the script                     | the build                                               | Never on their own.                                                                                      |
| The form models: one description for every form area                                                                                      | `GET /api/FormModel`                                  | the build and the language                              | Once per build and language (about 60 KB compressed); on each later page load a `304`.                   |
| The grid models: the columns and filters of every read-only table the user may read                                                       | `GET /api/GridModel/All`                              | the build, the language and the permissions of the user | Once per build, language and set of permissions; on each later page load a `304`.                        |
| The dashboards: the registry, parameters and tiles of every dashboard the user may see, without any card value                            | `GET /api/VisualisationDashboard/All`                 | the tenant, what the user may see, and every edit       | Once per change; on each later page load a `304`.                                                        |

A session therefore makes four requests for types, models and dashboard configuration however many screens are opened,
and the same four, each answered `304`, when the page is loaded again. The first three are constant for a build. The
fourth is not: it is configuration that users edit, and is held as a first answer to be checked, as section 7 sets out.

Each `304` is the work of the browser's own HTTP cache, which is where these four answers are kept between page loads,
and of the entity tags set out on the [Wire Format](../../Concepts/API/WireFormat/index.html) page. With
`WireEnvelopeEncryption` set to True nothing but the wire schema is kept there, and the other three travel in full on
every page load.

## 1. The shell and the client application

The server sends the shell from `clientShell` in `Jube.App/Startup.cs` with `Cache-Control: no-cache`, and every file
under `/assets` with `public, max-age=31536000, immutable`, because the name of each carries a hash of its content.
Every other static file is sent `no-cache` with an `ETag`. Each asset is compressed once, to brotli and gzip, by
`Jube.App/Code/ClientAssetCompressor.cs` and served by `Jube.App/Middlewares/ClientPrecompressedAssetMiddleware.cs`.

The build is `Jube.App/Vue/vite.config.ts`, which writes one script (`inlineDynamicImports`), the build number in
`build-id.txt` and in the `jube-build-id` meta tag, and the service worker `sw.js` from
`Jube.App/Vue/src/serviceWorker/worker.ts`. After the first visit the worker answers every asset from
Cache Storage, and the shell when the server cannot, as the [Client Service Worker](ClientServiceWorker/index.html) page sets out. The entry is
`Jube.App/Vue/src/main.ts`.

Guarded by `Jube.Tests/Security/PenTest/PenTestStaticAndSwaggerTests.cs` (hashed files immutable, every other file
revalidated) and `Jube.Tests/Code/ClientPrecompressedAssetMiddlewareTests.cs`.

## 2. Who is signed in

The router guard in `Jube.App/Vue/src/router/index.ts` asks `GET /api/Me` through `meQueryOptions` in
`Jube.App/Vue/src/auth/me.ts`, kept for five minutes under the key `me`. This is session data, not a type, and is the
only thing asked before a screen is chosen.

## 3. The wire schema

The server holds one `WireTypeRegistry` (`Jube.App/Wire/WireTypeRegistry.cs`), built by reflection over the DTOs and the
endpoints. `Jube.App/Endpoints/Query/WireSchemaEndpoints.cs` serves it at `GET /api/WireSchema` with the schema hash as
`ETag` and `Cache-Control: private, no-cache`, and answers a request carrying that tag in `If-None-Match` with
`304 Not Modified`. There is no other route for types.

In the interface every call goes through `useApi` in `Jube.App/Vue/src/api/useApi.ts`, which awaits `loadWireSchema` in
`Jube.App/Vue/src/api/wire.ts` before the first authenticated call. That function makes one request, with the cache mode
`no-cache` so that the browser revalidates its stored copy, and keeps the answer in one module variable for the life of
the page; every later call returns it without a request. It is kept there, and not in the query cache, because `useApi`
itself needs it to read any response. A response is written against a schema named in its `X-Wire-Schema` header; if
that names a hash other than the one held, which can only happen while a new build is being rolled out, the schema is
fetched once more.

Request bodies are encoded, and columnar JSON is read, from the schema by `encodeWire` and `decodeColumnarJson` in the
same module, as the [Wire Format](../../Concepts/API/WireFormat/index.html) page describes for the format itself.

Guarded by `Jube.App/Vue/src/api/__tests__/wire.spec.ts` (one request however many calls, none for an encode, one more
on a new hash) and `Jube.Tests/Security/PenTest/PenTestWireSchemaTests.cs` (the tag, the `304`, never immutable).

## 4. The compiled decoders

When `Jube.App` is built, the target `GenerateWireDecoders` in `Jube.App/Jube.App.csproj` runs
`dotnet Jube.App.dll --wire-generate`, handled by `Jube.App/Wire/WireGeneration.cs` and written by
`Jube.App/Wire/WireTypeScriptGenerator.cs` into `Jube.App/Vue/src/generated/wire.generated.ts` and
`Jube.App/Vue/src/generated/wireTypes.generated.json`. Neither is edited by hand; `--wire-check` fails when they are
stale. The first holds one decoder for each type, stamped with a hash of the types it was compiled from; the second is
the record of those field lists, which the tests read and the interface does not.

The decoders are not a second source of types. `setWireSchema` in `Jube.App/Vue/src/api/wire.ts` uses them only when
their stamp equals the `typesHash` of the schema the server has just sent and `WireGeneratedDecoders` is not `False`;
otherwise every response is decoded by walking the schema, which is slower and never wrong.

Guarded by `Jube.Tests/App/Wire/WireGenerationTests.cs`, `Jube.Tests/App/Wire/WireGeneratedDecodersTests.cs` and
`Jube.App/Vue/src/api/__tests__/wireGenerated.spec.ts`.

## 5. The form models

The server holds one `FormModelRegistry` (`Jube.Service/Query/FormModel/FormModelRegistry.cs`), derived at start from
the DTOs decorated with `[FormEndpoint]`, their validators and the resources,
as [Service Layer](../ServiceLayer/index.html) sets out. `GetAllLocalised` builds the list for a language once and
stamps it with a hash, and `Jube.App/Endpoints/Query/FormModelEndpoints.cs` serves it at `GET /api/FormModel` with that
hash and the wire schema hash together as `ETag`, `Cache-Control: private, no-cache` and `Vary: Accept, Accept-Language`,
answering `304` to a matching `If-None-Match`, so that a cached list is never read against a schema it was not written
with. The list does not depend on the user.

In the interface the only fetcher is `formModelApi.models` in `Jube.App/Vue/src/formModel/api.ts` and the only callers
are the composables in `Jube.App/Vue/src/formModel/useFormModels.ts`: `useFormModels()` for every area and
`useFormModel(area)` for one. A screen never fetches a model itself. The list is fetched ahead, once the shell is ready
and the platform is known not to be held, by `Jube.App/Vue/src/api/useTypeModelPrefetch.ts`. An area the server does not describe is reported as
not found through the usual alert; there is no fallback.

Guarded by `Jube.App/Vue/src/formModel/__tests__/useFormModels.spec.ts` (two mounts, ten minutes and a window focus make
one request), `Jube.App/Vue/e2e/typeModel.spec.ts` (a walk of screens makes one request, and one more after a reload)
and `Jube.Tests/Security/PenTest/PenTestFormModelTests.cs` (the tag per language, the `304`).

## 6. The grid models

`GET /api/GridModel/{area}` is served by `Jube.App/Endpoints/Query/GridModelEndpoints.cs` from
`Jube.Service/Query/GridModel/GridModelRegistry.cs` after the permission of the caller for that table has been checked.
The interface asks through `useGridModel(area)` in
`Jube.App/Vue/src/gridModel/useGridModel.ts` and keeps the answer in the same way as a form model. Once the shell is
ready, every area the caller is permitted is fetched ahead in one request, `GET /api/GridModel/All`, which carries an
`ETag` over the list, the language and the wire schema and is answered `304` while none of them has changed, so that the
first visit to a screen does not wait upon its model.

The request for one area remains for a screen that is opened before the fetch ahead has answered, and for an area that
is not in the list. The list is worked out from the permissions of the caller before the tag is compared, hence a tag
kept from one user is answered `304` to another only where both are permitted the same areas. Each model of the list is
placed in the cache under the key of its own area by `prefetchGridModels`, and is dropped if the language was changed,
or the user signed out, while the request was in flight.

Guarded by `Jube.App/Vue/src/gridModel/__tests__/prefetchGridModels.spec.ts`,
`Jube.Tests/Service/Query/GridModel/GridModelSetTests.cs` and `Jube.Tests/Security/PenTest/PenTestGridModelAllTests.cs`
(each user receives exactly the areas they may read, and a tag for one set is never answered `304` for another).

## 7. The dashboards

A dashboard is read from three places: its registry, its parameters and its tiles. `GET /api/VisualisationDashboard/All`
returns all three for every active dashboard of the tenant that the caller may see, in one answer, so that the first
dashboard opened does not wait upon three requests in turn. It is served by
`Jube.App/Endpoints/Query/VisualisationDashboardEndpoints.cs` from
`Jube.Service/Query/VisualisationDashboard/VisualisationDashboardService.cs`, which calls the same three services as
the requests it stands in for, and so applies the same permissions, the same tenant and the same visibility. No card
value is part of it: the data of a tile is asked for when the tile is shown.

Its `ETag` is a SHA-256 of what is returned together with the wire schema hash, sent with
`Cache-Control: private, no-cache` and `Vary: Accept, Accept-Language`. As the tag is taken from the content, it changes
with any edit to a dashboard and is the same for two callers only where they are returned the same dashboards. The
server reads and hashes the dashboards for every request, so a `304` saves the transfer and not the reading.

Once the shell is ready `useDashboardPrefetch` in `Jube.App/Vue/src/dashboard/prefetchDashboards.ts` makes the request
and places each part in the query cache under the key the dashboard itself reads (`queryKeys.visualisationRegistry`,
`queryKeys.visualisationParameters` and `queryKeys.visualisationTiles`). Unlike a type or a model, each is placed there
as already stale and is never placed over something a dashboard has loaded for itself: a dashboard that is opened draws
at once from what was placed, and reads its three parts from the server again behind it. The fetch ahead therefore
removes the wait before the first drawing and not the requests, and what a user is shown is never older than the
moment the dashboard was opened. A user without permission for dashboards is refused the request, which is ignored.

Guarded by `Jube.App/Vue/src/dashboard/__tests__/prefetchDashboards.spec.ts` and
`Jube.Tests/Security/PenTest/PenTestVisualisationDashboardAllTests.cs` (an anonymous caller and a caller without the
permission receive nothing, another tenant never receives the same dashboards, a matching tag is answered `304` and
stays private).

## 8. The cache and what replaces it

Form models and grid models are held in the query cache under one key family, `typeModel`, declared in
`Jube.App/Vue/src/api/queryKeys.ts` (`queryKeys.formModels` and `queryKeys.gridModel`, each ending in the language),
with the one policy in `Jube.App/Vue/src/api/typeModelCache.ts`: never stale, never collected, not fetched again on
mount, on focus or on reconnection. Nothing is kept in a store, in local storage, in Cache Storage or in a cookie; what
outlives the page is the copy the browser's own HTTP cache keeps of the four answers named at the head of this page,
which the browser never uses without asking the server whether it is current.

What is held is replaced by these events and by nothing else:

| Event                                | Effect                                                                   | Code                                                                               |
|--------------------------------------|--------------------------------------------------------------------------|------------------------------------------------------------------------------------|
| The language is changed              | the form models are asked for in the new language; the old ones are kept | `Jube.App/Vue/src/api/language.ts`, read by the keys                               |
| The page is loaded again             | four conditional requests, each answered `304`                           | the browser's HTTP cache and the `ETag`                                            |
| A response names another schema hash | the schema is fetched once more                                          | `loadWireSchema` in `Jube.App/Vue/src/api/wire.ts`                                 |
| The user signs out                   | the query cache is emptied                                               | `Jube.App/Vue/src/auth/session.ts`                                                 |
| A new build is deployed              | the event stream sends the build number; the tab then reloads itself     | `Jube.App/Vue/src/events/appEvents.ts`, `Jube.App/Vue/src/events/clientVersion.ts` |

The reload for a new build is not immediate: the next screen the user opens is loaded as a full page, and further
reloads follow only if that page is still of the older build, as
the [Client Service Worker](ClientServiceWorker/index.html) page sets out.

Record data is a different matter: it is kept for thirty seconds by default (`Jube.App/Vue/src/api/queryClient.ts`) and
replaced when the record is saved or when the event stream reports a change to its area. A change to a case, or to
something belonging to a case, names the case it belongs to, and only what that change affects is read again
(`Jube.App/Vue/src/cases/caseKeys.ts`); returning to a tab reads nothing again of itself. Where the browser supports it,
the tabs of one browser share a single connection to each event stream, one tab holding the connection and passing
events to the others (`Jube.App/Vue/src/events/sharedStream.ts`). A record opened from a list is read through the same
cache by `useRecordForm` in `Jube.App/Vue/src/formModel/useRecordForm.ts`, under `queryKeys.formRecord`, so the page
that shows it after the list reads it from the cache and not from the server a second time; a read after a save, or
after a change reported by the event stream, always goes to the server. The approval status of a record is likewise one
cached read under `queryKeys.approvalStatus`, shared by the approval panel and by the model story, which shows it as a
fact on the beat of the record. This is guarded by
`Jube.App/Vue/src/components/__tests__/OpeningARecordFromAList.spec.ts` and
`Jube.App/Vue/src/formModel/__tests__/useRecordForm.spec.ts`.

Guarded by `Jube.App/Vue/src/api/__tests__/typeModelGuard.spec.ts`, which fails if a route for a model, the fetcher, the
cache policy or the key family is named anywhere but in the modules above, and by
`Jube.App/Vue/src/api/__tests__/typeModelCache.spec.ts`.

## Adding a DTO, a field or a screen

Nothing in the mechanism is touched. A new DTO, or a new member with its `[Key]`, changes the schema and its hash when
`Jube.App` is built, and the same build regenerates the decoders. A form area is a DTO decorated with `[FormEndpoint]`
and its field attributes; it appears in `GET /api/FormModel` without any change to the interface. A new screen calls
`useFormModel`, `useFormModels` or `useGridModel`.

## To see it

Open the Network tab of the browser, filter on `WireSchema`, `FormModel`, `GridModel/All` and
`VisualisationDashboard/All`, and move between Models, a model, its
cards, Cases and Administration: one line for each, however long the session. Reload the page: each appears once more
with status `304` and a transferred size of about a kilobyte, and the script under `/assets` shows `(ServiceWorker)`.

## What is not generated

The TypeScript types of the interface are written by hand beside the DTOs they mirror (for example
`Jube.App/Vue/src/formModel/types.ts`); the build generates decoders and not types, so a change to a DTO that a screen
reads is followed by hand in the type that screen uses.
