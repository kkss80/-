# Этап сборки
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["BowlingClub.Api.csproj", "./"]
RUN dotnet restore "BowlingClub.Api.csproj"
COPY . .
RUN dotnet publish "BowlingClub.Api.csproj" -c Release -o /app/publish

# Этап запуска
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
# Render сам подставит переменную PORT, но на всякий случай слушаем 0.0.0.0
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "BowlingClub.Api.dll"]