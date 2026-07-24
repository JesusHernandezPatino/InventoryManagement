FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["src/Inventory.Web/Inventory.Web.csproj", "src/Inventory.Web/"]
RUN dotnet restore "src/Inventory.Web/Inventory.Web.csproj"
COPY src/Inventory.Web/ src/Inventory.Web/
WORKDIR /src/src/Inventory.Web
RUN dotnet publish "Inventory.Web.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8081
COPY --from=build /app/publish .
EXPOSE 8081
ENTRYPOINT ["dotnet", "Inventory.Web.dll"]
