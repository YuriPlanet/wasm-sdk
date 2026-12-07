using System;
using System.Collections.Generic;
using Vera20k;

using Examples.MusterField.Shared;

namespace Examples.MusterField.Simulation;

internal static class InboxModule
{
    public static int INBOX = 32;

    public static long[] INBOX_UNIT = new long[INBOX];

    public static long[] INBOX_CELL = new long[INBOX];

    public static long[] INBOX_COMMAND = new long[INBOX];

    public static long inboxLen = 0;

    /** One frame's orders, as `take` copied them. */
    public static long[] ORDER_UNIT = new long[INBOX];

    public static int[] ORDER_COMMAND = new int[INBOX];

    public static long[] ORDER_CELL = new long[INBOX];

    /**
     * Hands an order to the next `take`: a refused player order, or an
     * interface button's (`ui`). Writes module memory only, so a decision
     * handler may call it.
     */
    public static void Queue(long unit, int command, long cell)
    {
        var len = (int)inboxLen;
        if (len < INBOX) {
            INBOX_UNIT[len] = unit;
            INBOX_COMMAND[len] = (long)command;
            INBOX_CELL[len] = cell;
            inboxLen = (long)(len + 1);
        }
    }

    /** Forgets the queued orders. */
    public static void Clear()
    {
        inboxLen = 0;
    }

    /** Moves the queued orders to `ORDER_*` and returns how many there are. */
    public static int Take()
    {
        var len = (int)Math.Min(inboxLen, (long)INBOX);
        if (len <= 0) {
            return 0;
        }
        inboxLen = 0;
        for (var at = 0; at < len; at++) {
            ORDER_UNIT[at] = INBOX_UNIT[at];
            ORDER_COMMAND[at] = (int)INBOX_COMMAND[at];
            ORDER_CELL[at] = INBOX_CELL[at];
        }
        return len;
    }

    public static void Initialize()
    {
        for (var at = 0; at < INBOX; at++) {
            INBOX_UNIT[at] = Refs.None;
            INBOX_CELL[at] = Refs.None;
        }
    }
}
