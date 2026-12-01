using курсач_2._0.Crossingover;
using курсач_2._0.FindParent;
using курсач_2._0.Mutation;
using курсач_2._0.Select;

namespace курсач_2._0;

internal record EpochResult(int Cost, int[] Best, int[][] Migrants, int Accepted, int Pid);

internal sealed class IslandEpoch
{
    private readonly KZN_Data data;
    private readonly Random migration;
    private readonly Evolution evolution;

    internal IslandEpoch(KZN_Data data, List<int[]> population, int seed)
    {
        this.data = data;
        var random = new Random(seed);
        migration = new Random(unchecked(seed + 65537));
        evolution = new Evolution(data, population, new Insourcing(random), new Crossbreeding(random),
            new MutationInversion(random), new LineRang(random), random);
    }

    internal EpochResult Run(int[][] incoming, int generations, bool export)
    {
        int accepted = Accept(incoming);
        for (int i = 0; i < generations; i++) evolution.Step();
        var pool = evolution.Population;
        var best = pool.MinBy(data.GetCriteria)!;
        var emigrants = new List<int[]>();
        if (export)
        {
            emigrants.Add(best);
            var alternatives = pool.Where(p => !p.SequenceEqual(best)).ToList();
            if (alternatives.Count > 0)
            {
                var other = alternatives[migration.Next(alternatives.Count)];
                int differences = 0;
                for (int i = 0; i < best.Length; i++)
                    if (best[i] != other[i]) differences++;
                double probability = 0.25 + 0.50 * differences / best.Length;
                if (migration.NextDouble() < probability) emigrants.Add(other);
            }
        }
        return new EpochResult(data.GetCriteria(best), best, emigrants.ToArray(), accepted, Environment.ProcessId);
    }

    private int Accept(int[][] incoming)
    {
        if (incoming.Length == 0) return 0;
        var pool = evolution.Population;
        var replaceable = Enumerable.Range(0, pool.Count)
            .OrderBy(i => data.GetCriteria(pool[i])).Skip(1).Reverse().ToArray();
        int accepted = 0;
        foreach (var migrant in incoming)
        {
            if (accepted == replaceable.Length) break;
            if (pool.Any(p => p.SequenceEqual(migrant))) continue;
            pool[replaceable[accepted++]] = migrant;
        }
        return accepted;
    }
}
