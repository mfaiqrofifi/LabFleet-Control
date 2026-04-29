FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY LabFleet.Control.sln ./
COPY src/LabFleet.Api/LabFleet.Api.csproj src/LabFleet.Api/
COPY src/LabFleet.Application/LabFleet.Application.csproj src/LabFleet.Application/
COPY src/LabFleet.Domain/LabFleet.Domain.csproj src/LabFleet.Domain/
COPY src/LabFleet.Infrastructure/LabFleet.Infrastructure.csproj src/LabFleet.Infrastructure/

RUN dotnet restore src/LabFleet.Api/LabFleet.Api.csproj

COPY src/ src/
RUN dotnet publish src/LabFleet.Api/LabFleet.Api.csproj \
    --configuration Release \
    --output /app/publish \
    --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

EXPOSE 8080

ENV ASPNETCORE_URLS=http://+:8080

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "LabFleet.Api.dll"]
