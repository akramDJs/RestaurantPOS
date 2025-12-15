using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Restaurant.Data;
using Restaurant.Data.Entities;

namespace Restaurant.Tools.Commands
{
    public class RunPrintWorkerCommandHandler
    {
        private readonly RestaurantContext _db;
        private readonly int _batchSize = 10;
        private readonly int _pollSeconds = 5;
        private readonly int _maxAttempts = 5;
        private readonly int _maxDegreeOfParallelism = 4;

        public RunPrintWorkerCommandHandler(RestaurantContext db)
        {
            _db = db;
        }

        public async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            Console.WriteLine($"[PrintWorker] Started. Base polling interval: {_pollSeconds}s. Press Ctrl+C to stop.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    // Claim jobs atomically inside a transaction
                    List<PrintJob> claimed;
                    using (var tx = await _db.Database.BeginTransactionAsync(stoppingToken))
                    {
                        claimed = await _db.PrintJobs
                            .Where(p => p.Status == "queued" &&
                                        (p.NextTryAt == null || p.NextTryAt <= DateTime.UtcNow))
                            .OrderByDescending(p => p.Priority)
                            .ThenBy(p => p.CreatedAt)
                            .Take(_batchSize)
                            .Include(p => p.Printer)
                            .ToListAsync(stoppingToken);

                        foreach (var job in claimed)
                        {
                            job.Status = "processing";
                            job.Attempts++;
                            job.UpdatedAt = DateTime.UtcNow;
                        }

                        await _db.SaveChangesAsync(stoppingToken);
                        await tx.CommitAsync(stoppingToken);
                    }

                    if (claimed.Count == 0)
                    {
                        await Task.Delay(TimeSpan.FromSeconds(_pollSeconds), stoppingToken);
                        continue;
                    }

                    using var sem = new SemaphoreSlim(_maxDegreeOfParallelism);
                    var tasks = claimed.Select(async job =>
                    {
                        await sem.WaitAsync(stoppingToken);
                        try { await ProcessJobAsync(job); }
                        finally { sem.Release(); }
                    });

                    await Task.WhenAll(tasks);
                }
                catch (TaskCanceledException) { break; }
                catch (Exception ex)
                {
                    Console.WriteLine("[PrintWorker] Error in loop: " + ex);
                    await Task.Delay(TimeSpan.FromSeconds(_pollSeconds), stoppingToken);
                }
            }

            Console.WriteLine("[PrintWorker] Exited.");
        }

        private async Task ProcessJobAsync(PrintJob job)
        {
            var printer = job.Printer;
            if (printer == null || !printer.Enabled)
            {
                await MarkFailedAsync(job.Id, "Printer disabled or missing.");
                return;
            }

            Console.WriteLine($"[PrintWorker] Sending Job {job.Id} to printer '{printer.Nom}' (Attempt {job.Attempts})...");

            try
            {
                // simulate or implement real printer send
                await SendToPrinterAsync(printer.ConnectionInfo, job.Payload);

                await MarkPrintedAsync(job.Id);
                Console.WriteLine($"[PrintWorker] Job {job.Id} printed successfully.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[PrintWorker] Job {job.Id} failed: {ex.Message}");

                if (job.Attempts >= _maxAttempts)
                {
                    await MarkFailedAsync(job.Id, ex.Message);
                    return;
                }

                // exponential backoff
                int baseSeconds = 5;
                var backoffSeconds = Math.Min(3600, baseSeconds * (int)Math.Pow(2, Math.Max(0, job.Attempts - 1)));
                var nextTry = DateTime.UtcNow.AddSeconds(backoffSeconds);

                await RequeueWithBackoffAsync(job.Id, ex.Message, nextTry);
            }
        }

        private async Task SendToPrinterAsync(string? connectionInfo, string payload)
        {
            Console.WriteLine($"--- Printing to {connectionInfo ?? "local"} ---");
            Console.WriteLine(payload);
            Console.WriteLine("--- End of job ---");
            await Task.Delay(100);
        }

        private async Task MarkPrintedAsync(int jobId)
        {
            var j = await _db.PrintJobs.FirstOrDefaultAsync(p => p.Id == jobId);
            if (j == null) return;
            j.Status = "printed";
            j.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
        }

        private async Task MarkFailedAsync(int jobId, string reason)
        {
            var j = await _db.PrintJobs.FirstOrDefaultAsync(p => p.Id == jobId);
            if (j == null) return;
            j.Status = "failed";
            j.ErrorMessage = reason;
            j.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
        }

        private async Task RequeueWithBackoffAsync(int jobId, string reason, DateTime nextTryAt)
        {
            var j = await _db.PrintJobs.FirstOrDefaultAsync(p => p.Id == jobId);
            if (j == null) return;
            j.Status = "queued";
            j.ErrorMessage = reason;
            j.NextTryAt = nextTryAt;
            j.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
        }
    }
}
