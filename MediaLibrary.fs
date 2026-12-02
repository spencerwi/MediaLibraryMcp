module MediaLibrary

open System.ComponentModel
open ModelContextProtocol.Protocol
open ModelContextProtocol.Server
open LibraryStorage
open McpUtils

let private requestOverwriteFileConfirmation (path: string) =
    booleanConfirmationRequest
        "confirm_overwrite"
        $"A file already exists at {path}. Overwrite it?"

let private userHasConfirmedFileOverwrite (context: RequestContext<CallToolRequestParams>) =
    confirmedBoolean context "confirm_overwrite"

let private addFileWithOverwriteAllowed
    (successMessage: string -> string)
    (library: Library<'kind>)
    (request: AddFileRequest)
    =
    match library.Add { request with AllowOverwrite = true } with
    | Ok (FileAdded path) -> successResult (successMessage path)
    | Ok (FileAlreadyExists path) -> errorResult $"Could not overwrite {path}."
    | Error error -> errorResult error.Message

let private uploadFile
    (server: McpServer)
    (context: RequestContext<CallToolRequestParams>)
    (library: Library<'kind>)
    (request: AddFileRequest)
    =
    match context.Params.InputResponses with
    | null ->
        if request.AllowOverwrite then
            addFileWithOverwriteAllowed (fun path -> $"Uploaded file to {path}") library request
        else
            match library.Add request with
            | Ok (FileAdded path) ->
                successResult $"Uploaded file to {path}"
            | Ok (FileAlreadyExists path) ->
                if not server.IsMrtrSupported then
                    errorResult
                        $"A file already exists at {path}. Ask the user whether to overwrite it, then retry with overwrite=true."
                else
                    raise (InputRequiredException(requestOverwriteFileConfirmation path, null))
            | Error error ->
                errorResult error.Message
    | _ ->
        if userHasConfirmedFileOverwrite context then
            addFileWithOverwriteAllowed (fun path -> $"Overwrote file at {path}") library request
        else
            errorResult "User declined to overwrite."

[<McpServerToolType>]
type MusicTools(library: Library<Music>) =

    [<McpServerTool(Name = "upload_music_file");
      Description(
          "Upload a music file to the home music library. Provide the original filename, the album, and the artist (detect these from the file's media tags when possible, otherwise collect them from the user). 'contents' must be the base64-encoded raw bytes of the file. The file is stored at <music_library_path>/<artist>/<album>/<filename>. If a file already exists there, the server asks the user to confirm the overwrite before writing; only pass overwrite=true when the user has already confirmed."
      )>]
    member _.uploadMusic
        (
            server: McpServer,
            context: RequestContext<CallToolRequestParams>,
            [<Description("Artist name")>] artist: string,
            [<Description("Album name")>] album: string,
            [<Description("Destination filename")>] filename: string,
            [<Description("Base64-encoded raw bytes of the file.")>] contents: string,
            [<Description("Set to true only after the user confirms overwriting an existing file.")>]
            ?overwrite: bool
        ) : CallToolResult =

        let overwrite = defaultArg overwrite false in

        match tryBase64 contents with
        | None ->
            errorResult "'contents' must be base64-encoded."
        | Some bytes ->
            let request = {
                Creator = artist
                ParentCollection = album
                Filename = filename
                FileContents = bytes
                AllowOverwrite = overwrite
            } in

            uploadFile server context library request

[<McpServerToolType>]
type AudioBookTools(library: Library<Audiobooks>) =

    [<McpServerTool(Name = "upload_audiobook_file");
      Description(
          "Upload an audiobook file to the home audiobook library. Provide the original filename, the book title, and the author (detect these from the file's media tags when possible, otherwise collect them from the user). 'contents' must be the base64-encoded raw bytes of the file. The file is stored at <audiobook_library_path>/<author>/<title>/<filename>. If a file already exists there, the server asks the user to confirm the overwrite before writing; only pass overwrite=true when the user has already confirmed."
      )>]
    member _.uploadAudiobook
        (
            server: McpServer,
            context: RequestContext<CallToolRequestParams>,
            [<Description("Author name")>] author: string,
            [<Description("Book title")>] title: string,
            [<Description("Destination filename")>] filename: string,
            [<Description("Base64-encoded raw bytes of the file.")>] contents: string,
            [<Description("Set to true only after the user confirms overwriting an existing file.")>]
            ?overwrite: bool
        ) : CallToolResult =

        let overwrite = defaultArg overwrite false in

        match tryBase64 contents with
        | None ->
            errorResult "'contents' must be base64-encoded."
        | Some bytes ->
            let request = {
                Creator = author
                ParentCollection = title
                Filename = filename
                FileContents = bytes
                AllowOverwrite = overwrite
            } in

            uploadFile server context library request
