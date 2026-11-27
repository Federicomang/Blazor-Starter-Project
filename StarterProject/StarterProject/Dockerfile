ARG DOTNET_VERSION=10.0

# Base image
FROM mcr.microsoft.com/dotnet/aspnet:${DOTNET_VERSION} AS base

# Install tzdata (required for timezone support)
USER root
RUN apt-get update && apt-get install -y tzdata

# Set the timezone
ENV TZ=Europe/Rome

# Switch back to original user
USER $APP_UID

WORKDIR /app
EXPOSE 8080

# Build stage
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src
COPY StarterProject/ ./StarterProject/
COPY BlazorFeatures.Package/ ./BlazorFeatures.Package/
COPY BlazorFeatures.Tools/ ./BlazorFeatures.Tools/
WORKDIR /src/StarterProject/StarterProject/StarterProject

# Publish stage
FROM build AS publish
ARG BUILD_CONFIGURATION=Release
ARG DOTNET_VERSION
RUN dotnet publish "./StarterProject.csproj" -c "$BUILD_CONFIGURATION" -f "net${DOTNET_VERSION}" -o /app/publish /p:UseAppHost=false

# Final image
FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "StarterProject.dll"]
