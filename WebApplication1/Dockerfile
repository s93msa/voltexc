# Linux-container för VoltigeCore. Byggs med WebApplication1/ som kontext.
# Visual Studio (profilen "Container (Dockerfile)") använder bara steget "base" vid debug
# och monterar in den kompilerade koden, så allt appen behöver vid körning ska ligga i base.

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER root
# LibreOffice för xlsx -> pdf (LibreOfficePdfConverter).
# Typsnitt som är metriskt kompatibla med mallarnas Arial/Calibri/Cambria. Vid utveckling
# monteras dessutom C:\Windows\Fonts in för exakt samma utseende som i Windows.
# Svensk locale så att LibreOffice skriver decimalkomma i PDF:erna.
RUN apt-get update \
 && apt-get install -y --no-install-recommends \
        libreoffice-calc-nogui \
        fonts-liberation fonts-crosextra-carlito fonts-crosextra-caladea fontconfig \
        locales tzdata \
 && locale-gen sv_SE.UTF-8 \
 && rm -rf /var/lib/apt/lists/*
# LANG styr både .NET:s CurrentCulture (datumformat i mappnamn, t.ex. utskrift_2026-11-28)
# och LibreOffice. TZ ger svensk tid i tidsstämplar.
ENV LANG=sv_SE.UTF-8 \
    TZ=Europe/Stockholm
USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["VoltigeCore.csproj", "."]
RUN dotnet restore "./VoltigeCore.csproj"
COPY . .
RUN dotnet build "./VoltigeCore.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./VoltigeCore.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "VoltigeCore.dll"]
