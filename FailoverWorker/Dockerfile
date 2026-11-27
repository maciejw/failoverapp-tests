FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY FailoverWorker/FailoverWorker.csproj FailoverWorker/
COPY SqlServerExclusiveWork/SqlServerExclusiveWork.csproj SqlServerExclusiveWork/
ARG NUGET_SOURCE=https://api.nuget.org/v3/index.json
RUN dotnet restore FailoverWorker/FailoverWorker.csproj --source "$NUGET_SOURCE"
COPY FailoverWorker/ FailoverWorker/
COPY SqlServerExclusiveWork/ SqlServerExclusiveWork/
RUN dotnet publish FailoverWorker/FailoverWorker.csproj -c Release --no-restore -o /out

FROM mcr.microsoft.com/dotnet/runtime:10.0
WORKDIR /app
COPY --from=build /out .
USER $APP_UID
ENTRYPOINT ["dotnet", "FailoverWorker.dll"]
