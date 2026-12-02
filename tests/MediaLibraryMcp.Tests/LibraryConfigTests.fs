module LibraryConfigTests

open System.Collections.Generic
open System.IO
open NUnit.Framework
open FsUnit
open LibraryConfig

/// A stand-in for the process environment.
let private variables (pairs: (string * string) list) : IReadOnlyDictionary<string, string> = readOnlyDict pairs

/// The minimum configuration, plus any overrides a test cares about.
let private environmentWith (overrides: (string * string) list) =
    variables (
        [ "MUSIC_LIBRARY_PATH", "/music"; "AUDIOBOOK_LIBRARY_PATH", "/audiobooks" ]
        @ overrides
    )

let private expectedConfig musicPath audiobooksPath address port : AppConfig =
    {
        LibraryPaths =
            {
                MusicLibraryPath = Path.GetFullPath musicPath
                AudiobookLibraryPath = Path.GetFullPath audiobooksPath
            }
        Server = { Address = address; Port = port }
    }

/// FsUnit boxes the two sides of `should equal`, so the expected value has to
/// name its error type explicitly or it is inferred as obj and never compares equal.
let private configured (config: AppConfig) : Result<AppConfig, string> = Ok config
let private rejected (message: string) : Result<AppConfig, string> = Error message

[<Test>]
let ``loadFrom falls back to the documented defaults`` () =
    loadFrom (environmentWith [])
    |> should equal (configured (expectedConfig "/music" "/audiobooks" "127.0.0.1" 12345))

[<Test>]
let ``loadFrom uses the configured address and port`` () =
    loadFrom (environmentWith [ "SERVER_ADDRESS", "0.0.0.0"; "SERVER_PORT", "8080" ])
    |> should equal (configured (expectedConfig "/music" "/audiobooks" "0.0.0.0" 8080))

[<Test>]
let ``loadFrom reports both missing library paths at once`` () =
    loadFrom (variables [])
    |> should equal (rejected "Missing required environment variables: MUSIC_LIBRARY_PATH, AUDIOBOOK_LIBRARY_PATH.")

[<Test>]
let ``loadFrom names only the library path that is missing`` () =
    loadFrom (variables [ "MUSIC_LIBRARY_PATH", "/music" ])
    |> should equal (rejected "Missing required environment variables: AUDIOBOOK_LIBRARY_PATH.")

[<TestCase("")>]
[<TestCase("   ")>]
let ``loadFrom treats a blank library path as missing`` (blank: string) =
    loadFrom (variables [ "MUSIC_LIBRARY_PATH", blank; "AUDIOBOOK_LIBRARY_PATH", "/audiobooks" ])
    |> should equal (rejected "Missing required environment variables: MUSIC_LIBRARY_PATH.")

[<TestCase("0", "SERVER_PORT must be between 1 and 65535, but was 0.")>]
[<TestCase("65536", "SERVER_PORT must be between 1 and 65535, but was 65536.")>]
let ``loadFrom rejects a port outside the valid range`` (port: string) (expectedError: string) =
    loadFrom (environmentWith [ "SERVER_PORT", port ])
    |> should equal (rejected expectedError)

[<TestCase("http", "SERVER_PORT must be an integer, but was 'http'.")>]
[<TestCase("80.5", "SERVER_PORT must be an integer, but was '80.5'.")>]
let ``loadFrom rejects a port that is not an integer`` (port: string) (expectedError: string) =
    loadFrom (environmentWith [ "SERVER_PORT", port ])
    |> should equal (rejected expectedError)

[<Test>]
let ``loadFrom trims surrounding whitespace from values`` () =
    loadFrom (
        variables
            [
                "MUSIC_LIBRARY_PATH", "  /music  "
                "AUDIOBOOK_LIBRARY_PATH", "\t/audiobooks\t"
            ]
    )
    |> should equal (configured (expectedConfig "/music" "/audiobooks" "127.0.0.1" 12345))

[<Test>]
let ``loadFrom resolves relative library paths against the working directory`` () =
    loadFrom (
        variables
            [
                "MUSIC_LIBRARY_PATH", "relative-music"
                "AUDIOBOOK_LIBRARY_PATH", "/audiobooks"
            ]
    )
    |> should equal (configured (expectedConfig "relative-music" "/audiobooks" "127.0.0.1" 12345))
