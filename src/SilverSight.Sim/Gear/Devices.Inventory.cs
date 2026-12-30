using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Gear;

// What the player carries: cards, keys, gadgets and quest items; picking them up, and listing them.
public sealed partial class Devices
{
    /// <summary>
    /// How near an item you must walk to pick it up, in metres. 0.8 until R35 (Gavin, 25 Dec 2026: "lots
    /// of items sit on boxes so we can't actually get to them"). A first guess.
    /// </summary>
    public const float PickUpMetres = 1.1f;

    /// <summary>
    /// How near is near enough for something raised off the floor you stand on (on a crate, a bench, a
    /// shelf): what it lies on keeps your feet further off, so the reach is an arm's, not a step's.
    /// </summary>
    public const float RaisedPickUpMetres = 1.7f;

    /// <summary>How far above your feet a thing must be to count as raised, in metres.</summary>
    public const float RaisedAboveMetres = 0.2f;

    /// <summary>How far above or below your feet an item may be and still be picked up, in metres.</summary>
    public const float PickUpHeightMetres = 1.6f;

    /// <summary>Where a fallen guard's card lies, from where he does, in metres: beside him, not under him.</summary>
    private static readonly Vector3 DroppedCardOffset = new(0.35f, 0f, 0.2f);

    // The words for each card and item, made once: prompts are asked for every step and must cost nothing.
    private static readonly string[] CardNames = [.. Enum.GetValues<CardLevel>().Select(card => $"{card.ToString().ToUpperInvariant()} KEYCARD")];
    private static readonly string[] CardShortNames = [.. Enum.GetValues<CardLevel>().Select(card => $"{card.ToString().ToUpperInvariant()} CARD")];
    private static readonly string[] NeedsCard = [.. Enum.GetValues<CardLevel>().Select(card => $"NEEDS {card.ToString().ToUpperInvariant()} CARD")];
    private static readonly string[] ItemNames = [.. Enum.GetValues<ItemKind>().Select(ItemName)];
    private static readonly string[] PlantItem = [.. Enum.GetValues<ItemKind>().Select(kind => "PLANT " + ItemName(kind))];
    private static readonly string[] NeedsItem = [.. Enum.GetValues<ItemKind>().Select(kind => "NEEDS " + ItemName(kind))];

    private readonly bool[] _itemTaken;
    private readonly bool[] _cardDropped;
    private readonly HashSet<string> _keys = new(StringComparer.Ordinal);
    private readonly List<(CardLevel Card, Vector3 Position)> _looseCards = [];
    private readonly List<string> _quest = [];

    /// <summary>The best keycard carried.</summary>
    public CardLevel Card { get; private set; }

    /// <summary>Whether the decoder is carried.</summary>
    public bool HasDecoder { get; private set; }

    /// <summary>Whether the jammer is carried.</summary>
    public bool HasJammer { get; private set; }

    /// <summary>Whether the data copier is carried (not planted somewhere).</summary>
    public bool HasCopier { get; private set; }

    /// <summary>Bugs, trackers and charges carried.</summary>
    public int Bugs { get; private set; }

    /// <inheritdoc cref="Bugs"/>
    public int Trackers { get; private set; }

    /// <inheritdoc cref="Bugs"/>
    public int Charges { get; private set; }

    /// <summary>The metal keys carried, by id.</summary>
    public IReadOnlyCollection<string> Keys => _keys;

    /// <summary>Quest items held: ids of things a mission is about. Never lost.</summary>
    public IReadOnlyList<string> Quest => _quest;

    /// <summary>Whether each of the level's items has been picked up.</summary>
    public IReadOnlyList<bool> ItemTaken => _itemTaken;

    /// <summary>Keycards dropped by guards who went down, not yet picked up.</summary>
    public IReadOnlyList<(CardLevel Card, Vector3 Position)> LooseCards => _looseCards;

