---
layout: default
title: Supply Chain Assurance
nav_order: 6
parent: Developers
---

# Supply Chain Assurance

Supply Chain Assurance sets out what a deployer can check about the software being run, which is to say what is in it,
where it came from and that it has not been altered.

## Software bill of materials

The `supply-chain` workflow runs on every push to `master`, on every release tag and on request. It publishes two
CycloneDX JSON documents as the `sbom` artifact:

| File                 | Contents                                                                                                           |
|----------------------|--------------------------------------------------------------------------------------------------------------------|
| jube-dotnet.cdx.json | Every NuGet package of the solution, with versions, licences and package URLs, development-only packages excluded. |
| jube-vue.cdx.json    | Every npm package that ships in the web front end, development dependencies excluded.                              |

The documents can be fed to any SBOM consumer (Dependency-Track, Grype, Trivy, a procurement questionnaire) for the
purposes of answering whether the software contains a given component. The older
hand-maintained [Package Dependency Inventory](#appendix-package-dependency-inventory) remains for licence review, but
where it and the SBOM disagree, it is the SBOM that is right.

## Parsing untrusted binary input

PdfPig 0.1.16 (Apache-2.0, fully managed, no native code and no further packages on .NET 10) reads the text and images
of a PDF attached to an Ask Jooby conversation. It is the only parser of untrusted binary input on the Ask Jooby path,
and it is bounded in size, pages, decoded stream length, time and concurrency, as set out in
[Ask Jooby attachments](../../AskJooby/Using/index.html#attachments). Images are not decoded: their dimensions are read
from
the file header.

## Signed releases

A release tag (`v*`) additionally builds the images (`jube.app`, `jube.monitoring`, `jube.opentelemetrylistener` and
`jube.r`), saves each as a compressed tarball, adds the SBOMs and a `SHA256SUMS` file, records a build provenance
attestation for every file (the attestation of GitHub, which names the repository, the workflow, the commit and the
runner) and signs every file with cosign using the identity of the workflow itself, there being no long-lived key to
guard. Each file has a `.sigstore.json` bundle beside it.

Verification instructions are in `SECURITY.md` at the root of the repository.

A release run ends by creating a draft GitHub release holding the signed tarballs, the SBOMs, `SHA256SUMS`, the cosign
bundles and the provenance, for a person to review and publish. Nothing is pushed to any registry, as the project builds
from master, and the pushing of signed images to a public registry (and verifying them with `cosign verify` against an
image reference) is deliberately not done.

The `jube.etcd`, `jube.patroni` and `jube.loadtest` images are scanned daily, as the table below shows, and are not part
of the signed release, which holds the four images listed above.

## Vulnerability scanning

| Check             | What it covers                                                                                               | When                                     |
|-------------------|--------------------------------------------------------------------------------------------------------------|------------------------------------------|
| CodeQL            | C# and JavaScript/TypeScript source                                                                          | Every pull request to master; an unexplained alert fails it |
| Trivy             | The seven container images (app, monitoring, OpenTelemetry listener, etcd, Patroni, R sandbox and load test) | Weekly; a fixable critical fails it      |
| OWASP ZAP         | A running stack through the API and the web application                                                      | Every pull request to master that changes the running code |
| Dependency review | See the SBOM above                                                                                           | On demand                                |

The GitHub dependency review action is not run on pull requests, and the dependency review of the table is done by
feeding the SBOM to a consumer on demand.

## Pinned base images

The third party images that the compose files start, being the pgvector Postgres image and the Redis Stack cache of the
single node, are pinned by digest, such that a compose file deploys exactly the image that was tested, and not whatever
the tag points at today. To take an update, it is a matter of pulling the new image, reading its release notes, and
changing the digest in `docker-compose.yml` and the image in `Jube.Cluster/docker-compose.yml` together.

The ClamAV image behind [Upload scanning](../../Concepts/UploadScanning/index.html), `clamav/clamav`, is pinned by tag
and digest in `docker-compose.yml` and in the values of the Helm chart, which are changed together. It is licensed under
the GPL version 2, is pulled from its publisher and is neither built into nor shipped with any Jube image.

The images from which the Dockerfiles start (the .NET runtime and SDK, R and the others) are referenced by tag, not
digest, and it is the daily Trivy scan of the result that is the control for them.

The compose file docker-compose.yml pins both the pgvector image and the redis/redis-stack image by tag and digest.

## Appendix: Package Dependency Inventory

> **The generated software bill of materials is the authority for versions.** Every build of the `master` branch
> publishes
> CycloneDX SBOMs for the .NET solution and the web front end (workflow `supply-chain.yml`, artifact `sbom`), and each
> release tag publishes them with the signed image tarballs. This appendix is maintained by hand for licence review, so
> a version listed below can lag the SBOM; where they disagree the SBOM is right.

**Solution:** Jube (53 .csproj projects, all targeting `net10.0`)
**Scope:** All NuGet package references across the solution, plus all vendored/static third-party client-side assets
under `Jube.App/wwwroot` (outside NuGet).

### A. NuGet Packages (server-side, .NET)

- AgentGuard — 0.11.0 — NuGet
- AgentGuard.Onnx — 0.11.0 — NuGet
- AgentGuard.Pii — 0.11.0 — NuGet
- AsyncFixer — 1.6.0 — NuGet (Roslyn analyzer)
- coverlet.collector — 10.1.1 — NuGet (test)
- DiffPlex — 1.9.0 — NuGet
- DnsClient — 1.2.0 — NuGet
- DynamicExpresso.Core — 2.19.5 — NuGet
- Fastenshtein — 1.0.0.5 — NuGet
- FluentAssertions — 6.12.0 — NuGet (test)
- FluentMigrator — 3.3.2 — NuGet
- FluentMigrator.Extensions.Postgres — 3.3.2 — NuGet
- FluentMigrator.Runner — 3.3.2 — NuGet
- FluentMigrator.Runner.Postgres — 3.3.2 — NuGet
- FluentValidation — 10.3.6 — NuGet
- Isopoh.Cryptography.Argon2 — 1.1.12 — NuGet
- linq2db — 6.5.1 — NuGet
- log4net — 3.6.0 — NuGet
- MessagePack — 3.1.12 — NuGet
- Microsoft.Agents.AI — 1.20.0 — NuGet
- Microsoft.Agents.AI.Harness — 1.20.0 — NuGet
- Microsoft.AspNetCore.Authentication.JwtBearer — 9.0.14 — NuGet
- Microsoft.AspNetCore.Authentication.Negotiate — 6.0.8 — NuGet
- Microsoft.AspNetCore.Authentication.OpenIdConnect — 9.0.18 — NuGet
- Microsoft.AspNetCore.DataProtection.StackExchangeRedis — 10.0.12 — NuGet
- Microsoft.AspNetCore.Mvc.NewtonsoftJson — 9.0.11 — NuGet
- Microsoft.CodeAnalysis — 4.10.0 — NuGet
- Microsoft.CodeAnalysis.Common — 4.10.0 — NuGet
- Microsoft.CodeAnalysis.CSharp — 4.10.0 — NuGet
- Microsoft.CodeAnalysis.CSharp.Workspaces — 4.10.0 — NuGet
- Microsoft.CodeAnalysis.VisualBasic — 4.10.0 — NuGet
- Microsoft.CodeAnalysis.Workspaces.Common — 4.10.0 — NuGet
- Microsoft.Data.SqlClient — 5.2.3 — NuGet
- Microsoft.Extensions.AI.OpenAI — 10.9.0 — NuGet
- Microsoft.Extensions.Caching.Memory — 9.0.0 — NuGet
- Microsoft.Extensions.Diagnostics.Testing — 10.9.0 — NuGet (test)
- Microsoft.Extensions.Localization — 10.0.0 — NuGet
- Microsoft.Extensions.Localization.Abstractions — 10.0.0 — NuGet
- Microsoft.Extensions.Logging.Log4Net.AspNetCore — 6.0.0 — NuGet
- Microsoft.Extensions.Primitives — 9.0.10 — NuGet
- Microsoft.NET.Test.Sdk — 17.14.1 — NuGet (test)
- Microsoft.VisualStudio.Azure.Containers.Tools.Targets — 1.23.0 — NuGet (tooling)
- Microsoft.VisualStudio.Threading.Analyzers — 17.14.15 — NuGet (Roslyn analyzer)
- Microsoft.VisualStudio.Web.CodeGeneration.Design — 3.1.5 — NuGet (tooling)
- Newtonsoft.Json — 13.0.4 — NuGet
- Npgsql — 10.0.3 — NuGet
- Npgsql.Json.NET — 10.0.3 — NuGet
- OpenTelemetry — 1.18.0 — NuGet
- OpenTelemetry.Exporter.OpenTelemetryProtocol — 1.18.0 — NuGet
- OpenTelemetry.Extensions.Hosting — 1.18.0 — NuGet
- OpenTelemetry.Instrumentation.AspNetCore — 1.18.0 — NuGet
- OpenTelemetry.Instrumentation.Http — 1.18.0 — NuGet
- OpenTelemetry.Instrumentation.Process — 1.18.0-rc.1 — NuGet
- OpenTelemetry.Instrumentation.Runtime — 1.18.0 — NuGet
- OpenTelemetry.Instrumentation.StackExchangeRedis — 1.18.0-beta.1 — NuGet
- Otp.NET — 1.4.1 — NuGet
- pgsqlparser — 1.0.0 — NuGet
- PdfPig — 0.1.16 — NuGet (Apache-2.0)
- Polly — 8.6.6 — NuGet
- RabbitMQ.Client — 6.2.1 — NuGet
- StackExchange.Redis — 2.11.8 — NuGet
- Swashbuckle.AspNetCore.Swagger — 6.2.3 — NuGet
- Swashbuckle.AspNetCore.SwaggerGen — 6.2.3 — NuGet
- Swashbuckle.AspNetCore.SwaggerUI — 10.1.7 — NuGet
- System.ComponentModel.Annotations — 4.4.1 — NuGet
- System.ComponentModel.Composition — 5.0.0 — NuGet
- System.Data.DataSetExtensions — 4.5.0 — NuGet
- System.Diagnostics.PerformanceCounter — 9.0.10 — NuGet
- TasmanianDevil — 0.2.1 — NuGet
- xunit — 2.4.1 — NuGet (test)
- xunit.runner.visualstudio — 2.4.3 — NuGet (test)

*Note: the Accord.\* projects (Core, Genetic, MachineLearning, Math, Math.Core, Neuro, Statistics) are vendored source
forks compiled in-tree, not NuGet references — no `PackageReference` entries exist in them.

### B. Client-Side Dependencies (`Jube.App/Vue`, built into `Jube.App/wwwroot`)

`Jube.App/wwwroot` holds no vendored third-party libraries. It holds the build output of the single page application,
and the icons, images and charting stylesheet that Jube itself ships. The client-side dependencies are the npm packages
named in `Jube.App/Vue/package.json`, whose runtime `dependencies` are, at the version range declared there (the lock
file and the SBOM hold the exact versions):

- Vue 3.6 (`vue`), Vue Router (`vue-router`), Pinia (`pinia`), Vue I18n (`vue-i18n`) and TanStack Query
  (`@tanstack/vue-query`) — the application framework.
- Tabulator (`tabulator-tables`) — data grids; MapLibre GL (`maplibre-gl`) — maps; Lucide (`lucide-vue-next`) — icons.
- CodeMirror 6 (`codemirror` and the `@codemirror/*` and `@lezer/highlight` packages) — the editors of rules, SQL and
  templates.
- bpmn-js (`bpmn-js`) and `camunda-bpmn-moddle` — the process designer.
- Deep Chat (`deep-chat`) — the Ask Jooby chat surface.
- `@msgpack/msgpack` and `lz4js` — the wire format and its compression; `exceljs` — spreadsheet export; `qrcode` — the
  authenticator set-up code; `jquery` — the base of the rule and filter builder islands
  (`Jube.App/Vue/src/ruleBuilder/queryBuilderPlugin.ts`).
- IBM Plex Mono, IBM Plex Sans, Noto Naskh Arabic, Noto Nastaliq Urdu, Noto Sans Arabic, Noto Sans Devanagari and Noto
  Sans Georgian (`@fontsource/*`) — the typefaces, served from the application and not from a font service.

The development tools (Vite, Tailwind CSS with daisyUI, TypeScript, ESLint, Prettier, Vitest and Playwright) are not
shipped. The CycloneDX SBOM of the web front end named at the head of this page lists every package, transitive ones
included, with its licence.
