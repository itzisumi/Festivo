FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY Festivo.sln ./
COPY CrowdMonitorService/CrowdMonitorService.csproj CrowdMonitorService/
COPY Shared/Shared.csproj Shared/
RUN dotnet restore CrowdMonitorService/CrowdMonitorService.csproj
COPY . .
RUN dotnet publish CrowdMonitorService/CrowdMonitorService.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "CrowdMonitorService.dll"]
