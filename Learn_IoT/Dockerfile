FROM node:24-alpine AS ui
WORKDIR /ui
COPY frontend/package*.json ./
RUN npm ci
COPY frontend/ .
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Learn_IoT/Learn_IoT.csproj .
RUN dotnet restore
COPY Learn_IoT/ .
COPY --from=ui /ui/dist/ ./wwwroot/
RUN dotnet publish -c Release --no-restore -o /out /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /out/ .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Learn_IoT.dll"]
