FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base

USER root
RUN apt-get update \
    && apt-get upgrade -y \
    && apt-get install -y --no-install-recommends \
       libkrb5-3 \
       libgssapi-krb5-2 \
       krb5-user \
       ca-certificates \
       curl \
       dnsutils \
       inetutils-telnet \
       iproute2 \
       iputils-ping \
       lsof \
       mtr-tiny \
       netcat-openbsd \
       openssl \
       procps \
       socat \
       strace \
       tcpdump \
       traceroute \
    && rm -rf /var/lib/apt/lists/* \
    && mkdir -p /var/lib/jube/svirfd \
    && chown $APP_UID /var/lib/jube/svirfd

USER $APP_UID
WORKDIR /app
EXPOSE 5001

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release

# Jube.App.csproj builds the Vue front end itself (npm ci + vite build into wwwroot) as part of dotnet build, so the
# SDK stage needs Node alongside it; the version satisfies the engines range in Jube.App/Vue/package.json.
COPY --from=node:24-bookworm-slim /usr/local/bin/node /usr/local/bin/node
COPY --from=node:24-bookworm-slim /usr/local/lib/node_modules /usr/local/lib/node_modules
RUN ln -s /usr/local/lib/node_modules/npm/bin/npm-cli.js /usr/local/bin/npm \
    && ln -s /usr/local/lib/node_modules/npm/bin/npx-cli.js /usr/local/bin/npx

WORKDIR /src
COPY --parents Directory.Build.props **/*.csproj ./

RUN dotnet restore "Jube.App/Jube.App.csproj"

# The committed RAG corpus is the one thing the image ships besides the published application. It is copied in
# on its own, before the source, so it is written once, and so a change to application code leaves it alone.
# Jube.App/Dockerfile.dockerignore lets docs/ and the markdown through for the chunker; the final stage never
# sees them. The image build runs the same BuildRagCorpus target a developer build runs, and it never embeds:
# there is no key and no network call. With RagStrictCurrent=true the corpus must be current for the sources
# (a stale one fails the build with JUBERAG002) and the step only checks, so the image carries exactly the
# committed directory; with RagStrictVectors=true a release also refuses pending vectors (JUBERAG001).
COPY --link Jube.App/Rag/Corpus/ Jube.App/Rag/Corpus/
COPY --exclude=Jube.App/Rag/Corpus . .
WORKDIR "/src/Jube.App"
ARG RagStrictCurrent=false
ARG RagStrictVectors=false
RUN dotnet build "Jube.App.csproj" -c $BUILD_CONFIGURATION -o /app/build \
    -p:RagStrictCurrent=$RagStrictCurrent -p:RagCheck=$RagStrictCurrent -p:RagStrictVectors=$RagStrictVectors \
    -p:SchemaCheck=$RagStrictCurrent -p:SchemaStrictCurrent=$RagStrictCurrent

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
ARG RagStrictCurrent=false
ARG RagStrictVectors=false
RUN dotnet publish "Jube.App.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false \
    -p:RagStrictCurrent=$RagStrictCurrent -p:RagCheck=$RagStrictCurrent -p:RagStrictVectors=$RagStrictVectors \
    -p:SchemaCheck=$RagStrictCurrent -p:SchemaStrictCurrent=$RagStrictCurrent

WORKDIR /src
RUN dotnet publish "Jube.HealthCheck/Jube.HealthCheck.csproj" -c $BUILD_CONFIGURATION -o /app/publish/HealthCheck /p:UseAppHost=false

# CI only: the same runtime as final, from an application the pipeline has already published once on the runner, so
# the gate never compiles the solution a second time inside the image. Build it with
#   docker buildx build -f Jube.App/Dockerfile --target prebuilt \
#     --build-context published=<dotnet publish output, HealthCheck/ inside it> \
#     --build-context corpus=Jube.App/Rag/Corpus .
# It sits ahead of final so that a plain build still produces final.
FROM base AS prebuilt
WORKDIR /app
COPY --link --chown=$APP_UID:$APP_UID --chmod=a-w,a+rX --from=corpus . /app/Rag/Corpus/
COPY --from=published . .
HEALTHCHECK --interval=10s --timeout=5s --retries=3 --start-period=30s \
    CMD dotnet /app/HealthCheck/Jube.HealthCheck.dll || exit 1
ENTRYPOINT ["dotnet", "Jube.App.dll"]

FROM base AS final
WORKDIR /app

# The corpus is its own layer, ahead of the application, owned by the runtime user in the same instruction (a later
# chown would store the corpus twice). It is left read-only to that user: the sync task reads it and, finding it
# not writable, keeps any vectors it embeds in the table only.
COPY --link --chown=$APP_UID:$APP_UID --chmod=a-w,a+rX --from=publish /src/Jube.App/Rag/Corpus/ /app/Rag/Corpus/

COPY --from=publish /app/publish .

COPY --from=publish /app/publish/HealthCheck/ /app/HealthCheck/

# Explicit cadence, matching Patroni's own HEALTHCHECK (Jube.Cluster/patroni/Dockerfile) elsewhere in this
# cluster - without it Docker falls back to its engine defaults (interval=30s, timeout=30s, retries=3),
# which is far slower to notice a wedged container than the 5s in-process timeout Jube.HealthCheck itself
# already uses. start-period gives ASP.NET Core's own startup time before failures count against retries.
HEALTHCHECK --interval=10s --timeout=5s --retries=3 --start-period=30s \
    CMD dotnet /app/HealthCheck/Jube.HealthCheck.dll || exit 1

ENTRYPOINT ["dotnet", "Jube.App.dll"]
