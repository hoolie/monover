module MonoVer.Test.MsProjectsTests

open System.IO
open MonoVer
open MonoVer.Domain
open Microsoft.Build.Locator
open NUnit.Framework

MSBuildLocator.RegisterDefaults() |> ignore

let private withTempDirectory action =
    let path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName())
    Directory.CreateDirectory path |> ignore

    try action path
    finally Directory.Delete(path, true)

[<Test>]
let ``SLNX solution loads project paths relative to the solution`` () =
    withTempDirectory (fun root ->
        let projectDirectory = Path.Combine(root, "src", "Example")
        Directory.CreateDirectory projectDirectory |> ignore
        File.WriteAllText(
            Path.Combine(projectDirectory, "Example.csproj"),
            """<Project><PropertyGroup><VersionPrefix>1.2.3</VersionPrefix></PropertyGroup></Project>""")
        File.WriteAllText(
            Path.Combine(root, "Example.slnx"),
            """<Solution><Project Path="src/Example/Example.csproj" /></Solution>""")

        let solution = MsProjects.Load(Path.Combine(root, "Example.slnx"))

        Assert.That(solution.ContainsKey(ProjectId "Example"), Is.True))

[<Test>]
let ``SLNX is discovered when it is the only solution file`` () =
    withTempDirectory (fun root ->
        File.WriteAllText(Path.Combine(root, "Example.slnx"), "<Solution />")

        match MsProjects.TryLoadFrom root with
        | Ok solution -> Assert.That(solution.IsEmpty, Is.True)
        | Error error -> Assert.Fail($"Expected SLNX to load, got {error}"))

[<Test>]
let ``SLN and SLNX together are reported as multiple solution files`` () =
    withTempDirectory (fun root ->
        File.WriteAllText(Path.Combine(root, "Example.sln"), "")
        File.WriteAllText(Path.Combine(root, "Example.slnx"), "<Solution />")

        match MsProjects.TryLoadFrom root with
        | Error(MultipleSolutionFilesFoundInWorkdir files) -> Assert.That(Seq.length files, Is.EqualTo 2)
        | result -> Assert.Fail($"Expected multiple solution error, got {result}"))
