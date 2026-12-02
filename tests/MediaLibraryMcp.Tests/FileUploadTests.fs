module FileUploadTests

open System.IO
open NUnit.Framework
open FsUnit
open LibraryStorage
open FileUpload
open TestSupport

let private musicLibrary root = libraryAt<Music> root

/// Put a file at the request's destination, so the next upload finds it there.
let private seedExistingFile root =
    let destination = destinationIn root
    Directory.CreateDirectory(Path.GetDirectoryName destination) |> ignore
    File.WriteAllBytes(destination, existingBytes)

[<Test>]
let ``upload writes a file that is not there yet`` () =
    use temporary = new TemporaryLibraryRoot()
    let destination = destinationIn temporary.Root

    upload (musicLibrary temporary.Root) NotAsked addRequest
    |> should equal (Uploaded destination)

    File.ReadAllBytes destination |> should equal incomingBytes

[<Test>]
let ``upload asks for confirmation rather than replacing an existing file`` () =
    use temporary = new TemporaryLibraryRoot()
    let destination = destinationIn temporary.Root
    seedExistingFile temporary.Root

    upload (musicLibrary temporary.Root) NotAsked addRequest
    |> should equal (OverwriteNeedsConfirmation destination)

    File.ReadAllBytes destination |> should equal existingBytes

[<Test>]
let ``upload reports a pre-authorised overwrite as a plain upload`` () =
    // The caller passed overwrite=true, so no confirmation was involved: this
    // must keep saying "uploaded", as it did before the workflow was extracted.
    use temporary = new TemporaryLibraryRoot()
    let destination = destinationIn temporary.Root
    seedExistingFile temporary.Root

    upload
        (musicLibrary temporary.Root)
        NotAsked
        { addRequest with
            AllowOverwrite = true
        }
    |> should equal (Uploaded destination)

    File.ReadAllBytes destination |> should equal incomingBytes

[<Test>]
let ``upload replaces an existing file once the user confirms`` () =
    // The retry path: confirmation arrives without overwrite=true being passed.
    use temporary = new TemporaryLibraryRoot()
    let destination = destinationIn temporary.Root
    seedExistingFile temporary.Root

    upload (musicLibrary temporary.Root) Confirmed addRequest
    |> should equal (Overwritten destination)

    File.ReadAllBytes destination |> should equal incomingBytes

[<Test>]
let ``upload leaves an existing file alone when the user declines`` () =
    use temporary = new TemporaryLibraryRoot()
    let destination = destinationIn temporary.Root
    seedExistingFile temporary.Root

    upload (musicLibrary temporary.Root) Declined addRequest
    |> should equal OverwriteDeclined

    File.ReadAllBytes destination |> should equal existingBytes

[<Test>]
let ``upload reports an invalid path segment instead of writing`` () =
    use temporary = new TemporaryLibraryRoot()

    match upload (musicLibrary temporary.Root) NotAsked { addRequest with Creator = ".." } with
    | UploadFailed message -> StringAssert.Contains("'..'", message)
    | other -> Assert.Fail $"Expected an UploadFailed outcome, but got %A{other}"

    Assert.That(Directory.GetFiles(temporary.Root, "*", SearchOption.AllDirectories), Is.Empty)
