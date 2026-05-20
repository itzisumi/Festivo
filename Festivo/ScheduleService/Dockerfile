FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY Festivo.sln ./
COPY ScheduleService/ScheduleService.csproj ScheduleService/
COPY Shared/Shared.csproj Shared/
RUN dotnet restore ScheduleService/ScheduleService.csproj
COPY . .
RUN dotnet publish ScheduleService/ScheduleService.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "ScheduleService.dll"]
