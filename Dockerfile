# Roshetta - ASP.NET Core MVC on .NET 10
# Builds the startup project (Roshetta.PL) and runs it on the port the host assigns.

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish Roshetta.PL/Roshetta.PL.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
ENV ASPNETCORE_ENVIRONMENT=Production
COPY --from=build /app/publish .
# Product images are uploaded here at runtime, so the folder has to exist in the image.
RUN mkdir -p /app/wwwroot/images/medicines/uploads
EXPOSE 8080
# Bind Kestrel to the host's PORT (Render and most PaaS set it); fall back to 8080 locally.
CMD ["sh", "-c", "exec dotnet Roshetta.PL.dll --urls http://0.0.0.0:${PORT:-8080}"]
