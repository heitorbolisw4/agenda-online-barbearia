# Imagem da API. Build em duas etapas: a do SDK compila, a final só roda.
# Rodar da raiz do repositório: docker build -f deploy/api.Dockerfile .

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
# Copia primeiro só os .csproj: se eles não mudarem, o restore fica em cache.
COPY global.json ./
COPY src/Agenda.Domain/Agenda.Domain.csproj src/Agenda.Domain/
COPY src/Agenda.Application/Agenda.Application.csproj src/Agenda.Application/
COPY src/Agenda.Infrastructure/Agenda.Infrastructure.csproj src/Agenda.Infrastructure/
COPY src/Agenda.Web/Agenda.Web.csproj src/Agenda.Web/
RUN dotnet restore src/Agenda.Web/Agenda.Web.csproj
COPY src/ src/
RUN dotnet publish src/Agenda.Web/Agenda.Web.csproj -c Release --no-restore -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
# A imagem oficial já roda como usuário sem privilégio (app) e escuta na 8080.
USER app
ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080
ENTRYPOINT ["dotnet", "Agenda.Web.dll"]
