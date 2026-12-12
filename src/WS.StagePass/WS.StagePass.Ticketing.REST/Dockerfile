FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY ["src/WS.StagePass/WS.StagePass.Ticketing.REST/WS.StagePass.Ticketing.csproj", "WS.StagePass/WS.StagePass.Ticketing.REST/"]
COPY ["src/WS.StagePass/WS.StagePass.SharedContracts/WS.StagePass.SharedContracts.csproj", "WS.StagePass/WS.StagePass.SharedContracts/"]
RUN dotnet restore "WS.StagePass/WS.StagePass.Ticketing.REST/WS.StagePass.Ticketing.csproj"

COPY ["src/WS.StagePass/WS.StagePass.Ticketing.REST/", "WS.StagePass/WS.StagePass.Ticketing.REST/"]
COPY ["src/WS.StagePass/WS.StagePass.SharedContracts/", "WS.StagePass/WS.StagePass.SharedContracts/"]
WORKDIR "/src/WS.StagePass/WS.StagePass.Ticketing.REST"
RUN dotnet publish "WS.StagePass.Ticketing.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "WS.StagePass.Ticketing.dll"]