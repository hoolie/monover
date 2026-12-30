namespace MonoVer

open MonoVer.Domain

type MsProjectsError = 
    | SolutionFileNotFoundInWorkdir of string
    | MultipleSolutionFilesFoundInWorkdir of string seq
module MsProjects = 

    open System.IO
    open System.Xml.Linq
    open Microsoft.Build.Construction
    open Microsoft.Build.Evaluation

    type MsProject = Project
    type MsSolution = Map<ProjectId, MsProject>


    let Load (pathToSolution: string) : MsSolution =
        let projectPaths =
            match Path.GetExtension pathToSolution with
            | ".slnx" ->
                XDocument.Load pathToSolution
                |> _.Descendants()
                |> Seq.filter (fun element -> element.Name.LocalName = "Project")
                |> Seq.choose (fun element ->
                    match element.Attribute(XName.Get "Path") with
                    | null -> None
                    | path -> Some(Path.GetFullPath(Path.Combine(Path.GetDirectoryName pathToSolution, path.Value))))
            | _ ->
                SolutionFile.Parse pathToSolution
                |> _.ProjectsInOrder
                |> Seq.filter (fun p -> p.ProjectType = SolutionProjectType.KnownToBeMSBuildFormat)
                |> Seq.map _.AbsolutePath

        projectPaths
        |> Seq.map Project
        |> Seq.map (fun p -> ((ProjectId (p.GetPropertyValue("MsBuildProjectName"))), p))
        |> Map
        
    let TryLoadFrom(workdir: string) =
         let files =
             [| DirectoryInfo(workdir).GetFiles("*.sln")
                DirectoryInfo(workdir).GetFiles("*.slnx") |]
             |> Array.concat
             |> Array.map _.FullName

         match files with
            | [||] -> Error(SolutionFileNotFoundInWorkdir workdir)
            | [| x |] -> Ok(Load x)
            | files -> Error(MultipleSolutionFilesFoundInWorkdir files)
