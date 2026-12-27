namespace MonoVer

open System
open System.IO
open CommandLine
open MonoVer.Cli

[<Verb("init", HelpText= "initializes")>]
type InitOptions = {
    [<Option('w', "Workdir", Default = ".")>]
    Workdir: string
}


module InitCommand =
    let Run (options: InitOptions): Result<unit,ApplicationError> =
        let changesetDir = Path.Join(options.Workdir, ".changesets")
        let configFile = Path.Join(changesetDir, "config.json")
        if File.Exists configFile then
            Console.WriteLine("MonoVer is already initialized")
        else
            Directory.CreateDirectory(changesetDir) |> ignore
            File.WriteAllText(configFile, "{}")
            Console.WriteLine($"Initialized MonoVer in '{changesetDir}'")
        Ok ()

