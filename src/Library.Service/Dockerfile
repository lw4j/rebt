# Build context: repository root (needs Directory.*.props for central package management).
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /repo

# Cache dependencies for faster rebuilds. 
COPY Directory.Build.props Directory.Packages.props ./
COPY src/Library.Contracts/Library.Contracts.csproj src/Library.Contracts/
COPY src/Library.Data/Library.Data.csproj src/Library.Data/
COPY src/Library.Service/Library.Service.csproj src/Library.Service/
RUN dotnet restore src/Library.Service/Library.Service.csproj

COPY src/Library.Contracts/ src/Library.Contracts/
COPY src/Library.Data/ src/Library.Data/
COPY src/Library.Service/ src/Library.Service/
RUN dotnet publish src/Library.Service/Library.Service.csproj \
    -c Release -o /app --no-restore -p:UseAppHost=false

# gRPC health probe for the container HEALTHCHECK: pinned release, verified by checksum.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS probe
ARG GRPC_HEALTH_PROBE_VERSION=v0.4.63
RUN set -eu; \
    arch="$(dpkg --print-architecture)"; \
    case "$arch" in \
      amd64) sha=d5edc8957224e986350751dee39ea408d9333a31337bce2e4f1678f41d950fe6 ;; \
      arm64) sha=5f7a2b6fecc33fedbfde1b37eff0420ae9163fdac55cce79f1e363ff79c22af3 ;; \
      *) echo "Unsupported architecture: $arch" >&2; exit 1 ;; \
    esac; \
    curl -fsSL -o /grpc_health_probe \
      "https://github.com/grpc-ecosystem/grpc-health-probe/releases/download/${GRPC_HEALTH_PROBE_VERSION}/grpc_health_probe-linux-${arch}"; \
    echo "$sha  /grpc_health_probe" | sha256sum -c -; \
    chmod 755 /grpc_health_probe

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=probe /grpc_health_probe /usr/local/bin/grpc_health_probe
COPY --from=build /app .
USER $APP_UID
EXPOSE 8080
HEALTHCHECK --interval=5s --timeout=3s --start-period=10s --retries=6 \
    CMD ["grpc_health_probe", "-addr=localhost:8080", "-connect-timeout=2s", "-rpc-timeout=2s"]
ENTRYPOINT ["dotnet", "Library.Service.dll"]
