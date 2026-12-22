---
layout: default
title: Deploying with Docker
nav_order: 1
parent: Getting Started
---

# Deploying with Docker

Docker is the supported way to get Jube running. A `docker-compose.yml` file at the root of the repository orchestrates
Jube alongside its dependencies, being Postgres and a cache speaking the Resp protocol, which is Redis. Jube is not
published to Docker Hub, the images instead being built from source as part of bringing the stack up, and it follows
that the only prerequisite is Docker itself.

This base install is for evaluation and development only, and it is **not** intended for production use. It runs a
single node, connects to Postgres as superuser, and passes secrets as plain shell Environment Variables. Production
deployments should instead follow [Deploying with Jube Cluster](../DeployingWithJubeCluster/index.html), which covers a
load-balanced, highly available, clustered deployment with robust secret management (`Jube.Cluster/secrets-init.sh`,
Docker Swarm secrets, and per-environment generated credentials rather than shared placeholders).

Jube can be up and running in minutes with the following shell script:

```shell
git clone https://github.com/jube-home/aml-fraud-transaction-monitoring
cd aml-fraud-transaction-monitoring
export DockerComposePostgresPassword='IMPORTANT:_ChangeThisKey_SuperSecretPasswordToChangeForPg'
export DockerComposeProcessEnginePassword='IMPORTANT:_ChangeThisKey_SuperSecretPasswordToChangeForTheProcessEngine_1'
export DockerComposeJWTKey='IMPORTANT:_ChangeThisKey_et8WMyVE3qE0Fxie4dDMGMGLf5nOFaVjQ1UmLQ8L0ouKJoN8ADRaXmcWU1DpeoAu0njC4F4ASCxreCgucaM85dHKV4vIZa3zzDqkkrAzRdAd3sTtXRLhj1U3GPUA9BEL_UsingThisKeyIsDangerous'
export DockerComposeApiHmacKey='IMPORTANT:_ChangeThisKey_et8WMyVE3qE0Fxie4dDMGMGLf5nOFaVjQ1UmLQ8L0ouKJoN8ADRaXmcWU1DpeoAu0njC4F4ASCxreCgucaM85dHKV4vIZa3zzDqkkrAzRdAd3sTtXRLhj1U3GPUA9BEL_UsingThisKeyIsDangerous'
export DockerComposePasswordHashingKey='IMPORTANT:_ChangeThisKey_et8WMyVE3qE0Fxie4dDMGMGLf5nOFaVjQ1UmLQ8L0ouKJoN8ADRaXmcWU1DpeoAu0njC4F4ASCxreCgucaM85dHKV4vIZa3zzDqkkrAzRdAd3sTtXRLhj1U3GPUA9BEL_UsingThisKeyIsDangerous'
export DockerComposeElementSymmetricEncryptionKey='IMPORTANT:_ChangeThisKey_et8WMyVE3qE0Fxie4dDMGMGLf5nOFaVjQ1UmLQ8L0ouKJoN8ADRaXmcWU1DpeoAu0njC4F4ASCxreCgucaM85dHKV4vIZa3zzDqkkrAzRdAd3sTtXRLhj1U3GPUA9BEL_UsingThisKeyIsDangerous'
export DockerComposeCaseSimilarityHashingKey='IMPORTANT:_ChangeThisKey_et8WMyVE3qE0Fxie4dDMGMGLf5nOFaVjQ1UmLQ8L0ouKJoN8ADRaXmcWU1DpeoAu0njC4F4ASCxreCgucaM85dHKV4vIZa3zzDqkkrAzRdAd3sTtXRLhj1U3GPUA9BEL_UsingThisKeyIsDangerous'
export DockerComposeEnableAskJooby=False
export DockerComposeAskJoobyApiKey='OPTIONAL_IMPORTANT:_ChangeThisKey_et8WMyVE3qE0Fxie4dDMGMGLf5nOFaVjQ1UmLQ8L0ouKJoN8ADRaXmcWU1DpeoAu0njC4F4ASCxreCgucaM85dHKV4vIZa3zzDqkkrAzRdAd3sTtXRLhj1U3GPUA9BEL_UsingThisKeyIsDangerous'
docker compose up -d
```

