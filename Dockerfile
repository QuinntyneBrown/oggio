FROM node:24-alpine AS client
WORKDIR /client
COPY frontend/package*.json ./
RUN npm ci --no-audit --no-fund
COPY frontend/ .
COPY LICENSE THIRD_PARTY_NOTICES.md /
COPY tools/browser-notices.mjs /tools/browser-notices.mjs
COPY docs/licenses/lucide.txt /docs/licenses/lucide.txt
COPY docs/videos/assets/dm-sans-LICENSE.txt docs/videos/assets/fredoka-LICENSE.txt /docs/videos/assets/
COPY docs/design-system/tokens/tokens.css /docs/design-system/tokens/tokens.css
ENV NG_CLI_ANALYTICS=false
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS server
WORKDIR /src
COPY global.json ./
COPY backend/ backend/
RUN dotnet restore backend/Oggio.slnx --locked-mode
# Publish the Angular files with the API so the SDK builds Brotli and gzip assets once.
COPY --from=client /client/dist/oggio/browser/ backend/src/Oggio.Api/wwwroot/
RUN dotnet publish backend/src/Oggio.Api -c Release --no-restore -o /api && \
    dotnet publish backend/src/Oggio.Discovery -c Release --no-restore -o /job

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16
WORKDIR /app
COPY --from=server /api/ ./
COPY --from=server /job/ /job/
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet"]
CMD ["Oggio.Api.dll"]
