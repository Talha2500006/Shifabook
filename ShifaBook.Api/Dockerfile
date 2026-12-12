FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ShifaBook.Domain/ShifaBook.Domain.csproj ShifaBook.Domain/
COPY ShifaBook.Application/ShifaBook.Application.csproj ShifaBook.Application/
COPY ShifaBook.Infrastructure/ShifaBook.Infrastructure.csproj ShifaBook.Infrastructure/
COPY ShifaBook.Api/ShifaBook.Api.csproj ShifaBook.Api/

RUN dotnet restore ShifaBook.Api/ShifaBook.Api.csproj

COPY ShifaBook.Domain/ ShifaBook.Domain/
COPY ShifaBook.Application/ ShifaBook.Application/
COPY ShifaBook.Infrastructure/ ShifaBook.Infrastructure/
COPY ShifaBook.Api/ ShifaBook.Api/

RUN dotnet publish ShifaBook.Api/ShifaBook.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080

ENTRYPOINT ["sh", "-c", "ASPNETCORE_URLS=http://+:${PORT:-8080} dotnet ShifaBook.Api.dll"]
