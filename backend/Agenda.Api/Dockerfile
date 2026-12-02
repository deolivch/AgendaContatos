FROM mcr.microsoft.com/dotnet/sdk:8.0.408 AS build
WORKDIR /src
COPY Agenda.Api.csproj ./
RUN dotnet restore Agenda.Api.csproj
COPY . ./
RUN dotnet publish Agenda.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*
USER $APP_UID
COPY --from=build --chown=$APP_UID:$APP_UID /app/publish ./
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "Agenda.Api.dll"]
