FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY LocalPlatform.IamLab.sln ./
COPY src/LocalPlatform.IamLab.Api/LocalPlatform.IamLab.Api.csproj ./src/LocalPlatform.IamLab.Api/
RUN dotnet restore LocalPlatform.IamLab.sln

COPY . .
RUN dotnet publish src/LocalPlatform.IamLab.Api/LocalPlatform.IamLab.Api.csproj \
    --configuration Release \
    --output /app/publish \
    --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "LocalPlatform.IamLab.Api.dll"]
