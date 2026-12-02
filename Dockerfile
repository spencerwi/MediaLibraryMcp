# syntax=docker/dockerfile:1

# Build the server. .NET 11 images are Ubuntu 26.04 based ("resolute"); there is
# no noble or Debian variant for this major version.
FROM mcr.microsoft.com/dotnet/sdk:11.0-resolute AS build
WORKDIR /src
COPY global.json ./
COPY src/Directory.Build.props src/
COPY src/MediaLibraryMcp/MediaLibraryMcp.fsproj src/MediaLibraryMcp/
RUN dotnet restore src/MediaLibraryMcp/MediaLibraryMcp.fsproj
COPY src/ src/
RUN dotnet publish src/MediaLibraryMcp/MediaLibraryMcp.fsproj -c Release -o /app --no-restore

# Create the default library roots so the app can write to them even when no
# volumes are mounted (writes then land in the container's ephemeral layer).
RUN mkdir -p /media/music /media/audiobooks

# Run on the smallest ASP.NET Core runtime image. Chiseled images have no shell
# or package manager. .NET 11's Ubuntu images are "resolute" (26.04).
FROM mcr.microsoft.com/dotnet/aspnet:11.0-resolute-chiseled AS runtime
WORKDIR /app
COPY --from=build /app ./
COPY --from=build --chown=1000:1000 /media /media

# Container defaults. SERVER_ADDRESS must be 0.0.0.0 so the port is reachable
# from outside the container; mount the libraries at the paths below.
# HOME=/tmp gives the arbitrary UID a writable home for any .NET component that
# looks for one (the chiseled image only has a passwd entry for its own user).
ENV MUSIC_LIBRARY_PATH=/media/music \
    AUDIOBOOK_LIBRARY_PATH=/media/audiobooks \
    SERVER_ADDRESS=0.0.0.0 \
    SERVER_PORT=12345 \
    HOME=/tmp

EXPOSE 12345

# UID/GID 1000 matches the first regular user on most Linux hosts, so bind
# mounts owned by that user are writable without chown. Override with
# `docker run --user <uid>:<gid>` if your host user has a different ID.
USER 1000:1000
ENTRYPOINT ["dotnet", "MediaLibraryMcp.dll"]
