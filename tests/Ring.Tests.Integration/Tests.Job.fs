module Ring.Tests.Integration.Job

open Expecto
open FSharp.Control
open Ring.Client.Patterns
open Ring.Tests.Integration.Async
open Ring.Tests.Integration.RingControl
open Ring.Tests.Integration.Shared
open Ring.Tests.Integration.TestContext

let private runOnce logFile workspace =
    task {
        use ctx = new TestContext(localOptions >> logToFile logFile)
        let! (ring: Ring, dir: TestDir) = ctx.Init()
        return! ring.RunOnce(dir.InSourceDir $"../resources/job/{workspace}")
    }

[<Tests>]
let tests =
    testList
        "Job runnable tests"
        [
            testTask "should run job once apps are healthy" {
                use ctx = new TestContext(localOptions >> logToFile "job-headless.ring.log")
                let! (ring: Ring, dir: TestDir) = ctx.Init()

                ring.Headless(debugMode = true)
                do! ring.Client.Connect()
                do! ring.Client.LoadWorkspace(dir.InSourceDir "../resources/job/pass.toml")
                do! ring.Client.StartWorkspace()

                let! completed =
                    ring.Stream
                    |> AsyncSeq.exists (Runnable.completed "tests")
                    |> Async.AsTaskTimeout

                "Job should complete" |> Expect.isTrue completed
            }

            testTask "--once should exit 0 when jobs pass" {
                let! exitCode = runOnce "job-once-pass.ring.log" "pass.toml"
                "Exit code" |> Expect.equal exitCode 0
            }

            testTask "--once should exit with the job's exit code when a job fails" {
                let! exitCode = runOnce "job-once-fail.ring.log" "fail.toml"
                "Exit code" |> Expect.equal exitCode 1
            }

            testTask "--once should exit 3 when an app dies before healthy" {
                let! exitCode = runOnce "job-once-app-dies.ring.log" "app-dies.toml"
                "Exit code" |> Expect.equal exitCode 3
            }

            testTask "--once should exit 3 when an app is not healthy within healthTimeout" {
                let! exitCode = runOnce "job-once-health-timeout.ring.log" "health-timeout.toml"
                "Exit code" |> Expect.equal exitCode 3
            }
        ]
    |> testLabel "job"
