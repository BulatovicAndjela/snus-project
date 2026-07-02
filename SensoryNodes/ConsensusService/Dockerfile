FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["ConsensusService/ConsensusService.csproj", "ConsensusService/"]
COPY ["Shared/Shared.csproj", "Shared/"]
RUN dotnet restore "ConsensusService/ConsensusService.csproj"
COPY . .
RUN dotnet build "ConsensusService/ConsensusService.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "ConsensusService/ConsensusService.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "ConsensusService.dll"]
