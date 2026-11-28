# Contexto de build: pasta backend/ (precisa do projeto Shared).
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copia só os .csproj e restaura primeiro: o cache dos pacotes não se perde a cada mudança de código.
COPY Shared/Shared.csproj Shared/
COPY ImpressaoApi/ImpressaoApi.csproj ImpressaoApi/
RUN dotnet restore ImpressaoApi/ImpressaoApi.csproj

COPY Shared/ Shared/
COPY ImpressaoApi/ ImpressaoApi/
RUN dotnet publish ImpressaoApi/ImpressaoApi.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "ImpressaoApi.dll"]
