# Image of this fork, built on the linuxserver.io Sonarr image (Alpine, s6-overlay, PUID/PGID, /config).
# Only the application in /app/sonarr/bin is replaced with a build of this repository.
#
# Multi-arch (linux/amd64, linux/arm64): the frontend and backend stages run on the build machine's
# platform and cross-publish for the target, so no emulation is needed.
#
# Build from the repository root:
#   docker buildx build --platform linux/amd64,linux/arm64 -f distribution/docker/Dockerfile -t sonarr-fork .

ARG BASE_IMAGE=lscr.io/linuxserver/sonarr:develop

FROM --platform=$BUILDPLATFORM node:24-alpine AS frontend

WORKDIR /src

COPY package.json yarn.lock ./
RUN yarn install --frozen-lockfile --network-timeout 600000

COPY . .
RUN yarn build


FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0 AS backend

ARG TARGETARCH
ARG SONARR_VERSION=5.0.0.1
ARG SONARR_BRANCH=develop
ARG FRAMEWORK=net10.0

WORKDIR /src

COPY . .

# The base image is Alpine, so the musl runtime of the target architecture is used
RUN case "${TARGETARCH}" in \
        amd64) echo linux-musl-x64 > /runtime ;; \
        arm64) echo linux-musl-arm64 > /runtime ;; \
        *) echo "Unsupported architecture: ${TARGETARCH}" && exit 1 ;; \
    esac

RUN RUNTIME=$(cat /runtime) && \
    sed -i -e "s/<AssemblyVersion>[0-9.*]\+<\/AssemblyVersion>/<AssemblyVersion>${SONARR_VERSION}<\/AssemblyVersion>/g" \
           -e "s/<AssemblyConfiguration>[\$()A-Za-z-]\+<\/AssemblyConfiguration>/<AssemblyConfiguration>${SONARR_BRANCH}<\/AssemblyConfiguration>/g" \
           src/Directory.Build.props && \
    dotnet msbuild -restore src/Sonarr.sln \
        -p:SelfContained=true \
        -p:Configuration=Release \
        -p:Platform=Posix \
        -p:RuntimeIdentifiers=${RUNTIME} \
        -p:EnableWindowsTargeting=true \
        -t:PublishAllRids

# Same layout as the official Linux package
RUN RUNTIME=$(cat /runtime) && \
    mkdir -p /app && \
    cp -r _output/${FRAMEWORK}/${RUNTIME}/publish/. /app/ && \
    cp -r _output/Sonarr.Update/${FRAMEWORK}/${RUNTIME}/publish /app/Sonarr.Update && \
    cp LICENSE.md /app/ && \
    rm -f /app/ServiceUninstall.* /app/ServiceInstall.* /app/Sonarr.Windows.* && \
    cp /app/Sonarr.Mono.* /app/Openur.Mono.Unix.* /app/libMono.Unix.* /app/Sonarr.Update/


FROM ${BASE_IMAGE}

ARG SONARR_VERSION=5.0.0.1
ARG SONARR_BRANCH=develop

LABEL org.opencontainers.image.source="https://github.com/beszteribalazs/Sonarr"
LABEL org.opencontainers.image.description="Sonarr fork: downloads only the wanted seasons of multi-season packs"

RUN rm -rf /app/sonarr/bin && mkdir -p /app/sonarr/bin

COPY --from=backend /app/ /app/sonarr/bin/
COPY --from=frontend /src/_output/UI /app/sonarr/bin/UI

# UpdateMethod=docker keeps Sonarr from updating itself inside the container
RUN chmod a+x /app/sonarr/bin/Sonarr /app/sonarr/bin/ffprobe /app/sonarr/bin/Sonarr.Update/Sonarr.Update 2>/dev/null; \
    printf 'UpdateMethod=docker\nBranch=%s\nPackageVersion=%s-fork\nPackageAuthor=[beszteribalazs](https://github.com/beszteribalazs/Sonarr)\n' \
        "${SONARR_BRANCH}" "${SONARR_VERSION}" > /app/sonarr/package_info
