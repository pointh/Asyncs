using System;
using System.Threading.Tasks;
using System.Threading;
using System.Diagnostics;
using System.Collections.Generic;

namespace Vrtule
{
    class Vrtule
    {
        // Pokud chceme mít možnost ukončit procesy, které jedou na vláknech v threadpoolu,
        // musíme pracovat s objektem CancellationToken. Ten funguje jako sdílený semafor pro 
        // všechna jedoucí vlákna. Je řízený pomocí CancellationTokenSource.
        // V našem případě se voláním 'source.Cancel()' nastaví stopka na ct a my se podle toho,
        // zda ct.IsCancellationRequested == true/false můžeme
        // rozhodnout, zda má program na vláknu dál pokračovat
        private static readonly CancellationTokenSource source = new();
        private static readonly CancellationToken ct = source.Token;

        // U vícevláknových programů je třeba zabránit tomu, aby se jednotlivá vlákna "přetahovala"
        // o sdílené zdroje. V tomto případě je sdíleným zdrojem Console.
        // Později v kódu uzamkneme operace na Console pro vlákno, dokud nedokončí svou práci a potom 
        // objekt Console otevřeme ostatním vláknům.
        private static readonly Lock lockObject = new();

        public async static Task<int> Countdown()
        {
            int i;
            for (i = 10; i > -1; i--)
            {
                await Task.Delay(1000); // Jen aby to déle trvalo, simuluje zátěž

                // Zablokování Console pro aktuální vlákno,
                // ostatní vlákna musejí čekat na dokončení bloku uvnitř lock(lockObject){...}
                lock (lockObject)
                {
                    Console.SetCursorPosition(10, 10);
                    Console.Write($"{i} ");

                    // Pokud uživatel zadal cokoliv z klávesnice,
                    // ukonči cyklus, ukonči všechna vlákna napojená na source
                    // a vrať aktuální hodnotu i
                    if (Console.KeyAvailable)
                    {
                        break;
                    }
                }
            }

            // když skončíš cyklus - doběhnutím nebo přerušením,nastav semafor "Končíme" pro všechny,
            // kto mají token ze source (tedy odkazují se na proměnnou ct typu CancellationToken)
            source.Cancel();

            return i;
        }

        public async static Task RunVrtule(int x, int y)
        {
            // NOVÉ!!!
            // toto je interní metoda, platná pouze v rozsahu metody RunVrtule
            static async Task OverwriteVrtule(char c, int x, int y)
            {
                await Task.Delay(Random.Shared.Next(0, 300));
                Debug.WriteLine($"Thread Id {Thread.CurrentThread.ManagedThreadId} : processor unit {Thread.GetCurrentProcessorId()}");
                //c = Thread.GetCurrentProcessorId().ToString()[0];

                lock (lockObject)
                {
                    Console.CursorVisible = false;
                    Console.SetCursorPosition(x, y);
                    Console.Write(c);
                }
            }


            // Uvnitř této funkce máme nekonečný cyklus, který bude provádět animaci vrtule
            // dokud nedojde k přerušení pomocí CancellationToken ct
            // Metoda RunVrtule tedy poběží, dokud někdo nezavolá source.Cancel(),
            // což se stane v metodě Countdown, pokud uživatel stiskne nějakou klávesu
            // nebo pokud cyklus v Countdown doběhne do konce
            // V každé iteraci cyklu se zavolá interní asynchronní metoda OverwriteVrtule,
            // která na pozici (x, y) přepíše znak vrtule jedním ze čtyř znaků ('|', '/', '-', '\')
            // s náhodným zpožděním, aby animace vypadala přirozeně

            while (true)
            {
                // Pokud je na "semaforu" ct nastaveno "Končíme",
                // ukonči provádění metody a vyvolej výjimku OperationCanceledException
                if (ct.IsCancellationRequested) { 
                    throw new OperationCanceledException(ct); // vyvolá výjimku, která se zachytí v Main a ukončí všechny úlohy
                }

                await OverwriteVrtule('|', x, y);
                await OverwriteVrtule('/', x, y);
                await OverwriteVrtule('-', x, y);
                await OverwriteVrtule('\\', x, y);
            }
        }

        // Main musíme deklarovat jako async, protože v ní voláme asynchronní metody
        // a chceme, aby se program ukončil až po dokončení všech úloh
        // Vrací celočíselnou hodnotu, která bude použita jako návratová hodnota programu.
        static async Task<int> Main()
        {
            Console.CursorVisible = false;

            // Jen u této metody nás zajímá výsledek, proto si nadefinujeme proměnnou
            // Task<int>, kde <int> znamená, že po ukončení metody Countdown v 
            // asynchronním režimu můžeme pracovat s celočíselnou navrácenou hodnotou
            var taskCountdown = Countdown();

            // Vytvoř pole vrtulí na obrazovce
            // Vytvoříme si seznam úloh (tasků), které budeme chtít spustit
            // na vláknech v threadpoolu
            // Pro každou pozici (i, j) v zadaném rozsahu vytvoříme úlohu RunVrtule(i, j)
            List<Task> taskList = [];
            for (int i = 14; i <= 95; i++)
            {
                for (int j = 14; j <= 19; j++)
                {
                    taskList.Add(RunVrtule(i, j));
                }
            }

            try
            {
                // Počkáme si na dokončení všech úloh ve vláknech
                // Pokud dojde k přerušení, vyvolá se výjimka OperationCanceledException
                // v metodě RunVrtule, která se zachytí v catch bloku a my si vyžádáme návratovou hodnotu z taskCountdown
                await Task.WhenAll(taskList);
            }
            catch (OperationCanceledException)
            {
                int returnValue = await taskCountdown; // počkáme si na dokončení metody Countdown, aby se nám vrátila návratová hodnota
                lock (lockObject)
                {
                    Console.SetCursorPosition(0, 20);
                    Console.WriteLine($"Operace přerušena na hodnotě {returnValue}");

                    // Jenom u tasku taskCountdown nás zajímá návratová hodnota,
                    // taskCountdown.Result nám ji vrátí. Je to int, protože
                    // task jsme deklarovali jako Task<int> taskCountdown 
                    return returnValue;
                }
            }
            return 0;
        }
    }
}
