module LibraryStorage

open System
open System.IO
open LibraryConfig

/// The kind of media library a file belongs to.
type LibraryKind =
    | Audiobooks
    | Music

/// A marker type for a music library.
type Music = MusicTag

/// A marker type for an audiobook library.
type Audiobooks = AudiobooksTag

/// A request to add a file to a library.
type AddFileRequest = {
    /// The artist for music, or the author for audiobooks.
    Creator: string
    /// The album for music, or the book title for audiobooks.
    ParentCollection: string
    /// The destination filename within the parent collection.
    Filename: string
    /// Raw bytes of the file to write.
    FileContents: byte[]
    /// Whether an existing file may be replaced without confirmation.
    AllowOverwrite: bool
}

/// The result of attempting to add a file to a library.
type AddFileOutcome =
    | FileAdded of path: string
    | FileAlreadyExists of path: string

/// A failure while resolving or writing a file into a library.
type StorageError =
    | InvalidPath of message: string
    | WriteFailed of message: string

    member this.Message =
        match this with
        | InvalidPath message -> message
        | WriteFailed message -> message

let private isValidSegment (segment: string) =
    not (String.IsNullOrWhiteSpace segment)
    && segment <> "."
    && segment <> ".."
    && not (segment.Contains '/')
    && not (segment.Contains '\\')
    && segment.IndexOfAny(Path.GetInvalidFileNameChars()) < 0

let private describeInvalidSegment (segment: string) =
    $"Invalid path segment '{segment}'. Path segments must be non-empty, must not be '.' or '..', and must not contain directory separators."

/// A media library rooted at a base path, tagged by the kind of media it holds.
type Library<'kind> = {
    BasePath: string
}
    with
    member this.Add(request: AddFileRequest) : Result<AddFileOutcome, StorageError> =
        let segments = [ request.Creator; request.ParentCollection; request.Filename ] in

        match segments |> List.tryFind (isValidSegment >> not) with
        | Some invalidSegment ->
            Error(InvalidPath(describeInvalidSegment invalidSegment))
        | None ->
            try
                let root = Path.GetFullPath this.BasePath in
                let target = Path.GetFullPath(Path.Combine(root, Path.Combine(List.toArray segments))) in

                let rootPrefix =
                    root.TrimEnd Path.DirectorySeparatorChar
                    |> fun trimmed -> trimmed + string Path.DirectorySeparatorChar in

                if not (target.StartsWith(rootPrefix, StringComparison.Ordinal)) then
                    Error(InvalidPath $"Refusing to write outside the library root: {target}")
                elif not request.AllowOverwrite && File.Exists target then
                    Ok(FileAlreadyExists target)
                else
                    let directory = Path.GetDirectoryName target in
                    Directory.CreateDirectory directory |> ignore
                    File.WriteAllBytes(target, request.FileContents)
                    Ok(FileAdded target)
            with error ->
                Error(WriteFailed error.Message)

/// Build the music and audiobook libraries described by the configured paths.
let fromPaths (paths: LibraryPaths) =
    let music : Library<Music> = { BasePath = paths.MusicLibraryPath } in
    let audiobooks : Library<Audiobooks> = { BasePath = paths.AudiobookLibraryPath } in
    music, audiobooks
