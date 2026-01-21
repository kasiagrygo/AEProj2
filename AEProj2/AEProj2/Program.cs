using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Threading.Tasks;

class Program
{
    static void Main()
    {
        int dimensions = 30;
        int populationSize = 100;
        int maxIterations = 2000;
        double F = 0.8;
        double CR = 0.9;
        int numIslands = 9;
        int migrationInterval = 100;
        int migrantsCount = 5;
        int runs = 10;

        Console.WriteLine($"Parametry:");
        Console.WriteLine($"- Wymiary: {dimensions}");
        Console.WriteLine($"- Rozmiar populacji: {populationSize}");
        Console.WriteLine($"- Iteracje: {maxIterations}");
        Console.WriteLine($"- Wyspy: {numIslands}");
        Console.WriteLine($"- Migracja co: {migrationInterval} iteracji");
        Console.WriteLine($"- Liczba migrantów: {migrantsCount}");
        Console.WriteLine($"- Powtórzeń: {runs}\n");

        var singleResults = new List<List<double>>();
        var ringResults = new List<List<double>>();
        var torusResults = new List<List<double>>();

        for (int run = 0; run < runs; run++)
        {
            Console.WriteLine($"Uruchomienie {run + 1}/{runs}...");

            Console.Write("  Single Island... ");
            var single = RunSingleIsland(dimensions, populationSize, maxIterations, F, CR);
            singleResults.Add(single);
            Console.WriteLine($"Najlepszy: {single.Last():F6}");

            Console.Write("  Ring Topology... ");
            var ring = RunIslandModel(dimensions, populationSize, maxIterations, F, CR, numIslands, migrationInterval, migrantsCount, "ring");
            ringResults.Add(ring);
            Console.WriteLine($"Najlepszy: {ring.Last():F6}");

            Console.Write("  Torus Topology... ");
            var torus = RunIslandModel(dimensions, populationSize, maxIterations, F, CR, numIslands, migrationInterval, migrantsCount, "torus");
            torusResults.Add(torus);
            Console.WriteLine($"Najlepszy: {torus.Last():F6}\n");
        }

        var singleAvg = AverageResults(singleResults);
        var ringAvg = AverageResults(ringResults);
        var torusAvg = AverageResults(torusResults);

        Console.WriteLine("\n=== Wyniki końcowe (średnia z " + runs + " uruchomień) ===");
        Console.WriteLine($"Single Island: {singleAvg.Last():F6} ± {StdDev(singleResults.Select(r => r.Last()).ToList()):F6}");
        Console.WriteLine($"Ring Topology: {ringAvg.Last():F6} ± {StdDev(ringResults.Select(r => r.Last()).ToList()):F6}");
        Console.WriteLine($"Torus Topology: {torusAvg.Last():F6} ± {StdDev(torusResults.Select(r => r.Last()).ToList()):F6}");

        double improvement1 = ((singleAvg.Last() - ringAvg.Last()) / singleAvg.Last()) * 100;
        double improvement2 = ((singleAvg.Last() - torusAvg.Last()) / singleAvg.Last()) * 100;
        Console.WriteLine($"\nPoprawa Ring vs Single: {improvement1:F2}%");
        Console.WriteLine($"Poprawa Torus vs Single: {improvement2:F2}%");

        SaveToCSV(singleAvg, ringAvg, torusAvg, "results.csv");
        SaveDetailedResults(singleResults, ringResults, torusResults, "detailed_results.csv");

        Console.WriteLine("\nPliki wygenerowane:");
        Console.WriteLine("- results.csv (średnie wartości)");
        Console.WriteLine("- detailed_results.csv (wszystkie uruchomienia)");
    }

    static List<double> RunSingleIsland(int dim, int popSize, int maxIter, double F, double CR)
    {
        var de = new DifferentialEvolution(dim, popSize, F, CR, Rastrigin);
        var history = new List<double>();

        for (int i = 0; i < maxIter; i++)
        {
            de.Evolve();
            history.Add(de.BestFitness);
        }

        return history;
    }

