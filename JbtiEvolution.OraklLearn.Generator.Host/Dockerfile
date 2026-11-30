# escape=`

ARG WINDOWS_VERSION=ltsc2025
ARG DOTNET_CHANNEL=10.0
ARG DOTNET_INSTALL_SHA256=e8b873e18a81e5c4cd8ab69d84dac8fead291d50b3c44633cd7fddad709a13d6

# Base image for Windows Server 2025
FROM mcr.microsoft.com/windows/server:${WINDOWS_VERSION} AS base
ARG DOTNET_CHANNEL
ARG DOTNET_INSTALL_SHA256
ENV DOTNET_INSTALL_SHA256=${DOTNET_INSTALL_SHA256}

SHELL ["powershell", "-NoProfile", "-ExecutionPolicy", "Bypass", "-Command"]

# Enable Windows Media Playback feature
RUN Enable-WindowsOptionalFeature -FeatureName "MediaPlayback" -All -Online

# Install .NET 10 SDK/runtime into the base image
RUN New-Item -ItemType Directory -Force C:\temp | Out-Null ; `
    [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12 ; `
    Invoke-WebRequest -Uri "https://dot.net/v1/dotnet-install.ps1" -OutFile "C:\temp\dotnet-install.ps1" ; `
    $actual = (Get-FileHash "C:\temp\dotnet-install.ps1" -Algorithm SHA256).Hash.ToLowerInvariant() ; `
    if ($actual -ne $env:DOTNET_INSTALL_SHA256) { exit 1 } ; `
    & "C:\temp\dotnet-install.ps1" -Channel $env:DOTNET_CHANNEL -InstallDir C:\dotnet ; `
    Remove-Item "C:\temp\dotnet-install.ps1" -Force

ENV DOTNET_ROOT=C:\dotnet
ENV DOTNET_CLI_TELEMETRY_OPTOUT=1

WORKDIR C:\app


# Build stage
FROM mcr.microsoft.com/windows/server:${WINDOWS_VERSION} AS build
ARG DOTNET_CHANNEL
ARG DOTNET_INSTALL_SHA256
ENV DOTNET_INSTALL_SHA256=${DOTNET_INSTALL_SHA256}

SHELL ["powershell", "-NoProfile", "-ExecutionPolicy", "Bypass", "-Command"]

ARG BUILD_CONFIGURATION=Release
ARG BUILD_VERSION=1.0.0
ENV BUILD_VERSION=${BUILD_VERSION}

# Install .NET 10 SDK in build image
RUN New-Item -ItemType Directory -Force C:\temp | Out-Null ; `
    [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12 ; `
    Invoke-WebRequest -Uri "https://dot.net/v1/dotnet-install.ps1" -OutFile "C:\temp\dotnet-install.ps1" ; `
    $actual = (Get-FileHash "C:\temp\dotnet-install.ps1" -Algorithm SHA256).Hash.ToLowerInvariant() ; `
    if ($actual -ne $env:DOTNET_INSTALL_SHA256) { exit 1 } ; `
    & "C:\temp\dotnet-install.ps1" -Channel $env:DOTNET_CHANNEL -InstallDir C:\dotnet ; `
    Remove-Item "C:\temp\dotnet-install.ps1" -Force

ENV DOTNET_ROOT=C:\dotnet
ENV DOTNET_CLI_TELEMETRY_OPTOUT=1

WORKDIR C:\src

