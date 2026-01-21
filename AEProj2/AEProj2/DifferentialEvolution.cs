using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

class DifferentialEvolution
{
    private List<global::Individual> population;
    private int dimensions;
    private int populationSize;
    private double F;
    private double CR;
    private Func<double[], double> objectiveFunction;
    private Random rand;
    public double BestFitness => population.Min(ind => ind.Fitness);

    public DifferentialEvolution(int dim, int popSize, double f, double cr, Func<double[], double> objFunc)
    {
        dimensions = dim;
        populationSize = popSize;
        F = f;
        CR = cr;
        objectiveFunction = objFunc;
        rand = new Random(Guid.NewGuid().GetHashCode());

        InitializePopulation();
    }

    private void InitializePopulation()
    {
        population = new List<global::Individual>();
        for (int i = 0; i < populationSize; i++)
        {
            var ind = new global::Individual(dimensions);
            for (int d = 0; d < dimensions; d++)
            {
                ind.Position[d] = rand.NextDouble() * 10.24 - 5.12;
            }
            ind.Fitness = objectiveFunction(ind.Position);
            population.Add(ind);
        }
    }

    public void Evolve()
    {
        var newPopulation = new List<global::Individual>();

        for (int i = 0; i < populationSize; i++)
        {
            var indices = Enumerable.Range(0, populationSize)
                .Where(idx => idx != i)
                .OrderBy(_ => rand.Next())
                .Take(3)
                .ToArray();

            var trial = new global::Individual(dimensions);
            int jRand = rand.Next(dimensions);

            for (int d = 0; d < dimensions; d++)
            {
                if (rand.NextDouble() < CR || d == jRand)
                {
                    trial.Position[d] = population[indices[0]].Position[d] +
                                       F * (population[indices[1]].Position[d] - population[indices[2]].Position[d]);
                    trial.Position[d] = Math.Max(-5.12, Math.Min(5.12, trial.Position[d]));
                }
                else
                {
                    trial.Position[d] = population[i].Position[d];
                }
            }

            trial.Fitness = objectiveFunction(trial.Position);

            if (trial.Fitness < population[i].Fitness)
                newPopulation.Add(trial);
            else
                newPopulation.Add(population[i].Clone());
        }

        population = newPopulation;
    }

    public List<global::Individual> GetBestIndividuals(int k)
    {
        return population.OrderBy(ind => ind.Fitness).Take(k).Select(ind => ind.Clone()).ToList();
    }

    public void ReplaceWorst(List<global::Individual> migrants)
    {
        var sorted = population.OrderByDescending(ind => ind.Fitness).ToList();
        int toReplace = Math.Min(migrants.Count, sorted.Count);

        for (int i = 0; i < toReplace; i++)
        {
            int worstIndex = population.IndexOf(sorted[i]);
            population[worstIndex] = migrants[i].Clone();
        }
    }
}