    /// <summary>Gives the player an item directly: for tests, and for bays that start you equipped.</summary>
    /// <param name="kind">What it is.</param>
    /// <param name="card">For a keycard, its level.</param>
    /// <param name="key">For a key, a quest item or a weapon, its id.</param>
    /// <param name="count">For a weapon that is thrown, how many; 0 for the usual.</param>
    public void Give(ItemKind kind, CardLevel card = CardLevel.None, string? key = null, int count = 0)
    {
        switch (kind)
        {
            case ItemKind.Card:
                Card = (CardLevel)Math.Max((int)Card, (int)card);
                break;
            case ItemKind.Key when key is not null:
                _keys.Add(key);
                break;
            case ItemKind.Decoder:
                HasDecoder = true;
                break;
            case ItemKind.Jammer:
                HasJammer = true;
                break;
            case ItemKind.Bug:
                Bugs++;
                break;
            case ItemKind.Tracker:
                Trackers++;
                break;
            case ItemKind.Charge:
                Charges++;
                break;
            case ItemKind.Copier:
                HasCopier = true;
                break;
            case ItemKind.Code when key is not null:
                // A safe's combination on a slip of paper: kept with the keys, by its id.
                _keys.Add(key);
                break;
            case ItemKind.Quest when key is not null && !_quest.Contains(key):
                _quest.Add(key);
                break;
            case ItemKind.Armour:
                // Not carried: the sim puts it on at once.
                ArmourTaken++;
                break;
            case ItemKind.Uniform:
                // Worn at once, and listed by its id so a mission can ask for it.
                HasUniform = true;
                if (key is not null && !_quest.Contains(key))
                {
                    _quest.Add(key);
                }

                break;
            case ItemKind.Kettle:
                HasKettle = KettleFull = true;
                break;
            case ItemKind.Camera:
                HasCamera = true;
                break;
            case ItemKind.Weapon when key is not null:
                // Not carried here: the sim hands it to the player's guns.
                WeaponsFound.Enqueue((key, count));
                break;
        }
    }

    /// <summary>Whether the miniature camera is carried.</summary>
    public bool HasCamera { get; private set; }

    /// <summary>Whether the player has put on a uniform. Whether it still fools anyone is the guards' to say.</summary>
    public bool HasUniform { get; private set; }

    /// <summary>Ids of weapons picked up from the level and not yet handed to the player's guns, and how many of each (0 for the usual): the sim empties it.</summary>
    public Queue<(string Id, int Count)> WeaponsFound { get; } = new();

    /// <summary>How many vests of armour have been picked up. The sim puts each on as it is taken.</summary>
    public int ArmourTaken { get; private set; }

    /// <summary>Takes every item of a kind out of the level before play: armour on the hardest difficulty.</summary>
    public void Withhold(ItemKind kind)
    {
        for (int i = 0; i < _itemTaken.Length; i++)
        {
            _itemTaken[i] |= _level.Def.Items[i].Kind == kind && !_level.Def.Items[i].OnEveryClearance;
        }
    }

    /// <summary>Takes one item out of the level before play, by id: something the player was issued instead.</summary>
    public void WithholdItem(string id)
    {
        for (int i = 0; i < _itemTaken.Length; i++)
        {
            _itemTaken[i] |= _level.Def.Items[i].Id == id;
        }
    }

    /// <summary>Leaves out every gadget's spot that is only there on a harder difficulty (<see cref="DeviceDef.From"/>).</summary>
    public void LeaveOutBelow(int rank)
    {
        for (int i = 0; i < _status.Length; i++)
        {
            _status[i].LeftOut = Missions.Mission.RankOf(_level.Def.Devices[i].From) > rank;
        }
    }

    /// <summary>What an item is called on screen.</summary>
    public static string NameOf(ItemKind kind, CardLevel card) =>
        kind == ItemKind.Card ? CardNames[(int)card] : ItemNames[(int)kind];

    private static string ItemName(ItemKind kind) => kind switch
    {
        ItemKind.Card => "KEYCARD",
        ItemKind.Key => "KEY",
        ItemKind.Decoder => "DECODER",
        ItemKind.Jammer => "JAMMER",
        ItemKind.Bug => "BUG",
        ItemKind.Tracker => "TRACKER",
        ItemKind.Copier => "DATA COPIER",
        ItemKind.Charge => "CHARGE",
        ItemKind.Code => "COMBINATION",
        ItemKind.Armour => "BODY ARMOUR",
        ItemKind.Uniform => "UNIFORM: YOU ARE DISGUISED",
        ItemKind.Weapon => "DEAD DROP",
        ItemKind.Kettle => "TRAVELLING KETTLE",
        ItemKind.Camera => "CAMERA",
        _ => "ITEM",
    };

