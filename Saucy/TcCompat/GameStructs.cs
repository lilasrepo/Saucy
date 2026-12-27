using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using FFXIVClientStructs.FFXIV.Client.Game.Event;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Component.GUI;
using System;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

// porting-note(api13): structs upstream takes from the international ClientStructs and CS 6966 does not have (or has with
// an old layout). Offsets were checked on 2026-12-27 by finding the same instructions in the international and the TC exe:
// the directors start 0x60 later on TC, everything else is at the international offset.
namespace Saucy;

[StructLayout(LayoutKind.Explicit, Size = 0x2120)]
internal unsafe struct RaceChocoboDirector
{
    [FieldOffset(0)] public GoldSaucerDirector GoldSaucerDirector;
    [FieldOffset(0x682)] public bool RacersLoaded;
    [FieldOffset(0x684)] public RaceState State;
    [FieldOffset(0x688)] public float StateTimer;
    [FieldOffset(0x68C)] public uint ChocoboRaceId;
    [FieldOffset(0x694)] public float Progress;
    [FieldOffset(0x134A)] public sbyte RacerCount;
    [FieldOffset(0x134B)] public sbyte LocalRacerIndex;
    [FieldOffset(0x1350)] private RacerArray racers;
    [FieldOffset(0x20D0)] public byte HeldItem;
    [FieldOffset(0x20DB)] private ByteArray3 abilities;
    [FieldOffset(0x20DE)] private BoolArray3 abilityUsed;
    [FieldOffset(0x20E1)] public bool IsAccelerating;
    [FieldOffset(0x20E2)] public bool IsTurningLeft;
    [FieldOffset(0x20E3)] public bool IsTurningRight;
    [FieldOffset(0x20E4)] public bool IsDecelerating;

    [UnscopedRef] public Span<Racer> Racers => racers;
    [UnscopedRef] public Span<byte> Abilities => abilities;
    [UnscopedRef] public Span<bool> AbilityUsed => abilityUsed;

    public enum RaceState
    {
        None,
        Lobby,
        Countdown,
        Racing,
        Results
    }

    public enum RacerTurn
    {
        None,
        Left,
        Right
    }

    [StructLayout(LayoutKind.Explicit, Size = 0x1B0)]
    public struct Racer
    {
        [FieldOffset(0x10)] public int Index;
        [FieldOffset(0x14)] public uint EntityId;
        [FieldOffset(0xD4)] public float Stamina;
        [FieldOffset(0xD8)] public uint StatusFlags;
        [FieldOffset(0x111)] public sbyte CurrentPlace;
        [FieldOffset(0x112)] public bool HasFinished;
        [FieldOffset(0x114)] public int FinishTime;
        [FieldOffset(0x120)] public Vector3 Position;
        [FieldOffset(0x144)] public RacerTurn Turn;

        public readonly bool HasStatus(int row) => (StatusFlags & (1u << row)) != 0;
    }

    [InlineArray(8)] private struct RacerArray { private Racer first; }
    [InlineArray(3)] private struct ByteArray3 { private byte first; }
    [InlineArray(3)] private struct BoolArray3 { private bool first; }

    public void SendEventCommand(int command, int param1 = 0, int param2 = 0) =>
        ((delegate* unmanaged<RaceChocoboDirector*, int, int, int, void>)GameFunctions.SendEventCommand)((RaceChocoboDirector*)Unsafe.AsPointer(ref this), command, param1, param2);

    public void UseItem(uint itemId) =>
        ((delegate* unmanaged<RaceChocoboDirector*, uint, void>)GameFunctions.RaceUseItem)((RaceChocoboDirector*)Unsafe.AsPointer(ref this), itemId);

    public void UseAbility(uint abilityId) =>
        ((delegate* unmanaged<RaceChocoboDirector*, uint, void>)GameFunctions.RaceUseAbility)((RaceChocoboDirector*)Unsafe.AsPointer(ref this), abilityId);

    public bool CanUseItem() =>
        ((delegate* unmanaged<RaceChocoboDirector*, byte>)GameFunctions.RaceCanUseItem)((RaceChocoboDirector*)Unsafe.AsPointer(ref this)) != 0;

