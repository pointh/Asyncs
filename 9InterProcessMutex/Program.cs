using System.Diagnostics;
using System.Text;

namespace _9InterProcessMutex
{
    internal class Program
    {
        static async Task Main(string[] args)
        {
            // Tento příklad demonstruje použití globálního mutexu pro synchronizaci přístupu k sdílenému souboru mezi více procesy.
            const string sharedFile = "shared-log.txt";
            
            // Kontrola, zda je spuštěn jako hlavní proces nebo jako podproces.
            // Pokud je spuštěn bez argumentů, spustí se jako hlavní proces a vytvoří podproces s argumentem "CHILD".
            // Pokud je spuštěn s argumentem "CHILD", funguje jako podproces a zapisuje do sdíleného souboru.
            if (args.Length == 0)
            {
                // Spusť podproces s argumentem "CHILD", jsem v hlavním procesu
                var child = Process.Start(new ProcessStartInfo
                {
                    FileName = Environment.ProcessPath!, // current exe
                    Arguments = "CHILD",
                    UseShellExecute = false,
                    WorkingDirectory = AppContext.BaseDirectory
                });

                // Pokud existuje sdílený soubor z předchozího běhu, smaž ho, aby byl čistý start,
                // ale jen pokud je spuštěn hlavní proces, aby podproces nemazal soubor, který právě zapisuje.
                if (File.Exists(sharedFile))
                {
                    File.Delete(sharedFile);
                }

                Console.WriteLine($"Started child PID: {child?.Id}");
            }

            // Global mutex name musí být unikátní v RÁMCI SYSTÉMU. Používá se k synchronizaci mezi procesy.
            // Ideálně by měl být pojmenován tak, aby odrážel účel mutexu a byl unikátní pro danou aplikaci,
            // jako například Global\MyCompany.MyApp.SharedLog
            const string mutexName = @"Global\Asyncs_Demo_FileMutex";

            Console.OutputEncoding = Encoding.UTF8;

            string processUniqueID;
            if (args.Length > 0)
            {
                processUniqueID = args[0]; // "CHILD" nebo jiný tag pro podproces
            }
            else
            {
                processUniqueID = $"PID-{Environment.ProcessId}";
            }

            // Toto je nová syntaxe pro using statement, která zajišťuje, že mutex bude uvolněn a zničen na konci bloku using.
            // Konec bloku using je definování scope, ve kterém je mutex aktivní.
            // Po opuštění tohoto bloku bude mutex automaticky uvolněn.
            // V tomto případě je konec bloku using definován metodou Main, takže mutex bude uvolněn, když metoda Main skončí.
            using var mutex = new Mutex(false, mutexName);

            for (int i = 1; i <= 10; i++)
            {
                bool entered = false;
                try
                {
                    // Čekání na signál, že je mutex volný. Pokud je mutex již držen jiným procesem, aktuální proces bude čekat, dokud nebude mutex uvolněn.
                    // Pokud mutex není uvolněn během 5 sekund, pokračuje se na další iteraci smyčky, entered zůstane false
                    entered = mutex.WaitOne(TimeSpan.FromSeconds(5));

                    if (!entered) continue; // Pokud se nepodaří získat mutex během 5 sekund, pokračuj na další iteraci smyčky(i++).

                    string line = $"{DateTime.Now:mm:ss.fff} | {processUniqueID} | item {i}";
                    File.AppendAllText(sharedFile, line + "\n");
                    Console.WriteLine($"{processUniqueID}: Do souboru zapsal -> {line}");

                    // Úmyslně blokujeme vlákno na 200 ms, aby se simulovala zátěž a umožnilo se ostatním procesům čekat na uvolnění mutexu.
                    Thread.Sleep(200);
                }
                finally
                {
                    // Na každý pád musíme uvolnit mutex, aby se zabránilo deadlocku.
                    // I když dojde k výjimce, mutex bude uvolněn.
                    if (entered) mutex.ReleaseMutex();
                }

                await Task.Delay(100);
            }

            // Otevřeme další proces, který otevře sdílený soubor v Notepadu.
            // Současný proces zanikne, ale Notepad zůstane otevřený, aby uživatel mohl vidět obsah souboru.
            // notepad.exe musí být v PATH, aby se spustil. Pokud není, je třeba zadat plnou cestu k notepadu.
            string fullPath = Path.GetFullPath(sharedFile, AppContext.BaseDirectory);
            Process.Start(new ProcessStartInfo
            {
                FileName = "notepad.exe",
                Arguments = $"\"{fullPath}\"",
                UseShellExecute = true // UseShellExecute musí být true, aby se spustil Notepad jako samostatný proces a ne jako podproces tohoto programu.
            });
        }
    }
}
