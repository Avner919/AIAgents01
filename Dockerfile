FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY Exchange/ Exchange/
COPY Exchange.Api/ Exchange.Api/
RUN dotnet publish Exchange.Api/Exchange.Api.csproj -c Release -o /out /p:UseAppHost=false \
    && rm -f /out/exchangeNlog.config

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /out/ ./
ENV ASPNETCORE_URLS=http://0.0.0.0:5080 \
    ASPNETCORE_ENVIRONMENT=Production \
    AdminApi__EnableExchange=false
EXPOSE 5080
USER $APP_UID
ENTRYPOINT ["dotnet", "Exchange.Api.dll"]