    /// <summary>
    /// What picking something up says. A combination says its numbers and which safe; a weapon left for
    /// you says which; a uniform says what the mission calls it.
    /// </summary>
    private string TakenMessage(ItemDef item)
    {
        switch (item.Kind)
        {
            // A key says which key it is, as a paper says which paper.
            case ItemKind.Key:
            case ItemKind.Quest:
                return "TAKEN: " + QuestName(item.Id);

            case ItemKind.Code:
                foreach (DeviceDef device in _level.Def.Devices)
                {
                    if (device.Kind == DeviceKind.Safe && device.Key == item.Id && device.Combination.Length > 0)
                    {
                        return $"COMBINATION {string.Join('-', device.Combination)}: THE {device.Id.Replace('.', ' ').Replace('_', ' ').ToUpperInvariant()}";
                    }
                }

                break;

            case ItemKind.Weapon when Weapons.Arsenal.Find(item.Weapon ?? string.Empty) is Weapons.WeaponDefinition weapon:
                return "TAKEN: " + weapon.Name;

            case ItemKind.Uniform when _level.Def.Mission?.UniformTaken is string words:
                return words;
        }

        return NameOf(item.Kind, item.Card);
    }

    /// <summary>A quest item's name for the screen: the last part of its id, in capitals.</summary>
    public static string QuestName(string id) => id[(id.LastIndexOf('.') + 1)..].Replace('_', ' ').ToUpperInvariant();

    // Where each item lies now, and the guard who still has it on him (−1 once it is on the floor, or if nobody ever did).
    private Vector3[] _itemAt = [];
    private int[] _itemCarrier = [];

    // The same for somebody who is no guard (VIENNA's contact), by figure: what they had on them lay at their feet from the start.
    private int[] _itemBearer = [];

    /// <summary>When there is another in place of each item taken; 0 for never.</summary>
    private double[] _itemBackAt = [];

    /// <summary>
    /// Where each guard last stood on ground that can be stood on: what he had on him lies there, wherever he ends up.
    /// A card at the bottom of a chasm is no use to anybody.
    /// </summary>
    private Vector3[] _footing = [];

    /// <summary>True while somebody still has an item on them: it is not in the level to be seen or taken.</summary>
    public bool ItemHeld(int item) => item >= 0 && item < _itemCarrier.Length && (_itemCarrier[item] >= 0 || _itemBearer[item] >= 0);

    /// <summary>Where an item lies: where the level put it, or beside the guard who dropped it.</summary>
    public Vector3 ItemPosition(int item) => item >= 0 && item < _itemAt.Length ? _itemAt[item] : _level.Def.Items[item].Position;

    /// <summary>Finds who carries what, once: the first time anything asks.</summary>
    private void SetUpCarriedItems()
    {
        IReadOnlyList<ItemDef> items = _level.Def.Items;
        _itemAt = new Vector3[items.Count];
        _itemCarrier = new int[items.Count];
        _itemBearer = new int[items.Count];
        _itemBackAt = new double[items.Count];
        _footing = new Vector3[_guards.All.Count];
        for (int g = 0; g < _footing.Length; g++)
        {
            _footing[g] = _guards.BodyOf(g).Position;
        }

        for (int i = 0; i < items.Count; i++)
        {
            _itemAt[i] = items[i].Position;
            _itemCarrier[i] = _itemBearer[i] = -1;
            for (int g = 0; g < _guards.All.Count && items[i].CarriedBy is not null; g++)
            {
                _itemCarrier[i] = _guards.All[g].Id == items[i].CarriedBy ? g : _itemCarrier[i];
            }

            for (int f = 0; f < _level.Figures.Count && _itemCarrier[i] < 0 && items[i].CarriedBy is not null; f++)
            {
                _itemBearer[i] = _level.Figures[f].Def.Id == items[i].CarriedBy ? f : _itemBearer[i];
            }
        }
    }

    private bool Deadly(int room) =>
        room < 0 || (_level.Def.DeadlyFloors is DeadlyFloorDef deadly && Array.IndexOf(deadly.Rooms, _level.Rooms[room].Def.Id) >= 0);

