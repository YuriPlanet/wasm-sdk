using System;
using System.Collections.Generic;
using Vera20k;

namespace Examples.ControlBench.Simulation;

internal static class VarsModule
{
    public static GlobalVar BenchWave = new GlobalVar("BenchWave");

    public static HouseVar BenchScore = new HouseVar("BenchScore");

    public static ObjectVar BenchTag = new ObjectVar("BenchTag");

    public static void Initialize()
    {
    }
}
