namespace DiceLine;

/// <summary>
/// An object holding a generated die result.
/// </summary>
/// <remarks>
/// Dice are rolled upon constructing the object. Generating multiple object instances from the same DieRoll will yield different results.
/// </remarks>
public class DieResult
{
    private static readonly Random Random = new();

    /// <summary>
    /// A list of arrays containing individual die rolls.
    /// </summary>
    private IReadOnlyCollection<IReadOnlyCollection<int>> Results { get; }

    /// <summary>
    /// A list of arrays containing all die rolls that were ignored.
    /// </summary>
    private IReadOnlyCollection<IReadOnlyCollection<int>> Dropped { get; }

    /// <summary>
    /// The total result.
    /// </summary>
    private int Total { get; }

    /// <summary>
    /// A list of static modifiers that are added to the die roll.
    /// </summary>
    private IReadOnlyCollection<int> Modifier { get; }

    /// <summary>
    /// True if every die is the maximum value, false otherwise.
    /// </summary>
    /// <remarks>
    /// If the maximum die size is equal to 1, then this is always false.
    /// </remarks>
    public bool IsCrit { get; } = true;

    /// <summary>
    /// True if every die is a 1, false otherwise.
    /// </summary>
    /// <remarks>
    /// If the maximum die size is equal to 1, then this is always false.
    /// </remarks>
    public bool IsCritFail { get; } = true;

    /// <summary>
    /// Generates a string summary of the object.
    /// </summary>
    /// <returns></returns>
    public override string ToString()
    {
        return $"Result: {Total} {Details()}{Drop()}";

        string Details()
        {
            string[] strings = [
                ..Results.Select(result => $"{(result.Any(z => z < 0) ? "-" : "")}[{string.Join('+', result.Select(Math.Abs))}]"),
                ..Modifier.Count != 0 ? Modifier.Select(z => z.ToString()) : ["0"]
            ];

            return string.Join('+', strings).Replace("+-", "-");
        }

        string Drop()
        {
            int count = Dropped.Count(z => z.Count != 0);
            return count switch
            {
                0 => string.Empty,
                -1 or 1 => $" Dropped ({string.Join(',', Dropped.Single(z => z.Count > 0).Select(Math.Abs))})",
                _ => $" Dropped ({string.Join(", ", Dropped.Select(z => $"[{string.Join(',', z.Select(Math.Abs))}]"))})"
            };
        }
    }

    /// <summary>
    /// Constructs a die result, rolling all dice and generating the results. Resulting properties are read-only.
    /// </summary>
    /// <param name="rollInstructions">A set of instructions about how to roll the dice.</param>
    public DieResult(DieRoll rollInstructions)
    {
        Modifier = [.. rollInstructions.Modifiers];
        List<int[]> results = [];
        List<int[]> dropped = [];
        foreach (DieRoll.DieSet set in rollInstructions.DieSets)
        {
            int numberOfDice = set.NumberOfDice;
            bool isNeg = false;
            if (numberOfDice < 0)
            {
                numberOfDice = -numberOfDice;
                isNeg = true;
            }

            int[] localRaw = [.. Roll(Enumerable.Repeat(set.DieSize, numberOfDice))];

            int[] localResults;
            int[] localDrop;

            if (set.DropNumber == 0)
            {
                localResults = [.. localRaw];
                localDrop = [];
            }
            else
            {
                int[] sortIndexes = [..localRaw
                    .Select((z, i) => new KeyValuePair<int, int>(z, i))
                    .OrderBy(z => z.Key)
                    .Select(z => z.Value)
                ];
                if (set.DropNumber > 0)
                {
                    localDrop = [.. sortIndexes[..set.DropNumber].OrderBy(z => z).Select(z => localRaw[z])];
                    localResults = [.. sortIndexes[set.DropNumber..].OrderBy(z => z).Select(z => localRaw[z])];
                }
                else
                {
                    localDrop = [.. sortIndexes[-set.DropNumber..].OrderBy(z => z).Select(z => localRaw[z])];
                    localResults = [.. sortIndexes[..-set.DropNumber].OrderBy(z => z).Select(z => localRaw[z])];
                }
            }


            if (localResults.Any(z => z > 1))
            {
                IsCritFail = false;
            }

            if (localResults.Any(z => z < set.DieSize))
            {
                IsCrit = false;
            }

            if (isNeg)
            {
                localResults = [.. localResults.Select(z => -z)];
                localDrop = [.. localDrop.Select(z => -z)];
            }

            results.Add(localResults);
            dropped.Add(localDrop);
            continue;

            IEnumerable<int> Roll(IEnumerable<int> input)
            {
                int x = 150000;
                using IEnumerator<int> enumerator = input.GetEnumerator();
                while (enumerator.MoveNext())
                {
                    --x;
                    if (x < 0)
                    {
                        break;
                    }
                    int current = enumerator.Current;
                    int result;
                    do
                    {
                        do { result = Random.Next(current) + 1; } while (set.Reroll.Any(z => z == result));

                        if (result <= set.Minimum)
                        {
                            yield return set.Minimum;
                        }
                        else
                        {
                            yield return result;
                        }
                    } while (set.IsExploding && current == result);

                }
            }
        }

        if (IsCrit && IsCritFail)
        {
            IsCrit = false;
            IsCritFail = false;
        }

        Results = [.. results];
        Dropped = [.. dropped];
        Total = Results.SelectMany(z => z).Sum() + Modifier.Sum();

    }

}