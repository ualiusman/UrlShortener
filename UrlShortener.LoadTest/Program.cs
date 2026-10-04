using System.Collections.Concurrent;
using System.Diagnostics;

const string baseUrl = "https://localhost:7262";
const string shortCode = "NL0moi";

const int totalRequests = 2000;
const int concurrency = 50;
const int warmupRequests = 50;

Console.WriteLine("=================================");
Console.WriteLine("       URL SHORTENER LOAD TEST");
Console.WriteLine("=================================");
Console.WriteLine();

Console.WriteLine($"URL:         {baseUrl}/{shortCode}");
Console.WriteLine($"Requests:    {totalRequests}");
Console.WriteLine($"Concurrency: {concurrency}");
Console.WriteLine();

using var handler = new HttpClientHandler
{
    // Important:
    // We want to measure the 302 response from our API,
    // not follow the redirect to Google.
    AllowAutoRedirect = false
};

using var client = new HttpClient(handler);

client.Timeout = TimeSpan.FromSeconds(30);

// --------------------------------------------------
// Warmup
// --------------------------------------------------

Console.WriteLine($"Warming up with {warmupRequests} requests...");

for (var i = 0; i < warmupRequests; i++)
{
    try
    {
        using var response = await client.GetAsync(
            $"{baseUrl}/{shortCode}",
            HttpCompletionOption.ResponseHeadersRead);
    }
    catch
    {
        // Ignore warmup failures.
    }
}

Console.WriteLine("Warmup complete.");
Console.WriteLine();

// --------------------------------------------------
// Actual load test
// --------------------------------------------------

var latencies = new ConcurrentBag<double>();

var successful = 0;
var failed = 0;
var rateLimited = 0;

var testStopwatch = Stopwatch.StartNew();

var options = new ParallelOptions
{
    MaxDegreeOfParallelism = concurrency
};

await Parallel.ForEachAsync(
    Enumerable.Range(0, totalRequests),
    options,
    async (_, cancellationToken) =>
    {
        var stopwatch = Stopwatch.StartNew();

        try
        {
            using var response = await client.GetAsync(
                $"{baseUrl}/{shortCode}",
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);

            stopwatch.Stop();

            var latency = stopwatch.Elapsed.TotalMilliseconds;

            latencies.Add(latency);

            if ((int)response.StatusCode == 302)
            {
                Interlocked.Increment(ref successful);
            }
            else if((int)response.StatusCode == 429)
            {
                Interlocked.Increment(ref rateLimited);
            }
            else
            {
                Interlocked.Increment(ref failed);
            }
        }
        catch
        {
            stopwatch.Stop();

            Interlocked.Increment(ref failed);
        }
    });

testStopwatch.Stop();

// --------------------------------------------------
// Calculate statistics
// --------------------------------------------------

var orderedLatencies = latencies
    .OrderBy(x => x)
    .ToArray();

if (orderedLatencies.Length == 0)
{
    Console.WriteLine("No successful HTTP requests were measured.");
    return;
}

double Percentile(double percentile)
{
    var index = (percentile / 100.0) *
                (orderedLatencies.Length - 1);

    var lower = (int)Math.Floor(index);
    var upper = (int)Math.Ceiling(index);

    if (lower == upper)
    {
        return orderedLatencies[lower];
    }

    var fraction = index - lower;

    return orderedLatencies[lower] +
           (orderedLatencies[upper] -
            orderedLatencies[lower]) * fraction;
}

var min = orderedLatencies.First();
var max = orderedLatencies.Last();
var average = orderedLatencies.Average();

var p50 = Percentile(50);
var p95 = Percentile(95);
var p99 = Percentile(99);

var totalSeconds = testStopwatch.Elapsed.TotalSeconds;

var requestsPerSecond =
    totalRequests / totalSeconds;

// --------------------------------------------------
// Results
// --------------------------------------------------

Console.WriteLine();
Console.WriteLine("=================================");
Console.WriteLine("           RESULTS");
Console.WriteLine("=================================");

Console.WriteLine($"Total requests:     {totalRequests}");
Console.WriteLine($"Successful (302):   {successful}");
Console.WriteLine($"Failed:             {failed}");
Console.WriteLine($"rateLimited:             {rateLimited}");
Console.WriteLine();

Console.WriteLine("Latency:");
Console.WriteLine($"Min:                {min:N2} ms");
Console.WriteLine($"Average:            {average:N2} ms");
Console.WriteLine($"P50:                {p50:N2} ms");
Console.WriteLine($"P95:                {p95:N2} ms");
Console.WriteLine($"P99:                {p99:N2} ms");
Console.WriteLine($"Max:                {max:N2} ms");

Console.WriteLine();

Console.WriteLine($"Total test time:    {testStopwatch.Elapsed.TotalSeconds:N2} sec");
Console.WriteLine($"Requests/sec:       {requestsPerSecond:N2}");

Console.WriteLine("=================================");