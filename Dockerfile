
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

COPY SorayaJoon.csproj ./

RUN dotnet restore SorayaJoon.csproj

COPY . .

RUN dotnet publish SorayaJoon.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/runtime:10.0

WORKDIR /app

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "SorayaJoon.dll"]
