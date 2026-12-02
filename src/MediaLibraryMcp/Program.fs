open Microsoft.AspNetCore.Builder
open Microsoft.Extensions.DependencyInjection

let config =
    match LibraryConfig.load () with
    | Ok config -> config
    | Error error ->
        eprintfn "Configuration error: %s" error
        exit 1

let musicLibrary, audiobookLibrary = LibraryStorage.fromPaths config.LibraryPaths

let builder = WebApplication.CreateBuilder()

builder.Services
    .AddMcpServer()
    .WithHttpTransport()
    .WithTools<MediaLibraryTools.MusicTools>(MediaLibraryTools.MusicTools(musicLibrary))
    .WithTools<MediaLibraryTools.AudioBookTools>(MediaLibraryTools.AudioBookTools(audiobookLibrary))
|> ignore

let app = builder.Build()

app.Urls.Add($"http://{config.Server.Address}:{config.Server.Port}") |> ignore
app.MapMcp("/mcp") |> ignore
app.Run()