This quickstart leaves the mock HTTP Adaptation endpoints (`EnableMockEndpoints`, default True) mapped so that the
demonstration example model works, and the mock RSA MFA verifier unmapped (`EnableMockMfaEndpoint`, default False). Both
are anonymous test doubles, and for anything beyond evaluation `EnableMockEndpoints=False` should be set, as the Jube
Cluster compose files do.

## The values to change

Every value above must be changed from the example shown, as these are placeholders rather than defaults that can be
left in place, and each key should be at least as long as the example given.

| Value                                                                                                                      | Description                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                     |
|----------------------------------------------------------------------------------------------------------------------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `DockerComposePostgresPassword`                                                                                            | Bootstraps the superuser password of the `postgres` container upon first initialisation (`POSTGRES_PASSWORD`), and is packed by `docker-compose.yml` itself into the otherwise static `ConnectionString` and `ReportConnectionString` values of the `jube` and `jube-monitoring` services.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                      |
| `DockerComposeProcessEnginePassword`                                                                                       | Optional. The password of the process engine's service account. The compose file starts the Fluxnova process engine (the `fluxnova` container, which keeps its tables in the schema `fluxnova` of the Jube database, so there is no second database to run) and sets `EnableProcess` to `True`, so [Processes](../../Configuration/Models/Processes/index.html) are available from the first start. When it is not exported the Postgres password with `_Pw1` appended is used for the service account, because the engine's password policy needs a digit.                                                                                                                                                                                                                                                                                                     |
| `DockerComposeEnableServiceChangeStream`                                                                                   | Optional. Maps through to `EnableServiceChangeStream` and defaults to `True` in the compose file, so that open pages change as things change: a case, its processes, Next steps and approvals update without a reload.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                          |
| `DockerComposeEnableProcess`                                                                                               | Optional. Maps through to `EnableProcess` and defaults to `True`; set it to `False` to leave the feature off (the Fluxnova container still starts but is not used). The ready-made processes are installed with their bindings switched off, except the close binding of the demonstration Case Workflow and the approval binding of the demonstration model, which are installed switched on so that the prepared demonstration cases can be followed without any setup; nothing else about how cases behave changes until someone switches a binding on. The engine needs about 768 MB of memory. It starts only once Jube reports healthy, because Jube creates the schema the engine keeps its tables in, and the process definitions are deployed to it within two minutes of that, so allow a few minutes after the first start before processes can run. |
| `DockerComposeJWTKey`                                                                                                      | Maps through to the `JWTKey` Environment Variable. Jube will not start with an empty value.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                     |
| `DockerComposeApiHmacKey`                                                                                                  | Maps through to the `ApiHmacKey` Environment Variable, which is required only before issuing API keys.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                          |
| `DockerComposePasswordHashingKey`                                                                                          | Maps through to the `PasswordHashingKey` Environment Variable. Jube will not start with an empty value.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                         |
| `DockerComposeElementSymmetricEncryptionKey`                                                                               | Maps through to the `ElementSymmetricEncryptionKey` Environment Variable.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                       |
| `DockerComposeEnableAskJooby`                                                                                              | Optional. Maps through to `EnableAskJooby`, and Ask Jooby is off until it is set to `True`.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                     |
| `DockerComposeAskJoobyApiKey`                                                                                              | Optional. Maps through to `AskJoobyApiKey`, being the key of the inference provider.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                            |
| `DockerComposeEnableRagCorpusSync`                                                                                         | Optional, defaults to `True`. Maps through to `EnableRagCorpusSync`, which lets the node load the RAG corpus shipped in the image into the database in the background once Ask Jooby is on.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                     |
| `DockerComposeAskJoobyEmbeddingApiEndpoint`, `DockerComposeAskJoobyEmbeddingModel`, `DockerComposeAskJoobyEmbeddingApiKey` | Optional. Map through to `AskJoobyEmbeddingApiEndpoint` (default `https://openrouter.ai/api/v1`), `AskJoobyEmbeddingModel` (default `baai/bge-m3`) and `AskJoobyEmbeddingApiKey` (default empty, which inherits the key of the inference provider).                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                             |
| `DockerComposeCaseNarrativeUsers`                                                                                          | Optional, defaults to `Administrator`. Maps through to `CaseNarrativeUsers`, the user the background job narrates as. With Ask Jooby enabled and `DockerComposeEnableCaseNarratives` set to `True`, every open case of a Case Workflow with Enable narrative on gets an Ask Jooby narrative as its facts change, at most `CaseNarrativeMaximumCases` (5) a cycle.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                               |
| `DockerComposeEnableCaseNarratives`                                                                                        | Optional. Maps through to `EnableCaseNarratives`, and the narrative job is off until it is set to `True`, because every narrative is an Ask Jooby run that is paid for.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                         |
| `DockerComposeAllowedHosts`                                                                                                | Optional, defaults to `localhost;127.0.0.1;[::1]`. Maps through to `AllowedHosts`, the host names the application answers; a request for any other host is refused with 400. Set it to the names the browser uses when the stack is reached from another machine, for example `jube.example.com;localhost`.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                     |

