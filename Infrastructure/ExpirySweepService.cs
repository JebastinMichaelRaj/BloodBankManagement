using Microsoft.Extensions.Options;
using BloodBankManagement.Services;

namespace BloodBankManagement.Infrastructure;

public class ExpirySweepService(
    IServiceScopeFactory scopeFactory,
    IOptions<BloodBankOptions> options,
    ILogger<ExpirySweepService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromMinutes(Math.Max(1, options.Value.ExpirySweepMinutes));
        using var timer = new PeriodicTimer(interval);

        do
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var stock = scope.ServiceProvider.GetRequiredService<IStockService>();
                var count = await stock.ExpireOverdueUnitsAsync();
                if (count > 0)
                    logger.LogInformation("Marked {Count} unit(s) as expired.", count);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Expiry sweep failed.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
