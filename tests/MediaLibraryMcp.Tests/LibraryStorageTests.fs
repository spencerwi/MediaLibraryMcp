module LibraryStorageTests

open System.IO
open NUnit.Framework
open FsUnit
open LibraryConfig
open LibraryStorage
open TestSupport

/// FsUnit boxes the two sides of `should equal`, so the expected value has to
/// name its error type explicitly or it is inferred as obj and never compares equal.
let private addOutcome (outcome: AddFileOutcome) : Result<AddFileOutcome, StorageError> = Ok outcome

[<Test>]
let ``add writes the file beneath the creator and collection`` () =
    use temporary = new TemporaryLibraryRoot()
    let destination = destinationIn temporary.Root

    (libraryAt<Music> temporary.Root).Add addRequest
    |> should equal (addOutcome (FileAdded destination))

    File.ReadAllBytes destination |> should equal incomingBytes

[<Test>]
let ``add reports an existing file without touching it`` () =
    use temporary = new TemporaryLibraryRoot()
    let destination = destinationIn temporary.Root
    let library = libraryAt<Music> temporary.Root

    Directory.CreateDirectory(Path.GetDirectoryName destination) |> ignore
    File.WriteAllBytes(destination, existingBytes)

    library.Add addRequest
    |> should equal (addOutcome (FileAlreadyExists destination))

    File.ReadAllBytes destination |> should equal existingBytes

[<Test>]
let ``add replaces an existing file when the overwrite is allowed`` () =
    use temporary = new TemporaryLibraryRoot()
    let destination = destinationIn temporary.Root
    let library = libraryAt<Music> temporary.Root

    Directory.CreateDirectory(Path.GetDirectoryName destination) |> ignore
    File.WriteAllBytes(destination, existingBytes)

    library.Add
        { addRequest with
            AllowOverwrite = true
        }
    |> should equal (addOutcome (FileAdded destination))

    File.ReadAllBytes destination |> should equal incomingBytes

[<TestCase("")>]
[<TestCase(".")>]
[<TestCase("..")>]
[<TestCase("a/b")>]
[<TestCase("a\\b")>]
let ``add refuses a creator that is not a single safe path segment`` (creator: string) =
    use temporary = new TemporaryLibraryRoot()

    match (libraryAt<Music> temporary.Root).Add { addRequest with Creator = creator } with
    | Error(InvalidPath message) -> StringAssert.Contains($"'{creator}'", message)
    | other -> Assert.Fail $"Expected an InvalidPath error, but got %A{other}"

[<Test>]
let ``add refuses a filename containing characters the filesystem rejects`` () =
    use temporary = new TemporaryLibraryRoot()

    match
        (libraryAt<Music> temporary.Root).Add
            { addRequest with
                Filename = "bad\000name"
            }
    with
    | Error(InvalidPath _) -> ()
    | other -> Assert.Fail $"Expected an InvalidPath error, but got %A{other}"

[<Test>]
let ``add refuses a collection that is not a single safe path segment`` () =
    use temporary = new TemporaryLibraryRoot()

    match
        (libraryAt<Music> temporary.Root).Add
            { addRequest with
                ParentCollection = "../.."
            }
    with
    | Error(InvalidPath _) -> ()
    | other -> Assert.Fail $"Expected an InvalidPath error, but got %A{other}"

[<Test>]
let ``fromPaths roots each library at its configured path`` () =
    let music, audiobooks =
        LibraryStorage.fromPaths
            {
                MusicLibraryPath = "/music"
                AudiobookLibraryPath = "/audiobooks"
            }

    music |> should equal ({ BasePath = "/music" }: Library<Music>)
    audiobooks |> should equal ({ BasePath = "/audiobooks" }: Library<Audiobooks>)