    public bool CanUseAbility(uint abilityId) =>
        ((delegate* unmanaged<RaceChocoboDirector*, uint, byte>)GameFunctions.RaceCanUseAbility)((RaceChocoboDirector*)Unsafe.AsPointer(ref this), abilityId) != 0;
}

// Every signature has exactly one hit in the TC exe.
internal static unsafe class GameFunctions
{
    // Upstream's signature contains a race director offset, 0x60 higher on TC (83 20 -> E3 20).
    public static readonly nint SendEventCommand = Scan("E8 ?? ?? ?? ?? 40 88 AB E3 20 00 00 EB");
    public static readonly nint RaceHandleInput = Scan("E8 ?? ?? ?? ?? 48 8B CF E8 ?? ?? ?? ?? 48 8B CF E8 ?? ?? ?? ?? 48 8D 9F ?? ?? ?? ??");
    public static readonly nint RaceUseItem = Scan("45 33 C9 44 8B C2 41 8D 51 11");
    public static readonly nint RaceUseAbility = Scan("E8 ?? ?? ?? ?? E9 ?? ?? ?? ?? 4C 39 35");
    public static readonly nint RaceCanUseItem = Scan("E8 ?? ?? ?? ?? 84 C0 74 ?? 33 C0 E9 ?? ?? ?? ?? B8 A5 12 00 00");
    public static readonly nint RaceCanUseAbility = Scan("E8 ?? ?? ?? ?? 84 C0 75 ?? B8 A6 12 00 00");
    private static readonly nint RaceGetDirector = Scan("E8 ?? ?? ?? ?? 48 8B E8 48 85 C0 0F 84 ?? ?? ?? ?? 8B 57 78");

    private static readonly bool HasRaceFunctions = SendEventCommand != 0 && RaceHandleInput != 0 && RaceUseItem != 0 &&
                                                    RaceUseAbility != 0 && RaceCanUseItem != 0 && RaceCanUseAbility != 0 && RaceGetDirector != 0;

    public static RaceChocoboDirector* GetDirector(this ref RaceChocoboManager manager) => HasRaceFunctions
        ? ((delegate* unmanaged<RaceChocoboManager*, RaceChocoboDirector*>)RaceGetDirector)((RaceChocoboManager*)Unsafe.AsPointer(ref manager))
        : null;

    internal static nint Scan(string signature)
    {
        if (Svc.SigScanner.TryScanText(signature, out var address))
        {
            return address;
        }

        Svc.Log.Warning($"Signature not found: {signature}");
        return 0;
    }
}

[StructLayout(LayoutKind.Explicit, Size = 0x40)]
internal unsafe struct AgentEmj
{
    [FieldOffset(0)] public AgentInterface AgentInterface;
    [FieldOffset(0x28)] public EmjGame* Game;

    [StructLayout(LayoutKind.Explicit, Size = 0xFB8)]
    public struct EmjGame
    {
        [FieldOffset(0xF80)] public EmjEngine* Engine;
    }
}

[StructLayout(LayoutKind.Explicit, Size = 0x10)]
internal unsafe struct EmjEngine
{
    [FieldOffset(0x8)] public EmjEngineCore* Core;
}

[StructLayout(LayoutKind.Explicit, Size = 0x4E0)]
internal unsafe struct EmjEngineCore
{
    [FieldOffset(0x468)] public ClientTable* Table;
}

[StructLayout(LayoutKind.Explicit, Size = 0x1420)]
internal struct ClientTable
{
    [FieldOffset(0)] public Table Table;
    [FieldOffset(0x8)] private PlayerArray players;
    [FieldOffset(0x1350)] public TileInfo DrawnTile;
    [FieldOffset(0x136C)] public TileInfo LastDiscard;
    [FieldOffset(0x1418)] public uint LocalSeat;

    [UnscopedRef] public Span<Player> Players => players;

    [InlineArray(4)] private struct PlayerArray { private Player first; }

    [StructLayout(LayoutKind.Explicit, Size = 0x388)]
    public struct Player
    {
        [FieldOffset(0x4)] public uint Seat;
        [FieldOffset(0x8)] public int HandTileCount;
        [FieldOffset(0x11C)] private UintArray14 handTiles;
        [FieldOffset(0x190)] public bool CanRiichi;

