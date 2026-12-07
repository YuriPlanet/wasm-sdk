using System;
using System.Collections.Generic;
using Vera20k;

namespace Examples.UiReinforcements.Interface;

internal static class EntryModule
{
    /** The simulation module's variable, read under its visibility (private: this player's own house only). */
    public static ClientVar BOUGHT = new ClientVar("ReinforcementsBought");

    public static NotifyName REINFORCED = new NotifyName("Reinforced");

    /** Message type 1: buy. */
    public static byte[] BUY_MESSAGE = new byte[1];

    public static long buy = Refs.None;

    public static void Initialize()
    {
        BUY_MESSAGE[0] = 1;
    }
}
