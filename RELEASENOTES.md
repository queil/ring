# Release notes

## 7.1.2

* fix: app output is shown in the normal terminal colour instead of gray, and no ANSI colour codes are written when output is redirected (CI, pipes) or `NO_COLOR` is set

## 7.1.1

* fix: app output lines containing `err`/`fail` inside a word (e.g. `Overriding`) are no longer shown as errors
* fix: the last lines of a process's output were sometimes lost when it exited
* fix: `--once` doesn't watch workspace files and fails immediately on an invalid workspace instead of retrying

## 7.1.0

* add: `job` runnable - a process that runs once the other apps are healthy and is never restarted
* add: `ring run --once` - runs the workspace until all jobs finish and exits with their result (`3` if an app dies or never becomes healthy)
* add: `healthUrl` and `healthTimeout` for `dotnet` and `proc` apps - HTTP health checks
* add: `COMPLETED` and `FAILED` runnable states, `RUNNABLE_COMPLETED` and `RUNNABLE_FAILED` messages
* fix: stopping an app kills its whole process tree
* fix: `dotnet` apps report their `id` (instead of the csproj name) in logs and events
* fix: a restarted app stopped being health-checked

## 7.0.0

* BREAKING: removed the `netexe`, `iisexpress` and `iisxcore` runnables
* BREAKING: renamed the `aspnetcore` runnable to `dotnet` (`[[aspnetcore]]` -> `[[dotnet]]`)
* BREAKING: dotnet apps no longer get `ASPNETCORE_ENVIRONMENT=Development` - set it via `env`
* BREAKING: workspace info reports an app's type as its toml type id (`dotnet`, `proc`, ...) instead of the internal class name
* add: dotnet apps honour `args`
* add: workspaces using removed or renamed runnable types fail with an explicit migration message
* fix: no longer mutating ring's own `ASPNETCORE_URLS` when launching a dotnet app
* fix: env vars and urls no longer leak between restarts of the same dotnet app

## 5.0.0

* BREAKING: dotnet 8
* potentially BREAKING: replace Nett by Tomlyn

## 4.3.0

* add: allow defining auxiliary tasks that can be run from the client
* fix: improve logging scopes and readability 

## 4.2.0

* add: enable setting env vars in dotnet apps

## 4.1.0

* add: enable setting build configuration (Debug/Release) in dotnet apps

## 4.0.1

* fix: correctly read chunked messages on the client side

## 4.0.0

* BREAKING feat: use toml for configuring the ring itself
* BREAKING feat: make Kustomize runnables run directly in the OS ring runs in
* feat: process runnable - ability to run arbitrary processes
* feat: [workspace flavours](docs/authoring-workspaces.md#workspace-flavours)
* feat: allow overriding runnable `id` so it's now possible to run many instances of the same runnable
* feat: log streaming
* fix: make behaviour of `workingDir` runnable configuration more intuitive

## 3.2.0

* feat: simplified import syntax (#38)
* fix: drain pub-sub before terminate (ensure all messages reach the clients) (#29)
* fix: configuration sources priority (environment vars should always take precedence) (#39)
* fix: could not use Urls override in aspnetcore runnable on Windows when running as exe (#39)
* chore: more reliable integration tests 
* chore: use file-scoped namespaces

## 3.1.2

* fix: internal improvements around websockets

## 3.1.1

* fix: set VerisonPrefix in CI so the right version shows up in CLI

## 3.1.0

* feat: enable detection of a default workspace file in cwd (#20)

## 3.0.1

* fix: enable ring to run as a local tool

## 3.0.0

* Migrate to .NET 6

## 2.5.1

* Clone the default branch rather than hard-coded "master".

## 2.5.0

* Make core Ring cross-platform

## 2.4.4

* Optimisations
* Kustomize runnable: replace kubectl calls for direct API access
* IISExpress runnable: de-parallelise health checks
* Only add Uri detail if there are URLs
* Kustomize runnable: expose pod details
* RingVsix: added runnable context menu
* Use DetailsKeys
* Support for friendly name
* Fixed VSToolsPath
* Bump Vsix version

## 2.4.3

* KustomizeRunnable: improve init/start indication and other improvements

## 2.4.2

* git-supporting runnables: use shallow single-branch (master) clones
* kustomize runnables: enable built manifests caching 

## 2.4.1

* Awaiting runnables to terminate on server shutdown
* Deleting corrupted git repos no longer fails with access denied errors
* Kustomize runnable health check correctly reacts on pods deletion/recreation

## 2.4.0

* Support for Kustomize apps
* Ring clone command
* Added support for user configuration

## 2.3.4

* no changes vs 2.3.4-pre. Releasing as the stable release before staring work on new features.

## 2.3.4-pre

* Fixed https://github.com/AccountTechnologies/ring/issues/1

## 2.3.2-pre

* bug fixes

## 2.3.1-pre

* bug fixes

## 2.3.0-pre

* Enabled cloning aspnetcore runnables source code from git.

## 2.2.1-pre

* Fixed CsProj-based runnables trying to read from paths relative to the root working dir rather than the absolute ones. It was happening only if imported workspaces were in different folders.

## 2.2.0-pre

* Added IISXCore runnable (ASP.NET Core on IIS Express)

## 2.1.0-pre

* Upgraded to .NET Core 3.1
* Fixed iisexpress temp dir creation if does not exist
* Fixed pulling re-tagged Docker images (like latest)

## 2.0.0

Upgraded to NET Core 3

## 1.1.10

* IISExpress Runnable: enable retrieval of custom binding information from csproj files

Ring uses `/Project/ProjectExtensions/VisualStudio/FlavorProperties/WebProjectProperties` to determine how to run a particular project.
So far it used `DevelopmentServerPort` and assume `localhost`. From now on it will use the URL specified at `IISUrl` instead.

* Bugfixes

## 1.1.9

* Logging improvements.

## 1.1.8

* Fixed System.ArgumentOutOfRangeException if runnable is dead.

## 1.1.7

* Fixed swallowing exceptions if one of the base tasks fails. 
* Fixed Microsoft.AspNetCore.WebSockets reference.

## 1.1.6

* Added support for docker-compose files
* Fixed a bug on capturing output of exited processes
