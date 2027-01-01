FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0 AS api
ARG TARGETARCH
WORKDIR /src
COPY Directory.Build.props global.json VERSION ./
COPY iamalive.api/src/Iamalive.Data/Iamalive.Data.csproj iamalive.api/src/Iamalive.Data/
COPY iamalive.api/src/Iamalive.Api/Iamalive.Api.csproj iamalive.api/src/Iamalive.Api/
RUN case "$TARGETARCH" in \
      amd64) echo linux-musl-x64 > /tmp/rid ;; \
      arm64) echo linux-musl-arm64 > /tmp/rid ;; \
      *) echo "Unsupported architecture: $TARGETARCH" >&2; exit 1 ;; \
    esac \
 && dotnet restore iamalive.api/src/Iamalive.Api -r "$(cat /tmp/rid)"
COPY iamalive.api/src/ iamalive.api/src/
RUN dotnet publish iamalive.api/src/Iamalive.Api -c Release -r "$(cat /tmp/rid)" --self-contained false --no-restore -o /app

FROM --platform=$BUILDPLATFORM alpine:3.24 AS su-exec
ARG TARGETARCH
RUN case "$TARGETARCH" in \
      amd64) arch=x86_64 ;; \
      arm64) arch=aarch64 ;; \
      *) echo "Unsupported architecture: $TARGETARCH" >&2; exit 1 ;; \
    esac \
 && apk add --no-cache --root /target --arch "$arch" --initdb --no-scripts \
      --keys-dir "/usr/share/apk/keys/$arch" --repositories-file /etc/apk/repositories su-exec

FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine
COPY --from=su-exec /target/sbin/su-exec /sbin/su-exec
ENV ASPNETCORE_URLS=http://+:8080 \
    IAMALIVE_DATA_DIR=/data
WORKDIR /app
COPY --from=api /app ./
COPY --chmod=755 entrypoint.sh /usr/local/bin/entrypoint.sh
EXPOSE 8080
VOLUME ["/data"]
HEALTHCHECK --interval=30s --timeout=5s --start-period=20s --retries=3 \
    CMD wget -qO- http://127.0.0.1:8080/health || exit 1
ENTRYPOINT ["/usr/local/bin/entrypoint.sh"]
