using курсач_2._0.Crossingover;
using курсач_2._0.FindParent;
using курсач_2._0.Mutation;
using курсач_2._0.Select;

namespace курсач_2._0;

internal sealed class Evolution(KZN_Data data, List<int[]> population,
    IFindParents pairing, ICrossingover crossover, IMutation mutation, ISelect selection, Random random)
{
    internal List<int[]> Population { get; private set; } = population;
    private readonly List<int[]> children = new();

    internal void Step()
    {
        children.Clear();
        for (int i = 0; i < Population.Count; i++)
        {
            var (first, second) = pairing.GetParents(data.Size / 4, Population);
            children.Add(crossover.GetChild(first, second));
        }
        // В обоих режимах сохраняем правило мутации исходной программы.
        for (int i = 0; i < children.Count; i++)
            if (random.Next(100) <= 5)
                children.Add(mutation.Mutation(children[i]));

        Population = selection.GetNewPopulation(Population, children, data);
    }
}
