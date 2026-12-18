# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build
WORKDIR /src

# Copia propriedades de build e o csproj, e restaura dependências em uma camada separada
COPY ["Directory.Build.props", "."]
COPY ["src/Alexandria/Alexandria.csproj", "src/Alexandria/"]
RUN dotnet restore "src/Alexandria/Alexandria.csproj"

# Copia o restante do código-fonte e publica a aplicação
COPY src/ src/
WORKDIR "/src/src/Alexandria"
RUN dotnet publish "Alexandria.csproj" -c Release -o /app/publish --no-restore /p:UseAppHost=false

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine AS final
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

COPY --from=build /app/publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "Alexandria.dll"]
