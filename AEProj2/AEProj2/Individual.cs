using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


internal class Individual
{
    public double[] Position { get; set; }
    public double Fitness { get; set; }

    public Individual(int dimensions)
    {
        Position = new double[dimensions];
    }

    public Individual Clone()
    {
        var clone = new Individual(Position.Length);
        Array.Copy(Position, clone.Position, Position.Length);
        clone.Fitness = Fitness;
        return clone;
    }
}
