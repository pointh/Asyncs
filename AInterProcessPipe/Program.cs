using System.Diagnostics;
using System.IO.Pipes;
using System.Text;

namespace AInterProcessPipe
{
    internal class Program
    {
        private const string PipeName = "Asyncs_SimplePipe";

        static async Task Main(string[] args)
        {
            // Explicitní role: jen "client" je klient, vše ostatní je server.
            bool isClient = args.Length > 0 && args[0] == "client";

            // Stejný program může fungovat jako server i klient, podle toho, zda je spuštěn s argumentem "client" nebo bez něj.
            if (isClient)
                await RunClientAsync();
            else
                await RunServerAsync();
        }

        private static async Task RunServerAsync()
        {
            // Server vytvoří pipe DŘÍV, než spustí klienta.
            // Pokud by se klient pokusil připojit dříve, než server vytvoří pipe, došlo by k chybě.
            // await using zajišťuje, že NamedPipeServerStream bude správně uzavřen a uvolněn po dokončení asynchronní operace.
            // Použití "await using" je vhodné, protože NamedPipeServerStream implementuje IAsyncDisposable, což umožňuje asynchronní uvolnění prostředků.
            // Pokud by se použilo jen "using", uvolnění prostředků by bylo synchronní, což by mohlo blokovat vlákno a snížit výkon.
            //
            // Argumenty NamedPipeServerStream:
            // PipeName: název pipe, který musí být stejný pro server i
            // klienta, aby se mohli navzájem najít.
            // PipeDirection.InOut: pipe je obousměrná, server i klient mohou
            // číst i zapisovat data.
            // 1: maximální počet současných připojení, v tomto případě jen
            // jeden klient, protože je to jednoduchý příklad.
            // PipeTransmissionMode.Byte: data jsou přenášena po bajtech, ne po zprávách.
            // PipeOptions.Asynchronous: umožňuje asynchronní operace, což je vhodné pro moderní aplikace, které chtějí být reaktivní a neblokovat vlákna.
            await using var server = new NamedPipeServerStream(
                pipeName: PipeName,
                direction: PipeDirection.InOut,
                maxNumberOfServerInstances: 1,
                transmissionMode: PipeTransmissionMode.Byte,
                options: PipeOptions.Asynchronous);

            // Spuštění klientského procesu. Použití ProcessStartInfo umožňuje nastavit různé parametry spouštění procesu,
            // jako je název souboru, argumenty příkazového řádku, pracovní adresář a další. 
            // Environment.ProcessPath vrací cestu k aktuálně běžícímu procesu, což umožňuje spustit stejný program jako klienta.
            // UseShellExecute = false znamená, že proces bude spuštěn přímo, bez použití shellu, což je vhodné pro konzolové aplikace.
            // WorkingDirectory = AppContext.BaseDirectory nastavuje pracovní adresář procesu na adresář, kde je spuštěn aktuální program,
            // což zajišťuje, že klient bude mít přístup ke stejným souborům a prostředkům jako server.
            var child = Process.Start(new ProcessStartInfo
            {
                FileName = Environment.ProcessPath!, // cesta k aktuálně běžícímu procesu, bude stejná jako server, protože spouštíme stejný program jako klienta
                Arguments = "client",
                UseShellExecute = false,
                WorkingDirectory = AppContext.BaseDirectory // nastavení pracovního adresáře procesu na adresář, kde je spuštěn aktuální program
            });

            Console.WriteLine($"SERVER PID={Process.GetCurrentProcess().Id}, core {Thread.GetCurrentProcessorId()}: waiting, child PID={child?.Id}");

            // CancellationTokenSource umožňuje nastavit časový limit pro čekání na připojení klienta.
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));

            // Server čeká na připojení klienta. Tato operace je asynchronní, takže vlákno není blokováno a může provádět jiné úkoly, pokud by byly.
            // WaitForConnectionAsync() je vhodné použít v asynchronních aplikacích, vrací Task, který lze awaitovat,
            // což umožňuje efektivní využití zdrojů a lepší škálovatelnost.
            try
            {
                await server.WaitForConnectionAsync(timeout.Token);
                Console.WriteLine("SERVER: connected");
            }
            catch (OperationCanceledException)
            {
                Console.WriteLine("SERVER: connection canceled");
                return;
            }

