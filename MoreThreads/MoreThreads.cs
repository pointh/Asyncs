using System.Diagnostics;

namespace Asyncs
{
    internal class MoreThreads
    {
        static async Task Demo1()       
        {
            // Začátek první asynchronní metody.
            // Vypíše ID vlákna, na kterém se právě vykonává.
            Console.WriteLine($"11 start na {Thread.CurrentThread.ManagedThreadId} Demo1");

            // Neblokující čekání 3 sekundy.
            // Vlákno se mezitím může věnovat jiné práci.
            await Task.Delay(3000);

            // Pokračování po await.
            // Může běžet na stejném nebo jiném vlákně (typicky ThreadPool).
            Console.WriteLine($"14 konec na {Thread.CurrentThread.ManagedThreadId} Demo1");
        }

        static async Task Demo2()
        {
            // Začátek druhé asynchronní metody.
            // Opět vypíšeme ID aktuálního vlákna.
            Console.WriteLine($"21 start na {Thread.CurrentThread.ManagedThreadId} Demo2");

            // Neblokující čekání 3 sekundy.
            await Task.Delay(3000);

            // Dokončení druhé metody po čekání.
            Console.WriteLine($"24 Konec na {Thread.CurrentThread.ManagedThreadId} Demo2");
        }

        static async Task Main(string[] args)
        {
            Stopwatch stopwatch = new Stopwatch();
            stopwatch.Start();

            // Výpis vlákna, na kterém začíná Main.
            Console.WriteLine($"Main vlákno {Thread.CurrentThread.ManagedThreadId}");


            // Task.Run naplánuje spuštění Demo1 a Demo2 na ThreadPoolu.
            // Obě metody se mohou rozběhnout paralelně.
            // () => Demo1() je lambda výraz (anonymní funkce),
            // který říká, že se má spustit metoda Demo1.
            //var task1 = Task.Run(() => Demo1());
            //var task2 = Task.Run(() => Demo2());

            // Alternativně by šlo použít i await přímo,
            // ale pak by se metody spouštěly sekvenčně.
            // Rozběhly by se na stejném vlákně jako Main (tedy bez ThreadPoolu)
            // a Main by čekal na dokončení každé z nich, než by pokračoval dál.

            var task1 = Demo1();
            var task2 = Demo2();

            // await task1; a await task2; čekají na dokončení obou úkolů.
            // Protože ale používají neblokující čekání,
            // hlavní vlákno se mezitím může věnovat jiné práci.
            // Celkový čas běhu programu bude přibližně 3 sekundy,
            // protože obě metody běží paralelně.
            //await task1;
            //await task2;

            // Threadpool by se pak využil jen pro pokračování po Delay
            // a ne pro samotné spuštění Demo1 a Demo2.
            // Task nemusí být ukončen na stejném vlákně, na kterém začal.
            // Po await se může pokračovat na jiném vlákně.

            // Main mezitím pokračuje dál a vypisuje další řádky.
            Console.WriteLine($"2 vlákno {Thread.CurrentThread.ManagedThreadId}");
            Console.WriteLine($"3 vlákno {Thread.CurrentThread.ManagedThreadId}");

            // Počká na dokončení obou úkolů.
            // Bez tohoto await by aplikace mohla skončit dřív,
            // než se Demo1 a Demo2 stihnou dokončit.
            await Task.WhenAll(task1, task2);

            stopwatch.Stop();
            Console.WriteLine($"Celkový čas: {stopwatch.ElapsedMilliseconds} ms");
        }
    }
}
