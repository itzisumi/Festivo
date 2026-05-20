FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY Festivo.sln ./
COPY TicketService/TicketService.csproj TicketService/
COPY Shared/Shared.csproj Shared/
RUN dotnet restore TicketService/TicketService.csproj
COPY . .
RUN dotnet publish TicketService/TicketService.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "TicketService.dll"]