        [UnscopedRef] public Span<uint> HandTiles => handTiles;

        [InlineArray(14)] private struct UintArray14 { private uint first; }
    }
}

[StructLayout(LayoutKind.Explicit, Size = 0x1418)]
internal unsafe struct Table
{
    [FieldOffset(0x12C0)] public Board* Board;
}

[StructLayout(LayoutKind.Explicit, Size = 0x1C)]
internal struct TileInfo
{
    [FieldOffset(0)] public uint Seat;
    [FieldOffset(0x8)] public uint Tile;
    [FieldOffset(0xC)] public uint Flags;
}

[StructLayout(LayoutKind.Explicit, Size = 0xCF8)]
internal struct Board
{
    [FieldOffset(0)] private MeldListArray meldLists;
    [FieldOffset(0x560)] private DiscardPileArray discardPiles;
    [FieldOffset(0x990)] public RoundState RoundState;

    [UnscopedRef] public Span<MeldList> MeldLists => meldLists;
    [UnscopedRef] public Span<DiscardPile> DiscardPiles => discardPiles;

    [InlineArray(4)] private struct MeldListArray { private MeldList first; }
    [InlineArray(4)] private struct DiscardPileArray { private DiscardPile first; }

    [StructLayout(LayoutKind.Explicit, Size = 0xFC)]
    public struct DiscardPile
    {
        [FieldOffset(0)] public int Count;
        [FieldOffset(0x4)] private UintArray31 tiles;
        [FieldOffset(0x80)] private UintArray31 flags;

        [UnscopedRef] public Span<uint> Tiles => tiles;
        [UnscopedRef] public Span<uint> Flags => flags;

        [InlineArray(31)] private struct UintArray31 { private uint first; }
    }
}

[StructLayout(LayoutKind.Explicit, Size = 0x158)]
internal struct MeldList
{
    [FieldOffset(0x4)] public int Count;
    [FieldOffset(0x8)] private MeldArray melds;

    [UnscopedRef] public Span<Meld> Melds => melds;

    [InlineArray(4)] private struct MeldArray { private Meld first; }
}

[StructLayout(LayoutKind.Explicit, Size = 0x54)]
internal struct Meld
{
    [FieldOffset(0x4)] public MeldType Type;
    [FieldOffset(0x14)] private UintArray4 tiles;

    [UnscopedRef] public Span<uint> Tiles => tiles;

    [InlineArray(4)] private struct UintArray4 { private uint first; }
}

[Flags]
internal enum MeldType : uint
{
    None = 0,
    Claimed = 0x100,
    WaitKanchan = 0x10000,
    WaitPenchan = 0x20000,
    WaitRyanmen = 0x40000,
    Open = 0x400000,
    Unknown = 0x1000000,
    Sequence = 0x2000000,
    Pair = 0x4000000,
    Triplet = 0x8000000,
    Quad = 0x10000000,
    AddedQuad = 0x20000000,
    ConcealedQuad = 0x40000000
}

[StructLayout(LayoutKind.Explicit, Size = 0x368)]
internal struct RoundState
{
    [FieldOffset(0x28)] private IntArray4 points;
    [FieldOffset(0x3C)] public int RoundWind;
    [FieldOffset(0x40)] public int Dealer;
    [FieldOffset(0x44)] public int Honba;
    [FieldOffset(0x4C)] public int RiichiSticks;
    [FieldOffset(0xB4)] private IntArray4 isRiichi;
    [FieldOffset(0xE8)] public int WallTilesRemaining;
    [FieldOffset(0xF0)] public int DoraIndicatorCount;
    [FieldOffset(0xF4)] private UintArray5 doraIndicators;
    [FieldOffset(0x314)] public int StartSeatOffset;

    [UnscopedRef] public Span<int> Points => points;
    [UnscopedRef] public Span<int> IsRiichi => isRiichi;
    [UnscopedRef] public Span<uint> DoraIndicators => doraIndicators;

