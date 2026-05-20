FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY Festivo.sln ./
COPY WebApp/WebApp.csproj WebApp/
RUN dotnet restore WebApp/WebApp.csproj
COPY . .
RUN dotnet publish WebApp/WebApp.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM nginx:alpine AS final
RUN sed -i 's|error_log[[:space:]]*/var/log/nginx/error.log[[:space:]]*notice;|error_log /var/log/nginx/error.log warn;|' /etc/nginx/nginx.conf
COPY WebApp/nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/publish/wwwroot /usr/share/nginx/html
EXPOSE 80
