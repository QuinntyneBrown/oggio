FROM node:24-alpine AS client
WORKDIR /client
COPY frontend/package*.json ./
RUN npm ci --no-audit --no-fund
COPY frontend/ .
COPY LICENSE THIRD_PARTY_NOTICES.md PRIVACY.md TERMS.md /
COPY tools/browser-notices.mjs /tools/browser-notices.mjs
COPY docs/licenses/lucide.txt /docs/licenses/lucide.txt
COPY docs/videos/assets/dm-sans-LICENSE.txt docs/videos/assets/fredoka-LICENSE.txt /docs/videos/assets/
COPY docs/design-system/tokens/tokens.css /docs/design-system/tokens/tokens.css
ENV NG_CLI_ANALYTICS=false
RUN npm run build && npm run build:admin

# DB-IP City Lite. Download and verify the two read-only maps at build time.
# No lookup sends an address outside the application.
# Reuse the server SDK so a build with prebuilt client assets needs no Docker Hub pulls.
FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS cities
WORKDIR /cities
RUN curl -fsSL --retry 3 -o dbip.tgz https://registry.npmjs.org/@ip-location-db/dbip-city-mmdb/-/dbip-city-mmdb-2.3.2026060513.tgz && \
    echo "9132063b8ee6030cc1652a05f9523b940076f7f44bfd254ca6e47fb2a3953475  dbip.tgz" | sha256sum -c - && \
    tar -xzf dbip.tgz --strip-components=1 package/dbip-city-ipv4.mmdb package/dbip-city-ipv6.mmdb package/DBIP-LICENSE && \
    rm dbip.tgz

FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS server
WORKDIR /src
COPY global.json ./
COPY backend/ backend/
# Compile ahead of time. Starting on a quarter CPU otherwise spends most of its time in the JIT.
# Restore only what the image publishes. The portable og tool has no Linux lock entry.
RUN dotnet restore backend/src/Oggio.Api --locked-mode -p:RuntimeIdentifier=linux-x64 -p:PublishReadyToRun=true && \
    dotnet restore backend/src/Oggio.Discovery --locked-mode -p:RuntimeIdentifier=linux-x64 -p:PublishReadyToRun=true
# Publish the Angular files with the API so the SDK builds Brotli and gzip assets once.
COPY --from=client /client/dist/oggio/browser/ backend/src/Oggio.Api/wwwroot/
RUN dotnet publish backend/src/Oggio.Api -c Release --no-restore -r linux-x64 --no-self-contained -p:PublishReadyToRun=true -o /api && \
    dotnet publish backend/src/Oggio.Discovery -c Release --no-restore -r linux-x64 --no-self-contained -p:PublishReadyToRun=true -o /job

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16
WORKDIR /app
COPY --from=server /api/ ./
COPY --from=server /job/ /job/
COPY --from=cities /cities/ /app/cities/
ENV Accounts__CityDatabase=/app/cities
# Keep admin files outside the family site's static assets and SPA fallback.
COPY --from=client /client/dist/admin/browser/ ./admin/
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet"]
CMD ["Oggio.Api.dll"]
