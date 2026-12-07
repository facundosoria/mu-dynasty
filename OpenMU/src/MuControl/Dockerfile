FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
EXPOSE 8080

ENV ASPNETCORE_URLS=http://+:8080
ENV MUCONTROL_DATA_PATH=/data

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish MuControl/MUnique.OpenMU.MuControl.csproj -c Release -o /app/publish

FROM runtime AS final
WORKDIR /app
COPY --from=build /app/publish .

RUN mkdir -p /data && chown 1000:1000 /data

ARG APP_UID=1000
USER ${APP_UID}

VOLUME ["/data"]
ENTRYPOINT ["dotnet", "MUnique.OpenMU.MuControl.dll"]
