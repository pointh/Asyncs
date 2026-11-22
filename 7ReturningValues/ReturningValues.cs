using System.Diagnostics;
using System.Runtime.InteropServices;

namespace _7ReturningValues
{
    internal class ReturningValues
    {
        static async Task<int> CalculateSumAsync(int a, int b)
        {
            await Task.Delay(1000); // Simulace nějaké asynchronní práce
            Console.WriteLine($"Součet {a} a {b} na vlákně {Thread.CurrentThread.ManagedThreadId}");
            return a + b;
        }

        static async Task<int> CalculateProductAsync(int a, int b)
        {
            await Task.Delay(2000); // Simulace nějaké asynchronní práce
            Console.WriteLine($"Součin {a} a {b} na vlákně {Thread.CurrentThread.ManagedThreadId}");
            return a * b;
        }

        static async Task Main(string[] args)
        {
            Stopwatch sw = Stopwatch.StartNew();

            Console.WriteLine($"Main vlákno ID: {Thread.CurrentThread.ManagedThreadId}");

            // Spustíme na thread poolu dva úkoly, které budou počítat součet a součin dvou čísel asynchronně.
            // Nemůžeme určit, zda se úkoly spustí na stejném vlákně nebo na různých vláknech, protože to závisí na thread poolu a jeho aktuálním stavu.
            // Stejně tak nemůžeme určit, zda se použijí různá jádra CPU, protože to závisí na plánovači vláken a jeho rozhodnutí,
            // které vlákno bude spuštěno na kterém jádru.
            // Ani Parallel.ForEach nebo jiné paralelní konstrukce nezaručují, že se úkoly spustí na různých vláknech nebo jádrech CPU.
            // Z hlediska bezpečnosti a efektivity autoři systému jako celku preferují,
            // aby se úkoly spouštěly na thread poolu, který spravuje vlákna a jejich plánování.
            Task<int> sumTask = Task.Run(() => CalculateSumAsync(5, 10));
            Task<int> productTask = Task.Run(() => CalculateProductAsync(5, 10));
           
            await Task.WhenAny(sumTask, productTask); // Počkej, dokud se dokončí alespoň jeden z úkolů

            Console.WriteLine($"Suma: {await sumTask}");
            Console.WriteLine($"Součin: {await productTask}");
            // když použijeme await u zatím nedokončeného úkolu, počkáme na jeho dokončení a získáme výsledek.
            // Jeden z úkolů nemusí být dokončený a taskName.Result by mohl způsobit zablokování hlavního vlákna, pokud by úkol nebyl dokončený.
            // await je jistější způsob, jak získat výsledek úkolu, protože neblokuje hlavní vlákno a umožňuje pokračovat v asynchronním zpracování.

            sw.Stop();
            Console.WriteLine($"Celkový čas: {sw.ElapsedMilliseconds} ms");    
        }
    }
}
