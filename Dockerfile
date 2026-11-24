# ---------- Stage 1: build ----------
# The SDK image contains the compiler; it is large and only needed to build the app.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy only the project file first and restore packages.
# Docker caches this layer, so packages are not downloaded again unless the .csproj changes.
COPY CampusMarket.csproj ./
RUN dotnet restore

# Now copy the rest of the source code and publish a Release build.
COPY . .
RUN dotnet publish CampusMarket.csproj -c Release -o /app/publish --no-restore

# ---------- Stage 2: runtime ----------
# The ASP.NET runtime image is much smaller: it can run the app but not compile it.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

# Listen on port 8080 inside the container (HTTP only; HTTPS is not configured in the container).
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "CampusMarket.dll"]
