# syntax=docker/dockerfile:1
# Built from the root of the repository: docker build -f src/GarageBuddy.Web/Dockerfile .

FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:11.0 AS build
ARG TARGETARCH
ARG VERSION=0.0.0-dev
WORKDIR /repo
COPY . .
# Compiled for the processor in advance, so that it starts faster and with less memory.
RUN --mount=type=cache,target=/root/.nuget/packages,sharing=locked \
    dotnet publish src/GarageBuddy.Web -c Release -a $TARGETARCH --no-self-contained -p:PublishReadyToRun=true -p:Version=$VERSION -o /app
# Whichever service starts first, the keys of the site have to belong to the site.
RUN mkdir -p /data/keys

# An image without a shell and other tools. "Extra" brings the languages and the time zones.
FROM mcr.microsoft.com/dotnet/aspnet:11.0-resolute-chiseled-extra
WORKDIR /app
COPY --from=build /app .
COPY --from=build --chown=$APP_UID --chmod=700 /data /data
ENV DataFolder=/data
EXPOSE 8080
USER $APP_UID
HEALTHCHECK --interval=60s --start-period=60s --start-interval=3s CMD ["dotnet", "GarageBuddy.Web.dll", "healthcheck"]
ENTRYPOINT ["dotnet", "GarageBuddy.Web.dll"]
