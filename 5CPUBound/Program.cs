using System.Diagnostics;

namespace Asyncs
{
    internal class Program
    {
        static long Calculate()
        {
            Console.WriteLine($"Výpočet v threadu {Thread.CurrentThread.ManagedThreadId} začíná.");
            long count = 0;

            for (long i = 2; i < 5_000_000; i++)
            {
                bool isPrime = true;

                for (long j = 2; j * j <= i; j++)
                {
                    if (i % j == 0)
                    {
                        isPrime = false;
                        break;
                    }
                }

                if (isPrime)
                    count++;
            }
            Console.WriteLine($"Výpočet v threadu {Thread.CurrentThread.ManagedThreadId} končí.");
            return count;
        }

        static Task<long> CalculateAsync()
        {
            return Task.Run(() => Calculate());
        }

        static async Task Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8; // chci vidět i 'č' a 'ě' správně
            Stopwatch sw = new Stopwatch();
            sw.Start();
            Console.WriteLine("Synchronní zpracování");
            long result1 = Calculate();
            long result2 = Calculate();
            long result3 = Calculate();
            Console.WriteLine("Čekám na dokončení všech úloh a vlákno BYLO blokované.");
            Console.WriteLine($"Počet prvočísel: {result1 + result2 + result3}");
            sw.Stop();
            Console.WriteLine($"Čas výpočtu: {sw.ElapsedMilliseconds} ms\n");

            Console.WriteLine("Asynchronní zpracování");
            sw.Restart();
            Task<long> task1 = CalculateAsync();
            Task<long> task2 = CalculateAsync();
            Task<long> task3 = CalculateAsync();
            Console.WriteLine("Čekám na dokončení všech úloh a vlákno NENÍ blokované.");
            await Task.WhenAll(task1, task2, task3);
            Console.WriteLine($"Počet prvočísel: {task1.Result + task2.Result + task3.Result}");
            sw.Stop();
            Console.WriteLine($"Čas výpočtu: {sw.ElapsedMilliseconds} ms\n");

            Console.WriteLine("Asynchronní zpracování s omezením počtu vláken");
            sw.Restart();
            int maxThreads = 2;
            using (SemaphoreSlim semaphore = new SemaphoreSlim(maxThreads))
            {
                Task<long> limitedTask1 = Task.Run(async () =>
                {
                    await semaphore.WaitAsync();
                    try
                    {
                        return Calculate();
                    }
                    finally
                    {
                        semaphore.Release();
                    }
                });
                Task<long> limitedTask2 = Task.Run(async () =>
                {
                    await semaphore.WaitAsync();
                    try
                    {
                        return Calculate();
                    }
                    finally
                    {
                        semaphore.Release();
                    }
                });
                Task<long> limitedTask3 = Task.Run(async () =>
                {
                    await semaphore.WaitAsync();
                    try
                    {
                        return Calculate();
                    }
                    finally
                    {
                        semaphore.Release();
                    }
                });
                Console.WriteLine("Čekám na dokončení všech úloh a vlákno NENÍ blokované.");
                await Task.WhenAll(limitedTask1, limitedTask2, limitedTask3);
                Console.WriteLine($"Počet prvočísel: {limitedTask1.Result + limitedTask2.Result + limitedTask3.Result}");
            }
            sw.Stop();
            Console.WriteLine($"Čas výpočtu: {sw.ElapsedMilliseconds} ms\n");


        }
    }
}
