FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0.405-noble AS builder
WORKDIR /source
COPY NBXplorer/NBXplorer.csproj NBXplorer/NBXplorer.csproj
COPY NBXplorer.Client/NBXplorer.Client.csproj NBXplorer.Client/NBXplorer.Client.csproj
# Cache some dependencies
RUN cd NBXplorer && dotnet restore && cd ..
COPY . .
RUN cd NBXplorer && \
    dotnet publish --output /app/ --configuration Release
# With SOURCE_DATE_EPOCH set, the same commit gives the same image per platform: replace the build times that dotnet publish writes
ARG SOURCE_DATE_EPOCH
RUN if [ -n "$SOURCE_DATE_EPOCH" ]; then \
      sed -i -E "s/(\"Last-Modified\",\"Value\":\")[^\"]*/\1$(LC_ALL=C date -u -d "@$SOURCE_DATE_EPOCH" '+%a, %d %b %Y %H:%M:%S GMT')/g" /app/NBXplorer.staticwebassets.endpoints.json; \
    fi

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16-noble
WORKDIR /app

# With SOURCE_DATE_EPOCH set, take the Ubuntu packages as they were one hour before that time.
# apt knows the snapshot server for amd64 only, so it is named here for ARM (ports.ubuntu.com).
ARG SOURCE_DATE_EPOCH
RUN if [ -n "$SOURCE_DATE_EPOCH" ]; then \
      SNAPSHOT="--snapshot=$(date -u -d "@$((SOURCE_DATE_EPOCH - 3600))" +%Y%m%dT%H%M%SZ) -o Acquire::Snapshots::URI::Host::ports.ubuntu.com=https://snapshot.ubuntu.com/ubuntu/@SNAPSHOTID@/"; \
    fi && \
    apt-get update $SNAPSHOT && apt-get install -y --no-install-recommends $SNAPSHOT curl && \
    rm -rf /var/lib/apt/lists/* /var/log/apt/* /var/log/dpkg.log /var/cache/ldconfig/aux-cache

RUN mkdir /datadir
ENV NBXPLORER_DATADIR=/datadir
VOLUME /datadir

COPY --from=builder "/app" .
ENTRYPOINT ["dotnet", "NBXplorer.dll"]
