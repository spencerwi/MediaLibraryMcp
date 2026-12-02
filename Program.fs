open Microsoft.AspNetCore.Builder
open Microsoft.Extensions.DependencyInjection

let config =
    match LibraryConfig.load () with
    | Ok config -> config
    | Error error ->
        eprintfn "Configuration error: %s" error
        exit 1 in

let musicLibrary, audiobookLibrary = LibraryStorage.fromPaths config.LibraryPaths in

let builder = WebApplication.CreateBuilder() in

builder.Services
    .AddMcpServer()
    .WithHttpTransport()
    .WithTools<MediaLibrary.MusicTools>(MediaLibrary.MusicTools(musicLibrary))
    .WithTools<MediaLibrary.AudioBookTools>(MediaLibrary.AudioBookTools(audiobookLibrary))
|> ignore

let app = builder.Build() in
app.Urls.Add($"http://{config.Server.Address}:{config.Server.Port}") |> ignore
app.MapMcp("/mcp") |> ignore
app.Run()
