---
layout: default
title: Package Dependency Appendix
nav_order: 11
---

# Appendix: Package Dependency Inventory

> **The generated software bill of materials is the authority for versions.** Every build of the `master` branch
> publishes
> CycloneDX SBOMs for the .NET solution and the web front end (workflow `supply-chain.yml`, artifact `sbom`), and each
> release tag publishes them with the signed image tarballs. This appendix is maintained by hand for licence review, so
> a version listed below can lag the SBOM; where they disagree the SBOM is right.

**Solution:** Jube (53 .csproj projects, all targeting `net10.0`)
**Scope:** All NuGet package references across the solution, plus all vendored/static third-party client-side assets
under `Jube.App/wwwroot` (outside NuGet).

## A. NuGet Packages (server-side, .NET)

- AgentGuard — 0.11.0 — NuGet
- AgentGuard.Onnx — 0.11.0 — NuGet
- AgentGuard.Pii — 0.11.0 — NuGet
- AsyncFixer — 1.6.0 — NuGet (Roslyn analyzer)
- coverlet.collector — 3.1.0 — NuGet (test)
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
- log4net — 3.3.1 — NuGet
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
- Microsoft.VisualStudio.Azure.Containers.Tools.Targets — 1.10.9 — NuGet (tooling)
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
- Polly — 8.6.6 — NuGet
- RabbitMQ.Client — 6.2.1 — NuGet
- StackExchange.Redis — 2.11.8 — NuGet
- Svirfd — 0.0.3 — NuGet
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

## B. Client-Side Dependencies (`Jube.App/Vue`, built into `Jube.App/wwwroot`)

`Jube.App/wwwroot` no longer holds vendored third-party libraries (Kendo UI, jQuery, Ace, Bootstrap and the rest of the previous release's static assets are gone). It holds the build output of the single page application, and the icons, images and charting stylesheet that Jube itself ships. The client-side dependencies are the npm packages named in `Jube.App/Vue/package.json`, whose runtime `dependencies` are, at the version range declared there (the lock file and the SBOM hold the exact versions):

- Vue 3.6 (`vue`), Vue Router (`vue-router`), Pinia (`pinia`), Vue I18n (`vue-i18n`) and TanStack Query (`@tanstack/vue-query`) — the application framework.
- Tabulator (`tabulator-tables`) — data grids; MapLibre GL (`maplibre-gl`) — maps; Lucide (`lucide-vue-next`) — icons.
- CodeMirror 6 (`codemirror` and the `@codemirror/*` and `@lezer/highlight` packages) — the editors of rules, SQL and templates.
- bpmn-js (`bpmn-js`) and `camunda-bpmn-moddle` — the process designer.
- Deep Chat (`deep-chat`) — the Ask Jooby chat surface.
- `@msgpack/msgpack` and `lz4js` — the wire format and its compression; `exceljs` — spreadsheet export; `qrcode` — the authenticator set-up code; `jquery` — the base of the rule and filter builder islands (`Jube.App/Vue/src/ruleBuilder/queryBuilderPlugin.ts`).
- IBM Plex Mono, IBM Plex Sans, Noto Naskh Arabic, Noto Nastaliq Urdu, Noto Sans Arabic, Noto Sans Devanagari and Noto Sans Georgian (`@fontsource/*`) — the typefaces, served from the application and not from a font service.

The development tools (Vite, Tailwind CSS with daisyUI, TypeScript, ESLint, Prettier, Vitest and Playwright) are not shipped. The CycloneDX SBOM of the web front end named at the head of this page lists every package, transitive ones included, with its licence.
