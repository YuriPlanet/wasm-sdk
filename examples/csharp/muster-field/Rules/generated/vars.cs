using System;
using System.Collections.Generic;
using Vera20k;

using Examples.MusterField.Shared;

namespace Examples.MusterField.Simulation;

internal static class VarsModule
{
    public static HouseVar MfPhase = new HouseVar("MfPhase");

    public static HouseVar MfWave = new HouseVar("MfWave");

    public static HouseVar MfBanners = new HouseVar("MfBanners");

    public static HouseVar MfRank = new HouseVar("MfRank");

    public static HouseVar MfPicks = new HouseVar("MfPicks");

    public static HouseVar MfFlags = new HouseVar("MfFlags");

    public static HouseVar MfOffers = new HouseVar("MfOffers");

    public static HouseVar MfChoices = new HouseVar("MfChoices");

    public static HouseVar MfCompanyLow = new HouseVar("MfCompanyLow");

    public static HouseVar MfCompanyHigh = new HouseVar("MfCompanyHigh");

    public static HouseVar MfTaken = new HouseVar("MfTaken");

    public static HouseVar MfBattle = new HouseVar("MfBattle");

    public static HouseVar MfFront = new HouseVar("MfFront");

    public static HouseVar MfLast = new HouseVar("MfLast");

    public static void Initialize()
    {
    }
}
