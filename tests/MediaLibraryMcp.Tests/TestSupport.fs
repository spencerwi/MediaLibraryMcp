module TestSupport

open System
open System.IO
open LibraryStorage

/// The bytes a test asks to be written.
let incomingBytes = [| 1uy; 2uy; 3uy |]

/// The bytes a test leaves on disk beforehand, distinct from incomingBytes so
/// that "the file was replaced" is observable.
let existingBytes = [| 9uy; 9uy; 9uy |]

/// A request to add a file at <library>/artist/album/track.mp3.
let addRequest =
    {
        Creator = "artist"
        ParentCollection = "album"
        Filename = "track.mp3"
        FileContents = incomingBytes
        AllowOverwrite = false
    }

/// Where addRequest puts its file, given a library root.
let destinationIn (root: string) =
    Path.Combine(root, "artist", "album", "track.mp3")

/// View a directory as a library of the given kind.
let libraryAt<'kind> (root: string) : Library<'kind> = { BasePath = root }

/// A throwaway library root in a fresh temporary directory, removed on Dispose.
type TemporaryLibraryRoot() =
    let root =
        Path.Combine(Path.GetTempPath(), "MediaLibraryMcpTests", Guid.NewGuid().ToString "N")

    do Directory.CreateDirectory root |> ignore

    member _.Root = root

    interface IDisposable with
        member _.Dispose() =
            if Directory.Exists root then
                Directory.Delete(root, true)