    static List<double> RunIslandModel(int dim, int popSize, int maxIter, double F, double CR, int numIslands, int migInterval, int k, string topology)
    {
        var islands = new List<DifferentialEvolution>();
        for (int i = 0; i < numIslands; i++)
        {
            islands.Add(new DifferentialEvolution(dim, popSize, F, CR, Rastrigin));
        }

        var history = new List<double>();

        for (int iter = 0; iter < maxIter; iter++)
        {
            foreach (var island in islands)
            {
                island.Evolve();
            }

            if ((iter + 1) % migInterval == 0)
            {
                if (topology == "ring")
                    MigrateRing(islands, k);
                else if (topology == "torus")
                    MigrateTorus(islands, k);
            }

            double globalBest = islands.Min(isl => isl.BestFitness);
            history.Add(globalBest);
        }

        return history;
    }

    static void MigrateRing(List<DifferentialEvolution> islands, int k)
    {
        int n = islands.Count;
        var migrants = new List<List<Individual>>();

        for (int i = 0; i < n; i++)
        {
            migrants.Add(islands[i].GetBestIndividuals(k));
        }

        for (int i = 0; i < n; i++)
        {
            int prev = (i - 1 + n) % n;
            int next = (i + 1) % n;

            var toReceive = new List<Individual>();
            toReceive.AddRange(migrants[prev]);
            toReceive.AddRange(migrants[next]);

            islands[i].ReplaceWorst(toReceive);
        }
    }

    static void MigrateTorus(List<DifferentialEvolution> islands, int k)
    {
        int n = islands.Count;
        int gridSize = (int)Math.Sqrt(n);

        var migrants = new List<List<Individual>>();
        for (int i = 0; i < n; i++)
        {
            migrants.Add(islands[i].GetBestIndividuals(k));
        }

        for (int i = 0; i < n; i++)
        {
            int row = i / gridSize;
            int col = i % gridSize;

            int up = ((row - 1 + gridSize) % gridSize) * gridSize + col;
            int down = ((row + 1) % gridSize) * gridSize + col;
            int left = row * gridSize + ((col - 1 + gridSize) % gridSize);
            int right = row * gridSize + ((col + 1) % gridSize);

            var toReceive = new List<Individual>();
            toReceive.AddRange(migrants[up]);
            toReceive.AddRange(migrants[down]);
            toReceive.AddRange(migrants[left]);
            toReceive.AddRange(migrants[right]);

            islands[i].ReplaceWorst(toReceive);
        }
    }

    static double Rastrigin(double[] x)
    {
        double sum = 10 * x.Length;
        foreach (var xi in x)
        {
            sum += xi * xi - 10 * Math.Cos(2 * Math.PI * xi);
        }
        return sum;
    }

    static List<double> AverageResults(List<List<double>> results)
    {
        int length = results[0].Count;
        var avg = new List<double>();

        for (int i = 0; i < length; i++)
        {
            avg.Add(results.Average(r => r[i]));
        }

        return avg;
    }

    static double StdDev(List<double> values)
    {
        double avg = values.Average();
        double sumSquares = values.Sum(v => Math.Pow(v - avg, 2));
        return Math.Sqrt(sumSquares / values.Count);
    }

    static void SaveToCSV(List<double> single, List<double> ring, List<double> torus, string filename)
    {
        using (var writer = new StreamWriter(filename))
        {
            writer.WriteLine("Iteration,SingleIsland,RingTopology,TorusTopology");
            for (int i = 0; i < single.Count; i++)
            {
                writer.WriteLine($"{i},{single[i]},{ring[i]},{torus[i]}");
            }
        }
    }

    static void SaveDetailedResults(List<List<double>> single, List<List<double>> ring, List<List<double>> torus, string filename)
    {
        using (var writer = new StreamWriter(filename))
        {
            writer.Write("Iteration");
            for (int r = 0; r < single.Count; r++)
            {
                writer.Write($",Single_Run{r},Ring_Run{r},Torus_Run{r}");
            }
            writer.WriteLine();

            for (int i = 0; i < single[0].Count; i++)
            {
                writer.Write(i);
                for (int r = 0; r < single.Count; r++)
                {
                    writer.Write($",{single[r][i]},{ring[r][i]},{torus[r][i]}");
                }
                writer.WriteLine();
            }
        }
    }
}