# Dockerfile for Gate Register (Linux container).
# Visual Studio uses it for the "Container (Dockerfile)" launch profile; the build context is the
# solution folder (see <DockerfileContext> in the .csproj and docker-compose.yml).
# Multi-stage build: the SDK image compiles the app, the much smaller ASP.NET runtime image runs it.

# ---- base: runtime image (Visual Studio also uses this stage for fast debugging) ----
FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS base
USER root
# Fonts for the PDF reports (the runtime image has none); create the data folder for SQLite.
RUN apt-get update \
 && apt-get install -y --no-install-recommends fonts-dejavu-core \
 && rm -rf /var/lib/apt/lists/* \
 && mkdir -p /app/data && chown "$APP_UID" /app/data
# (Set in the base stage, so Visual Studio debugging uses it too.)
# The SQLite database and the data-protection keys live in /app/data: mount a volume there,
# otherwise all data is lost when the container is replaced.
ENV ConnectionStrings__GateRegister="Data Source=/app/data/gateregister.db"
VOLUME /app/data
# Run as the built-in non-root user, not as root.
USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

# ---- build: restore packages (incl. Bootstrap via LibMan) and compile ----
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
# Copy only the project file first, so "dotnet restore" is cached until the packages change.
COPY ["GateRegister/GateRegister.csproj", "GateRegister/"]
RUN dotnet restore "./GateRegister/GateRegister.csproj"
COPY . .
WORKDIR "/src/GateRegister"
RUN dotnet build "./GateRegister.csproj" -c $BUILD_CONFIGURATION -o /app/build

# ---- publish: the files that go into the final image ----
FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./GateRegister.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

# ---- final: runtime image with the published app ----
FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "GateRegister.dll"]
