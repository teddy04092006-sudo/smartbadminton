# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy solution and project files for dependency restore caching
COPY SmartBadminton.sln ./
COPY SmartBadminton.Domain/SmartBadminton.Domain.csproj SmartBadminton.Domain/
COPY SmartBadminton.Application/SmartBadminton.Application.csproj SmartBadminton.Application/
COPY SmartBadminton.Infrastructure/SmartBadminton.Infrastructure.csproj SmartBadminton.Infrastructure/
COPY SmartBadminton.Web/SmartBadminton.Web.csproj SmartBadminton.Web/
COPY SmartBadminton.Tests/SmartBadminton.Tests.csproj SmartBadminton.Tests/

RUN dotnet restore SmartBadminton.Web/SmartBadminton.Web.csproj

# Copy remaining source and publish
COPY . .
WORKDIR /src/SmartBadminton.Web
RUN dotnet publish -c Release -o /app/publish --no-restore

# Stage 2: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
EXPOSE 8080

COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "SmartBadminton.Web.dll"]
