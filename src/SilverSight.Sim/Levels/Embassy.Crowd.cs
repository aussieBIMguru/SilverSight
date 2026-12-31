using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The rest of the party: enough people that it reads as one. More groups in the ballroom, couples
// dancing, a barman and his customers, the band, card players, chauffeurs waiting by the cars, a doorman,
// a couple by the fountain, more hands in the kitchen. None of them does anything but be there, and be
// frightened if it comes to that.
public static partial class Embassy
{
    /// <summary>
    /// The grey-haired man by the front door, who wishes you good evening and is never remarked on. He is the
    /// Meridian (STORY §3, mission 5), and the same man, in the same look and voice, as in CHAMBERS and RETREAT.
    /// </summary>
    public const string GreyMan = "guest.grey";

    private static void BuildCrowd(Plan plan)
    {
        LevelBuilder b = plan.Builder;
        void Stand(string id, string room, float x, float z, float facing, string outfit) =>
            b.Person(id, room, new Vector3(x, 0f, z), facing, outfit, FigureRole.Civilian);

        // Two who face each other, close: dancing, or deep in talk.
        void Pair(string id, string room, float x, float z, float dx, float dz, string first, string second)
        {
            Vector3 a = new(x, 0f, z), c = new(x + dx, 0f, z + dz);
            b.Person(id + ".a", room, a, Towards(a, c), first, FigureRole.Civilian);
            b.Person(id + ".b", room, c, Towards(c, a), second, FigureRole.Civilian);
        }

        // The ballroom: two couples on the floor, groups by the west doors and the north chairs, the bar.
        Pair("dance.1", Ballroom, 12.6f, 21.7f, 0.62f, 0.3f, "guest", "evening_dress");
        Pair("dance.2", Ballroom, 18.7f, 18.4f, 0.6f, 0.34f, "guest_dark", "evening_dress_red");
        Pair("talk.1", Ballroom, 9.4f, 23.4f, 1.1f, 0.5f, "guest", "evening_dress_red");
        Stand("talk.1.c", Ballroom, 9.8f, 24.6f, FaceNorth, "evening_dress");
        Pair("talk.2", Ballroom, 13.6f, 18.2f, 1.1f, 0.3f, "guest_dark", "guest");
        Pair("bar.patrons", Ballroom, 25.7f, 17.2f, 0.1f, 1.3f, "guest", "evening_dress");
        Stand("barman", Ballroom, 27.4f, 18f, FaceWest, "waiter");
        Stand("buffet.1", Ballroom, 20f, 25.2f, FaceSouth, "guest_dark");
        Stand("buffet.2", Ballroom, 24.6f, 25.2f, FaceSouth, "evening_dress");
        b.Seated("guest.s3", Ballroom, new Vector3(10.5f, 0f, 15.25f), FaceSouth, "guest");
        b.Seated("guest.s4", Ballroom, new Vector3(13.89f, 0f, 15.25f), FaceSouth, "guest_dark");
        b.Seated("cellist", Ballroom, new Vector3(7.7f, Dais, 23.2f), FaceEast, "guest_dark");
        b.Person("bassist", Ballroom, new Vector3(7.3f, Dais, 20.6f), FaceEast, "guest", FigureRole.Civilian);

        // The hall, the smoking room, the dining room.
        Pair("hall.late", Hall, 17.9f, 5f, 0.9f, 0.3f, "guest_dark", "evening_dress_red");
        b.Seated("hall.sitter", Hall, new Vector3(27.6f, 0f, 3.8f), FaceWest, "guest");
        b.Seated("cards.w", Smoking, new Vector3(12.65f, 0f, 10.7f), FaceEast, "guest");
        b.Seated("cards.e", Smoking, new Vector3(14.75f, 0f, 10.7f), FaceWest, "guest_dark");
        Pair("dining.early", Dining, 38.3f, 11.4f, 0.5f, 1f, "guest", "evening_dress");

        // The terrace and the garden.
        Pair("terrace.air", Terrace, 16.6f, 29.2f, 0.9f, 0.4f, "guest_dark", "evening_dress");
        b.Seated("terrace.sitter", Terrace, new Vector3(18.9f, 0f, 30f), FaceEast, "guest");
        Pair("fountain", Garden, 21.2f, 38.4f, 0.7f, 0.9f, "guest", "evening_dress_red");

        // The drive: two chauffeurs by their cars, a doorman under the portico, a couple just arrived.
        Stand("chauffeur.w", Forecourt, 13.9f, -6.2f, FaceEast, "clerk");
        Stand("chauffeur.e", Forecourt, 33.4f, -6.1f, FaceWest, "clerk");
        Stand("doorman", Forecourt, 24.2f, 0f - 1.5f, FaceNorth, "waiter");
        Pair("arrivals", Forecourt, 23.4f, -5.4f, 0.9f, -0.3f, "evening_dress", "guest_dark");

        // Below stairs: more hands in the kitchen.
        Stand("cook.2", Kitchen, 33.4f, 15.4f, FaceNorth, "coat_man");
        Stand("scullery", Kitchen, 32.5f, 17f, FaceWest, "coat_woman");

        // And those with somewhere to be: two waiters between the kitchen and the rooms they serve, and
        // two guests taking a turn through the house and out to the fountain.
        string Stop(string id, string room, float x, float z, float facing)
        {
            b.Pad(id, room, new Vector3(x, 0f, z), facing);
            return id;
        }

        b.Stroller("waiter.kitchen", Kitchen, new Vector3(37.4f, 0f, 23.4f), FaceWest, "waiter",
            Stop("round.buffet.kitchen", Kitchen, 37.4f, 23.4f, FaceWest), Stop("round.buffet.ballroom", Ballroom, 21.4f, 25.2f, FaceSouth));
        b.Stroller("waiter.tray", Dining, new Vector3(33f, 0f, 12.4f), FaceNorth, "waiter",
            Stop("round.tray.dining", Dining, 33f, 12.4f, FaceNorth), Stop("round.tray.kitchen", Kitchen, 36.6f, 16.2f, FaceWest));
        b.Stroller("guest.turn.1", Hall, new Vector3(23.6f, 0f, 3.4f), FaceSouth, "guest",
            Stop("round.turn.hall", Hall, 23.6f, 3.4f, FaceSouth), Stop("round.turn.ballroom", Ballroom, 15.4f, 24.4f, FaceEast), Stop("round.turn.terrace", Terrace, 22.6f, 28.8f, FaceSouth));
        b.Stroller("guest.turn.2", TerraceWest, new Vector3(11.6f, 0f, 28.6f), FaceSouth, "evening_dress",
            Stop("round.air.terrace", TerraceWest, 11.6f, 28.6f, FaceSouth), Stop("round.air.fountain", Garden, 17.6f, 36f, FaceSouth), Stop("round.air.bench", Garden, 22.6f, 40f, FaceWest));

        // Last of all, since everybody else's voice goes by their place in the list.
        Stand(GreyMan, Hall, 23.8f, 1.6f, FaceWest, "meridian");
    }
}
