FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY oficinafiap-billing-service.sln .
COPY Oficina.Billing.Api/Oficina.Billing.Api.csproj Oficina.Billing.Api/
COPY Oficina.Billing.Application/Oficina.Billing.Application.csproj Oficina.Billing.Application/
COPY Oficina.Billing.Domain/Oficina.Billing.Domain.csproj Oficina.Billing.Domain/
COPY Oficina.Billing.Infrastructure/Oficina.Billing.Infrastructure.csproj Oficina.Billing.Infrastructure/
COPY Oficina.Billing.Domain.UnitTests/Oficina.Billing.Domain.UnitTests.csproj Oficina.Billing.Domain.UnitTests/
COPY Oficina.Billing.Application.UnitTests/Oficina.Billing.Application.UnitTests.csproj Oficina.Billing.Application.UnitTests/
COPY Oficina.Billing.Api.IntegrationTests/Oficina.Billing.Api.IntegrationTests.csproj Oficina.Billing.Api.IntegrationTests/

RUN dotnet restore "oficinafiap-billing-service.sln"

COPY . .

RUN dotnet build "oficinafiap-billing-service.sln" -c Release --no-restore

RUN dotnet test "Oficina.Billing.Domain.UnitTests/Oficina.Billing.Domain.UnitTests.csproj" -c Release --no-build --no-restore
RUN dotnet test "Oficina.Billing.Application.UnitTests/Oficina.Billing.Application.UnitTests.csproj" -c Release --no-build --no-restore

WORKDIR /src/Oficina.Billing.Api
RUN dotnet publish "Oficina.Billing.Api.csproj" -c Release -o /app/publish --no-restore --no-build

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080

RUN apt-get update && apt-get install -y curl && \
    curl -Lo /tmp/datadog-dotnet-apm.deb https://github.com/DataDog/dd-trace-dotnet/releases/download/v3.3.1/datadog-dotnet-apm_3.3.1_amd64.deb && \
    dpkg -i /tmp/datadog-dotnet-apm.deb && \
    rm /tmp/datadog-dotnet-apm.deb && \
    apt-get clean && rm -rf /var/lib/apt/lists/*

ENV CORECLR_ENABLE_PROFILING=1
ENV CORECLR_PROFILER={846F5F1C-F9AE-4B07-969E-05C26BC060D8}
ENV CORECLR_PROFILER_PATH=/opt/datadog/Datadog.Trace.ClrProfiler.Native.so
ENV DD_DOTNET_TRACER_HOME=/opt/datadog

EXPOSE 8080
ENTRYPOINT ["dotnet", "Oficina.Billing.Api.dll"]
