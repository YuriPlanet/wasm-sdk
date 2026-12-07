using System;
using System.Collections.Generic;
using Vera20k;

namespace Examples.MusterField.Shared;

internal static class SharedProtoModule
{
    // Between `rules.wasm` and `ui.wasm` (RFC 0001 section 10).
    //
    // The simulation publishes the camp as private house variables of the
    // player's house, written when they change; the interface reads them each
    // render frame. Variables are saved with the match, so an interface that
    // starts again after a load sees the camp at once. Both `vera.json` files
    // declare these names.
    //
    // The interface sends two-byte messages, `[what, index]`. The simulation
    // turns each into the order a player would give a camp unit, so a button
    // and the order do the same thing (`shop.uiOrder`).
    /** `PHASE`: 0 waiting, 1 muster, 2 battle, 3 over. */
    public static string PHASE = "MfPhase";

    public static string WAVE = "MfWave";

    public static string BANNERS = "MfBanners";

    public static string RANK = "MfRank";

    public static string PICKS = "MfPicks";

    /** `FLAG_OFFICER`, `FLAG_TRUCKS`. */
    public static string FLAGS = "MfFlags";

    /** A byte per offer (`packOffer`), offer 0 in the low byte. */
    public static string OFFERS = "MfOffers";

    /** A byte per supply truck: the supply plus one, 0 for none. */
    public static string CHOICES = "MfChoices";

    /** A byte per member (`packMember`): members 0..5, then 5..10. */
    public static string COMPANY_LOW = "MfCompanyLow";

    public static string COMPANY_HIGH = "MfCompanyHigh";

    /** Four bits per supply: how often it was taken. */
    public static string TAKEN = "MfTaken";

    /** The battle: company standing, raiders standing, raiders arrived, 16 bits each. */
    public static string BATTLE = "MfBattle";

    /** The front's index in `FRONT_NAMES`. */
    public static string FRONT = "MfFront";

    /** The last battle (`packLast`); 0 before the first. */
    public static string LAST = "MfLast";

    /** The officer stands in camp: improve and redraw work. */
    public static long FLAG_OFFICER = 1;

    /** The supply trucks stand: a pick works. */
    public static long FLAG_TRUCKS = 2;

    public static byte MSG_HIRE = 1;

    public static byte MSG_KEEP = 2;

    public static byte MSG_REDRAW = 3;

    public static byte MSG_IMPROVE = 4;

    public static byte MSG_START = 5;

    public static byte MSG_PICK = 6;

    public static byte MSG_DISMISS = 7;

    /** Byte `at` of `packed`. */
    public static byte Byte(long packed, int at)
    {
        if (at < 0 || at >= 8) {
            return 0;
        }
        return (byte)((packed >> (8 * at)));
    }

    /** `packed` with byte `at` set to `value`. */
    public static long WithByte(long packed, int at, byte value)
    {
        if (at < 0 || at >= 8) {
            return packed;
        }
        var shift = 8 * at;
        return (packed & ~((long)0xff << shift)) | ((long)value << shift);
    }

    public static byte KIND = 0x1f;

    public static byte BIT_A = 1 << 5;

    public static byte BIT_B = 1 << 6;

    /**
     * A place in the row: `kind` its index in `MERCS` (−1 for none), `kept`,
     * and `standing` (its unit stands in the row; a kept offer may wait for
     * room).
     */
    public static byte PackOffer(int kind, bool kept, bool standing)
    {
        if (kind < 0 || kind >= (int)KIND) {
            return 0;
        }
        return (byte)((kind + 1) | (kept ? BIT_A : 0) | (standing ? BIT_B : 0));
    }

    /** The kind of a packed offer or member, −1 for none. */
    public static int KindOf(byte packed)
    {
        var kind = packed & KIND;
        return kind == 0 ? -1 : (int)kind - 1;
    }

    /** A packed offer's `kept`, a packed member's `champion`. */
    public static bool BitA(byte packed)
    {
        return (packed & BIT_A) != 0;
    }

    /** Whether a packed offer's or member's unit stands. */
    public static bool Standing(byte packed)
    {
        return (packed & BIT_B) != 0;
    }

    /** A place in the company: `champion` takes the offer's `kept` bit. */
    public static byte PackMember(int kind, bool champion, bool standing)
    {
        return PackOffer(kind, champion, standing);
    }

    /** How the last battle went: `result` 0 none yet, 1 won, 2 lost. */
    public static long PackLast(long result, bool supply, long kills, long paid)
    {
        return (result & 3L) | (supply ? 4L : 0L) | ((kills & 0xffff) << 8) | ((paid & 0xffffff) << 24);
    }

    public static long LastResult(long packed)
    {
        return packed & 3;
    }

    public static bool LastSupply(long packed)
    {
        return (packed & 4) != 0;
    }

    public static long LastKills(long packed)
    {
        return (packed >> 8) & 0xffff;
    }

    public static long LastPaid(long packed)
    {
        return (packed >> 24) & 0xffffff;
    }

    /** Three counts of 16 bits. */
    public static long Battle(long ours, long theirs, long arrived)
    {
        return (ours & 0xffff) | ((theirs & 0xffff) << 16) | ((arrived & 0xffff) << 32);
    }

    /** Count `at` (0 ours, 1 theirs, 2 arrived) of a packed `battle`. */
    public static long Unbattle(long packed, int at)
    {
        return (packed >> (16 * at)) & 0xffff;
    }

    /** Four bits per supply. */
    public static long Taken(long packed, int perk)
    {
        if (perk < 0 || perk >= 16) {
            return 0;
        }
        return (packed >> (4 * perk)) & 0xf;
    }

    public static long WithTaken(long packed, int perk, long count)
    {
        if (perk < 0 || perk >= 16) {
            return packed;
        }
        var shift = 4 * perk;
        return (packed & ~((long)0xf << shift)) | ((count & 0xf) << shift);
    }

    public static void Initialize()
    {
    }
}
