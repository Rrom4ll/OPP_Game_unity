# Java reference comparison

The original `OOP_Game` project is read-only. Reference builds run from its copy at
`Temp/java-reference`. `JavaReference.java` compiles against that copy's JAR and
exports line-delimited snapshots after each supplied core command.

The `legacy` section preserves `Game.toStateJson()`. The `domain` section also
captures instance fields for class/mastery, gold, equipment and ammunition, map
tiles, pending reward state and boss arenas. Shared graph references use field
paths. RNG implementation state is omitted, so replay comparison must include
subsequent actions; the separate RNG vectors exercise Java's public RNG behavior.

This harness is verification tooling outside Unity's imported `Assets` folder.
It never changes the original Java source or its build outputs.

From the Unity project directory, run `dotnet run --project Tools/Parity/RngParity.csproj`
to compare native C# RNG/shuffle outputs with the Java fixture and to verify all 34
original glyph/mask hashes. It uses only the installed .NET SDK, with no third-party
NuGet packages. `Build-JavaBaselines.ps1` rebuilds the harness and command snapshots
against the copied Java JAR; it does not build the original project.

`Verify-OriginalJava.ps1` compares every original source/resource file with the
persistent pre-port manifest in `Fixtures/java-source-sha256.json`.

To regenerate the temporary reference project and replay fixtures after Unity
cleans `Temp`, run `./Tools/Parity/Prepare-JavaReference.ps1`. It reads the sibling
`OOP_Game` folder (or `-JavaProject <path>`), copies the needed files into this
project's `Temp/java-reference`, builds and tests only that copy, then exports
snapshots. This requires the Java project's JDK 21+ build toolchain. The original
project is verified against its saved hashes after the operation.

`VerifyUnityInput.cs` runs through Pipeline in Play Mode and injects temporary
Input System devices, removing them in `finally`. `VerifyUnityScenes.cs` prepares
meshes for all scenarios and checks death/restart through a real enemy phase;
actual pixel captures use Pipeline `capture game_view` separately.
