using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace DiceLine;

/// <summary>
/// A class containing a roll that may be performed by calling Roll.
/// </summary>
/// <remarks>
/// The dice aren't rolled unless you call the roll method or construct a new die result.
/// </remarks>
public class DieRoll
{
    /// <summary>
    /// Converts a string into a collection of die rolls.
    /// </summary>
    /// <param name="arg">
    /// A single string with no white space containing instructions about how to roll a die. Each instruction is a token separated by a + or -.<br/>
    /// A modifier token is an <c>int</c> and is added or subtracted to the running total.<br/>
    /// A <c>DieSet</c> token is formatted as {NumberOfDice = 1}d{DieSize} to set the properties of DieSet (default values shown)<br/>
    /// Optionally, a token may be suffixed with any of the following to modify the following from their default values<br/>
    /// "d{DropNumber = 0}", "m{Minimum = 0}", "r{Reroll}"<br/>
    /// If "e" is provided, the maximum die will explode and roll again.
    /// </param>
    /// <returns></returns>
    public static IEnumerable<DieRoll> Generate(string arg)
    {
        arg = arg.ToLower();
        if (arg.Contains('x'))
        {
            string[] splitArg = arg.Split('x', 2);
            int num = int.Parse(splitArg[1]);
            for (int n = 0; n < num; ++n)
            {
                yield return new DieRoll(splitArg[0]);
            }
        }
        else
        {
            yield return new DieRoll(arg);
        }
    }

    /// <summary>
    /// Generate a <c>DieResult</c> with rolled dice.
    /// </summary>
    /// <returns>
    /// Returns a new <c>DieResult</c> with freshly rolled dice.
    /// </returns>
    public DieResult Roll() => new(this);

    /// <summary>
    /// A list of <c>DieSet</c> containing instructions about how to roll the given dice.
    /// </summary>
    public required List<DieSet> DieSets { get; init; }= [];
    /// <summary>
    /// The list of static modifiers to add to the die roll
    /// </summary>
    public required List<int> Modifiers { get; init; } = [];

    /// <summary>
    /// Instructions about how to roll a set of dice. 
    /// </summary>
    public class DieSet
    {
        /// <summary>
        /// The maximum value of a die. Must be greater than 0.
        /// </summary>
        public required int DieSize { get; init; }
        /// <summary>
        /// The number of dice to roll, summing the result.
        /// </summary>
        /// <remarks>
        /// If this value is negative, the resulting dice will be subtracted from the total
        /// </remarks>
        public int NumberOfDice { get; init; } = 1;
        /// <summary>
        /// AFter rolling, set this many dice aside and don't add them to the total.
        /// </summary>
        /// <remarks>
        /// A positive value will remove the lowest rolls. A negative value will remove the highest rolls.
        /// </remarks>
        public int DropNumber { get; init; }
        /// <summary>
        /// True if rolling the maximum result will result in an additional die being rolled, false otherwise.
        /// </summary>
        public bool IsExploding { get; init; }
        /// <summary>
        /// A list of integer values to disallow as results, forcing a reroll.
        /// </summary>
        /// <remarks>
        /// If this list contains no values, all rolls are kept, otherwise any rolls matching these values will be regenerated.
        /// </remarks>
        public int[] Reroll { get; init; } = [];
        /// <summary>
        /// Any die rolls below this value will be changed to this value.
        /// </summary>
        public int Minimum { get; init; }
    }

    
    // ReSharper disable once UnusedMember.Global
    /// <summary>
    /// Public contructor, requires initization of fields from object initializer.
    /// </summary>
    public DieRoll()
    {
    }

    [SetsRequiredMembers]
    private DieRoll(string dieString)
    {
        char[] dieChars = dieString.ToCharArray();
        StringBuilder sb = new();
        char currentToken = '+';
        foreach (char c in dieChars)
        {
            if (c is not ('+' or '-'))
            {
                sb.Append(c);
                continue;
            }

            if (sb.Length == 0)
            {
                currentToken = c;
                continue;
            }

            if (sb[^1] == 'd')
            {
                sb.Append(c);
                continue;
            }

            Read(sb.ToString());
            sb.Clear();
            currentToken = c;
        }

        Read(sb.ToString());
        sb.Clear();

        void Read(string instructions)
        {
            try
            {
                instructions = instructions.ToLower();

                if (instructions.StartsWith('d'))
                {
                    instructions = $"1{instructions}";
                }

                bool isExploding = instructions.Contains('e');

                if (isExploding)
                {
                    instructions = instructions.Replace("e", "");
                }

                List<int> reroll = [];
                int min = 0;

                while (instructions.Contains('m'))
                {
                    StringBuilder rerollBuilder = new();
                    for (int n = instructions.IndexOf('m') + 1; n < instructions.Length; ++n)
                    {
                        char c = instructions[n];
                        if (instructions[n] is 'r' or 'd' or 'm')
                        {
                            break;
                        }

                        rerollBuilder.Append(c);
                    }

                    string s = rerollBuilder.ToString();
                    min = int.Parse(s);
                    instructions = instructions.Replace($"m{s}", "");
                }

                while (instructions.Contains('r'))
                {
                    StringBuilder rerollBuilder = new();
                    for (int n = instructions.IndexOf('r') + 1; n < instructions.Length; ++n)
                    {
                        char c = instructions[n];
                        if (instructions[n] is 'r' or 'd')
                        {
                            break;
                        }

                        rerollBuilder.Append(c);
                    }

                    string s = rerollBuilder.ToString();
                    reroll.Add(int.Parse(s));
                    instructions = instructions.Replace($"r{s}", "");
                }


                int[] tokenStrings = [.. instructions.Split('d').Select(int.Parse)];
                switch (tokenStrings.Length)
                {
                    case 1:
                        Modifiers.Add(currentToken == '+' ? tokenStrings[0] : -tokenStrings[0]);
                        return;
                    case 2:
                        DieSets.Add(new DieSet
                        {
                            NumberOfDice = currentToken == '+' ? tokenStrings[0] : -tokenStrings[0],
                            DieSize = tokenStrings[1],
                            DropNumber = 0,
                            IsExploding = isExploding,
                            Reroll = [.. reroll],
                            Minimum = min,
                        });
                        return;
                    case 3:
                        DieSets.Add(new DieSet
                        {
                            NumberOfDice = currentToken == '+' ? tokenStrings[0] : -tokenStrings[0],
                            DieSize = tokenStrings[1],
                            DropNumber = tokenStrings[2],
                            IsExploding = isExploding,
                            Reroll = [.. reroll],
                            Minimum = min,
                        });
                        return;
                    default:
                        throw new FormatException();
                }
            }
            catch (FormatException)
            {
                throw new FormatException($"Instruction [{instructions}] was not formatted correctly");
            }
        }
    }
}