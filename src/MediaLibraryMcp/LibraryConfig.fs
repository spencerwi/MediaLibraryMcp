module LibraryConfig

open System
open System.Collections
open System.Collections.Generic
open System.IO

/// Filesystem roots for the two libraries this server manages.
type LibraryPaths =
    {
        MusicLibraryPath: string
        AudiobookLibraryPath: string
    }

/// Network settings for the MCP HTTP endpoint.
type ServerSettings = { Address: string; Port: int }

/// The complete media-library configuration.
type AppConfig =
    {
        LibraryPaths: LibraryPaths
        Server: ServerSettings
    }

let private defaultAddress = "127.0.0.1"
let private defaultPort = 12345

/// Read a variable from the given set, treating blank values as unset.
let private variableFrom (variables: IReadOnlyDictionary<string, string>) (name: string) =
    match variables.TryGetValue name with
    | true, value when not (String.IsNullOrWhiteSpace value) -> Some(value.Trim())
    | _ -> None

let private portFrom (variables: IReadOnlyDictionary<string, string>) =
    match variableFrom variables "SERVER_PORT" with
    | None -> Ok defaultPort
    | Some value ->
        match Int32.TryParse value with
        | true, port when port >= 1 && port <= 65535 -> Ok port
        | true, port -> Error $"SERVER_PORT must be between 1 and 65535, but was {port}."
        | false, _ -> Error $"SERVER_PORT must be an integer, but was '{value}'."

/// Load the server configuration from a set of environment variables.
///
///     MUSIC_LIBRARY_PATH      required
///     AUDIOBOOK_LIBRARY_PATH  required
///     SERVER_ADDRESS          optional, defaults to 127.0.0.1
///     SERVER_PORT             optional, defaults to 12345
///
/// Relative library paths are resolved against the process's current directory.
let loadFrom (variables: IReadOnlyDictionary<string, string>) : Result<AppConfig, string> =
    let musicPath = variableFrom variables "MUSIC_LIBRARY_PATH"
    let audiobooksPath = variableFrom variables "AUDIOBOOK_LIBRARY_PATH"

    let missing =
        [
            if musicPath.IsNone then
                "MUSIC_LIBRARY_PATH"
            if audiobooksPath.IsNone then
                "AUDIOBOOK_LIBRARY_PATH"
        ]

    match musicPath, audiobooksPath with
    | Some music, Some audiobooks ->
        match portFrom variables with
        | Error error -> Error error
        | Ok port ->
            Ok
                {
                    LibraryPaths =
                        {
                            MusicLibraryPath = Path.GetFullPath music
                            AudiobookLibraryPath = Path.GetFullPath audiobooks
                        }
                    Server =
                        {
                            Address = variableFrom variables "SERVER_ADDRESS" |> Option.defaultValue defaultAddress
                            Port = port
                        }
                }
    | _ ->
        let names = String.Join(", ", missing)
        Error $"Missing required environment variables: {names}."

/// The process's environment variables, as the settings this app cares about are read from.
let processEnvironment () : IReadOnlyDictionary<string, string> =
    Environment.GetEnvironmentVariables()
    |> Seq.cast<DictionaryEntry>
    |> Seq.choose (fun entry ->
        match entry.Key, entry.Value with
        | (:? string as name), (:? string as value) -> Some(name, value)
        | _ -> None)
    |> readOnlyDict

/// Load the server configuration from the process environment.
let load () = loadFrom (processEnvironment ())
