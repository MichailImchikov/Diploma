using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace курсач_2._0.StartPopulation
{
    public class RandomPopulations(Random? random = null) : IStartPopulations
    {
        public List<int[]> GetBasePopulation(int size,int countPopulation)
        {
            List<int[]> pupulation = new();
            var rnd = random ?? Random.Shared;
            for (int i =0; i< countPopulation; i++)
            {
                int[] newPermutation = new int[size];
                List<int> remainingNumber = Enumerable.Range(1, size).ToList();
                for (int j =0; j< size; j++)
                {
                    var randomIndex = rnd.Next(0, remainingNumber.Count);
                    var randomNumber = remainingNumber[randomIndex];
                    newPermutation[j] = randomNumber;
                    remainingNumber.RemoveAt(randomIndex);
                }
                pupulation.Add(newPermutation);
            }
            return pupulation;
        }

        public string GetName()
        {
            return "RandomPopulations";
        }
    }
}
