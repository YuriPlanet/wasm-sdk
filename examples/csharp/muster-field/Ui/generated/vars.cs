using System;
using System.Collections.Generic;
using Vera20k;

using Examples.MusterField.Shared;

namespace Examples.MusterField.Interface;

internal static class VarsModule
{
    public static ClientVar MfPhase = new ClientVar("MfPhase");

    public static ClientVar MfWave = new ClientVar("MfWave");

    public static ClientVar MfBanners = new ClientVar("MfBanners");

    public static ClientVar MfRank = new ClientVar("MfRank");

    public static ClientVar MfPicks = new ClientVar("MfPicks");

    public static ClientVar MfFlags = new ClientVar("MfFlags");

    public static ClientVar MfOffers = new ClientVar("MfOffers");

    public static ClientVar MfChoices = new ClientVar("MfChoices");

    public static ClientVar MfCompanyLow = new ClientVar("MfCompanyLow");

    public static ClientVar MfCompanyHigh = new ClientVar("MfCompanyHigh");

    public static ClientVar MfTaken = new ClientVar("MfTaken");

    public static ClientVar MfBattle = new ClientVar("MfBattle");

    public static ClientVar MfFront = new ClientVar("MfFront");

    public static ClientVar MfLast = new ClientVar("MfLast");

    public static void Initialize()
    {
    }
}
