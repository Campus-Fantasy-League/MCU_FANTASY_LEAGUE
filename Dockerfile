# Used by Render to build and run the app. You do NOT need Docker installed.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Directory.Build.props .
COPY FantasyLeague.Web/FantasyLeague.Web.csproj FantasyLeague.Web/
RUN dotnet restore FantasyLeague.Web/FantasyLeague.Web.csproj
COPY FantasyLeague.Web/ FantasyLeague.Web/
RUN dotnet publish FantasyLeague.Web/FantasyLeague.Web.csproj -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
ENTRYPOINT ["dotnet", "FantasyLeague.Web.dll"]
