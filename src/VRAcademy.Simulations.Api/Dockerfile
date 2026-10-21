FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["src/VRAcademy.Simulations.Api/VRAcademy.Simulations.Api.csproj", "src/VRAcademy.Simulations.Api/"]
RUN dotnet restore "src/VRAcademy.Simulations.Api/VRAcademy.Simulations.Api.csproj"
COPY ["src/VRAcademy.Simulations.Api/", "src/VRAcademy.Simulations.Api/"]
WORKDIR "/src/src/VRAcademy.Simulations.Api"
RUN dotnet build "./VRAcademy.Simulations.Api.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./VRAcademy.Simulations.Api.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "VRAcademy.Simulations.Api.dll"]
