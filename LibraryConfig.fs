module LibraryConfig

open System
open System.IO

/// Filesystem roots for the two libraries this server manages.
type LibraryPaths = {
    MusicLibraryPath: string
    AudiobookLibraryPath: string
}

/// Network settings for the MCP HTTP endpoint.
type ServerSettings = {
    Address: string
    Port: int
}

/// The complete media-library configuration.
type AppConfig = {
    LibraryPaths: LibraryPaths
    Server: ServerSettings
}

let private defaultAddress = "127.0.0.1"
let private defaultPort = 12345

/// Read an environment variable, treating blank values as unset.
let private environmentValue (name: string) =
    match Environment.GetEnvironmentVariable name with
    | null -> None
    | value when String.IsNullOrWhiteSpace value -> None
    | value -> Some (value.Trim ())

let private portFromEnvironment () =
    match environmentValue "SERVER_PORT" with
    | None -> Ok defaultPort
    | Some value ->
        match Int32.TryParse value with
        | true, port when port >= 1 && port <= 65535 -> Ok port
        | true, port ->
            Error $"SERVER_PORT must be between 1 and 65535, but was {port}."
        | false, _ ->
            Error $"SERVER_PORT must be an integer, but was '{value}'."

/// Load the server configuration from environment variables.
///
///     MUSIC_LIBRARY_PATH      required
///     AUDIOBOOK_LIBRARY_PATH  required
///     SERVER_ADDRESS          optional, defaults to 127.0.0.1
///     SERVER_PORT             optional, defaults to 12345
///
/// Relative library paths are resolved against the process's current directory.
let load () : Result<AppConfig, string> =
    let musicPath = environmentValue "MUSIC_LIBRARY_PATH" in
    let audiobooksPath = environmentValue "AUDIOBOOK_LIBRARY_PATH" in

    let missing =
        [
            if musicPath.IsNone then
                "MUSIC_LIBRARY_PATH"
            if audiobooksPath.IsNone then
                "AUDIOBOOK_LIBRARY_PATH"
        ]
    in

    match musicPath, audiobooksPath with
    | Some music, Some audiobooks ->
        match portFromEnvironment () with
        | Error error -> Error error
        | Ok port ->
            Ok {
                LibraryPaths = {
                    MusicLibraryPath = Path.GetFullPath music
                    AudiobookLibraryPath = Path.GetFullPath audiobooks
                }
                Server = {
                    Address =
                        environmentValue "SERVER_ADDRESS"
                        |> Option.defaultValue defaultAddress
                    Port = port
                }
            }
    | _ ->
        let names = String.Join(", ", missing) in
        Error $"Missing required environment variables: {names}."
