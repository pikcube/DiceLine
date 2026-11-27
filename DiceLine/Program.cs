namespace DiceLine;

internal static class Program
{
    private static void Main(string[] args)
    {
        if (args.Length == 0)
        {
            Console.WriteLine("Missing dice");
            return;
        }

        foreach (DieResult result in args.SelectMany(DieRoll.Generate).Select(z => new DieResult(z)))
        {
            ConsoleColor color = Console.ForegroundColor;
            if (result.IsCrit)
            {
                Console.ForegroundColor = ConsoleColor.Green;
            }

            if (result.IsCritFail)
            {
                Console.ForegroundColor = ConsoleColor.Red;
            }
            Console.WriteLine(result.ToString());
            Console.ForegroundColor = color;
        }
    }
}