COPY ["JbtiEvolution.OraklLearn.Connectors.AzureBlob/JbtiEvolution.OraklLearn.Connectors.AzureBlob.csproj", "JbtiEvolution.OraklLearn.Connectors.AzureBlob/"]
COPY ["JbtiEvolution.OraklLearn.Core/JbtiEvolution.OraklLearn.Core.csproj", "JbtiEvolution.OraklLearn.Core/"]
COPY ["JbtiEvolution.OraklLearn.Instance.Core/JbtiEvolution.OraklLearn.Instance.Core.csproj", "JbtiEvolution.OraklLearn.Instance.Core/"]
COPY ["JbtiEvolution.OraklLearn.Diagnostics/JbtiEvolution.OraklLearn.Diagnostics.csproj", "JbtiEvolution.OraklLearn.Diagnostics/"]
COPY ["JbtiEvolution.OraklLearn.Generator.Host/JbtiEvolution.OraklLearn.Generator.Host.csproj", "JbtiEvolution.OraklLearn.Generator.Host/"]
COPY ["JbtiEvolution.OraklLearn.Generator/JbtiEvolution.OraklLearn.Generator.csproj", "JbtiEvolution.OraklLearn.Generator/"]
COPY ["JbtiEvolution.OraklLearn.Inference/JbtiEvolution.OraklLearn.Inference.csproj", "JbtiEvolution.OraklLearn.Inference/"]
COPY ["JbtiEvolution.OraklLearn.OpenAI/JbtiEvolution.OraklLearn.OpenAI.csproj", "JbtiEvolution.OraklLearn.OpenAI/"]
COPY ["JbtiEvolution.OraklLearn.Renderers.Html/JbtiEvolution.OraklLearn.Renderers.Html.csproj", "JbtiEvolution.OraklLearn.Renderers.Html/"]
COPY ["JbtiEvolution.OraklLearn.Renderers.Markdown/JbtiEvolution.OraklLearn.Renderers.Markdown.csproj", "JbtiEvolution.OraklLearn.Renderers.Markdown/"]
COPY ["JbtiEvolution.OraklLearn.Renderers.Pdf/JbtiEvolution.OraklLearn.Renderers.Pdf.csproj", "JbtiEvolution.OraklLearn.Renderers.Pdf/"]
COPY ["JbtiEvolution.OraklLearn.Types/JbtiEvolution.OraklLearn.Types.csproj", "JbtiEvolution.OraklLearn.Types/"]

RUN C:\dotnet\dotnet.exe restore "JbtiEvolution.OraklLearn.Generator.Host\JbtiEvolution.OraklLearn.Generator.Host.csproj" /p:TreatWarningsAsErrors=false /p:NoWarn=CS8604%3BCS8618%3BCS1591%3BCS1573 /p:NuGetAudit=true /clp:ErrorsOnly

COPY . .

WORKDIR C:\src\JbtiEvolution.OraklLearn.Generator.Host

RUN C:\dotnet\dotnet.exe build "JbtiEvolution.OraklLearn.Generator.Host.csproj" -c $env:BUILD_CONFIGURATION -o C:\app\build /p:Version=$env:BUILD_VERSION /p:IncludeSourceRevisionInInformationalVersion=false /p:TreatWarningsAsErrors=false /p:NoWarn=CS8604%3BCS8618%3BCS1591%3BCS1573 /p:NuGetAudit=true /clp:ErrorsOnly


# Publish stage
FROM build AS publish

ARG BUILD_CONFIGURATION=Release

RUN C:\dotnet\dotnet.exe publish "JbtiEvolution.OraklLearn.Generator.Host.csproj" -c $env:BUILD_CONFIGURATION -o C:\app\publish /p:UseAppHost=false /p:Version=$env:BUILD_VERSION /p:IncludeSourceRevisionInInformationalVersion=false /p:NoWarn=CS8604%3BCS8618%3BCS1591%3BCS1573 /p:TreatWarningsAsErrors=false /p:NuGetAudit=true /clp:ErrorsOnly

RUN if (Test-Path 'C:\app\publish\appsettings.secrets.json') { Remove-Item -LiteralPath 'C:\app\publish\appsettings.secrets.json' -Force }

# Final runtime image
FROM base AS final

WORKDIR C:\app

COPY --from=publish C:/app/publish/ .

ENTRYPOINT ["C:\\dotnet\\dotnet.exe", "JbtiEvolution.OraklLearn.Generator.Host.dll"]
