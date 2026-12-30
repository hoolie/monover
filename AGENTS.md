# AGENTS.md

## Project Overview

MonoVer is an F#/.NET 10 CLI tool for version management in monorepos (changesets, semantic versioning, changelogs, NuGet publishing).

### Solution Structure

- `MonoVer/` – CLI application (commands, MSBuild integration, file system)
- `MonoVer.Domain/` – Pure domain logic (versions, changesets, publishing rules). No I/O.
- `MonoVer.Test/` – NUnit + FsUnit tests

## Build & Test

```sh
dotnet build MonoVer.sln
dotnet test MonoVer.sln
```

Requires .NET SDK 10.0.300 (see `MonoVer/global.json`).

## Git & Commits

Use [Conventional Commits](https://www.conventionalcommits.org/) for all commit messages:

```
<type>(<optional scope>): <short summary>
```

- Types: `feat`, `fix`, `docs`, `chore`, `test`, `refactor`, `build`, `ci`.
- Use a short, lowercase summary in imperative mood (e.g. `fix(publish): resolve changesets path relative to root`).
- Keep commits focused on a single logical change.

## F# Conventions

### Compilation order

F# files are compiled in the order listed in the `.fsproj` `<Compile Include="...">` items. When adding a new file, add it to the `.fsproj` in the correct dependency order (dependencies first).

### Code style

- Prefer small, pure functions and the `|>` / `>>` pipeline style.
- Use `FSharpPlus` for functional helpers: `|>>` (map), `>>=` (bind/collect), `monad { ... }` computation expressions, `sequence`, `String.trimEnd`, `Option.toResultWith`, `id<StringBuilder>`.
- Keep functions `private` unless part of the module's public API.
- Use type annotations on public functions and record fields; concise annotations on locals are fine.
- Avoid explicit `return`/`yield` boilerplate; lean on expressions and pipelines.
- No comments unless explaining non-obvious parser/algorithm logic. Match existing comment density.

### Domain modeling

- Single-case discriminated unions for IDs and primitives: `type ProjectId = ProjectId of string`, `type ChangesetId = ChangesetId of string`, `type VersionSuffix = VersionSuffix of string`.
- Discriminated unions for variants/errors: `type SemVerImpact = Major | Minor | Patch`.
- Records for data; use record-update syntax `{ x with Field = v }`.
- Use `Result<'T, 'Error>` for fallible operations, with dedicated error DUs per module (e.g. `PublishError`, `UpdateVersionError`, `FindChangesetRootError`).
- CLI layer translates domain errors into `ApplicationError.CommandError (code, message)` with negative numeric codes (see `CreateChangesetCommand.fs`, `PublishCommand.fs`).

### Modules & namespaces

- Domain files: `namespace MonoVer.Domain` with a companion `module X = ...` for functions operating on the types in that file.
- CLI files: `namespace MonoVer` (or top-level `module MonoVer.X` like `FileSystem.fs`, `PublishCommand.fs`).
- Public functions in PascalCase (`Parse`, `Serialize`, `Validate`, `Publish`, `FromString`, `ToString`); private helpers and local bindings in camelCase.
- Compose workflows with the `monad { let! ... }` CE and map errors at the boundary via `Result.mapError`.

### Naming quirks to keep consistent

- Existing code uses mixed casing in places (`Serialize`, `serializeDescriptions`); follow the casing of the module you are editing rather than "fixing" unrelated code.
- Tests use backtick-quoted descriptive names: `` ``Transitive dependencies are correctly updated`` ``.
- Test helper bindings are often PascalCase (e.g. `NewChangelogEntry`, `Major`, `VersionIncreased`) in `PublishTests.fs`.

## Testing

- Framework: NUnit `[<Test>]` (or `[<TestFixture>]` / `member _.``...`` ()` style), assertions via FsUnit (`should equal`, `should equivalent`, `should contain`, `should be Empty`, `should haveLength`).
- Tests are organized as modules (`module MonoVer.Test.XTests`).
- Define mock/helper functions at module level (see `PublishTests.fs`).
- When testing `Result` values, pattern match or use local helpers (`shouldBeOk`, `shouldBeError`).
- Add tests for new domain logic in `MonoVer.Test/` and register the file in `MonoVer.Test.fsproj`.

## CLI Commands

- Command options are records with `[<Verb(...)>]` and `[<Option(...)>]` attributes (CommandLineParser).
- Each command exposes a `Run` / `RunXxx` returning `Result<unit, ApplicationError>`.
- Register new commands in `Program.fs` (`ParseArguments<...>`) and `runCommand`.

## Dependencies

- `FSharpPlus` – functional helpers / monad CE
- `FParsec` – parsing changeset markdown
- `CommandLineParser` – CLI argument parsing
- `Microsoft.Build` / `Microsoft.Build.Locator` – MSBuild project/solution loading
- `Markdig` – markdown
- `FsUnit`, `NUnit` – testing

Do not introduce new dependencies without a clear need; prefer what is already referenced.