    /// <summary>Notes where everybody stands, but for whoever is over, or down in, a floor that kills.</summary>
    private void NoteFooting()
    {
        for (int g = 0; g < _footing.Length; g++)
        {
            FigureState body = _guards.BodyOf(g);
            _footing[g] = Deadly(body.Room) ? _footing[g] : body.Position;
        }
    }

    /// <summary>How far apart the things one body drops lie, in metres, so that a key does not hide in a paper.</summary>
    private const float DroppedApartMetres = 0.3f;

    /// <summary>Anybody who had something on them and has gone down leaves it lying by them.</summary>
    private void DropItemsOfTheFallen()
    {
        for (int i = 0; i < _itemCarrier.Length; i++)
        {
            if (_itemBearer[i] >= 0 && _guards.FigureAt(_itemBearer[i]) is { IsDown: true } body)
            {
                int before = 0;
                for (int other = 0; other < i; other++)
                {
                    before += _level.Def.Items[other].CarriedBy == _level.Def.Items[i].CarriedBy ? 1 : 0;
                }

                _itemAt[i] = body.Position + (DroppedCardOffset with { Y = 0f }) + Vector3.UnitZ * (before * DroppedApartMetres);
                _itemBearer[i] = -1;
            }

            if (_itemCarrier[i] >= 0 && _guards.All[_itemCarrier[i]].Mind == GuardMind.Down)
            {
                Vector3 fell = _footing[_itemCarrier[i]];
                _itemAt[i] = fell - DroppedCardOffset with { Y = 0f };
                _itemCarrier[i] = -1;
            }
        }
    }

    /// <summary>Another in place of whatever is due back (<see cref="ItemDef.BackAfterSeconds"/>), but never under the player's hand.</summary>
    private void PutBackItems(Vector3 feet, double seconds)
    {
        for (int i = 0; i < _itemBackAt.Length; i++)
        {
            if (_itemBackAt[i] > 0.0 && seconds >= _itemBackAt[i] && !InPickUpReach(_itemAt[i] - feet))
            {
                _itemBackAt[i] = 0.0;
                _itemTaken[i] = false;
            }
        }
    }

    /// <summary>Walking over an item takes it.</summary>
    private void PickUp(Vector3 feet, double seconds, List<SimEvent> events, List<string> messages)
    {
        NoteFooting();
        DropItemsOfTheFallen();
        for (int i = 0; i < _itemTaken.Length; i++)
        {
            ItemDef item = _level.Def.Items[i];
            if (_itemTaken[i] || ItemHeld(i) || !CanTake(_itemAt[i], feet))
            {
                continue;
            }

            _itemTaken[i] = true;
            _itemBackAt[i] = item.BackAfterSeconds > 0f ? seconds + item.BackAfterSeconds : 0.0;
            Give(item.Kind, item.Card, item.Kind == ItemKind.Weapon ? item.Weapon : item.Id, item.Count);
            events.Add(new SimEvent(SimEventKind.ItemPickedUp, i, _itemAt[i], Detail: (int)item.Kind));
            messages.Add(TakenMessage(item));
        }

        for (int i = _looseCards.Count - 1; i >= 0; i--)
        {
            if (CanTake(_looseCards[i].Position, feet))
            {
                Give(ItemKind.Card, _looseCards[i].Card);
                events.Add(new SimEvent(SimEventKind.ItemPickedUp, -1, _looseCards[i].Position, Detail: (int)ItemKind.Card));
                messages.Add(NameOf(ItemKind.Card, _looseCards[i].Card));
                _looseCards.RemoveAt(i);
            }
        }
    }

    /// <summary>The reach there was before R35, in metres: within it nothing is asked but nearness, as it always was.</summary>
    public const float SureReachMetres = 0.8f;

    /// <summary>How high the hand that reaches is, and how far above where it lies a thing is reached for, in metres.</summary>
    private const float ReachFromHeight = 1.2f, ReachToHeight = 0.2f;

    /// <summary>
    /// Whether the player, standing here, takes something lying there: near enough, and, past the old
    /// short reach, with nothing solid between the hand and it. The longer reach must not take a thing
    /// through a wall or a shut door.
    /// </summary>
    private bool CanTake(Vector3 lies, Vector3 feet)
    {
        Vector3 to = lies - feet;
        if (!InPickUpReach(to))
        {
            return false;
        }

        return to.X * to.X + to.Z * to.Z <= SureReachMetres * SureReachMetres
            || _level.HasLineOfSight(_state, feet + Vector3.UnitY * ReachFromHeight, lies + Vector3.UnitY * ReachToHeight, _playerRoom);
    }

