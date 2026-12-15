# Контейнеризация Windows Forms требует Windows-контейнеров.
# Этот Dockerfile предназначен для сборки и запуска тестов в Linux-контейнере
# только после выделения кроссплатформенной библиотеки бизнес-логики.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet test tests/MotorMaster.Tests/MotorMaster.Tests.csproj --configuration Release