    [InlineArray(4)] private struct IntArray4 { private int first; }
    [InlineArray(5)] private struct UintArray5 { private uint first; }
}

internal enum TurnState : byte
{
    Waiting = 0,
    NormalMove = 1,
    MaskedMove = 2
}

[StructLayout(LayoutKind.Explicit, Size = 0xFD8)]
internal unsafe struct AddonTripleTriad
{
    [FieldOffset(0)] public AtkUnitBase AtkUnitBase;
    [FieldOffset(0x238)] public TurnState TurnState;
    [FieldOffset(0x240)] private CardArray5 blueDeck;
    [FieldOffset(0x588)] private CardArray5 redDeck;
    [FieldOffset(0x8D0)] private CardArray9 board;

    [UnscopedRef] public Span<TripleTriadCard> BlueDeck => blueDeck;
    [UnscopedRef] public Span<TripleTriadCard> RedDeck => redDeck;
    [UnscopedRef] public Span<TripleTriadCard> Board => board;

    [InlineArray(5)] private struct CardArray5 { private TripleTriadCard first; }
    [InlineArray(9)] private struct CardArray9 { private TripleTriadCard first; }

    [StructLayout(LayoutKind.Explicit, Size = 0xA8)]
    public struct TripleTriadCard
    {
        [FieldOffset(0x8)] public AtkComponentBase* CardDropControl;
        [FieldOffset(0x80)] public byte CardRarity;
        [FieldOffset(0x81)] public byte CardType;
        [FieldOffset(0x82)] public byte CardOwner;
        [FieldOffset(0x83)] public byte NumSideU;
        [FieldOffset(0x84)] public byte NumSideD;
        [FieldOffset(0x85)] public byte NumSideR;
        [FieldOffset(0x86)] public byte NumSideL;
        [FieldOffset(0xA4)] public bool HasCard;
    }
}

// CS 6966 has this one, but 0x528 is TotalPages, not SelectedPage.
[StructLayout(LayoutKind.Explicit, Size = 0x560)]
internal unsafe struct AddonGSInfoCardList
{
    [FieldOffset(0)] public AtkUnitBase AtkUnitBase;
    [FieldOffset(0x3D0)] private ButtonArray cardButtons;
    [FieldOffset(0x500)] public AtkTextNode* SelectedCardDescription;
    [FieldOffset(0x52C)] public int RequestedPage;
    [FieldOffset(0x530)] public int SelectedPage;

    public AtkComponentButton* CardButton(int index) => (AtkComponentButton*)cardButtons[index];

    [InlineArray(30)] private struct ButtonArray { private nint first; }
}

[StructLayout(LayoutKind.Explicit, Size = 0x210)]
internal struct AgentGoldSaucer
{
    [FieldOffset(0)] public AgentInterface AgentInterface;
    [FieldOffset(0x100)] public int EditDeckSelectedPage;
    [FieldOffset(0x108)] public int EditDeckSelectedCardIndex;
    [FieldOffset(0x10C)] public CardListFilterMode CardListFilterMode;
}

internal enum CardListFilterMode : byte
{
    All = 0,
    OwnedOnly = 1,
    MissingOnly = 2
}

internal static unsafe class GameExtensions
{
    // The function is not in CS 6966; upstream's signature has exactly one hit in the TC exe.
    private static readonly nint NpcBeaten = GameFunctions.Scan("40 53 48 83 EC 20 8D 82 FE FF DC FF");
    private static readonly nint RequestParametersPtr = GameFunctions.Scan("48 83 EC 38 C7 41 04 01 00 00 00 45 33 C9 B9 6C 07 00 00");
    private static readonly nint AttributesCurrent = GameFunctions.Scan("E8 ?? ?? ?? ?? 48 8D 55 ?? 48 8B CF E8 ?? ?? ?? ?? 48 8D 77");
    private static readonly nint AttributesMaximum = GameFunctions.Scan("E8 ?? ?? ?? ?? 48 8D 77 ?? 41 BF");
    private static readonly nint AttributesStars = GameFunctions.Scan("48 83 EC ?? 48 8B 05 ?? ?? ?? ?? 48 33 C4 48 89 44 24 ?? 4C 8B D2 4C 8B C9");
    private static readonly nint Rating = GameFunctions.Scan("E8 ?? ?? ?? ?? 8B CE 48 6B D1");
    private static readonly nint PedigreeLevel = GameFunctions.Scan("80 79 ?? 00 77 ?? 33 C0");

