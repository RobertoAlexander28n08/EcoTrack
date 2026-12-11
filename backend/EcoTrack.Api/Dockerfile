FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY backend/EcoTrack.Core/*.csproj backend/EcoTrack.Core/
COPY backend/EcoTrack.Api/*.csproj backend/EcoTrack.Api/
RUN dotnet restore backend/EcoTrack.Api/EcoTrack.Api.csproj

COPY backend/ backend/
RUN dotnet publish backend/EcoTrack.Api/EcoTrack.Api.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
RUN apt-get update \
    && apt-get install -y --no-install-recommends libgssapi-krb5-2 \
    && rm -rf /var/lib/apt/lists/*

COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:10000
EXPOSE 10000
ENTRYPOINT ["dotnet", "EcoTrack.Api.dll"]