The Postgres password is henceforth the one value set once and used consistently everywhere it is needed, with nothing
to keep in sync by hand. The Environment Variables to which the remainder map are described
in [Environment Variables](../../Concepts/EnvironmentVariables/index.html).

`ElementSymmetricEncryptionKey` ships with a well-known placeholder default, and leaving it unchanged means that any
value encrypted via the Inline Script AES helper
(see [Field Level Encryption](../../Concepts/FieldEncryption/index.html)) is trivially reversible by anyone with a copy
of this documentation.

For Ask Jooby, `DockerComposeAskJoobyApiKey` is where the key goes, which is to say an OpenRouter key, as
`AskJoobyApiEndpoint` and `AskJoobyEmbeddingApiEndpoint` default to OpenRouter. It is the only key Ask Jooby needs, as
the embedding, reranker and AI analysis roles all inherit it, and there are no separate exports for them. A deployment
that serves one of those roles from a different provider can add the matching `AskJoobyEmbeddingApiKey`,
`AskJoobyRerankerApiKey` or `AskJoobyAiAnalysisApiKey` Environment Variable to the `jube` service.

None of these values are hardcoded anywhere in `docker-compose.yml` itself, and every secret the compose file needs is
interpolated by Docker Compose from the shell Environment at `docker compose up` time. One further value is read from
the shell where it has been exported and is otherwise left empty, being `DockerComposeSvirfdApiKey` (the `SvirfdApiKey`
Environment Variable), which is not needed to start. `DockerComposeCaseSimilarityHashingKey` (the
`CaseSimilarityHashingKey` Environment Variable) is exported above so that Similar cases is switched on. Like the other
keys it is a placeholder to be changed, and if it is not exported the system still starts but no case is compared.