    public static bool IsTripleTriadNpcBeaten(this ref UIState state, uint row) =>
        NpcBeaten != 0 && ((delegate* unmanaged<UIState*, uint, byte>)NpcBeaten)((UIState*)Unsafe.AsPointer(ref state), row) != 0;

    public static RaceChocoboState GetState(this ref RaceChocoboManager manager) =>
        *(RaceChocoboState*)((byte*)Unsafe.AsPointer(ref manager) + 0x4);

    public static void RequestParameters(this ref RaceChocoboManager manager)
    {
        if (RequestParametersPtr != 0)
        {
            ((delegate* unmanaged<RaceChocoboManager*, byte>)RequestParametersPtr)((RaceChocoboManager*)Unsafe.AsPointer(ref manager));
        }
    }

    public static void GetAttributesCurrent(this ref RaceChocoboManager manager, RaceChocoboAttributeValues* values) => Fill(AttributesCurrent, ref manager, values);
    public static void GetAttributesMaximum(this ref RaceChocoboManager manager, RaceChocoboAttributeValues* values) => Fill(AttributesMaximum, ref manager, values);
    public static void GetAttributesStars(this ref RaceChocoboManager manager, RaceChocoboAttributeValues* values) => Fill(AttributesStars, ref manager, values);
    public static int GetRating(this ref RaceChocoboManager manager) => Read(Rating, ref manager);
    public static int GetPedigreeLevel(this ref RaceChocoboManager manager) => Read(PedigreeLevel, ref manager);

    // PlayerState is 0x3A smaller here than upstream's (0x739); same code, 0x6FF on TC.
    public static byte GetCompletedLoVMStages(this ref PlayerState state) => *((byte*)Unsafe.AsPointer(ref state) + 0x6FF);

    public static uint GetGimmickId(this ref GameObject obj) => *(uint*)((byte*)Unsafe.AsPointer(ref obj) + 0x80);

    public static GameObject* GetEventGameObject(this ref FFXIVClientStructs.FFXIV.Client.Game.Event.EventHandler handler) => *(GameObject**)((byte*)Unsafe.AsPointer(ref handler) + 0x70);

    public static Character* GetAsCharacter(this ref GameObject obj) => obj.IsCharacter() ? (Character*)Unsafe.AsPointer(ref obj) : null;

    public static ContentsId ToContentsId(this ContentsFinderQueueInfo.QueueEntry entry) => new() { ContentType = entry.ContentType, Id = entry.ConditionId };

    private static void Fill(nint function, ref RaceChocoboManager manager, RaceChocoboAttributeValues* values)
    {
        *values = default;
        if (function != 0)
        {
            ((delegate* unmanaged<RaceChocoboManager*, RaceChocoboAttributeValues*, void>)function)((RaceChocoboManager*)Unsafe.AsPointer(ref manager), values);
        }
    }

    private static int Read(nint function, ref RaceChocoboManager manager) =>
        function == 0 ? 0 : ((delegate* unmanaged<RaceChocoboManager*, int>)function)((RaceChocoboManager*)Unsafe.AsPointer(ref manager));
}

internal enum RaceChocoboState
{
    Invalid,
    Requested,
    Loaded
}

[StructLayout(LayoutKind.Explicit, Size = 0x14)]
internal struct RaceChocoboAttributeValues
{
    [FieldOffset(0)] private UintArray5 values;

    [UnscopedRef] public Span<uint> Values => values;

    [InlineArray(5)] private struct UintArray5 { private uint first; }
}

// Only so that the Keybound Brawler code compiles; the module is not created on TC.
internal static class TcMissing
{
    public const AgentId Agent = 0;
    public const FFXIVClientStructs.FFXIV.Client.Game.InstanceContent.InstanceContentType ContentType = (FFXIVClientStructs.FFXIV.Client.Game.InstanceContent.InstanceContentType)255;
}
