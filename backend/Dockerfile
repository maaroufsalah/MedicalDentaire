# Multi-stage build: SDK to compile, slim ASP.NET runtime to run as a non-root user.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY global.json Directory.Build.props Directory.Packages.props MedicalDentaire.slnx ./
COPY src/ src/
COPY tools/ tools/
RUN dotnet publish src/MedicalDentaire.Api -c Release -o /app/api \
 && dotnet publish tools/MedicalDentaire.DbTool -c Release -o /app/dbtool

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS api
WORKDIR /app
COPY --from=build /app/api .
ENV ASPNETCORE_URLS=http://+:8080
USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "MedicalDentaire.Api.dll"]

# The ASP.NET runtime, not the bare one: the seeder uses ASP.NET Core Identity.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS dbtool
WORKDIR /app
COPY --from=build /app/dbtool .
USER app
ENTRYPOINT ["dotnet", "MedicalDentaire.DbTool.dll"]
