FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY ["src/WS.StagePass/WS.StagePass.ApiGateway/WS.StagePass.ApiGateway.csproj", "WS.StagePass/WS.StagePass.ApiGateway/"]
RUN dotnet restore "WS.StagePass/WS.StagePass.ApiGateway/WS.StagePass.ApiGateway.csproj"

COPY ["src/WS.StagePass/WS.StagePass.ApiGateway/", "WS.StagePass/WS.StagePass.ApiGateway/"]
WORKDIR "/src/WS.StagePass/WS.StagePass.ApiGateway"
RUN dotnet publish "WS.StagePass.ApiGateway.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "WS.StagePass.ApiGateway.dll"]