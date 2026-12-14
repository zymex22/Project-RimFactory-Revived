# Contributing tests

From the repository root, run these commands with the .NET 10 SDK. NuGet supplies the reference assemblies for the mod build.

```sh
dotnet build Source/ProjectRimFactory/ProjectRimFactory.csproj --configuration Release --output ../rimfactory-build
dotnet test Source/ProjectRimFactory.Tests/ProjectRimFactory.Tests.csproj --configuration Release
```

The tests compile the shared `FuzzySearch.cs` source directly. XML checks parse the declared `Defs` and `Patches` folders and check selected drone and storage definitions for every version listed in `About/About.xml`. The definition checks follow the unconditional entries in `LoadFolders.xml` and inspect the base definitions before patches. They require no RimWorld installation and cover neither translations nor in-game patch execution.

The **PR checks** workflow runs the build and tests on Linux, with build output in the runner's temporary directory.
