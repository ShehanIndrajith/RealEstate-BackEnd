# Build stage
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

# Copy project files
COPY ["RealEstate.API/RealEstate.API.csproj", "RealEstate.API/"]
COPY ["RealEstate.Core/RealEstate.Core.csproj", "RealEstate.Core/"]
COPY ["RealEstate.Shared/RealEstate.Shared.csproj", "RealEstate.Shared/"]
COPY ["RealEstate.Infrastructure/RealEstate.Infrastructure.csproj", "RealEstate.Infrastructure/"]

# NOTE: no certificate and no secrets are copied into the image. Pass secrets as
# environment variables at run time (--env-file RealEstate.API/.env) and mount the
# HTTPS certificate if you want HTTPS (-v ./certs:/root/certs:ro). See RUNNING.md.

# Restore dependencies
RUN dotnet restore "./RealEstate.API/RealEstate.API.csproj"


# Copy all source files
COPY . .
WORKDIR "/src/RealEstate.API"

# Build
RUN dotnet build "./RealEstate.API.csproj" -c $BUILD_CONFIGURATION -o /app/build

# Publish
FROM build AS publish
RUN dotnet publish "./RealEstate.API.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

# Final image (FIXED)
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=publish /app/publish .

# HTTP only by default, so the image starts without a certificate.
# For HTTPS, mount the certificate and override at run time, e.g.
#   -v ./certs:/root/certs:ro
#   -e ASPNETCORE_URLS="http://+:8080;https://+:8081"
#   -e ASPNETCORE_Kestrel__Certificates__Default__Path=/root/certs/aspnetapp.pfx
#   (the certificate password comes from the --env-file)
RUN mkdir -p /root/certs
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Development
EXPOSE 8080 8081

# Run the app
ENTRYPOINT ["dotnet", "RealEstate.API.dll"]
