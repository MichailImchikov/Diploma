using System.Diagnostics;
using курсач_2._0.Crossingover;
using курсач_2._0.FindParent;
using курсач_2._0.Mutation;
using курсач_2._0.Select;
using курсач_2._0.StartPopulation;

namespace курсач_2._0;

public class ProblemSolving
{
    private Configuration _configuration;
    public ProblemSolving(Configuration cfg)
    {
     _configuration = cfg;   
    }
    public void Run(int size, int row, string pref = "")
    {
        int countPopulation = size / 2;
        int countStep = size * 100 ;
        int сounter = 0;
        int iteracion = 0;
        float bestCriteria = float.MaxValue;
        
        Random rnd = new Random();
        Stopwatch stopwatch = new Stopwatch();
        KZN_Data data = new(size.ToString()+pref);
        
        var parents = _configuration.StartPopulation.GetBasePopulation(size, countPopulation);
        var evolution = new Evolution(data, parents, _configuration.FindParents, _configuration.Crossover,
            _configuration.Mutation, _configuration.Select, rnd);
        stopwatch.Start();
        do
        {
            evolution.Step();
            parents = evolution.Population;
            iteracion++;
            int currentBestCriteria = data.GetCriteria(parents[0]);
            if (bestCriteria > currentBestCriteria)
            {
                сounter = 0;
                bestCriteria = currentBestCriteria;
            }
            else сounter++;
        } while (сounter < countStep);
        stopwatch.Stop();
        _configuration.excelManager.WriteCell(row, 4, data.GetCriteria(parents[0]));
        _configuration.excelManager.WriteCell(row, 5, stopwatch.Elapsed.TotalSeconds);
        _configuration.excelManager.WriteCell(row, 6, iteracion);
    }
}