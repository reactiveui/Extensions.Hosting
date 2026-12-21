# AGENTS.md

Rules for coding agents working in `ReactiveUI.Hosting.Extensions`. Every rule here is mandatory unless it says otherwise.

## Repository

Microsoft Generic Host integration for WPF, WinForms, WinUI, Avalonia, MAUI and HyperPresentation, with ReactiveUI/Splat bridges, plug-ins, Windows service hosting, single-instance enforcement, Identity/EF Core registration and a Log4Net provider.

| Path | Contents |
| --- | --- |
| `src/ReactiveUI.Hosting.Extensions.slnx` | The only solution. Run every `dotnet` command from `src/`. |
| `src/ReactiveUI.Hosting.Extensions.*` | Shipping libraries. Namespaces start with `ReactiveUI.Hosting.Extensions`. |
| `src/*.Reactive` | `System.Reactive` variants. They link the source of their sibling and define `REACTIVE_SHIM`; every edit must compile in both modes. |
| `src/tests` | TUnit test projects on Microsoft Testing Platform. |
| `src/benchmarks` | BenchmarkDotNet suite and `allocation-baseline.json`. |
| `src/examples` | Sample apps. Not shipped, excluded from coverage. |
| `src/Polyfills` | .NET Framework and netstandard2.0 polyfills, wired by `Polyfills.props`. |
| `src/ReactiveUI.Hosting.Extensions.Plugins.SourceGenerators`, `.Plugins.Analyzers` | Plug-in source generator and its RXHP analyzers. They ship inside both plug-in packages (`src/build/PluginSourceGenerators.targets`), never as packages of their own. |
| `src/Shared` | Internal helpers that several packages compile in, namespace `ReactiveUI.Hosting.Extensions.Shared`. |

Target frameworks: `net47`, `net471`, `net472`, `net48`, `net481`, `net10.0` and `net11.0`, plus the `-windows`, `-windows10.0.19041.0`, Android and Apple variants a platform needs. Use the `Hosting*Targets` properties from `src/Directory.Build.props`; never hard-code a TFM list. Windows targets build on every OS through `EnableWindowsTargeting`. The generator and analyzers are the one exception: the compiler loads only `netstandard2.0` analyzer assemblies, and they build against Roslyn 5.0.0, the compiler in the first .NET 10 SDK.

Generator rules: follow the Roslyn incremental generators cookbook. Every pipeline output is a `record` or `readonly record struct` of strings, numbers and `EquatableArray<T>`; never an `ISymbol`, `SyntaxNode`, `Compilation`, `SemanticModel` or `Location` (`IncrementalCachingTests` enforces it). Generated code uses only the plug-in packages' public API and injects no types of its own (no marker or `Embedded` attributes); any type it needs, such as `IPluginProvider`, belongs in the package. Generated types sit in the per-assembly `Generated.<AssemblyName>` namespace so assemblies that share `InternalsVisibleTo` never clash. Report diagnostics from the analyzers, never the generator; the analyzers link the generator's rule files so both judge a class the same way. Generated code must compile at C# 7.3. Approve snapshot changes by running the generator tests with `ACCEPT_SNAPSHOTS=1`, then review the diff.

## Commands

```bash
cd src
dotnet build ReactiveUI.Hosting.Extensions.slnx -c Release
dotnet test --project tests/ReactiveUI.Hosting.Extensions.Tests/ReactiveUI.Hosting.Extensions.Tests.csproj -c Release
dotnet test --project tests/ReactiveUI.Hosting.Extensions.Tests/ReactiveUI.Hosting.Extensions.Tests.csproj -c Release -- --treenode-filter "/*/*/PluginScannerTests/*"
dotnet test --project <test project> -c Release --coverage --coverage-output-format cobertura
dotnet run -c Release --project benchmarks/ReactiveUI.Hosting.Extensions.Benchmarks -f net11.0 -- --filter "*"
```

Never pass `--no-build` to `dotnet test`. Runner flags go after `--`. WPF, WinForms, WinUI, MAUI Windows and Windows service test projects set `IsWindowsOnlyTestProject`; they compile everywhere but only run on Windows.

## Hard rules

