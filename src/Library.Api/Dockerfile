# Build context: repository root (needs Directory.*.props for central package management).
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /repo

# Cache dependencies for faster rebuilds.
COPY Directory.Build.props Directory.Packages.props ./
COPY src/Library.Contracts/Library.Contracts.csproj src/Library.Contracts/
COPY src/Library.Api/Library.Api.csproj src/Library.Api/
RUN dotnet restore src/Library.Api/Library.Api.csproj

COPY src/Library.Contracts/ src/Library.Contracts/
COPY src/Library.Api/ src/Library.Api/
RUN dotnet publish src/Library.Api/Library.Api.csproj \
    -c Release -o /app --no-restore -p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Library.Api.dll"]
