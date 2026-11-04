FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source
COPY src/backend/HTTTHD.Api/HTTTHD.Api.csproj src/backend/HTTTHD.Api/
RUN dotnet restore src/backend/HTTTHD.Api/HTTTHD.Api.csproj
COPY src/backend/HTTTHD.Api/ src/backend/HTTTHD.Api/
RUN dotnet publish src/backend/HTTTHD.Api/HTTTHD.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app ./
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "HTTTHD.Api.dll"]
