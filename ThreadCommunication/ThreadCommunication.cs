using System.Collections.Concurrent;

namespace ThreadCommunication
{
    internal class ThreadCommunication
    {
        // Mutex je použitelný i pro synchronizaci mezi procesy,
        // ale v tomto případě je použit pouze pro synchronizaci mezi vlákny v rámci jednoho procesu.
        static Mutex mutex = new Mutex();
        static decimal counter = 0;
        static readonly object counterLock = new();

        static async Task IncrementCounterAsyncLock()
        {
            for (int i = 0; i < 100; i++)
            {
                await Task.Delay(Random.Shared.Next(0, 100)); // Simulate some asynchronous work

                // Toto vlákno získá zámek na objekt counterLock, aby zajistilo, že pouze jedno vlákno může měnit hodnotu counter v daném okamžiku.
                lock (counterLock)
                {
                    counter++;
                    Console.WriteLine($"Counter incremented to {counter} on thread {Thread.CurrentThread.ManagedThreadId}");
                }
                // Zámek je automaticky uvolněn, když vlákno opustí blok lock, ať už normálně nebo kvůli výjimce.
            }
        }

        static async Task IncrementCounterAsyncMutex()
        {
            for (int i = 0; i < 100; i++)
            {
                await Task.Delay(Random.Shared.Next(0, 100)); // Simuluj práci, která trvá náhodně mezi 0 a 100 milisekundami

                // Použití mutexu pro synchronizaci přístupu ke sdílenému zdroji
                // Mutex je vhodný pro synchronizaci mezi vlákny, ale je třeba být opatrný při jeho používání v asynchronním kontextu.
                // Pokud se mutex použije v asynchronní metodě, je důležité zajistit, aby byl vždy uvolněn, i když dojde k výjimce.
                // V opačném případě by mohlo dojít k deadlocku, kdyby jiné vlákno čekalo na uvolnění mutexu, který nebyl nikdy uvolněn.
                // Proto je vhodné použít try-finally blok, aby se zajistilo, že mutex bude vždy uvolněn.
                // V tomto  je mutex použit pro synchronizaci přístupu ke sdílenému čítači, aby se zabránilo race condition.
                // Mutex.WaitOne() blokuje aktuální vlákno, dokud není mutex uvolněn. Pokud je mutex již držen jiným vláknem, aktuální vlákno bude čekat,
                // dokud nebude mutex uvolněn.
                mutex.WaitOne();
                try
                {
                    counter++;
                    Console.WriteLine($"Counter incremented to {counter} on thread {Thread.CurrentThread.ManagedThreadId}");
                }
                finally
                {
                    // vždy uvolníme mutex, aby se zabránilo deadlocku
                    // I když dojde k výjimce, mutex bude uvolněn
                    mutex.ReleaseMutex();
                }
            }
        }

        // BlockingCollection je kolekce, která je bezpečná pro více vláken a poskytuje vestavěnou podporu pro synchronizaci mezi producenty a konzumenty.
        // V tomto případě je použita k implementaci PRODUCER-CONSUMER vzoru, kde PRODUCER přidává položky do kolekce a CONSUMER je odebírá.
        // BlockingCollection je vhodná pro scénáře, kde je potřeba synchronizovat přístup k datům mezi více vlákny,
        // aniž by bylo nutné implementovat vlastní synchronizační mechanismy.

        // Omez kolekci na maximálně 5 položek, aby se zabránilo nekontrolovanému růstu paměti.
        static BlockingCollection<int> blockingCollection = new BlockingCollection<int>(5);
        static bool producerRunning = true;
        // PRODUCER-CONSUMER s použitím BlockingCollection s omezenou kapacitou. PRODUCER přidává položky do kolekce, zatímco CONSUMER je odebírá.
        static async Task IncrementCounterAsyncBlockingCollectionProducer()
        {
            producerRunning = true;
            int i = 0;
            while (i<200)
            {
                await Task.Delay(Random.Shared.Next(5, 100));
                if (blockingCollection.TryAdd(i++) && blockingCollection.Count < blockingCollection.BoundedCapacity)
                {
                    Console.WriteLine($"PRODUCER: Item {i} added on thread {Thread.CurrentThread.ManagedThreadId}");
                }
                else
                {
                    Console.WriteLine($"PRODUCER: FAILED to add item {i} on thread {Thread.CurrentThread.ManagedThreadId}");
                    await Task.Delay(10); // Počkej krátkou dobu před dalším pokusem
                    // Pokud kolekce dosáhne své kapacity, počkej na CONSUMER, aby odstranil položky, než se pokusíš přidat další.
                }
            }
            Console.WriteLine($"PRODUCER: Finished producing items. In queue {blockingCollection.Count}");
            producerRunning = false;
        }

        static async Task IncrementCounterAsyncBlockingCollectionConsumer()
        { 
            int countZero = 0;

            // Pokud PRODUCER stále běží nebo pokud je v kolekci ještě nějaký prvek, pokračuj ve zpracování.
            while (producerRunning || blockingCollection.Count > 0)
            {
                if (blockingCollection.Count == 0)
                {
                    // Pokud je kolekce prázdná, počkej krátkou dobu před dalším pokusem
                    await Task.Delay(Random.Shared.Next(0, 50));
                    if (++countZero > 5)
                        break;
                    if (countZero > 1)
                    {
                        Console.WriteLine($"CONSUMER: WAITING for items to be added on thread {Thread.CurrentThread.ManagedThreadId}.");
                        await Task.Delay(200); 
                    }
                    continue;
                }

                if (blockingCollection.TryTake(out int item))
                {
                    Console.WriteLine($"CONSUMER: Item {item} removed on thread {Thread.CurrentThread.ManagedThreadId} In queue {blockingCollection.Count} items");
                    await Task.Delay(Random.Shared.Next(5, 100)); // Simuluj práci, která trvá náhodně
                    countZero = 0; // Úspěšně jsme odstranili položku, resetujeme počítadlo prázdných pokusů
                }
                else
                {
                    Console.WriteLine($"CONSUMER: FAILED to remove item on thread {Thread.CurrentThread.ManagedThreadId}");
                }
            }   
            Console.WriteLine($"CONSUMER: Finished consuming items. In queue {blockingCollection.Count}");
        }

        static void Main(string[] args)
        {
            /*
            Task t1 = IncrementCounterAsyncLock();
            Task t2 = IncrementCounterAsyncLock();
            Task t3 = IncrementCounterAsyncLock();
            Task t4 = IncrementCounterAsyncLock();
            Task t5 = IncrementCounterAsyncLock();
            Task t6 = IncrementCounterAsyncLock();
            */

            /*
            Task t1 = IncrementCounterAsyncMutex();
            Task t2 = IncrementCounterAsyncMutex();
            Task t3 = IncrementCounterAsyncMutex();
            Task t4 = IncrementCounterAsyncMutex();
            Task t5 = IncrementCounterAsyncMutex();
            Task t6 = IncrementCounterAsyncMutex();
            */

            Task t1 = Task.Run(() => IncrementCounterAsyncBlockingCollectionProducer());
            Task t2 = Task.Run(() => IncrementCounterAsyncBlockingCollectionConsumer());
 

            Task.WaitAll(t1, t2);

            //Console.WriteLine($"Counter: {counter}");
            Console.WriteLine($"BlockingCollection count: {blockingCollection.Count}");
        }
    }
}


