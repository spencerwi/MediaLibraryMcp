module FileUpload

open LibraryStorage

/// How the user answered the overwrite question that was posed to them.
type OverwriteAnswer =
    | NotAsked
    | Confirmed
    | Declined

/// What happened when a file was offered to a library.
type UploadOutcome =
    | Uploaded of path: string
    | Overwritten of path: string
    /// The file exists and the user has not been asked whether to replace it.
    | OverwriteNeedsConfirmation of path: string
    | OverwriteDeclined
    | UploadFailed of message: string

/// Write the file, replacing anything already there. `onAdded` chooses how a
/// successful write is reported: a pre-authorised overwrite still reads as a
/// plain upload, because no confirmation was involved in it.
let private addAllowingOverwrite
    (onAdded: string -> UploadOutcome)
    (library: Library<'kind>)
    (request: AddFileRequest)
    =
    match library.Add { request with AllowOverwrite = true } with
    | Ok(FileAdded path) -> onAdded path
    | Ok(FileAlreadyExists path) -> UploadFailed $"Could not overwrite {path}."
    | Error error -> UploadFailed error.Message

/// Offer a file to a library, writing it unless doing so needs the user's consent.
let upload (library: Library<'kind>) (answer: OverwriteAnswer) (request: AddFileRequest) : UploadOutcome =
    match answer with
    | Declined -> OverwriteDeclined
    | Confirmed -> addAllowingOverwrite Overwritten library request
    | NotAsked ->
        if request.AllowOverwrite then
            addAllowingOverwrite Uploaded library request
        else
            match library.Add request with
            | Ok(FileAdded path) -> Uploaded path
            | Ok(FileAlreadyExists path) -> OverwriteNeedsConfirmation path
            | Error error -> UploadFailed error.Message