The pattern of exporting and then running `docker compose up` passes secrets as plain shell Environment Variables, which
is fine for local evaluation, yet it is not how a real deployment should hand over credentials.
`Jube.Cluster/secrets-init.sh` provides for this in the clustered Docker Swarm deployment, as described
in [Creating Secrets](../DeployingWithJubeCluster/DeploymentRunbook/index.html#creating-secrets), by generating random
credentials and an RSA keypair and loading them into Swarm's own secret store, to be resolved at container start via the
`SecretsPath` and `[@Key@]` Docker Secrets tokenisation documented
in [Environment Variables](../../Concepts/EnvironmentVariables/index.html). That script relies on
`docker secret create`, which requires Swarm mode, and it follows that it is not usable from this single-node quickstart
as it stands. There is not, at present, an equivalent for Docker Compose, and the quickstart keeps the plain shell
Environment Variable pattern for that reason.

## What happens

Copy and paste the full block of shell script above into the terminal. The Jube software is first cloned locally:

```text
Cloning into 'aml-fraud-transaction-monitoring'...
remote: Enumerating objects: ..., done.
remote: Counting objects: 100% (...), done.
remote: Compressing objects: 100% (...), done.
Receiving objects: 100% (...), done.
```

The software is built locally after it has been cloned, there being four images: `jube.app`, `jube.monitoring`, `jube.r`
and `jube.opentelemetrylistener`. Once the images have been built, Docker Compose ensures that the remaining
dependencies, Postgres, Redis and the Fluxnova image, are available, and then orchestrates the stack. The build output
is long and is not reproduced here, although it concludes in the following form, where the timings and the exact wording
differ by version of Docker:

```text
 ✔ jube.app                                            Built
 ✔ jube.monitoring                                     Built
 ✔ jube.r                                              Built
 ✔ jube.opentelemetrylistener                          Built
 ✔ Network aml-fraud-transaction-monitoring_default    Created
 ✔ Network aml-fraud-transaction-monitoring_rsandbox   Created
 ✔ Volume "aml-fraud-transaction-monitoring_postgres"  Created
 ✔ Volume "aml-fraud-transaction-monitoring_resp"      Created
 ✔ Volume "aml-fraud-transaction-monitoring_svirfd"    Created
 ✔ Container postgres                                  Started
 ✔ Container resp                                      Started
 ✔ Container jube-r                                    Started
 ✔ Container jube-otel-listener                        Started
 ✔ Container jube-monitoring                           Started
 ✔ Container jube                                      Started
 ✔ Container fluxnova                                  Started
```

The containers are as follows:

| Container            | Description                                                                                                                                                                                                                           | Port on the host |
|----------------------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|------------------|
| `jube`               | The Jube application, being the user interface, the API, the engine and the background jobs in one container.                                                                                                                         | 5001             |
| `postgres`           | Postgres 17 with the pgvector extension, and `pg_stat_statements` preloaded.                                                                                                                                                          | 5432             |
| `resp`               | Redis, the cache, persisting to an append only file.                                                                                                                                                                                  | 6379             |
| `fluxnova`           | The Fluxnova process engine behind [Processes](../../Configuration/Models/Processes/index.html), keeping its tables in the schema `fluxnova` of the Postgres database. It starts as soon as Postgres accepts connections, without waiting for `jube`. Limited to 768 MB. | None             |
| `jube-r`             | The sandbox in which R scripts are executed. It is read only, has all capabilities dropped, and sits on an internal network reachable only by `jube`.                                                                                 | None             |
| `jube-monitoring`    | A sidecar sampling the Docker containers, host and events through a read only mount of the Docker socket.                                                                                                                             | None             |
| `jube-otel-listener` | The listener to which OpenTelemetry is exported.                                                                                                                                                                                      | None             |
| `clamav`             | The scanner behind [upload scanning](../../Concepts/UploadScanning/index.html). It needs at least 3 GiB of memory and is limited to 4 GiB.                                                                                            | None             |

Uploads are scanned for malware by the `clamav` container. After the first start it loads its signatures for a few
minutes, during which uploaded files are refused as not scannable; nothing else waits for it.
`DockerComposeEnableUploadScan=False` turns scanning off. A site without internet access should
read [the scanner in Docker Compose](../../Concepts/UploadScanning/index.html#the-scanner-in-docker-compose).

Redis is the cache of the quickstart and the only supported cache
(see [Garnet](../../Concepts/Architecture/index.html#garnet) for an ambition).

Navigate to [http://localhost:5001/](http://localhost:5001/), which presents the Sign in page, having a User name and a
Password. The default User name and Password are Administrator / Administrator, requiring change on first login.

{% comment %}SHOT id=getting-started-docker-sign-in
     route=/
     steps=sign-out
     frame=viewport
     state=the Sign in page as first presented by a fresh installation, showing the Jube wordmark, the card with the User name and Password boxes and Sign in, and the theme and language switchers
     conveys=a deployment that has come up answers at its address with the Sign in page
     alt=The Sign in page of Jube showing a card with User name and Password boxes and a Sign in button, alongside the theme and language switchers{% endcomment %}

![The Sign in page of Jube showing a card with User name and Password boxes and a Sign in button, alongside the theme and language switchers](getting-started-docker-sign-in.png)

Upon signing in for the first time the page moves to the step Choose a new password, where a New password and Confirm
new password are entered. The requirements of a new password are listed alongside and are marked as Met or Not met as
the password is typed. Clicking Change password and sign in completes the login.

Upon change, navigation to Ask Jooby takes place, which is the first item of the main menu and the landing page for
every login. Where Ask Jooby has been left off, as it is in the script above, the page states that Jooby is not switched
on for this installation, and what Jooby can do can be read about, yet replies are off until an inference backend is
configured. The remainder of the main menu is alongside: Cases, Override, Models, Visualisation, Graph, Sanctions,
Svirfd, Watcher and Administration.

{% comment %}SHOT id=getting-started-docker-landing-ask-jooby
     route=/ask-jooby
     steps=none
     frame=viewport
     state=the Ask Jooby page as first seen by the Administrator after login on a fresh installation with Ask Jooby off, showing the main menu, the notice that Jooby is not switched on, the list of conversations and the welcome
     conveys=login lands on Ask Jooby, with the main menu giving access to everything else
     alt=The Ask Jooby page after the first login, with the main menu listing Ask Jooby, Cases, Override, Models, Visualisation, Graph, Sanctions, Svirfd, Watcher and Administration, and a notice that Jooby is not switched on for this installation{% endcomment %}

![The Ask Jooby page after the first login, with the main menu listing Ask Jooby, Cases, Override, Models, Visualisation, Graph, Sanctions, Svirfd, Watcher and Administration, and a notice that Jooby is not switched on for this installation](getting-started-docker-landing-ask-jooby.png)

The connection strings of the compose file carry `Search Path=jube,public`, and the first start on an empty database
creates the schema `jube` and places the application in it, while extensions are in `public`. The engine keeps its
tables in the schema `fluxnova`. A database that already holds the application in `public` is run there,
as [Upgrading](../Upgrading/index.html#the-application-schema) describes.

## Build dependencies

Nothing further needs installing to build the image, and the following are called out only so that it is clear why they
are in `Jube.App/Dockerfile` should it be customised:

* The Kerberos libraries `libkrb5-3`, `libgssapi-krb5-2` and `krb5-user`, required for Negotiate (Windows Integrated /
  Kerberos) authentication. .NET stopped bundling these from .NET 8 onwards, hence they are installed explicitly as root
  in the base image stage. `libgssapi-krb5-2` is what the Negotiate P/Invoke calls actually need at runtime, and
  `libkrb5-3` is pulled in as its dependency.
* The `Jube.Cryptography` and `Jube.Preservation` projects are copied and built as part of the image, required at
  runtime by Inline Script reflection and by Preservation import and export respectively.
* The image build context carries `docs/`, the markdown and the committed RAG corpus (`Jube.App/Rag/Corpus`), because
  the image build runs the same corpus step as a developer build; `Jube.App/Dockerfile.dockerignore` lets them in and
  the final image contains none of the sources or documentation, only the published application and the corpus as a
  layer of its own at `/app/Rag/Corpus`. The first build therefore sends the corpus, about 650 MB, to the builder, and
  later builds send only what changed.
  See [the RAG corpus](../../AskJooby/RagCorpus/Operating/index.html#the-container-image).

## Hardening beyond the quickstart

The quickstart above connects Jube to Postgres as the `postgres` superuser, which is adequate for evaluation but not for
a real deployment. `docs/GettingStarted/CreateUsers.sql` creates two restricted Postgres users, `service` (used for the
`ConnectionString` of the application) and `reporting` (used for `ReportConnectionString`), scoped to only the grants
each actually needs, rather than running as superuser. The grants are made upon the schema rather than table by table,
in the manner of `Jube.Cluster/database.sh`: `service` may select, insert and update every table, and delete only from
the inbound queue, `reporting` may only select, and default privileges carry the same grants to the tables that a later
Migration creates, provided the script and the Migration are run by the same login. Neither restricted user needs DDL
rights, since Migration can instead run under a separate, DDL-capable credential via `MigrationConnectionString`
(falling back to `ConnectionString` when unset), as described
in [Environment Variables](../../Concepts/EnvironmentVariables/index.html).

When `ReportConnectionString` is left at the quickstart value, being the same superuser as `ConnectionString`, Jube
writes a warning to the log at startup, because user-supplied reporting SQL then runs with full privileges behind only a
read-only transaction and the SQL validator. It should be noted that the quickstart sets `Log4NetLogLevel=ERROR`, at
which level the warning is not written, hence its absence from the log is not evidence that the reporting connection is
restricted.
See [the reporting database role](../../Configuration/Visualisations/SecurityPolicy/index.html#the-reporting-database-role)
for the exact `CREATE ROLE` and `GRANT SELECT` statements.

`docker-compose.yml` does not wire these restricted users in by default. `CreateUsers.sql` is run with `psql`, after the
first start, and grants on the schema that holds the application, `jube` or `public`. Running `CreateUsers.sql` means
also updating the connection strings in the compose file, and the setup of the Postgres users, by hand, which is a
manual hardening step. The roles of a production deployment are instead created by `Jube.Cluster/database.sh`, and the
simple `docker-compose.yml` is not intended for production use, at least without significant hardening.

## Sizing the quickstart's Postgres and cache containers

The root `docker-compose.yml` pins the `postgres` container to fixed memory-related settings (`shared_buffers`,
`work_mem`, `maintenance_work_mem`, `effective_cache_size`, `wal_buffers`, `max_wal_size`, `min_wal_size`,
`max_connections`, `temp_file_limit`) rather than leaving them at the conservative defaults of Postgres.

These are sized for a development or evaluation host with several GB of RAM to spare, and are not derived from the
actual allocation of the container. They should be resized (or the `command:` override removed entirely, letting
Postgres pick its own defaults) to match the memory actually available to the host or container before using this
compose file as a starting point for anything beyond local evaluation.

The `resp` container, being Redis on the Redis Stack image, is started through `REDIS_ARGS` with an append only file
(`appendonly yes`), `io-threads 4` with `io-threads-do-reads yes`, and a ceiling of `maxmemory` 18gb unless `RespMemory`
is set, with `maxmemory-policy noeviction`. Redis holds every key in memory, so set `RespMemory` to the memory available
to it, and size it for the longest outage the message queues are to ride out. `maxmemory-policy noeviction` means that
Redis will start refusing writes rather than silently evicting the queue and cache payload keys once `maxmemory` is
reached, which is the safer failure mode for a cache that also holds TTL Counter and cache payload state, yet it means
that an undersized `maxmemory` shows up as write errors rather than degraded performance.

The stack is deployed as a single `jube` service, one image and one container, rather than being split across separate
web API and background jobs services. It follows that every feature flag (reprocessing, cache pruning, sanctions
loading, `EnablePublicInvokeController`, and so on) is enabled together, and `LocalCache` stays `True` throughout.

## Beyond a single node

This page covers a single-node Docker Compose deployment, which is the right starting point for evaluation and proof of
concept, but is **not** intended for production use as it stands. For a load-balanced, highly available, clustered
deployment with robust secret management, see [Deploying with Jube Cluster](../DeployingWithJubeCluster/index.html).
