# syntax=docker/dockerfile:1

FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:11.0 AS build
ARG TARGETARCH
WORKDIR /repo
COPY . .
# Compiled for the processor in advance, so that it starts faster and with less memory.
RUN --mount=type=cache,target=/root/.nuget/packages \
    dotnet publish src/GarageBuddy.Web -c Release -a $TARGETARCH --no-self-contained -p:PublishReadyToRun=true -o /app
RUN mkdir /data

# An image without a shell and other tools. "Extra" brings the languages and the time zones.
FROM mcr.microsoft.com/dotnet/aspnet:11.0-resolute-chiseled-extra
WORKDIR /app
COPY --from=build /app .
COPY --from=build --chown=$APP_UID --chmod=700 /data /data
ENV DataFolder=/data
VOLUME /data
EXPOSE 8080
USER $APP_UID
HEALTHCHECK --interval=60s --start-period=60s --start-interval=3s CMD ["dotnet", "GarageBuddy.Web.dll", "healthcheck"]
ENTRYPOINT ["dotnet", "GarageBuddy.Web.dll"]
