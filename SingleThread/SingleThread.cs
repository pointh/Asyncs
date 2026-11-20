namespace Asyncs
{
    internal class SingleThread
    {
        static async Task Demo()
        {
            Console.WriteLine(1);

            // Task.Delay neblokuje hlavní vlákno a umožňuje
            // programu pokračovat v provádění dalších úkolů,
            // zatímco čeká na dokončení zadaného časového intervalu.
            // Po 3 sekundách se program vrátí zpět a pokračuje v provádění.
            await Task.Delay(3000);

            // Pokud byste použili Thread.Sleep, hlavní vlákno
            // by bylo zablokováno a program by se zastavil na 3 sekundy.
            // Vyzkoušejte odkomentovat následující řádek, zakomentujte
            // await Task.Delay(3000) a uvidíte rozdíl.
            //Thread.Sleep(3000);

            Console.WriteLine(4);
        }

        static async Task Main(string[] args)
        {
            // Spuštění asynchronní metody Demo() a uložení úkolu do proměnné task.
            // await task; na konci programu čeká na dokončení úkolu Demo()
            // a umožňuje programu pokračovat v provádění dalších úkolů,
            // protože Delay neblokuje hlavní vlákno.
            var task = Demo();

            // Zatímco metoda Demo() čeká na dokončení,
            // program může pokračovat v provádění dalších úkolů.
            // V tomto případě se vypíše číslo 2 a 3, zatímco metoda Demo() čeká na dokončení.
            Console.WriteLine(2);
            Console.WriteLine(3);

            // Čeká na dokončení úkolu Demo().
            // Bez await task; by program skončil dřív, než by se dokončila 
            // metoda Demo() a 4 (druhý výpis v Demo()) by se nevypisovalo.

            // Mohli bychom počkat i obyčejným Console.ReadLine(),
            // ale to by blokovalo hlavní vlákno a nebylo by to asynchronní.
            // V našem případě by to nevadilo, protože se nic jiného neděje,
            // ale v reálném programu by to mohlo být problém.
            await task;

            // A jak to bylo s thready?
            // Všechno se děje v hlavním vlákně,
            // protože metoda Main() je asynchronní a používá await.
            // Vzniklo zde pouze jedno vlákno, které se stará o provádění všech úkolů.
        }
    }
}
