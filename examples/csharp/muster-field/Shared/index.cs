using System;
using System.Collections.Generic;
using Vera20k;

namespace Examples.MusterField.Shared;

internal static class SharedDataIndexModule
{
    // What "Muster Field"'s `rules.wasm` and `ui.wasm` both know: the tables
    // of what can be hired, won and met, the camp's prices, and the protocol
    // between the two (the variables the simulation publishes and the messages
    // the interface sends). No engine calls: both modules import it. The port
    // of the Rust example's `data/` crate.
    public static int MAX_OFFERS = 5;

    public static int MAX_COMPANY = 10;

    public static int MAX_RAIDERS = 24;

    /** The sides the raiders come from, as `battle` names them (its `SIDES` order). */
    public static string[] FRONT_NAMES = ["西南", "东南", "东北", "西北", "南面", "东面", "西面", "北面"];

    public static void Initialize()
    {
    }
}
