# escape=`

ARG WINDOWS_VERSION=ltsc2025
ARG DOTNET_CHANNEL=10.0

FROM mcr.microsoft.com/dotnet/aspnet:${DOTNET_CHANNEL}-windowsservercore-${WINDOWS_VERSION} AS base
WORKDIR C:\app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENV DOTNET_CLI_TELEMETRY_OPTOUT=1

FROM mcr.microsoft.com/dotnet/sdk:${DOTNET_CHANNEL}-windowsservercore-${WINDOWS_VERSION} AS build
ENV DOTNET_CLI_TELEMETRY_OPTOUT=1
ARG BUILD_CONFIGURATION=Release
ARG BUILD_VERSION=1.0.0
ENV BUILD_VERSION=${BUILD_VERSION}
WORKDIR C:\src

COPY ["JbtiEvolution.OraklLearn.API/JbtiEvolution.OraklLearn.API.csproj", "JbtiEvolution.OraklLearn.API/"]
COPY ["JbtiEvolution.OraklLearn.Catalog.Dto/JbtiEvolution.OraklLearn.Catalog.Dto.csproj", "JbtiEvolution.OraklLearn.Catalog.Dto/"]
COPY ["JbtiEvolution.OraklLearn.Connectors.AzureBlob/JbtiEvolution.OraklLearn.Connectors.AzureBlob.csproj", "JbtiEvolution.OraklLearn.Connectors.AzureBlob/"]
COPY ["JbtiEvolution.OraklLearn.Core/JbtiEvolution.OraklLearn.Core.csproj", "JbtiEvolution.OraklLearn.Core/"]
COPY ["JbtiEvolution.OraklLearn.Diagnostics/JbtiEvolution.OraklLearn.Diagnostics.csproj", "JbtiEvolution.OraklLearn.Diagnostics/"]
COPY ["JbtiEvolution.OraklLearn.Security/JbtiEvolution.OraklLearn.Security.csproj", "JbtiEvolution.OraklLearn.Security/"]
COPY ["JbtiEvolution.OraklLearn.Instance.Core/JbtiEvolution.OraklLearn.Instance.Core.csproj", "JbtiEvolution.OraklLearn.Instance.Core/"]
COPY ["JbtiEvolution.OraklLearn.RevisionProject.Core/JbtiEvolution.OraklLearn.RevisionProject.Core.csproj", "JbtiEvolution.OraklLearn.RevisionProject.Core/"]
COPY ["JbtiEvolution.OraklLearn.Types/JbtiEvolution.OraklLearn.Types.csproj", "JbtiEvolution.OraklLearn.Types/"]
RUN dotnet restore "JbtiEvolution.OraklLearn.API\JbtiEvolution.OraklLearn.API.csproj" /p:TreatWarningsAsErrors=false /p:NoWarn=CS8604%3BCS8618%3BCS1591%3BCS1573 /p:NuGetAudit=true /clp:ErrorsOnly

COPY . .
WORKDIR C:\src\JbtiEvolution.OraklLearn.API
RUN dotnet publish "JbtiEvolution.OraklLearn.API.csproj" -c %BUILD_CONFIGURATION% -o C:\app\publish /p:UseAppHost=false /p:Version=%BUILD_VERSION% /p:IncludeSourceRevisionInInformationalVersion=false /p:TreatWarningsAsErrors=false /p:NoWarn=CS8604%3BCS8618%3BCS1591 /p:NuGetAudit=true /clp:ErrorsOnly --no-restore
RUN if exist C:\app\publish\appsettings.secrets.json del /f /q C:\app\publish\appsettings.secrets.json

FROM base AS final
WORKDIR C:\app
COPY --from=build C:/app/publish/ .
ENTRYPOINT ["dotnet", "JbtiEvolution.OraklLearn.API.dll"]
