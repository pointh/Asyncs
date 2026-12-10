using System;
using System.Diagnostics;
using System.Net.Http;
using System.Threading.Tasks;
using System.Xml;
using System.Collections.Generic;
using System.Threading;

namespace Asyncs;
class IOBound
{
    private static readonly HttpClient s_httpClient = new();

    static List<string> urlss = new List<string>
    {
        "https://learn.microsoft.com/cs-cz/dotnet/api/system.random?view=net-11.0",
        "https://learn.microsoft.com/cs-cz/dotnet/api/system.threading.tasks.task?view=net-11.0",
        "https://learn.microsoft.com/cs-cz/dotnet/api/system.threading.semaphoreslim?view=net-11.0",
        "https://learn.microsoft.com/en-us/dotnet/csharp/tour-of-csharp/strategy",
        "https://learn.microsoft.com/en-us/dotnet/csharp/tour-of-csharp/tips-for-javascript-developers",
        "https://learn.microsoft.com/en-us/dotnet/csharp/tour-of-csharp/expressions",
        "https://learn.microsoft.com/en-us/dotnet/csharp/tour-of-csharp/statements",
        "https://learn.microsoft.com/en-us/dotnet/csharp/tour-of-csharp/arrays",
    };
    static async Task Main(string[] args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8; // chci vidět i 'č' a 'ě' správně
        Stopwatch sw = new Stopwatch();
        sw.Start();
        foreach (var path in urlss)
        {
            DownloadData(path);
        }
        sw.Stop();
        Console.WriteLine($"Všechny úlohy SYNCHRONNĚ dokončeny za {sw.ElapsedMilliseconds} ms.\n");

        sw.Restart();
        List<Task> tasks = new();
        foreach (var path in urlss)
        {
            tasks.Add(DownloadDataAsync(path));
        }
        Console.WriteLine("Pokračuji na main threadu.");
        await Task.WhenAll(tasks);
        sw.Stop();
        Console.WriteLine($"Všechny úlohy ASYNCHRONNĚ dokončeny za {sw.ElapsedMilliseconds} ms.\n");

    }

    private static void DownloadData(string url)
    {
        // Synchronously download the data from the web service.
        var stringData = s_httpClient.GetStringAsync(url).Result;
        int titleIndex = stringData.IndexOf("<title>");
        Console.WriteLine(stringData.Substring(titleIndex, 40));
    }
    private static async Task DownloadDataAsync(string url)
    {
        // Asynchronously download the data from the web service.
        var stringData = await s_httpClient.GetStringAsync(url);
        int titleIndex = stringData.IndexOf("<title>");
        Console.WriteLine(stringData.Substring(titleIndex, 40));
    }
}