    /// <summary>Whether something this far from the player's feet is near enough to take.</summary>
    public static bool InPickUpReach(Vector3 to)
    {
        float reach = to.Y > RaisedAboveMetres ? RaisedPickUpMetres : PickUpMetres;
        return MathF.Abs(to.Y) <= PickUpHeightMetres && to.X * to.X + to.Z * to.Z <= reach * reach;
    }

    /// <summary>A guard who carried a card and has gone down leaves it lying by him.</summary>
    private void DropCardsOfFallenGuards()
    {
        for (int i = 0; i < _cardDropped.Length; i++)
        {
            GuardState guard = _guards.All[i];
            if (!_cardDropped[i] && guard.Def.Carries != CardLevel.None && guard.Mind == GuardMind.Down)
            {
                _cardDropped[i] = true;
                _looseCards.Add((guard.Def.Carries, _footing[i] + DroppedCardOffset));
            }
        }
    }

    /// <summary>
    /// Something is handed to the player that was never lying in the level: a word given by someone
    /// sat beside them, an answer given back. Carried as a quest item. Does nothing if already carried.
    /// </summary>
    /// <param name="id">Its name, as an objective knows it.</param>
    /// <param name="at">Where it happened, for the sound.</param>
    /// <param name="words">What the screen says; empty for the plain "TAKEN" line.</param>
    public void HandOver(string id, Vector3 at, List<SimEvent> events, List<string> messages, string words = "")
    {
        if (_quest.Contains(id))
        {
            return;
        }

        _quest.Add(id);
        events.Add(new SimEvent(SimEventKind.ItemPickedUp, -1, at, Detail: (int)ItemKind.Quest));
        messages.Add(words.Length > 0 ? words : "TAKEN: " + QuestName(id));
    }

    /// <summary>A quest item comes into the player's hands: listed, and never lost.</summary>
    private void TakeQuest(string id, Vector3 at, List<SimEvent> events, List<string> messages)
    {
        if (_quest.Contains(id))
        {
            return;
        }

        _quest.Add(id);
        events.Add(new SimEvent(SimEventKind.ItemPickedUp, -1, at, Detail: (int)ItemKind.Quest));
        messages.Add("TAKEN: " + QuestName(id));
    }

    /// <summary>
    /// A number that changes whenever what is carried changes, so a list of it need only be rebuilt then.
    /// </summary>
    public int InventoryStamp =>
        (int)Card + (HasDecoder ? 8 : 0) + (HasJammer ? 16 : 0) + (HasCopier ? 32 : 0) + (KettleFull ? 2 : 0) + (HasKettle ? 4 : 0) + (HasCamera ? 1 << 24 : 0)
        + Bugs * 64 + Trackers * 512 + Charges * 4096 + _keys.Count * 32768 + _quest.Count * 1048576;

    /// <summary>What the player carries, one line each, in the order it is shown: gadgets, card, keys, quest items.</summary>
    /// <param name="into">The list to fill; emptied first.</param>
    public void ListInventory(List<string> into)
    {
        into.Clear();
        if (HasDecoder)
        {
            into.Add("DECODER");
        }

        if (HasJammer)
        {
            into.Add("JAMMER");
        }

        if (HasCopier)
        {
            into.Add("DATA COPIER");
        }

        if (HasKettle)
        {
            into.Add(KettleFull ? "KETTLE: FULL" : "KETTLE: EMPTY");
        }

        if (HasCamera)
        {
            into.Add("CAMERA");
        }

        AddCounted(into, "BUG", Bugs);
        AddCounted(into, "TRACKER", Trackers);
        AddCounted(into, "CHARGE", Charges);
        if (Card != CardLevel.None)
        {
            into.Add(CardShortNames[(int)Card]);
        }

        foreach (string key in _keys)
        {
            into.Add("KEY: " + QuestName(key));
        }

        foreach (string quest in _quest)
        {
            into.Add(QuestName(quest));
        }
    }

    private static void AddCounted(List<string> into, string name, int count)
    {
        if (count > 0)
        {
            into.Add(count == 1 ? name : $"{name} X{count}");
        }
    }
}
