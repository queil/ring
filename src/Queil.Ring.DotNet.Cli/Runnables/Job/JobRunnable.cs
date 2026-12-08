namespace Queil.Ring.DotNet.Cli.Runnables.Job;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Abstractions;
using Infrastructure;
using Logging;
using Microsoft.Extensions.Logging;
using Protocol;
using Tools;
using static Dtos.DetailsKeys;
using JobConfig = Queil.Ring.Configuration.Runnables.Job;

public class JobRunnable : IRunnable
{
    private readonly Dictionary<string, object> _details = [];
    private readonly ILogger<JobRunnable> _logger;
    private readonly ProcessRunner _runner;
    private readonly ISender _sender;
    private readonly TaskCompletionSource _started = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public JobRunnable(JobConfig config, ILogger<JobRunnable> logger, ISender sender, ProcessRunner runner)
    {
        Config = config;
        _logger = logger;
        _sender = sender;
        _runner = runner;
        _runner.Command = config.Command;
        if (config.FriendlyName != null) _details.Add(FriendlyName, config.FriendlyName);
        if (config.WorkingDir != null) _details.Add(WorkDir, config.WorkingDir);
    }

    public JobConfig Config { get; }
    public string UniqueId => Config.UniqueId;
    public State State { get; private set; } = State.Zero;
    public IReadOnlyDictionary<string, object> Details => _details;
    public event EventHandler? OnHealthCheckCompleted;
    public event EventHandler? OnInitExecuted;
    public Task WaitUntilStarted() => _started.Task;

    public void DisableRecovery()
    {
    }

    public async Task ConfigureAsync(CancellationToken token)
    {
        using var _ = _logger.BeginScope(this.ToScope());
        using var __ = _logger.BeginScope(Scope.Event(LogEvent.INIT));
        State = State.Idle;
        _logger.LogDebug(LogEventStatus.OK);
        await _sender.EnqueueAsync(Message.RunnableInitiated(UniqueId), token);
        OnInitExecuted?.Invoke(this, EventArgs.Empty);
    }

    public async Task RunAsync(CancellationToken token)
    {
        using var _ = _logger.BeginScope(this.ToScope());
        try
        {
            ExecutionInfo info;
            using (_logger.BeginScope(Scope.Event(LogEvent.START)))
            {
                info = await _runner.RunAsync(Config.Args, Config.WorkingDir, Config.Env, token: token);
                if (info.Pid != 0) _details[ProcessId] = info.Pid;
                State = State.Pending;
                _logger.LogInformation(LogEventStatus.OK);
                await _sender.EnqueueAsync(Message.RunnableStarted(UniqueId), token);
                _started.TrySetResult();
                OnHealthCheckCompleted?.Invoke(this, EventArgs.Empty);
            }

            var exitCode = info is { Pid: not 0, Task: { } exit } ? (await exit).ExitCode ?? -1 : -1;
            token.ThrowIfCancellationRequested();

            using (_logger.BeginScope(Scope.Event(LogEvent.STOP)))
            {
                _details[ExitCode] = exitCode;
                if (exitCode == 0)
                {
                    State = State.Completed;
                    _logger.LogInformation("COMPLETED");
                    await _sender.EnqueueAsync(Message.RunnableCompleted(UniqueId), token);
                }
                else
                {
                    State = State.Failed;
                    _logger.LogError("FAILED (exit code {ExitCode})", exitCode);
                    await _sender.EnqueueAsync(Message.RunnableFailed(UniqueId), token);
                }
            }

            OnHealthCheckCompleted?.Invoke(this, EventArgs.Empty);
        }
        catch (OperationCanceledException)
        {
            _logger.LogDebug("Job cancelled");
        }
    }

    public async Task TerminateAsync()
    {
        using var _ = _logger.BeginScope(this.ToScope());
        State = State.Zero;
        await _sender.EnqueueAsync(Message.RunnableStopped(UniqueId), default);
        await _sender.EnqueueAsync(Message.RunnableDestroyed(UniqueId), default);
    }
}
