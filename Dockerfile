FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src
COPY src/Payroll.Api/Payroll.Api.csproj src/Payroll.Api/
RUN dotnet restore src/Payroll.Api/Payroll.Api.csproj
COPY src/ src/
RUN dotnet publish src/Payroll.Api/Payroll.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:11.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "Payroll.Api.dll"]
