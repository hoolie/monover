namespace MonoVer

open System
open System.IO
open FSharpPlus
open CommandLine
open MonoVer.Cli
open MonoVer.Domain
open MonoVer.FileSystem

[<Verb("new", HelpText = "Add a new changeset.")>]
type NewChangesetOption =
    {
      [<Option('w', "Workdir", Default = ".")>]
      Workdir: string
      [<Option('n', "name", Default = "")>]
      Name: string
      [<Option('i', "impact", Required = true, HelpText ="The impact this change has on the affected project" )>]
      Impact: string
      [<Option('p', "projects", Required = true, HelpText = "The project(s) that are affected")>]
      Projects: string seq
      [<Option('m', "message", Required = true, HelpText = "A message that describes the change")>]
      Message: string
       }
   
type CreateChangesetError =
    | MsProjectsError of MsProjectsError
    | ParseImpactError of ParseImpactError
    | ProjectNotFound of string
    | ChangesetRootNotFound of string
    
module CreateChangesetCommand =
            
    let findRoot workdir = findRoot workdir |> Result.mapError (function | FindChangesetRootError.ChangesetRootNotFound x -> ChangesetRootNotFound x )
    let private tryFindProjectInSolution (projects: Project list) (projectName: string) =
            projects
            |>> _.Id
            |> Seq.tryFind (fun key -> key = (ProjectId projectName))
            |> function
                | Some project -> Ok project
                | None -> Result.Error (ProjectNotFound projectName)
    let Run ({
        Name = rawName
        Impact = rawImpact
        Projects = projects
        Message = message
        Workdir = workdir
    }: NewChangesetOption): Result<unit,ApplicationError> =
        
        let changesetName =
            match String.IsNullOrWhiteSpace rawName with
            | true -> Guid.NewGuid().ToString()
            | false -> String.trimEnd ".md" rawName
        monad {
            let! projectRoot =
                match findRoot workdir with
                | Ok root -> Ok root
                | Error _ ->
                    let root = Path.GetFullPath workdir
                    Directory.CreateDirectory(Path.Join(root, ".changesets")) |> ignore
                    Ok root
            let! impact = SemVerImpact.Parse rawImpact
                            |> Result.mapError ParseImpactError
            let! msProjects = MsProjects.TryLoadFrom projectRoot
                            |>> Projects.FromSolution
                            |> Result.mapError MsProjectsError
            let! validatedProjects =
                    projects
                    |> Seq.toList
                    |>> (tryFindProjectInSolution msProjects)
                    |> sequence
                    
            let affectedProjects =
                        validatedProjects
                        |>> (fun proj-> {Project= proj; Impact = impact})
            let changeset = Changeset.Serialize {
                Id = ChangesetId "todo"
                AffectedProjects = affectedProjects
                Description = ChangesetDescription.ChangesetDescription message
            }
            File.WriteAllText (Path.Join(projectRoot, ".changesets", changesetName + ".md"), changeset)
            Console.WriteLine($"Created: {changesetName}.md")
            return ()
             
        }
        |> Result.mapError (
            function
            | MsProjectsError (SolutionFileNotFoundInWorkdir x) -> CommandError (-5, $"Could not find any solution file in working directory '{x}'") 
            | MsProjectsError (MultipleSolutionFilesFoundInWorkdir x) -> CommandError (-6, $"""Found multiple solution file in working directory: {x}""")
            | ParseImpactError (FailedToParseImpact rawImpact) -> CommandError (-8, $"Failed to parse impact: {rawImpact}")
            | ProjectNotFound project -> CommandError (-9, $"Project not found: {project}. Is the VersionPrefix property set?")
            | ChangesetRootNotFound workdir -> CommandError (-10, $"The .changesets directory was not found in the upwards path of '{workdir}'")
            )
        

      
