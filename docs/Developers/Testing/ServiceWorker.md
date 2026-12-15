---
layout: default
title: Client Service Worker Tests
nav_order: 31
parent: Testing
grand_parent: Developers
---

# Client Service Worker

The tests of the client service worker described in Concepts, Client Service Worker. The pure decisions of the worker
are Vitest specs under `Jube.App/Vue/src/serviceWorker/__tests__`, run by `npm run test:unit`. The behaviour in a real
browser is a Playwright spec, `Jube.App/Vue/e2e-sw/serviceWorker.spec.ts`, run by `npm run test:sw` from `Jube.App/Vue`:
it builds two builds into `test-results/sw-builds`, serves them with `scripts/serveBuild.mjs` using the same cache
headers, compression and shell behaviour as the server, and drives Chromium against `http://localhost:4179`. It is left
out of the default `npm run test:e2e` run. These specs are hand-written rows and are not checked by
`TestDocumentationTests`.

## routing.spec.ts (Vitest)

| Test                                                                           | Verifies                                                                                              |
|--------------------------------------------------------------------------------|-------------------------------------------------------------------------------------------------------|
| serves the shell for a navigation to any client route                          | A navigation to the root or any client route is answered with the shell.                              |
| serves anything under assets cache first so lazy files are stored on first use | A request under `/assets` is cache first even when it is not in the manifest.                         |
| serves a precached vendor file cache first                                     | A file named in the manifest is cache first.                                                          |
| never touches a POST, PUT, DELETE, PATCH                                       | Every non GET method is left to the network.                                                          |
| bypasses the API, Swagger and hub paths                                        | `/api`, `/swagger` and `/hubs` are never answered or stored, for navigations as well as subresources. |
| bypasses the worker script and the build id probe                              | `/sw.js` and `/build-id.txt` always go to the network.                                                |
| bypasses other origins and range requests                                      | A request to another origin or carrying a Range header is left alone.                                 |
| bypasses an unknown subresource that is neither an asset nor precached         | A file outside the assets and the manifest is not cached.                                             |
| treats the method case insensitively                                           | `get` is handled as `GET`.                                                                            |

## precacheManifest.spec.ts (Vitest)

| Test                                                                                 | Verifies                                                                                                                    |
|--------------------------------------------------------------------------------------|-----------------------------------------------------------------------------------------------------------------------------|
| roots a bundle file name                                                             | A bundle file name becomes an absolute URL path.                                                                            |
| takes the entry bundle, stylesheet, worker script and vendor files                   | The manifest holds the entry script and stylesheet, the map worker, the vendor files, the chart stylesheet and the favicon. |
| takes only the latin and diagram fonts eagerly and leaves other scripts to first use | Only Latin and diagram woff2 fonts are precached; legacy woff files, other scripts and SVG are not.                         |
| never takes the shell, the build id, the worker itself or unrelated images           | `index.html`, `build-id.txt`, `sw.js` and images outside the list are excluded.                                             |
| is sorted and free of duplicates                                                     | The manifest is deterministic.                                                                                              |
| accepts the shell of the same build                                                  | The shell check passes when the meta tag matches the build identifier.                                                      |
| rejects a shell of another build or without the marker                               | A shell of another build, or one with no marker, is rejected.                                                               |
| stores only a complete same origin response                                          | Only a 200, non opaque response without `Vary: *` is stored.                                                                |

## cacheNames.spec.ts (Vitest)

| Test                                                      | Verifies                                                   |
|-----------------------------------------------------------|------------------------------------------------------------|
| keys a cache by the build id                              | The cache name is `jube-build-` plus the build identifier. |
| selects every older build cache and keeps the current one | Cleanup selects older build caches and not the current.    |
| never selects a cache that this worker does not own       | Caches without the prefix are never deleted.               |
| selects nothing when there is nothing cached              | An empty list gives an empty selection.                    |

## register.spec.ts (Vitest)

| Test                                                                            | Verifies                                                          |
|---------------------------------------------------------------------------------|-------------------------------------------------------------------|
| registers the root worker without the HTTP cache in a secure production context | Registration uses `/sw.js`, scope `/` and `updateViaCache: none`. |
| does not register in development                                                | No registration outside a production build.                       |
| does not register over plain HTTP                                               | No registration in an insecure context.                           |
| does nothing where service workers are unavailable                              | No error where the browser has no service worker support.         |
| swallows a rejected registration so the application still starts                | A failed registration is not an error.                            |

## worker.spec.ts (Vitest, fake scope and cache storage)

| Test                                                                                           | Verifies                                                     |
|------------------------------------------------------------------------------------------------|--------------------------------------------------------------|
| precaches the shell and every manifest file into the cache of its build and takes over at once | Install fills `jube-build-<id>` and calls skipWaiting.       |
| refuses to install when the server shell belongs to another build                              | Install fails on a build mismatch.                           |
| refuses to install when a manifest file cannot be fetched                                      | Install fails if any file does not return 200.               |
| deletes older build caches and keeps its own and unrelated ones on activate                    | Activate removes stale build caches only and claims clients. |
| serves a navigation from the cached shell without touching the network for it                  | A navigation is answered from the cache.                     |
| checks the build id in the background and asks for a worker update when the server moved on    | A differing build id calls update.                           |
| does not ask for an update while the server is still on this build                             | An equal build id does not.                                  |
| still serves the shell when the build id check fails                                           | An offline probe does not break the shell.                   |
| serves a precached asset from the cache with no network request                                | A precached file causes no request.                          |
| fetches a lazy asset once, stores it and then serves it from the cache                         | A lazy asset is requested once.                              |
| does not store a failed lazy asset                                                             | A 404 is not stored.                                         |
| leaves api calls and non GET requests to the network untouched                                 | Such requests are not handled by the worker.                 |
| never stores anything under the api path                                                       | No API path is in Cache Storage.                             |

## serviceWorker.spec.ts (Playwright)

| Test                                                                              | Verifies                                                                                                                                                                                                         |
|-----------------------------------------------------------------------------------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| the worker precaches a build and serves every later load from Cache Storage       | After install the cache holds the shell, entry script, stylesheet and vendor file; a later reload sends no request for the shell, `/assets`, `/vendor` or `/css` and every asset reports zero transferred bytes. |
| the shell loads with the network off                                              | With the browser offline, a navigation to a client route still loads the application shell.                                                                                                                      |
| a new build id replaces the cache and a later load takes nothing from the network | Swapping the server to a new build installs the new cache, deletes the old, loads the new shell and again needs no asset request.                                                                                |
| an api request is never stored in Cache Storage                                   | No `/api` path appears in any cache.                                                                                                                                                                             |
