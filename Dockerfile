FROM node:24-bookworm-slim AS frontend
WORKDIR /src/frontend
COPY frontend/package*.json ./
RUN npm ci
COPY frontend/ ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY backend/RoomBooking.Api/RoomBooking.Api.csproj backend/RoomBooking.Api/
RUN dotnet restore backend/RoomBooking.Api
COPY backend/RoomBooking.Api/ backend/RoomBooking.Api/
RUN dotnet publish backend/RoomBooking.Api -c Release --no-restore -o /publish
COPY --from=frontend /src/frontend/dist/frontend/browser/ /publish/wwwroot/

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /publish/ ./
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "RoomBooking.Api.dll"]
