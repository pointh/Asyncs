using System;
using System.Threading;
using System.Threading.Tasks;

namespace Asyncs;
public class Example
{
    private static SemaphoreSlim? semaphore;

    public static void Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8; // chci vidět i 'č' a 'ě' správně
        // Přes tento semafor se mohou spouštět maximálně tři vlákna současně.
        semaphore = new SemaphoreSlim(0, 3);
        Task[] tasks = new Task[5];

        // Necháme threadpool spustit 5 úloh, které se budou snažit získat přístup k semaforu.
        for (int i = 0; i < 5; i++)
        {
            tasks[i] = Task.Run(() =>
            {
                Console.WriteLine("Task {0} začíná a čeká na semafor.", Task.CurrentId);
                semaphore.Wait();
                try
                {
                    Console.WriteLine("Task {0} vstupuje do semaforu.", Task.CurrentId);
                    Thread.Sleep(1000);
                }
                finally
                {
                    semaphore.Release();
                    Console.WriteLine("Task {0} uvolňuje semafor.", Task.CurrentId);
                }
            });
        }

        // Počkáme půl sekundy, aby všechny úlohy měly čas začít a zablokovat se.
        Thread.Sleep(500);

        // Obnovíme počet semaforů na jeho maximální hodnotu.
        // Do doby uvolnění semaforu se budou úlohy blokovat.
        // Release(3) uvolní tři úlohy, které čekají na semafor.
        semaphore.Release(3);
        Task.WaitAll(tasks);
        Console.WriteLine("Konec Main vlákna");
    }
}