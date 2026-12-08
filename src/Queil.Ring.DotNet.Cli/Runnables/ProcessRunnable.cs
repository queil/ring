namespace Queil.Ring.DotNet.Cli.Runnables;

using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Abstractions;
using Abstractions.Context;
using Configuration;
using Infrastructure;
using Microsoft.Extensions.Logging;
using Tools;

public abstract class ProcessRunnable<TContext, TConfig>(
    TConfig config,
    ILogger<ProcessRunnable<TContext, TConfig>> logger,
    ISender sender)
    : Runnable<TContext, TConfig>(config, logger, sender)
    where TContext : ITrackProcessId
    where TConfig : IRunnableConfig
{
    private static readonly HttpClient HealthClient = new() { Timeout = TimeSpan.FromSeconds(3) };

    protected override Task DestroyAsync(TContext ctx, CancellationToken token) => Task.CompletedTask;

    /// <summary>
    ///     The default implementation checks whether the process exists
    /// </summary>
    /// <param name="ctx"></param>
    /// <param name="token"></param>
    /// <returns></returns>
    protected override async Task<HealthStatus> CheckHealthAsync(TContext ctx, CancellationToken token)
    {
        if (ctx.ProcessId == 0 || !ProcessExtensions.IsProcessRunning(ctx.ProcessId)) return HealthStatus.Unhealthy;
        if (Config is not IHttpHealthCheck { HealthUrl: { } url } http) return HealthStatus.Ok;
        if (await IsHttpHealthyAsync(url, token)) return HealthStatus.Ok;
        if (HasBeenHealthy) return HealthStatus.Unhealthy;
        if (SinceStarted < TimeSpan.FromSeconds(http.HealthTimeout)) return HealthStatus.Starting;
        logger.LogError("Not healthy within {HealthTimeout}s ({HealthUrl})", http.HealthTimeout, url);
        return HealthStatus.Unhealthy;
    }

    protected override TimeSpan StartupHealthCheckPeriod =>
        Config is IHttpHealthCheck { HealthUrl: not null } ? TimeSpan.FromSeconds(1) : HealthCheckPeriod;

    private async Task<bool> IsHttpHealthyAsync(string url, CancellationToken token)
    {
        try
        {
            using var response = await HealthClient.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, token);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !token.IsCancellationRequested)
        {
            logger.LogDebug("Health probe failed: {Message}", ex.Message);
            return false;
        }
    }

    /// <summary>
    ///     The default implementation kills the process
    /// </summary>
    /// <param name="ctx"></param>
    /// <param name="token"></param>
    /// <returns></returns>
    protected override Task StopAsync(TContext ctx, CancellationToken token)
    {
        if (ctx == null || ctx.ProcessId == 0) return Task.CompletedTask;
        ProcessExtensions.KillProcess(ctx.ProcessId);
        return Task.CompletedTask;
    }
}
