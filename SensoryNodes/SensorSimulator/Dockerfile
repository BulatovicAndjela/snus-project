FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["SensorSimulator/SensorSimulator.csproj", "SensorSimulator/"]
COPY ["Shared/Shared.csproj", "Shared/"]
RUN dotnet restore "SensorSimulator/SensorSimulator.csproj"
COPY . .
RUN dotnet build "SensorSimulator/SensorSimulator.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "SensorSimulator/SensorSimulator.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "SensorSimulator.dll"]
