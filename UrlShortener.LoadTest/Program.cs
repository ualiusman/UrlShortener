
using System.Diagnostics;

const string baseUrl = " https://localhost:7262";
const string shortCode = "NL0moi";

const int totalRequests = 1000;
const int concurrency = 50;

using var client = new HttpClient();

// Don't follow the 302 redirect.
// We want to measure the URL-shortener API itself.
client.DefaultRequestHeaders.Add("Accept", "text/plain");

var options = new ParallelOptions
{
    MaxDegreeOfParallelism = concurrency
};

var stopwatch = Stopwatch.StartNew();

var completed = 0;
var successful = 0;
var failed = 0;

await Parallel.ForEachAsync(
    Enumerable.Range(0, totalRequests),
    options,
    async (_, cancellationToken) =>
    {
        try
        {
            using var response = await client.GetAsync(
                $"{baseUrl}/{shortCode}",
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);

            Interlocked.Increment(ref completed);

            if ((int)response.StatusCode == 302)
            {
                Interlocked.Increment(ref successful);
            }
            else
            {
                Interlocked.Increment(ref failed);
            }
        }
        catch
        {
            Interlocked.Increment(ref failed);
        }
    });

stopwatch.Stop();

var totalMilliseconds = stopwatch.Elapsed.TotalMilliseconds;
var averageMilliseconds =
    totalMilliseconds / totalRequests;

var requestsPerSecond =
    totalRequests / stopwatch.Elapsed.TotalSeconds;

Console.WriteLine();
Console.WriteLine("===== Load Test Results =====");
Console.WriteLine($"Total requests:     {totalRequests}");
Console.WriteLine($"Concurrency:        {concurrency}");
Console.WriteLine($"Completed:          {completed}");
Console.WriteLine($"Successful (302):   {successful}");
Console.WriteLine($"Failed:             {failed}");
Console.WriteLine($"Total time:         {totalMilliseconds:N2} ms");
Console.WriteLine($"Average:            {averageMilliseconds:N2} ms/request");
Console.WriteLine($"Requests/sec:       {requestsPerSecond:N2}");
Console.WriteLine("=============================");