            // Použití StreamReader a StreamWriter umožňuje snadné čtení a zápis textových dat do pipe.
            // leaveOpen: true zajistí, že po uzavření readeru nebo writeru
            // zůstane pipe otevřená, aby bylo možné pokračovat v komunikaci.
            using var reader = new StreamReader(server, leaveOpen: true);

            // await using zajišťuje, že StreamWriter bude správně uzavřen a uvolněn po dokončení asynchronní operace.
            // Scope using bloku je omezen na metodu RunServerAsync, takže writer bude uzavřen, když metoda skončí.
            // Takže skončí po dokončení komunikace s klientem, což je vhodné pro správu prostředků a zabránění únikům paměti.
            await using var writer = new StreamWriter(server, leaveOpen: true)
            {
                // AutoFlush = true zajistí, že data budou okamžitě odeslána do pipe po každém volání Write(char),
                // což je důležité pro reaktivní komunikaci mezi serverem a klientem.
                // AutoFlush je vlastnost StreamWriteru.
                AutoFlush = true
            };

            // Server čte zprávu od klienta. ReadLineAsync() je asynchronní metoda, která čte řádek textu z pipe,
            // dokud nenarazí na znak nového řádku.
            string? message = await reader.ReadLineAsync();
            Console.WriteLine($"SERVER <- {message}");

            // Server odesílá zpět potvrzení (ACK) klientovi. WriteLineAsync() je asynchronní metoda,
            // která zapisuje řádek textu do pipe a automaticky přidává znak nového řádku.
            await writer.WriteLineAsync("ACK from server");

            // Je to už zajištěno AutoFlush = true.
            // Kdybychom nenastavili AutoFlush = true, museli bychom vždy zavolat FlushAsync() ručně, aby se data odeslala do pipe.
            //await writer.FlushAsync();

            Console.WriteLine("SERVER: ACK sent");

            // reader i writer jsou uzavřeny při opuštění using bloku, server je uzavřen při opuštění using bloku.
            // using blok je v tomto případě definován metodou RunServerAsync, takže server bude uzavřen,
            // když metoda RunServerAsync skončí.
            // Nemusíme je tedy explicitně uzavírat, protože using blok se postará o jejich uzavření.
        }

        private static async Task RunClientAsync()
        {
            // Rozdíl mezi NamedPipeServerStream a NamedPipeClientStream je v tom, že server stream je určen pro server, který čeká na připojení klienta, zatímco client stream je určen pro klienta, který se připojuje k serveru.
            await using var client = new NamedPipeClientStream(
                ".", // "." znamená lokální počítač, protože pipe je lokální, ne síťová(windows only).
                PipeName,
                PipeDirection.InOut,
                PipeOptions.Asynchronous);

            try
            {
                await client.ConnectAsync(5000);
                Console.WriteLine($"CLIENT PID={Process.GetCurrentProcess().Id}, core {Thread.GetCurrentProcessorId()}: connected");
            }
            catch (TimeoutException)
            {
                Console.WriteLine("CLIENT: connection timeout");
                return;
            }

            using var reader = new StreamReader(client, leaveOpen: true);
            await using var writer = new StreamWriter(client, leaveOpen: true)
            {
                AutoFlush = true
            };

            await writer.WriteLineAsync($"Hello from client PID {Environment.ProcessId}");

            // Je to už zajištěno AutoFlush = true.
            // Kdybychom nenastavili AutoFlush = true, museli bychom vždy zavolat FlushAsync() ručně, aby se data odeslala do pipe.
            //await writer.FlushAsync();
            
            Console.WriteLine("CLIENT: message sent");

            string? ack = await reader.ReadLineAsync();
            Console.WriteLine($"CLIENT <- {ack}");

            // reader i writer jsou uzavřeny při opuštění using bloku, client je uzavřen při opuštění using bloku.
        }
    }

    /*
    sekvenční diagram
    účastník S jako Server Process
    účastník P jako Named Pipe (Asyncs_SimplePipe)
    účastník C jako Client Process

    S->>P: Server vytvoří NamedPipeServerStream a čeká na připojení
    S->>C: Spustí klientský proces
    C->>P: Klient se připojí pomocí ConnectAsync
    P-->>S: Doručit Připojení navázáno
    C->>P: "Hello from client"
    P-->>S: Doručit zprávu
    S->>P: "ACK from server"
    P-->>C: Doručit ACK
    C->>P: Zavřít
    S->>P: Zavřít
    */
}



