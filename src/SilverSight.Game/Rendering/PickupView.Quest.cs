using Microsoft.Xna.Framework;

namespace SilverSight.Game.Rendering;

/// <summary>What sort of thing something a mission is about is drawn as, when it has no model that is its alone.</summary>
public enum QuestLook
{
    /// <summary>A buff folder with papers showing: files, lists, orders, minutes. What anything not named below is.</summary>
    Folder,

    /// <summary>An envelope with a red seal.</summary>
    Letter,

    /// <summary>One loose typed page.</summary>
    Sheet,

    /// <summary>A small slip with a line or two on it.</summary>
    Slip,

    /// <summary>A sheet too big to lie flat, rolled up with a band round it: plans, drawings, maps.</summary>
    Roll,

    /// <summary>A thick bound book with a ribbon.</summary>
    Book,

    /// <summary>A small white card with a black edge.</summary>
    Card,

    /// <summary>A book of matches, open.</summary>
    Matchbook,

    /// <summary>A school slate in a wooden frame, with chalk on it.</summary>
    Slate,

    /// <summary>A long pale green cheque, stamped across.</summary>
    Cheque,

    /// <summary>Three tickets in a fan.</summary>
    Tickets,

    /// <summary>Quill's Door-Knocker: a ring on a brass plate.</summary>
    Knocker,

    /// <summary>Quill's Nightingale: a clockwork bird with a key in its back.</summary>
    Nightingale,
}

// The things missions are about that are not files, and so do not look like one (R61: Gavin, 31 Dec 2026).
public sealed partial class PickupView
{
    private static readonly Vector3 PaleGreen = new(1.05f, 1.5f, 1.1f);
    private static readonly Vector3 Pink = new(1.6f, 1.1f, 1.05f);

    /// <summary>What a mission's item is drawn as, by the last part of its id, which is also its name on screen.</summary>
    /// <param name="id">The item's id, such as <c>tower.cheque</c>; null is a folder.</param>
    public static QuestLook LookOf(string? id) => id?[(id.LastIndexOf('.') + 1)..] switch
    {
        "letter" or "envelope" => QuestLook.Letter,
        "carbon_sheet" or "sign-out_sheet" or "house_log" or "quarry_deed" or "contract" => QuestLook.Sheet,
        "telegram" or "number" or "receipt" or "docket" or "note" or "dead_drop" or "calder_and_voss" => QuestLook.Slip,
        "plan" or "plans" or "villa_drawing" or "search_map" or "drawing_of_a_bench" or "seating" => QuestLook.Roll,
        "prison_register" or "visitors_book" or "logbook" => QuestLook.Book,
        "place_card" or "pillow_card" => QuestLook.Card,
        "matchbook" => QuestLook.Matchbook,
        "slate" => QuestLook.Slate,
        "cheque" => QuestLook.Cheque,
        "tickets" => QuestLook.Tickets,
        "door_knocker" => QuestLook.Knocker,
        "nightingale" => QuestLook.Nightingale,
        _ => QuestLook.Folder,
    };

