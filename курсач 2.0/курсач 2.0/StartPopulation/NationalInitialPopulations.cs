using System.Dynamic;

namespace курсач_2._0.StartPopulation;

public class NationalInitialPopulations : IStartPopulations
{
    private List<(IStartPopulations metod, float ratio)> _members = new();
    public void GetMember(params (IStartPopulations, float)[] member)
    {
        foreach (var value in member)
        {
            _members.Add((value.Item1, value.Item2));
        }
    }
    public List<int[]> GetBasePopulation(int size, int countPopulation)
    {
        // ratio задан в процентах (20, 40, ...) от размера популяции.
        var populations = new List<int[]>();
        float totalRatio = _members.Sum(m => m.ratio);
        for (int k = 0; k < _members.Count; k++)
        {
            var member = _members[k];
            int count = k == _members.Count - 1
                ? countPopulation - populations.Count // остаток, чтобы сумма была ровно countPopulation
                : (int)Math.Round(countPopulation * member.ratio / totalRatio);
            if (count <= 0) continue;
            var memberPopulation = member.metod.GetBasePopulation(size, count);
            populations.AddRange(memberPopulation);
        }
        return populations;
    }

    public string GetName()
    {
        string name = string.Empty;
        foreach (var member in _members)
        {
            name += member.metod.GetName()+ "_"+ member.ratio +" ";
        }
        return name;
    }
}