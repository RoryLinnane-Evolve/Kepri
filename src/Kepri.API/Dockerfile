FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy csproj files for all projects and restore as distinct layers
COPY ["Kepri.API/Kepri.API.csproj", "Kepri.API/"]
COPY ["Kepri.Domain/Kepri.Domain.csproj", "Kepri.Domain/"]
COPY ["Kepri.Infrastructure/Kepri.Infrastructure.csproj", "Kepri.Infrastructure/"]

# Restore NuGet packages
RUN dotnet restore "Kepri.API/Kepri.API.csproj"

# Copy the entire source code
COPY . .

# Build the application
WORKDIR "/src/Kepri.API"
RUN dotnet build "Kepri.API.csproj" -c Release -o /app/build

# Publish the application
RUN dotnet publish "Kepri.API.csproj" -c Release -o /app/publish

# Build runtime image
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app/publish .

# Explicitly copy configuration files to ensure they're included
COPY ["Kepri.API/appsettings.json", "/app/"]
COPY ["Kepri.API/appsettings.*.json", "/app/"]

# Set environment variables
ENV ASPNETCORE_URLS=http://+:80
ENV ASPNETCORE_ENVIRONMENT=Production

# Expose port
EXPOSE 80

ENTRYPOINT ["dotnet", "Kepri.API.dll"]