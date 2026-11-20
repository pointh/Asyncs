namespace Asyncs
{
    internal class Program
    {
        static void Main(string[] args)
        {
            Func<int[], int[]> sort = (array) =>
            {
                Array.Sort(array);
                return array;
            };

            Func<double, double, double> prepona = (a, b) => Math.Sqrt(a * a + b * b);

            Func<int, Func<int, int>> mult = (x) => (y) => x * y;
            Func<int, int> times2 = mult(2);
            Func<int, int> times3 = mult(3);


            Console.WriteLine(times2(6));
            Console.WriteLine(times3(6));

            Console.WriteLine(prepona(3.0, 4.0));

            Console.WriteLine(string.Join(", ", sort([3, 1, 2, -3])));
        }
    }
}
