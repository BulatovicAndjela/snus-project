FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 5001

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["IngestionService/IngestionService.csproj", "IngestionService/"]
COPY ["Shared/Shared.csproj", "Shared/"]
RUN dotnet restore "IngestionService/IngestionService.csproj"
COPY . .
RUN dotnet build "IngestionService/IngestionService.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "IngestionService/IngestionService.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "IngestionService.dll"]
