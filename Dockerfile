# API Consultorio Dental (.NET 11). Contexto: raiz del repo.
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src
COPY ConsultorioDental.Api/ConsultorioDental.Api.csproj ConsultorioDental.Api/
RUN dotnet restore ConsultorioDental.Api/ConsultorioDental.Api.csproj
COPY ConsultorioDental.Api/ ConsultorioDental.Api/
RUN dotnet publish ConsultorioDental.Api/ConsultorioDental.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "ConsultorioDental.Api.dll"]
