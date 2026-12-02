module MediaLibraryTools

open System
open System.ComponentModel
open ModelContextProtocol.Protocol
open ModelContextProtocol.Server
open LibraryStorage
open FileUpload
open McpToolResults
open McpConfirmations

let private overwriteConfirmationKey = "confirm_overwrite"

let private requestOverwriteFileConfirmation (path: string) =
    booleanConfirmationRequest overwriteConfirmationKey $"A file already exists at {path}. Overwrite it?"

/// How the user answered the overwrite question, if it was asked at all.
let private overwriteAnswer (context: RequestContext<CallToolRequestParams>) =
    if isNull context.Params.InputResponses then
        NotAsked
    elif confirmedBoolean context overwriteConfirmationKey then
        Confirmed
    else
        Declined

/// Translate a workflow outcome into something the MCP client can act on.
let private respond (server: McpServer) (outcome: UploadOutcome) : CallToolResult =
    match outcome with
    | Uploaded path -> successResult $"Uploaded file to {path}"
    | Overwritten path -> successResult $"Overwrote file at {path}"
    | OverwriteNeedsConfirmation path when not server.IsMrtrSupported ->
        errorResult
            $"A file already exists at {path}. Ask the user whether to overwrite it, then retry with overwrite=true."
    | OverwriteNeedsConfirmation path -> raise (InputRequiredException(requestOverwriteFileConfirmation path, null))
    | OverwriteDeclined -> errorResult "User declined to overwrite."
    | UploadFailed message -> errorResult message

/// Decode a base64 string, returning None if it is not valid base64.
let private tryBase64 (value: string) =
    try
        Some(Convert.FromBase64String value)
    with _ ->
        None

[<McpServerToolType>]
type MusicTools(library: Library<Music>) =

    [<McpServerTool(Name = "upload_music_file");
      Description("Upload a music file to the home music library. Provide the original filename, the album, and the artist (detect these from the file's media tags when possible, otherwise collect them from the user). 'contents' must be the base64-encoded raw bytes of the file. The file is stored at <music_library_path>/<artist>/<album>/<filename>. If a file already exists there, the server asks the user to confirm the overwrite before writing; only pass overwrite=true when the user has already confirmed.")>]
    member _.uploadMusic
        (
            server: McpServer,
            context: RequestContext<CallToolRequestParams>,
            [<Description("Artist name")>] artist: string,
            [<Description("Album name")>] album: string,
            [<Description("Destination filename")>] filename: string,
            [<Description("Base64-encoded raw bytes of the file.")>] contents: string,
            [<Description("Set to true only after the user confirms overwriting an existing file.")>] ?overwrite: bool
        ) : CallToolResult =

        let overwrite = defaultArg overwrite false

        match tryBase64 contents with
        | None -> errorResult "'contents' must be base64-encoded."
        | Some bytes ->
            let request =
                {
                    Creator = artist
                    ParentCollection = album
                    Filename = filename
                    FileContents = bytes
                    AllowOverwrite = overwrite
                }

            respond server (upload library (overwriteAnswer context) request)

[<McpServerToolType>]
type AudioBookTools(library: Library<Audiobooks>) =

    [<McpServerTool(Name = "upload_audiobook_file");
      Description("Upload an audiobook file to the home audiobook library. Provide the original filename, the book title, and the author (detect these from the file's media tags when possible, otherwise collect them from the user). 'contents' must be the base64-encoded raw bytes of the file. The file is stored at <audiobook_library_path>/<author>/<title>/<filename>. If a file already exists there, the server asks the user to confirm the overwrite before writing; only pass overwrite=true when the user has already confirmed.")>]
    member _.uploadAudiobook
        (
            server: McpServer,
            context: RequestContext<CallToolRequestParams>,
            [<Description("Author name")>] author: string,
            [<Description("Book title")>] title: string,
            [<Description("Destination filename")>] filename: string,
            [<Description("Base64-encoded raw bytes of the file.")>] contents: string,
            [<Description("Set to true only after the user confirms overwriting an existing file.")>] ?overwrite: bool
        ) : CallToolResult =

        let overwrite = defaultArg overwrite false

        match tryBase64 contents with
        | None -> errorResult "'contents' must be base64-encoded."
        | Some bytes ->
            let request =
                {
                    Creator = author
                    ParentCollection = title
                    Filename = filename
                    FileContents = bytes
                    AllowOverwrite = overwrite
                }

            respond server (upload library (overwriteAnswer context) request)