    /// <summary>Draws something a mission is about. Writing goes right through the paper, so it is there from either side.</summary>
    private void Quest(QuestLook look)
    {
        switch (look)
        {
            case QuestLook.Letter:
                Part(_paper, 0f, 0f, 0f, 0.34f, 0.21f, 0.016f, White);
                Part(_tan, 0f, 0.098f, 0f, 0.342f, 0.016f, 0.02f, Manila);
                Part(_tan, 0f, 0.05f, 0f, 0.2f, 0.008f, 0.02f, Dark);
                Part(_silver, 0f, 0.01f, 0f, 0.05f, 0.05f, 0.03f, Red);
                break;
            case QuestLook.Sheet:
                Part(_paper, 0f, 0f, 0f, 0.25f, 0.34f, 0.01f, White);
                Part(_black, -0.03f, 0.13f, 0f, 0.13f, 0.018f, 0.014f, Dark);
                for (int i = 0; i < 5; i++)
                {
                    Part(_black, i == 4 ? -0.04f : 0f, 0.075f - i * 0.045f, 0f, i == 4 ? 0.11f : 0.19f, 0.009f, 0.014f, Dark);
                }

                break;
            case QuestLook.Slip:
                Part(_paper, 0f, 0f, 0f, 0.28f, 0.16f, 0.01f, Manila);
                Part(_black, 0f, 0.045f, 0f, 0.22f, 0.014f, 0.014f, Dark);
                Part(_black, -0.02f, 0f, 0f, 0.18f, 0.01f, 0.014f, Dark);
                Part(_black, -0.05f, -0.035f, 0f, 0.12f, 0.01f, 0.014f, Dark);
                break;
            case QuestLook.Roll:
                // Two boxes through each other, so the roll is round, with its end showing and one corner come loose.
                Part(_paper, 0f, 0f, 0f, 0.44f, 0.1f, 0.075f, White);
                Part(_paper, 0f, 0f, 0f, 0.44f, 0.075f, 0.1f, White);
                Part(_black, 0f, 0f, 0f, 0.446f, 0.04f, 0.04f, Dark);
                Part(_paper, 0f, -0.06f, 0.03f, 0.43f, 0.06f, 0.008f, White);
                Part(_silver, 0f, 0f, 0f, 0.035f, 0.112f, 0.112f, Red);
                break;
            case QuestLook.Book:
                // Brown boards on a block of pages, and a ribbon hanging out of it.
                Part(_tan, 0f, 0f, 0.045f, 0.28f, 0.36f, 0.016f, Leather);
                Part(_tan, 0f, 0f, -0.045f, 0.28f, 0.36f, 0.016f, Leather);
                Part(_tan, -0.135f, 0f, 0f, 0.02f, 0.36f, 0.1f, Leather);
                Part(_paper, 0.005f, 0f, 0f, 0.255f, 0.335f, 0.08f, White);
                Part(_silver, 0.06f, -0.2f, 0f, 0.02f, 0.1f, 0.008f, Red);
                break;
            case QuestLook.Card:
                Part(_black, 0f, 0f, 0f, 0.2f, 0.12f, 0.006f, Dark);
                Part(_paper, 0f, 0f, 0f, 0.18f, 0.1f, 0.012f, White);
                Part(_black, 0f, 0f, 0f, 0.1f, 0.012f, 0.016f, Dark);
                break;
            case QuestLook.Matchbook:
                // The cover standing up behind, the striking strip along the foot, and a comb of matches between.
                Part(_silver, 0f, 0.02f, 0.025f, 0.2f, 0.26f, 0.01f, Red);
                Part(_silver, 0f, -0.075f, -0.02f, 0.2f, 0.07f, 0.01f, Red);
                Part(_silver, 0f, -0.108f, 0f, 0.2f, 0.01f, 0.05f, Red);
                Part(_black, 0f, -0.09f, -0.027f, 0.19f, 0.022f, 0.006f, Dark);
                for (int i = 0; i < 6; i++)
                {
                    float x = -0.075f + i * 0.03f;
                    Part(_paper, x, -0.01f, 0f, 0.016f, 0.16f, 0.012f, White);
                    Part(_black, x, 0.08f, 0f, 0.02f, 0.026f, 0.018f, Dark);
                }

                break;
            case QuestLook.Slate:
                Part(_black, 0f, 0f, 0f, 0.3f, 0.22f, 0.014f, White);
                foreach (float side in (ReadOnlySpan<float>)[-1f, 1f])
                {
                    Part(_tan, 0f, side * 0.115f, 0f, 0.35f, 0.028f, 0.026f, Leather);
                    Part(_tan, side * 0.16f, 0f, 0f, 0.028f, 0.22f, 0.026f, Leather);
                }

                Part(_paper, -0.02f, 0.05f, 0f, 0.2f, 0.012f, 0.018f, White);
                Part(_paper, -0.05f, 0.01f, 0f, 0.14f, 0.012f, 0.018f, White);
                Part(_paper, -0.03f, -0.03f, 0f, 0.18f, 0.012f, 0.018f, White);
                break;
            case QuestLook.Cheque:
                Part(_paper, 0f, 0f, 0f, 0.38f, 0.17f, 0.01f, PaleGreen);
                Part(_black, -0.06f, 0.05f, 0f, 0.2f, 0.012f, 0.014f, Dark);
                Part(_black, -0.02f, 0.01f, 0f, 0.28f, 0.008f, 0.014f, Dark);
                Part(_black, 0.1f, -0.05f, 0f, 0.13f, 0.008f, 0.014f, Dark);
                Part(_silver, -0.08f, -0.045f, 0f, 0.13f, 0.035f, 0.016f, Red);
                break;
            case QuestLook.Tickets:
                for (int i = 0; i < 3; i++)
                {
                    float x = -0.05f + i * 0.05f, y = -0.035f + i * 0.035f, z = -0.018f + i * 0.018f;
                    Part(_paper, x, y, z, 0.28f, 0.12f, 0.008f, i == 1 ? Pink : White);
                    Part(_silver, x, y + 0.045f, z, 0.281f, 0.025f, 0.01f, Blueprint);
                    Part(_black, x + 0.08f, y - 0.012f, z, 0.006f, 0.085f, 0.011f, Dark);
                }

                break;
            case QuestLook.Knocker:
                // A plate and a boss, and the ring hanging from it.
                Part(_brass, 0f, 0.02f, 0.02f, 0.16f, 0.3f, 0.02f, White);
                Part(_brass, 0f, 0.09f, -0.015f, 0.08f, 0.08f, 0.06f, White);
                Part(_brass, 0f, 0.06f, -0.05f, 0.16f, 0.025f, 0.025f, White);
                Part(_brass, -0.08f, -0.02f, -0.05f, 0.025f, 0.16f, 0.025f, White);
                Part(_brass, 0.08f, -0.02f, -0.05f, 0.025f, 0.16f, 0.025f, White);
                Part(_brass, 0f, -0.1f, -0.05f, 0.18f, 0.035f, 0.035f, White);
                break;
            case QuestLook.Nightingale:
                // Body, breast, head and beak, a cocked tail, two wire legs on a base, and the key.
                Part(_brass, 0f, 0.01f, 0.01f, 0.1f, 0.1f, 0.18f, White, pitch: 14f);
                Part(_silver, 0f, 0f, -0.07f, 0.08f, 0.09f, 0.05f, Copper);
                Part(_brass, 0f, 0.09f, -0.08f, 0.075f, 0.075f, 0.08f, White);
                Part(_steel, 0f, 0.085f, -0.14f, 0.02f, 0.02f, 0.05f, White);
                Part(_black, 0f, 0.105f, -0.095f, 0.08f, 0.018f, 0.018f, Dark);
                Part(_brass, 0f, 0.03f, 0.15f, 0.06f, 0.014f, 0.14f, White, pitch: -24f);
                Part(_steel, -0.025f, -0.08f, 0f, 0.01f, 0.09f, 0.01f, White);
                Part(_steel, 0.025f, -0.08f, 0f, 0.01f, 0.09f, 0.01f, White);
                Part(_black, 0f, -0.13f, 0f, 0.15f, 0.02f, 0.15f, White);
                Part(_steel, 0f, 0.09f, 0.03f, 0.012f, 0.06f, 0.012f, White);
                Part(_steel, 0f, 0.13f, 0.03f, 0.012f, 0.035f, 0.08f, White);
                break;
            default:
                // A buff folder with papers showing and a red band across it.
                Part(_tan, 0f, 0f, 0f, 0.27f, 0.34f, 0.03f, Manila);
                Part(_paper, 0.012f, 0.012f, 0f, 0.25f, 0.33f, 0.014f, White);
                Part(_tan, 0.08f, 0.185f, 0f, 0.09f, 0.035f, 0.03f, Manila);
                Part(_silver, 0f, 0.06f, 0f, 0.275f, 0.04f, 0.034f, Red);
                break;
        }
    }
}
