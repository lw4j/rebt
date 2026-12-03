# Run-once job: applies migrations (and optionally seeds demo data), then exits 0 on success, non-zero on failure.
# Build context: repository root (needs Directory.*.props for central package management).
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /repo

# Cache dependencies for faster rebuilds. 
COPY Directory.Build.props Directory.Packages.props ./
COPY src/Library.Data/Library.Data.csproj src/Library.Data/
COPY src/Library.Provisioning/Library.Provisioning.csproj src/Library.Provisioning/
RUN dotnet restore src/Library.Provisioning/Library.Provisioning.csproj

COPY src/Library.Data/ src/Library.Data/
COPY src/Library.Provisioning/ src/Library.Provisioning/
RUN dotnet publish src/Library.Provisioning/Library.Provisioning.csproj \
    -c Release -o /app --no-restore -p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/runtime:10.0 AS final
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
ENTRYPOINT ["dotnet", "Library.Provisioning.dll"]
