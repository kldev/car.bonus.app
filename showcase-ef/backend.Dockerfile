# syntax=docker/dockerfile:1
# backend-ef do showcase: build w SDK .NET 11, uruchomienie na obrazie aspnet jako użytkownik bez roota.

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src
# najpierw ustawienia buildu i projekty: warstwa restore zostaje w cache, póki nie zmienią się paczki
COPY global.json nuget.config Directory.Build.props Directory.Packages.props .editorconfig ./
COPY src/Calculations.Domain/Calculations.Domain.csproj src/Calculations.Domain/
COPY src/Calculations.Api/Calculations.Api.csproj src/Calculations.Api/
RUN --mount=type=cache,target=/root/.nuget/packages dotnet restore src/Calculations.Api/Calculations.Api.csproj
COPY src src
RUN --mount=type=cache,target=/root/.nuget/packages \
    dotnet publish src/Calculations.Api/Calculations.Api.csproj -c Release --no-restore -o /app

FROM mcr.microsoft.com/dotnet/aspnet:11.0
WORKDIR /app
COPY --from=build /app .
# APP_UID (1654) z obrazu aspnet; port 8080 z ASPNETCORE_HTTP_PORTS obrazu
USER $APP_UID
EXPOSE 8080
# aplikacja sprawdza samą siebie (/health/ready, baza) - obraz nie ma curl ani wget
HEALTHCHECK --start-period=60s --start-interval=1s --interval=10s --timeout=5s --retries=3 \
  CMD ["dotnet", "Calculations.Api.dll", "--health-check"]
ENTRYPOINT ["dotnet", "Calculations.Api.dll"]
