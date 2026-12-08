---
title: "Authoring workspaces"
---

Workspaces are [TOML](https://github.com/toml-lang/toml) files and they mostly use the [arrays of tables](https://github.com/toml-lang/toml#array-of-tables) to define workspace components.

## Apps

### Kustomize app

Requirements:

* local Kubernetes cluster
* kubectl
* kustomize

```toml
[[kustomize]]
path = "path/to/app"
```

### Docker Compose app

Requirements:

* Docker Desktop

```toml
[[dockercompose]]
path = "path/to/docker-compose.yml"
```

### Dotnet app

Requirements:

* Dotnet SDK

```toml
[[dotnet]]
csproj = "/path/to/your/project.csproj"
args = ["--my-switch=42"]
```

More keys: [dotnet runnable](runnables/dotnet.md)

### Process

```toml
[[proc]]
command = "sleep"
args = ["30"]

[proc.env]
    MY_TEST_ENV_VAR = "NONSENSE"
    YET_ANOTHER = "QUIT"
```
#### Example

Running a service via dotnet watch

```toml
[[proc]]
id = "my.project"
command = "dotnet"
args = ["watch", "--project", "path/to/proj"]

[proc.env]
  URLS = "https://localhost:8080"
```

`proc` apps support `healthUrl` and `healthTimeout` - see [HTTP health checks](#http-health-checks).

### Job

A process that runs to completion, e.g. a test suite.

```toml
[[job]]
id = "smoke-tests"
command = "dotnet"
args = ["test", "tests/Smoke.Tests", "--no-build"]
```

* Supports the same keys as `proc` except `healthUrl` and `healthTimeout`.
* Starts once all the other apps in the workspace are healthy. Multiple jobs run in parallel.
* Ring never health-checks or restarts a job. When it exits it is `COMPLETED` (exit code `0`) or `FAILED` (anything else).
  The exit code is in the job's details.
* To run it again, stop and start it (exclude and include).
* Ring kills the job's process tree when it stops the job before the job exits. Processes the job leaves running after it exits are not
  tracked - e.g. with `dotnet test` set `MSBUILDDISABLENODEREUSE = "1"` in `env`.

See [running jobs once](#running-jobs-once-ci) for CI.

## Keys common to all apps

* `id` (`string`) - the app identifier. Apps sharing an identifier are deduplicated -
  see [running multiple instances](#running-multiple-instances-of-an-app).
  Defaults to `path` (kustomize, dockercompose), `command` (proc), or the csproj file name without the extension (dotnet apps).
* `friendlyName` (`string`) - name displayed by clients
* `tags` (`string[]`) - see [flavours](#workspace-flavours)
* `workingDir` (`string`) - where the app runs. Relative paths resolve against the directory of the TOML file
  declaring the app - which is also the default. Relative `path` and `csproj` resolve against `workingDir`.
* `env` (table) - see [environment variables](#environment-variables)
* `tasks` (table) - see [tasks](#tasks)

`dotnet` and `proc` apps also support:

* `healthUrl` (`string`) - see [HTTP health checks](#http-health-checks)
* `healthTimeout` (`int`) - seconds the app has to become healthy after it starts. Only applies with `healthUrl`. Default: `60`

## HTTP health checks

By default Ring considers a `dotnet` or `proc` app healthy while its process is alive. With `healthUrl` the app is healthy
only when the process is alive and `GET healthUrl` returns 2xx.

```toml
[[dotnet]]
id = "api"
csproj = "src/Orders.Api/Orders.Api.csproj"
urls = ["http://127.0.0.1:5200"]
healthUrl = "http://127.0.0.1:5200/health"
healthTimeout = 120
```

* While the app is starting Ring probes every second. Failed probes don't count as failures until `healthTimeout` passes.
* If the process exits, or the app isn't healthy within `healthTimeout`, the app is unhealthy and Ring restarts it.
* Once healthy, Ring probes every 5 seconds and any non-2xx response makes the app unhealthy.

## Running jobs once (CI)

`ring run --once` runs the workspace until all its [jobs](#job) finish and then exits:

```
ring run -w smoke.toml --once
```

* Ring starts all apps and starts the jobs once the other apps are healthy.
* Ring never restarts anything. If an app dies or isn't healthy within `healthTimeout`, Ring stops everything and exits with `3`.
* When all jobs finish Ring stops all apps and exits with `0` if all jobs passed, or with the exit code of a failed job.
* It doesn't listen on the websocket port (`--port` is ignored) so parallel runs don't clash.
* A workspace without jobs exits with `3`.

Example - start a stub and the API under test, then run smoke tests against them:

```toml
[[dotnet]]
id = "stub"
csproj = "test/Stub.Api/Stub.Api.csproj"
urls = ["http://127.0.0.1:5100"]
healthUrl = "http://127.0.0.1:5100/health"

[[dotnet]]
id = "api"
csproj = "src/Orders.Api/Orders.Api.csproj"
urls = ["http://127.0.0.1:5200"]
healthUrl = "http://127.0.0.1:5200/health"

[dotnet.env]
  ASPNETCORE_ENVIRONMENT = "Development"

[[job]]
id = "tests"
command = "dotnet"
args = ["test", "src/Orders.Api.Tests", "--no-build", "--filter", "TestCategory=Smoke"]

[job.env]
  MSBUILDDISABLENODEREUSE = "1"
```

The same workspace works with `ring run` and the VS Code extension: the tests run once the apps are healthy and stay
`COMPLETED`/`FAILED` while the apps keep running.

## Environment variables

Supported by `proc` and `dotnet` apps.

```toml
[[proc]]
command = "dotnet"
args = ["watch", "--project", "src/api"]

[proc.env]
  URLS = "https://localhost:8080"
```

Mind the TOML rule: `[proc.env]` belongs to the last `[[proc]]` declared above it.

Vars can also be set per app type for the whole workspace and everything it imports:

```toml
[env.dotnet]
  SUAVE_PORT = "4444"
```

An app's own `env` wins over the workspace-level one. If the same var is set in both an importing and an
imported workspace, the imported one wins.

## Tasks

Tasks are named commands attached to an app. They are triggered from a client (the VS Code / VS extension),
not from the CLI.

```toml
[[dotnet]]
csproj = "src/api/api.csproj"

[dotnet.tasks.build]
  command = "dotnet"
  args = ["build"]
  bringDown = true
```

* `command` (`string`) + `args` (`string[]`) - what to run
* `bringDown` (`bool`) - if `true` ring stops the app before running the task and starts it back up if the task
  succeeded. This is how you rebuild an app, as ring only builds it when its output assembly is missing.

Tasks of dotnet apps run in the app's working directory. For the other app types they run in ring's
working directory.

Like env vars, tasks can be declared per app type for the whole workspace:

```toml
[tasks.dotnet.build]
  command = "dotnet"
  args = ["build"]
  bringDown = true
```

## Imports

Ring workspaces can be composed from other workspaces. If the same app is declared multiple times in imported 
workspaces they will be deduplicated and only one instance of an app will be launched.

Simplified syntax:

```toml
imports = [
  "path/to/workspace/a.toml",
  "path/to/workspace/b.toml",
  "path/to/yet/another/workspace/c.toml"
]
```

Classic syntax:

```toml
[[import]]
path = "path/to/workspace/a.toml"

[[import]]
path = "path/to/workspace/b.toml"

[[import]]
path = "path/to/yet/another/workspace/c.toml"
```

## Comment

```toml
# This is a comment
# [[dotnet]]
# csproj = "/path/to/your/project.csproj"
```

## Running multiple instances of an app

:warning: v4 only

If there are two (or more) apps with the same identifier Ring
de-duplicates them and only runs a single instance. Sometimes the user
may want run multiple instances of a single app. Each instance can be 
configured with an `id` key as follows:

```toml
[[proc]]
command = "sleep"
args = ["30"]
id = "sleep-1"

[[proc]]
command = "sleep"
args = ["60"]
id = "sleep-2"
```
Now ring runs two `sleep` processes.

## Workspace flavours

:warning: v4 only

Sometimes the user may have multiple workspaces that significantly overlap. Stopping one workspace and starting another may
be quite slow if there are tens of apps. *Flavours* help to solve that problem with only stopping apps that are not
included in the new workspace and only starting the ones that were not running in the previous one. All the apps existing in both
keep happily running.

:bulb: Example

Flavours are specified with `tags` and each app can have multiple.
The below workspace has 3 flavours: `a`, `b`, and `backend`.

Given we run flavour `a`:

- `app-x`
- `app-common-1`
- `app-common-2`
- `app-common-3`
- `ui-a`

When we apply flavour `b`:

It stops:

- `app-x`
- `ui-a`

It starts:

- `app-y`
- `ui-b`

All the 3 common apps keep running.

```toml
[[kustomize]]
path = "app-x"
tags = ["a", "backend"]

[[kustomize]]
path = "app-y"
tags = ["b", "backend"]

[[kustomize]]
path = "app-common-1"
tags = ["a", "b", "backend"]

[[kustomize]]
path = "app-common-2"
tags = ["a", "b", "backend"]

[[kustomize]]
path = "app-common-3"
tags = ["a", "b", "backend"]

[[kustomize]]
path = "ui-a"
tags = ["a"]

[[kustomize]]
path = "ui-b"
tags = ["b"]

```

## Reloading

Ring watches the workspace file and every file it imports. On save it starts the apps that were added and stops
the ones that were removed. Apps are matched by identifier, so editing settings of an already running app does
not restart it - stop and start it from a client, or restart ring.

If the workspace fails to load (missing file, invalid TOML) ring logs the error and retries every 5 seconds,
so you can fix the file in place. Workspaces using app types removed in v7 (`aspnetcore`, `netexe`,
`iisexpress`, `iisxcore`) fail the same way, with a message saying what to change.