- **Analyzers are the gate.** StyleSharp, PerformanceSharp, SecuritySharp, PublicApiSharp and the .NET analyzers run with warnings as errors. Never add `NoWarn`, `#pragma warning disable`, `[SuppressMessage]`, `GlobalSuppressions` or a weaker `.editorconfig` severity. Fix the code.
- **Public API is tracked.** Any public change updates `PublicAPI/<tfm>/PublicAPI.txt` for every target of that project.
- **No production friend assemblies.** `InternalsVisibleTo` may name test and benchmark assemblies only.
- **Namespaces.** Never add a namespace segment named `ReactiveUI` under `ReactiveUI.Hosting.Extensions`; it hides the root `ReactiveUI` namespace. ReactiveUI bridges use the platform namespace (`ReactiveUI.Hosting.Extensions.Wpf`, `ReactiveUI.Hosting.Extensions.Reactive.Wpf`).
- **Guards and locks.** Use `ArgumentExceptionHelper.ThrowIfNull`, `ArgumentOutOfRangeExceptionHelper` and `ObjectDisposedExceptionHelper`; they bind to the BCL on modern .NET and to `src/Polyfills` on .NET Framework. Lock on a `private readonly Lock _gate = new();` field (`System.Threading.Lock` on .NET 10+, `object` on .NET Framework). No `#if` at call sites for either. A project with no `init` accessors or positional records sets `<HostingCompileIsExternalInit>false</HostingCompileIsExternalInit>`; remove that line when you add one.
- **Usings.** Project-wide namespaces go in `<Using>` items in the `.csproj`, not `GlobalUsings.cs`. MAUI projects are the exception for internal namespaces: the MAUI SDK publishes every global using as a XAML namespace, so use file-level usings there.
- **No duplicate logic.** Before writing a body that another package already has, use the BCL or a package API first (for example `MatcherExtensions.AddIncludePatterns`, `ReactiveUI.Primitives.Disposables`), then a helper in `src/Shared`. Link a shared file with `<Compile Include="..\Shared\File.cs" Link="Shared\File.cs" />` in an `ItemGroup` labelled `Shared`, in the package and its `.Reactive` twin. Shared helpers are `internal static` and own the argument guards, so each public overload is a one-line call.
- **Cross-platform.** No P/Invoke, no platform-only packages, no unguarded `[SupportedOSPlatform]` APIs. Guard Unix-only calls with `OperatingSystem` checks.
- **Async.** No `.Result`, `.Wait()`, `GetAwaiter().GetResult()` or `Thread.Sleep`. Pass `CancellationToken` explicitly. `TaskCompletionSource` uses `RunContinuationsAsynchronously`. Internal awaits use `ConfigureAwait(false)` unless they must resume on the UI thread.
- **Scripts.** Automation is a C# file-based app (`dotnet run file.cs`). No Python, Node, `sed`, `awk`, `perl` or shell redirection. Scratch output lives in `~/.cache`, never in the repo.

## Types and data

- **All internal and private data is a `record` or `readonly record struct`.** Carriers, keys, options snapshots, state passed through callbacks and anything compared by value. Use positional records; prefer `readonly record struct` when the value is small (up to about four fields) and short-lived.
- Classes are `sealed` unless an external framework needs to derive from them. Prefer composition to base classes.
- Hard-to-test logic (environment, file system, thread or platform decisions) moves into an `internal static` method on an `internal static` helper class that takes its inputs as parameters, so tests can call it directly.

## Performance

Hosting code runs at start-up and shutdown, but the logging provider, plug-in scanning and UI thread hand-off run often enough to matter. Treat them as hot paths.

- Skip work first: argument and disposal checks, then empty and no-op early exits, then the real work. Never allocate before an early exit.
- No LINQ, `Regex`, `yield return` or closures on production hot paths. Lambdas and local functions are `static` and take state explicitly through a record or record struct.
- Use concrete collection types (`List<T>`, `Dictionary<TKey, TValue>`, arrays) so `foreach` uses struct enumerators. One dictionary lookup per operation (`TryGetValue`, `CollectionsMarshal.GetValueRefOrAddDefault`). Pass `StringComparer.Ordinal` for string keys.
- Use `stackalloc` for small fixed-size scratch buffers (never inside a loop), `ArrayPool<T>.Shared` for larger ones, returned in `finally`. Use `Span<T>`, `SearchValues<T>` and the vectorised `MemoryExtensions` helpers instead of hand loops; write explicit `Vector128`/`Vector256` code only when a benchmark proves the gain.
- Cache `static readonly` singletons (empty arrays, comparers, event args, delegates). Use `[LoggerMessage]` for every log call.
- Frozen collections are banned. Reflection is allowed only where a public API takes a `Type`; keep `net10.0`/`net11.0` trim and AOT clean.

## Benchmarks and allocations

- Every allocation-sensitive path has a `[MemoryDiagnoser]` benchmark in `src/benchmarks/ReactiveUI.Hosting.Extensions.Benchmarks`.
- `src/benchmarks/allocation-baseline.json` records bytes allocated and mean time per benchmark for each allocation-removal step. Measure before and after every step on `net10.0` and `net11.0` in Release, and update the file in the same change.
- A step is kept only if allocated bytes stay equal or drop and the mean time stays within 15% of the previous step (the machine is shared, so smaller timing moves are noise).
- Never claim a speed-up from reading code. Profiling runs (EventPipe, dotTrace, dotMemory) find causes; only clean BenchmarkDotNet runs count as evidence.

## Tests

- TUnit on Microsoft Testing Platform. Every test is `async Task`, awaits every assertion, and has an XML `<summary>` (plus `<param>` and `<returns>`).
- Test classes are named `<ClassUnderTest>Tests`. Name tests and files after behaviour, never after the chore (`Coverage`, `Fix`, `New`).
- Wait on observable conditions with bounded timeouts; never `Task.Delay` and hope.
- Line and branch coverage of shipping code is 100%. Code that cannot run in a test process (for example `Application.Run` on a real desktop, a Windows service entry point) is kept as small as possible and marked `[ExcludeFromCodeCoverage(Justification = "...")]` with the concrete reason.

## Pull requests

One PR per piece of work, one commit unless asked otherwise, Conventional Commit messages, no AI attribution. Update `README.md` and `Skill.md` when public behaviour changes.
