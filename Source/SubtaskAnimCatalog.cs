namespace ChooseBestPriority;

// Pure data + classification (no Unity / RimWorld references) so it can be unit-tested directly.

public enum MiniAnimArchetype
{
    Firefight,
    SelfGoToBed,
    RescueOrCarryPawnToTarget,
    InteractWithBedOrPatient,
    TendSelf,
    SocialOrWardenStanding,
    ReleaseActor,
    DeliverItemToTarget,
    TakeItemFromTarget,
    HaulMerge,
    FlickOrToggle,
    StripPawn,
    RopeAnimalToPen,
    HuntRanged,
    Fishing,
    WorkAtBench,
    ConstructOrModifyStructure,
    WalkAcrossTiles,
    TreeWork,
    MineOrDrill
}

public enum AnimAccent
{
    Green,
    Blue,
    Amber,
    Red,
    Neutral
}

public enum SecondaryActorKind
{
    None,
    ColonistAlly,
    Prisoner,
    Slave,
    Baby,
    Child,
    Corpse,
    AnimalCow,
    AnimalMuffalo,
    AnimalDeer,
    AnimalHusky,
    Mech,
    Entity
}

[Flags]
public enum AnimFlags
{
    None = 0,
    ShowFireOnTarget = 1 << 0,
    TargetShakes = 1 << 1,
    ShowProgressBar = 1 << 2,
    TargetFadesOut = 1 << 3,
    TargetBecomesSolid = 1 << 4,
    SecondaryStartsDowned = 1 << 5,
    UrgentSpeed = 1 << 6,
    RemoveOverlay = 1 << 7,
    PaintEffect = 1 << 8,
    SwapToSecondaryTarget = 1 << 9,
    SecondaryStartsOnLeft = 1 << 10,
    TwoPens = 1 << 11,
    DropItemOnGround = 1 << 12,
    RadarPulse = 1 << 13,
    CarryTargetAway = 1 << 14,
    CremateCorpse = 1 << 15,
    ShowPackOnAnimal = 1 << 16,
    ShowWaterBackground = 1 << 17,
    GroundStrip = 1 << 18,
    CarryInRotated = 1 << 19
}

/// <summary>Reference to a real game sprite: ThingDef icon (with optional stuff), terrain def, or texture path.</summary>
public readonly record struct SpriteSpec(
    string? Thing,
    string? Stuff,
    string? Tex,
    string? Terrain,
    string? FallbackThing,
    string? FallbackTex,
    uint TintArgb);

public sealed class SubtaskAnimSpec
{
    public MiniAnimArchetype Archetype;
    public string Badge = string.Empty;
    public AnimAccent Accent;
    public AnimFlags Flags;
    public SpriteSpec? Target;
    public SpriteSpec? Target2;
    public SpriteSpec? CarryIn;
    public SpriteSpec? CarryOut;
    public SpriteSpec? Effect;
    public SpriteSpec? Effect2;
    public SpriteSpec? StatusBefore;
    public SpriteSpec? StatusAfter;
    public SecondaryActorKind Actor;

    public bool Has(AnimFlags f) => (Flags & f) != 0;
}

public static class SubtaskAnimCatalog
{
    // ---- sprite shorthands -------------------------------------------------
    private static SpriteSpec Th(string def, string? stuff = null, string? fbThing = null, string? fbTex = null, uint tint = 0) =>
        new(def, stuff, null, null, fbThing, fbTex, tint);

    private static SpriteSpec Tx(string path, string? fbTex = null, uint tint = 0) =>
        new(null, null, path, null, null, fbTex, tint);

    private static SpriteSpec Tr(string terrainDef, string? fbTex = null) =>
        new(null, null, null, terrainDef, null, fbTex, 0);

    private static SpriteSpec M(string name, uint tint = 0) => Tx("Things/Mote/" + name, null, tint);
    private static SpriteSpec Ui(string name) => Tx("UI/Icons/" + name);
    private static SpriteSpec Des(string name) => Tx("UI/Designators/" + name);
    private static SpriteSpec Cmd(string name) => Tx("UI/Commands/" + name);
    private static SpriteSpec Ovl(string name) => Tx("UI/Overlays/" + name);

    private static readonly SpriteSpec Wall = Tx("Things/Building/Linked/WallBricks_MenuIcon");
    private static readonly SpriteSpec Blueprint = Tx("Things/Special/TerrainBlueprint");
    private static readonly SpriteSpec Stockpile = Des("ZoneCreate_Stockpile");
    private static readonly SpriteSpec Steel = Th("Steel");
    private static readonly SpriteSpec Rice = Th("RawRice", null, "RawPotatoes");
    private static readonly SpriteSpec Meal = Th("MealSimple", null, "MealFine");
    private static readonly SpriteSpec Med = Th("MedicineIndustrial", null, "MedicineHerbal");
    private static readonly SpriteSpec Herbal = Th("MedicineHerbal", null, "MedicineIndustrial");
    private static readonly SpriteSpec Wood = Th("WoodLog");
    private static readonly SpriteSpec Component = Th("ComponentIndustrial", null, "Steel");
    private static readonly SpriteSpec Heart = M("Heart");
    private static readonly SpriteSpec Cross = M("HealingCross");
    private static readonly SpriteSpec Smoke = M("Smoke");
    private static readonly SpriteSpec Dust = M("DustPuff");
    private static readonly SpriteSpec Spark = M("SparkThrown");
    private static readonly SpriteSpec Electric = M("ElectricalSpark");
    private static readonly SpriteSpec Blood = M("BloodSplash");
    private static readonly SpriteSpec Bleeding = Ui("Medical/Bleeding");
    private static readonly SpriteSpec TendedNeed = Ui("Medical/TendedNeed");
    private static readonly SpriteSpec TendedWell = Ui("Medical/TendedWell");
    private static readonly SpriteSpec BandageWell = Ui("Medical/BandageWell");
    private static readonly SpriteSpec MedicalRest = Ui("ColonistBar/MedicalRest");
    private static readonly SpriteSpec HospitalBed = Th("HospitalBed", null, "Bed");
    private static readonly SpriteSpec WoodBed = Th("Bed", "WoodLog");
    private static readonly SpriteSpec Crib = Th("Crib", "WoodLog", "Bed");
    private static readonly SpriteSpec SleepSpot = Th("SleepingSpot");
    private static readonly SpriteSpec HoldingPlatform = Th("HoldingPlatform", null, "Grave");
    private static readonly SpriteSpec Pen = Th("PenMarker", null, null, "Things/Building/Furniture/PenMarker");
    private static readonly SpriteSpec Sword = Th("MeleeWeapon_LongSword", "Steel");
    private static readonly SpriteSpec Rifle = Th("Gun_BoltActionRifle");
    private static readonly SpriteSpec Parka = Th("Apparel_Parka", "Cloth");
    private static readonly SpriteSpec Fuel = Th("Chemfuel", null, "WoodLog");
    private static readonly SpriteSpec Skull = Th("Skull", null, "Steel");
    private static readonly SpriteSpec Pack = Tx("Things/Pawn/Animal/Muffalo/MuffaloPack_east");
    private static readonly SpriteSpec TreeOak = Th("Plant_TreeOak", null, "WoodLog");
    private static readonly SpriteSpec TreeGauranlen = Th("Plant_TreeGauranlen", null, "Plant_TreeOak");
    private static readonly SpriteSpec RicePlant = Th("Plant_Rice", null, "RawRice");
    private static readonly SpriteSpec Rock = Th("MineableSteel", null, "ChunkGranite");
    private static readonly SpriteSpec Meat = Th("Meat_Cow", null, "RawRice");

    private static SubtaskAnimSpec Mk(
        MiniAnimArchetype a,
        string badge,
        AnimAccent accent,
        AnimFlags flags = AnimFlags.None,
        SpriteSpec? target = null,
        SpriteSpec? target2 = null,
        SpriteSpec? carryIn = null,
        SpriteSpec? carryOut = null,
        SpriteSpec? effect = null,
        SpriteSpec? effect2 = null,
        SpriteSpec? before = null,
        SpriteSpec? after = null,
        SecondaryActorKind actor = SecondaryActorKind.None) =>
        new()
        {
            Archetype = a,
            Badge = badge,
            Accent = accent,
            Flags = flags,
            Target = target,
            Target2 = target2,
            CarryIn = carryIn,
            CarryOut = carryOut,
            Effect = effect,
            Effect2 = effect2,
            StatusBefore = before,
            StatusAfter = after,
            Actor = actor
        };

    private const AnimFlags Bar = AnimFlags.ShowProgressBar;
    private const MiniAnimArchetype Bench = MiniAnimArchetype.WorkAtBench;
    private const MiniAnimArchetype Build = MiniAnimArchetype.ConstructOrModifyStructure;
    private const MiniAnimArchetype Deliver = MiniAnimArchetype.DeliverItemToTarget;
    private const MiniAnimArchetype Take = MiniAnimArchetype.TakeItemFromTarget;
    private const MiniAnimArchetype Carry = MiniAnimArchetype.RescueOrCarryPawnToTarget;
    private const MiniAnimArchetype Visit = MiniAnimArchetype.InteractWithBedOrPatient;
    private const MiniAnimArchetype Stand = MiniAnimArchetype.SocialOrWardenStanding;
    private const MiniAnimArchetype Rope = MiniAnimArchetype.RopeAnimalToPen;
    private const MiniAnimArchetype Tree = MiniAnimArchetype.TreeWork;
    private const AnimAccent Gr = AnimAccent.Green;
    private const AnimAccent Bl = AnimAccent.Blue;
    private const AnimAccent Am = AnimAccent.Amber;
    private const AnimAccent Rd = AnimAccent.Red;
    private const AnimAccent Ne = AnimAccent.Neutral;
    private const SecondaryActorKind Ally = SecondaryActorKind.ColonistAlly;

    private static readonly Dictionary<string, SubtaskAnimSpec> Explicit = BuildExplicit();

    public static IReadOnlyCollection<string> ExplicitDefNames => Explicit.Keys;

    private static Dictionary<string, SubtaskAnimSpec> BuildExplicit()
    {
        var d = new Dictionary<string, SubtaskAnimSpec>(StringComparer.Ordinal);

        // 1. Firefighter
        d["FightFires"] = Mk(MiniAnimArchetype.Firefight, "Extinguish", Rd, AnimFlags.UrgentSpeed,
            effect: Tx("Things/Mote/FoamSpray/Foam_A"), effect2: M("FeedbackExtinguish"));

        // 2. Rest
        d["PatientGoToBedEmergencyTreatment"] = Mk(MiniAnimArchetype.SelfGoToBed, "Urgent bed", Rd, AnimFlags.UrgentSpeed,
            target: HospitalBed, before: Bleeding, after: MedicalRest);
        d["PatientGoToBedTreatment"] = Mk(MiniAnimArchetype.SelfGoToBed, "To tending", Am,
            target: HospitalBed, before: TendedNeed, after: TendedNeed);
        d["PatientGoToBedRecuperate"] = Mk(MiniAnimArchetype.SelfGoToBed, "Recuperate", Gr,
            target: WoodBed, effect: M("SleepZ"), after: TendedWell);

        // 3. Doctor
        d["DoctorTendEmergency"] = Mk(Visit, "Urgent tend", Rd, AnimFlags.UrgentSpeed | Bar,
            target: HospitalBed, carryIn: Med, effect: Cross, before: Bleeding, after: BandageWell, actor: Ally);
        d["DoctorTendToSelfEmergency"] = Mk(MiniAnimArchetype.TendSelf, "Self-aid!", Rd, AnimFlags.UrgentSpeed | Bar,
            carryIn: Med, effect: Cross, before: Bleeding, after: BandageWell);
        d["DoctorTendToSelf"] = Mk(MiniAnimArchetype.TendSelf, "Self-tend", Gr, Bar,
            carryIn: Herbal, effect: Cross, before: TendedNeed, after: TendedWell);
        d["DoctorRescue"] = Mk(Carry, "Rescue", Rd,
            AnimFlags.SecondaryStartsDowned | AnimFlags.SecondaryStartsOnLeft | AnimFlags.UrgentSpeed,
            target: HospitalBed, before: M("IncapIcon"), after: MedicalRest, actor: Ally);
        d["DoctorTendToHumanlikes"] = Mk(Visit, "Tending", Gr, Bar,
            target: HospitalBed, carryIn: Med, effect: Cross, before: TendedNeed, after: TendedWell, actor: Ally);
        d["DoctorFeedHumanlikes"] = Mk(Visit, "Feeding", Gr,
            target: HospitalBed, carryIn: Meal, effect: Heart, actor: Ally);
        d["FeedHemogen"] = Mk(Visit, "Hemogen", Rd,
            target: HospitalBed, carryIn: Th("HemogenPack", null, "MedicineIndustrial"), effect: Cross, actor: Ally);
        d["DoctorTendToAnimals"] = Mk(Stand, "Tend animal", Gr, Bar,
            target: SleepSpot, carryIn: Herbal, effect: Cross, before: Bleeding, after: TendedWell, actor: SecondaryActorKind.AnimalMuffalo);
        d["DoctorFeedAnimals"] = Mk(Stand, "Feed animal", Gr,
            target: SleepSpot, carryIn: Rice, effect: Heart, actor: SecondaryActorKind.AnimalMuffalo);
        d["DoBillsMedicalHumanOperation"] = Mk(Visit, "Surgery", Bl, Bar,
            target: HospitalBed, carryIn: Med, effect: Cross, before: Ui("SurgicalInspection") with { FallbackTex = "UI/Commands/AsMedical" },
            after: TendedWell, actor: Ally);
        d["DoBillsMedicalAnimalOperation"] = Mk(Stand, "Animal surg.", Bl, Bar,
            target: SleepSpot, carryIn: Med, effect: Cross, before: Cmd("AsMedical"), after: TendedWell, actor: SecondaryActorKind.AnimalCow);
        d["TakeToBedToOperate"] = Mk(Carry, "To surgery", Bl, AnimFlags.SecondaryStartsOnLeft,
            target: HospitalBed, after: Cmd("AsMedical"), actor: Ally);
        d["VisitSickPawn"] = Mk(Visit, "Visit", Bl,
            target: HospitalBed, effect: Tx("Things/Mote/SpeechSymbols/KindWords"), after: Heart, actor: Ally);
        d["DoctorTendToEntities"] = Mk(Stand, "Tend entity", Am, Bar,
            target: HoldingPlatform, carryIn: Med, effect: Cross, before: Bleeding, after: TendedWell, actor: SecondaryActorKind.Entity);
        d["ExtractBioferrite"] = Mk(Stand, "Bioferrite", Am, Bar,
            target: HoldingPlatform, carryOut: Th("Bioferrite", null, "Steel"),
            effect: Tx("Things/Mote/HoraxianSpark", "Things/Mote/SparkThrown"), actor: SecondaryActorKind.Entity);

        // 4. Warden
        d["BringBabyToSafety"] = Mk(Carry, "To safety", Am, AnimFlags.SecondaryStartsOnLeft | AnimFlags.UrgentSpeed,
            target: Crib, before: Cmd("TempLower"), after: Heart, actor: SecondaryActorKind.Baby);
        d["BreastfeedBaby"] = Mk(Visit, "Breastfeed", Gr,
            target: Crib, effect: Heart, actor: SecondaryActorKind.Baby);
        d["BottleFeedBaby"] = Mk(Visit, "Bottle feed", Gr,
            target: Crib, carryIn: Th("BabyFood", null, "Milk"), effect: Heart, actor: SecondaryActorKind.Baby);
        d["CarryToBreastfeed"] = Mk(Carry, "To mother", Gr, AnimFlags.SecondaryStartsOnLeft,
            target: WoodBed, after: Heart, actor: SecondaryActorKind.Baby);
        d["PlayWithBaby"] = Mk(Visit, "Play", Bl,
            target: Th("ToyBox", null, "Crib"), effect: M("MusicNote"), after: Heart, actor: SecondaryActorKind.Baby);
        d["ChildcarerTeach"] = Mk(Stand, "Teaching", Bl, Bar,
            target: Th("SchoolDesk", "WoodLog", "SimpleResearchBench"), effect: M("ResearchPage"), after: Heart, actor: SecondaryActorKind.Child);
        d["TakePrisonerToBed"] = Mk(Carry, "To cell", Am, AnimFlags.SecondaryStartsDowned | AnimFlags.SecondaryStartsOnLeft,
            target: WoodBed, before: Tx("UI/Icons/Prisoner"), after: Cmd("ForPrisoners"), actor: SecondaryActorKind.Prisoner);
        d["FeedPrisoner"] = Mk(Visit, "Hand-feed", Am,
            target: WoodBed, carryIn: Meal, effect: Heart, before: Cmd("ForPrisoners"), actor: SecondaryActorKind.Prisoner);
        d["DeliverFoodToPrisoner"] = Mk(Deliver, "Food to cell", Am, AnimFlags.DropItemOnGround,
            carryIn: Meal, before: Cmd("ForPrisoners"), actor: SecondaryActorKind.Prisoner);
        d["DeliverHemogenToPrisoner"] = Mk(Deliver, "Hemogen", Rd, AnimFlags.DropItemOnGround,
            carryIn: Th("HemogenPack", null, "MedicineIndustrial"), before: Cmd("ForPrisoners"), actor: SecondaryActorKind.Prisoner);
        d["ChatWithPrisoner"] = Mk(Stand, "Recruit", Bl,
            effect: Tx("Things/Mote/SpeechSymbols/PrisonerRecruit"), before: Cmd("ForPrisoners"), actor: SecondaryActorKind.Prisoner);
        d["ConvertPrisoner"] = Mk(Stand, "Convert", Bl,
            effect: Tx("Things/Mote/SpeechSymbols/BuildRapport"), before: Cmd("ForPrisoners"), actor: SecondaryActorKind.Prisoner);
        d["InterrogatePrisoner"] = Mk(Stand, "Interrogate", Am,
            effect: Tx("Things/Mote/SpeechSymbols/ReduceWill"), before: Cmd("ForPrisoners"), actor: SecondaryActorKind.Prisoner);
        d["SuppressSlave"] = Mk(Stand, "Suppress", Am,
            effect: Tx("Things/Mote/SpeechSymbols/ReduceWill"), before: Cmd("ForSlaves"), actor: SecondaryActorKind.Slave);
        d["EnslavePrisoner"] = Mk(Stand, "Enslave", Am,
            effect: Tx("Things/Mote/SpeechSymbols/ReduceWill"), before: Cmd("ForPrisoners"), after: Cmd("ForSlaves"),
            actor: SecondaryActorKind.Prisoner);
        d["ReleasePrisoner"] = Mk(MiniAnimArchetype.ReleaseActor, "Release", Gr,
            effect: Heart, before: Ovl("Locked"), actor: SecondaryActorKind.Prisoner);
        d["BasicReleasePrisoner"] = d["ReleasePrisoner"];
        d["EmancipateSlave"] = Mk(MiniAnimArchetype.ReleaseActor, "Emancipate", Gr,
            effect: Heart, before: Cmd("ForSlaves"), actor: SecondaryActorKind.Slave);
        d["ImprisonSlave"] = Mk(Carry, "Imprison", Am, AnimFlags.SecondaryStartsOnLeft,
            target: WoodBed, before: Cmd("ForSlaves"), after: Cmd("ForPrisoners"), actor: SecondaryActorKind.Slave);
        d["DoExecution"] = Mk(Stand, "Execute", Rd, AnimFlags.TargetFadesOut,
            carryIn: Sword, effect: M("FeedbackMelee"), after: Tx("Things/Mote/BattleSymbols/Skull"), actor: SecondaryActorKind.Prisoner);
        d["ExecuteGuiltyColonist"] = Mk(Stand, "Execute", Rd, AnimFlags.TargetFadesOut,
            carryIn: Sword, effect: M("FeedbackMelee"), after: Tx("Things/Mote/BattleSymbols/Skull"), actor: Ally);
        d["ExecuteSlave"] = Mk(Stand, "Execute", Rd, AnimFlags.TargetFadesOut,
            carryIn: Sword, effect: M("FeedbackMelee"), after: Tx("Things/Mote/BattleSymbols/Skull"), actor: SecondaryActorKind.Slave);
        d["ActivitySuppression"] = Mk(Stand, "Suppress", Am, Bar,
            target: HoldingPlatform, effect: Tx("Things/Mote/EnergyCrackleA", "Things/Mote/ElectricalSpark"), actor: SecondaryActorKind.Entity);
        d["ExecuteEntity"] = Mk(Stand, "Exec. entity", Rd, AnimFlags.TargetFadesOut,
            target: HoldingPlatform, carryIn: Sword, effect: M("FeedbackMelee"),
            after: Tx("Things/Mote/BattleSymbols/Skull"), actor: SecondaryActorKind.Entity);
        d["ReleaseEntity"] = Mk(MiniAnimArchetype.ReleaseActor, "Release", Am,
            target: HoldingPlatform, before: Ovl("Locked"), actor: SecondaryActorKind.Entity);

        // 5. Animals
        d["TakeRoamingAnimalsToPen"] = Mk(Rope, "Return to pen", Gr,
            target: Pen, effect: Heart, before: Ovl("Rope"), actor: SecondaryActorKind.AnimalMuffalo);
        d["TakeToPen"] = Mk(Rope, "Lead to pen", Gr,
            target: Pen, effect: Heart, before: Ovl("Rope"), actor: SecondaryActorKind.AnimalCow);
        d["RebalanceAnimalsInPens"] = Mk(Rope, "Rebalance", Bl, AnimFlags.TwoPens,
            target: Pen, before: Ovl("Rope"), actor: SecondaryActorKind.AnimalMuffalo);
        d["HandlingFeedPatientAnimals"] = Mk(Stand, "Feed sick", Gr,
            target: SleepSpot, carryIn: Rice, effect: Heart, actor: SecondaryActorKind.AnimalCow);
        d["Milk"] = Mk(Take, "Milking", Gr, Bar,
            carryOut: Th("Milk"), effect: M("AirPuff"), actor: SecondaryActorKind.AnimalCow);
        d["Shear"] = Mk(Take, "Shearing", Gr, Bar,
            carryOut: Th("WoolMuffalo"), effect: Dust, actor: SecondaryActorKind.AnimalMuffalo);
        d["Slaughter"] = Mk(Stand, "Slaughter", Rd, AnimFlags.TargetFadesOut,
            carryIn: Sword, carryOut: Meat, effect: Blood, before: Des("Slaughter"), actor: SecondaryActorKind.AnimalCow);
        d["Tame"] = Mk(Stand, "Taming", Gr,
            carryIn: Rice, effect: Tx("Things/Mote/SpeechSymbols/AnimalChat"), before: Des("Tame"), after: Heart,
            actor: SecondaryActorKind.AnimalDeer);
        d["Train"] = Mk(Stand, "Training", Bl,
            effect: Tx("Things/Mote/SpeechSymbols/TrainAttempt"), before: Ui("Trainables/Obedience"), after: Heart,
            actor: SecondaryActorKind.AnimalHusky);
        d["ReleaseToWild"] = Mk(MiniAnimArchetype.ReleaseActor, "Release", Am,
            before: Des("ReleaseToTheWild"), actor: SecondaryActorKind.AnimalDeer);
        d["HunterHunt"] = Mk(MiniAnimArchetype.HuntRanged, "Hunting", Rd,
            carryIn: Rifle, effect: Blood, before: Des("Hunt"), actor: SecondaryActorKind.AnimalDeer);
        d["Fish"] = Mk(MiniAnimArchetype.Fishing, "Fishing", Bl, Bar | AnimFlags.ShowWaterBackground,
            target: Tr("WaterShallow", "Terrain/Surfaces/WaterShallowRamp"),
            carryOut: Th("Fish_Salmon", null, "Fish_Bass", null), effect: M("Splash"));

        // 6. Cooking
        d["DoBillsCook"] = Mk(Bench, "Cooking", Am, Bar,
            target: Th("ElectricStove"), carryIn: Rice, carryOut: Meal, effect: M("CookBit"), effect2: Smoke);
        d["DoBillsCookCampfire"] = Mk(Bench, "Campfire", Am, Bar | AnimFlags.ShowFireOnTarget,
            target: Th("Campfire"), carryIn: Rice, carryOut: Meal, effect: Smoke);
        d["DoBillsButcherFlesh"] = Mk(Bench, "Butchering", Rd, Bar | AnimFlags.CarryInRotated,
            target: Th("TableButcher", "WoodLog"), carryIn: Tx("Things/Pawn/Animal/Deer/Deer_east"), carryOut: Meat, effect: Blood);
        d["DoBillsBrew"] = Mk(Bench, "Brewing", Am, Bar,
            target: Th("Brewery", "WoodLog"), carryIn: Rice, carryOut: Th("Wort", null, "Beer"), effect: Smoke);

        // 7. Construction
        d["FixBrokenDownBuilding"] = Mk(Build, "Fix broken", Rd, Bar,
            target: Th("WoodFiredGenerator"), carryIn: Component, before: Ovl("BrokenDown"), effect: Electric);
        d["Repair"] = Mk(Build, "Repair", Am, Bar, target: Wall, effect: Spark);
        d["ConstructFinishFrames"] = Mk(Build, "Construct", Gr, Bar | AnimFlags.TargetBecomesSolid,
            target: Blueprint, target2: Wall, effect: Spark);
        d["ConstructDeliverResourcesToFrames"] = Mk(Deliver, "To frame", Bl, target: Blueprint, target2: Wall, carryIn: Steel);
        d["DeliverResourcesToFrames"] = d["ConstructDeliverResourcesToFrames"];
        d["ConstructDeliverResourcesToBlueprints"] = Mk(Deliver, "To blueprint", Bl, target: Blueprint, carryIn: Wood);
        d["DeliverResourcesToBlueprints"] = d["ConstructDeliverResourcesToBlueprints"];
        d["BuildRoofs"] = Mk(Build, "Build roof", Bl, Bar | AnimFlags.TargetBecomesSolid,
            target: Ovl("DiagonalStripesTile"), before: Des("BuildRoofArea"), effect: Dust);
        d["RemoveRoofs"] = Mk(Build, "Remove roof", Am, Bar | AnimFlags.TargetFadesOut,
            target: Ovl("DiagonalStripesTile"), before: Des("NoRoofArea"), effect: Dust);
        d["Deconstruct"] = Mk(Build, "Deconstruct", Am, Bar | AnimFlags.TargetFadesOut,
            target: Wall, carryOut: Th("BlocksGranite", null, "Steel"), before: Des("Deconstruct"), effect: Dust);
        d["DeconstructForBlueprint"] = Mk(Build, "Clear site", Am, Bar | AnimFlags.SwapToSecondaryTarget,
            target: Wall, target2: Blueprint, before: Des("Deconstruct"), effect: Dust);
        d["Uninstall"] = Mk(Build, "Uninstall", Bl, Bar | AnimFlags.CarryTargetAway,
            target: WoodBed, before: Des("Uninstall"), effect: Dust);
        d["ConstructRemoveFloors"] = Mk(Build, "Remove floor", Am, Bar | AnimFlags.SwapToSecondaryTarget | AnimFlags.GroundStrip,
            target: Tx("Terrain/Surfaces/TileStone"), target2: Tx("Terrain/Surfaces/Soil"), before: Des("RemoveFloor"), effect: Dust);
        d["ConstructRemoveFoundations"] = Mk(Build, "Remove bridge", Am,
            Bar | AnimFlags.SwapToSecondaryTarget | AnimFlags.GroundStrip,
            target: Tx("Terrain/Surfaces/Bridge_MenuIcon"), target2: Tr("WaterShallow", "Terrain/Surfaces/WaterShallowRamp"),
            before: Des("RemoveBridge"), effect: M("WoodBit"));
        d["ConstructSmoothFloors"] = Mk(Build, "Smooth floor", Bl, Bar | AnimFlags.SwapToSecondaryTarget | AnimFlags.GroundStrip,
            target: Tx("Terrain/Surfaces/RoughStone"), target2: Tx("Terrain/Surfaces/SmoothStone"),
            before: Des("SmoothSurface"), effect: Dust);
        d["ConstructSmoothWalls"] = Mk(Build, "Smooth wall", Bl, Bar | AnimFlags.SwapToSecondaryTarget,
            target: Th("ChunkGranite"), target2: Tx("Things/Building/Linked/Wall/RockSmooth_MenuIcon"),
            before: Des("SmoothSurface"), effect: Dust);
        d["FillIn"] = Mk(Build, "Fill in", Am, Bar | AnimFlags.SwapToSecondaryTarget,
            target: Des("FillCrater"), target2: Tx("Terrain/Surfaces/Soil"), effect: Dust);

        // 8. Farming
        d["GrowerHarvest"] = Mk(MiniAnimArchetype.WalkAcrossTiles, "Harvest", Gr, AnimFlags.GroundStrip | AnimFlags.TargetFadesOut,
            target: Tx("Terrain/Surfaces/SoilRich"), target2: RicePlant, carryOut: Rice, effect: M("Harvest"));
        d["GrowerSow"] = Mk(MiniAnimArchetype.WalkAcrossTiles, "Sowing", Gr, AnimFlags.GroundStrip | AnimFlags.TargetBecomesSolid,
            target: Tx("Terrain/Surfaces/SoilRich"), target2: RicePlant, effect: Dust);
        d["PlantSeed"] = Mk(Tree, "Plant seed", Gr, AnimFlags.TargetBecomesSolid,
            target: TreeGauranlen, carryIn: Th("GauranlenSeed", null, "RawRice"), effect: M("Harvest"));
        d["Replant"] = Mk(Tree, "Replant", Gr, AnimFlags.TargetBecomesSolid,
            target: TreeOak, carryIn: Wood, before: Des("ReplantTree"), effect: Dust);
        d["ExtractTree"] = Mk(Tree, "Extract tree", Am, Bar | AnimFlags.CarryTargetAway,
            target: TreeOak, before: Des("ExtractTree"), effect: Dust);
        d["PlantsCut"] = Mk(Tree, "Plant cut", Am, Bar | AnimFlags.TargetFadesOut | AnimFlags.TargetShakes,
            target: TreeOak, carryOut: Wood, before: Des("HarvestWood"), effect: M("WoodBit"));
        d["PruneGauranlenTree"] = Mk(Tree, "Prune tree", Gr, Bar,
            target: TreeGauranlen, effect: M("WoodBit"), effect2: M("Harvest"));

        // 9. Mining
        d["Mine"] = Mk(MiniAnimArchetype.MineOrDrill, "Mining", Am, Bar | AnimFlags.TargetShakes | AnimFlags.TargetFadesOut,
            target: Rock, carryOut: Steel, before: Des("Mine"), effect: Spark, effect2: Dust);
        d["Drill"] = Mk(MiniAnimArchetype.MineOrDrill, "Deep drill", Am, Bar | AnimFlags.TargetShakes,
            target: Th("DeepDrill"), carryOut: Steel, effect: Dust, effect2: Spark);

        // 10. Crafting
        d["RepairMech"] = Mk(Build, "Repair mech", Bl, Bar,
            target: Th("Mech_Constructoid", null, "Turret_MiniTurret"), before: Ovl("BrokenDown"), effect: Electric);
        d["DoBillsFabricationBench"] = Mk(Bench, "Fabricate", Bl, Bar,
            target: Th("FabricationBench"), carryIn: Steel, carryOut: Component, effect: Spark);
        d["DoBillsMachiningTable"] = Mk(Bench, "Machining", Bl, Bar,
            target: Th("TableMachining"), carryIn: Steel, carryOut: Rifle, effect: Spark);
        d["DoBillsMakeWeapons"] = Mk(Bench, "Smithing", Am, Bar,
            target: Th("ElectricSmithy"), carryIn: Steel, carryOut: Sword, effect: Spark);
        d["DoBillsMakeApparel"] = Mk(Bench, "Tailoring", Gr, Bar,
            target: Th("ElectricTailoringBench"), carryIn: Th("Cloth"), carryOut: Parka, effect: Dust);
        d["DoBillsProduceDrugs"] = Mk(Bench, "Synthesize", Bl, Bar,
            target: Th("DrugLab"), carryIn: Rice, carryOut: Th("GoJuice", null, "SmokeleafJoint"), effect: Smoke);
        d["DoBillsRefinery"] = Mk(Bench, "Refining", Am, Bar,
            target: Th("BiofuelRefinery"), carryIn: Wood, carryOut: Fuel, effect: Smoke);
        d["DoBillsMechGestator"] = Mk(Bench, "Gestator", Bl, Bar,
            target: Th("MechGestator"), carryIn: Steel, carryOut: Th("Mech_Lifter", null, "ComponentIndustrial"), effect: Electric);
        d["DoBillsSubcoreEncoder"] = Mk(Bench, "Subcore", Bl, Bar,
            target: Th("SubcoreEncoder", null, "SubcoreSoftscanner"), carryIn: Steel, carryOut: Component, effect: Electric);
        d["DoBillsBioferriteShaper"] = Mk(Bench, "Bioferrite", Rd, Bar,
            target: Th("BioferriteShaper"), carryIn: Th("Bioferrite", null, "Steel"), carryOut: Sword,
            effect: Tx("Things/Mote/HoraxianSpark", "Things/Mote/SparkThrown"));
        d["DoBillsSerumCentrifuge"] = Mk(Bench, "Serum", Am, Bar,
            target: Th("SerumCentrifuge"), carryIn: Th("Bioferrite", null, "Steel"), carryOut: Med, effect: Smoke);
        d["DoBillsSmelter"] = Mk(Bench, "Smelting", Am, Bar | AnimFlags.ShowFireOnTarget,
            target: Th("ElectricSmelter"), carryIn: Th("ChunkSlagSteel", null, "Steel"), carryOut: Steel, effect: Spark);
        d["DoBillsStonecut"] = Mk(Bench, "Stonecut", Ne, Bar,
            target: Th("TableStonecutter", "WoodLog"), carryIn: Th("ChunkGranite"), carryOut: Th("BlocksGranite"), effect: Dust);
        d["DoBillsUseCraftingSpot"] = Mk(Bench, "Crafting", Am, Bar,
            target: Th("CraftingSpot"), carryIn: Wood, carryOut: Th("Bow_Short", "WoodLog", "WoodLog"), effect: M("WoodBit"));
        d["DoBillsSculpt"] = Mk(Bench, "Sculpting", Bl, Bar,
            target: Th("TableSculpting", "WoodLog"), carryIn: Th("BlocksGranite"), carryOut: Th("SculptureSmall", "BlocksGranite"),
            effect: Dust);
        d["PaintBuilding"] = Mk(Build, "Paint wall", Bl, Bar | AnimFlags.PaintEffect,
            target: Wall, carryIn: Th("Dye"), before: Des("Paint_Top"), effect: M("Paint"));
        d["PaintFloor"] = Mk(Build, "Paint floor", Bl, Bar | AnimFlags.PaintEffect | AnimFlags.GroundStrip,
            target: Tx("Terrain/Surfaces/TileStone"), carryIn: Th("Dye"), before: Des("PaintFloor_Top"), effect: M("Paint"));
        d["RemovePaintBuilding"] = Mk(Build, "Strip paint", Am, Bar | AnimFlags.PaintEffect | AnimFlags.RemoveOverlay,
            target: Wall, before: Des("RemovePaint"), effect: M("AirPuff"));
        d["RemovePaintFloor"] = Mk(Build, "Strip floor", Am,
            Bar | AnimFlags.PaintEffect | AnimFlags.RemoveOverlay | AnimFlags.GroundStrip,
            target: Tx("Terrain/Surfaces/TileStone"), before: Des("RemovePaint"), effect: M("AirPuff"));

        // 11. Hauling
        d["Flick"] = Mk(MiniAnimArchetype.FlickOrToggle, "Flick switch", Am,
            target: Tx("Things/Building/Power/PowerSwitch_Off"), target2: Tx("Things/Building/Power/PowerSwitch"),
            before: Ovl("PowerOff"), effect: Electric);
        d["ChangeTreeMode"] = Mk(MiniAnimArchetype.FlickOrToggle, "Dryad mode", Gr,
            target: TreeGauranlen, effect: M("Meditate"));
        d["RearmTurrets"] = Mk(Deliver, "Rearm", Am, Bar,
            target: Th("Turret_MiniTurret"), carryIn: Steel, before: Ovl("OutOfFuel"));
        d["Refuel"] = Mk(Deliver, "Refuel", Am, Bar,
            target: Th("WoodFiredGenerator"), carryIn: Wood, before: Ovl("OutOfFuel"));
        d["TakeEntityToHoldingPlatform"] = Mk(Carry, "To platform", Rd, AnimFlags.SecondaryStartsDowned | AnimFlags.SecondaryStartsOnLeft,
            target: HoldingPlatform, actor: SecondaryActorKind.Entity);
        d["TransferEntity"] = Mk(Carry, "Transfer", Am, AnimFlags.SecondaryStartsOnLeft,
            target: HoldingPlatform, actor: SecondaryActorKind.Entity);
        d["UnloadCarriers"] = Mk(Take, "Unload", Bl, AnimFlags.ShowPackOnAnimal,
            carryOut: Steel, actor: SecondaryActorKind.AnimalMuffalo);
        d["HelpGatheringItemsForCaravan"] = Mk(Deliver, "Load caravan", Bl, AnimFlags.ShowPackOnAnimal,
            carryIn: Meal, before: Ui("ColonistBar/FormingCaravan"), actor: SecondaryActorKind.AnimalMuffalo);
        d["LoadTransporters"] = Mk(Deliver, "Load pod", Bl,
            target: Tx("Things/Special/DropPod", "Things/Special/DropPod"), carryIn: Steel, before: Cmd("LoadTransporter"));
        d["HaulToPortal"] = Mk(Deliver, "To portal", Bl, target: Cmd("EnterCave"), carryIn: Steel);
        d["CookFillHopper"] = Mk(Deliver, "Fill hopper", Gr, target: Th("Hopper"), carryIn: Rice);
        d["HaulGeneral"] = Mk(Deliver, "Haul", Bl, target: Stockpile, carryIn: Steel);
        d["HaulMerge"] = Mk(MiniAnimArchetype.HaulMerge, "Merge stack", Bl,
            target: Stockpile, carryIn: Steel, effect: M("Harvest"));
        d["Open"] = Mk(Take, "Open", Am,
            target: Th("Door", "Steel"), carryOut: Steel, before: Ovl("Locked"), effect: M("SparkFlash"));
        d["EjectFuel"] = Mk(Take, "Eject fuel", Am,
            target: Th("PodLauncher", null, "WoodFiredGenerator"), carryOut: Fuel, before: Des("EjectFuel"));
        d["HaulToBiosculpterPod"] = Mk(Deliver, "Biosculpter", Bl, target: Th("BiosculpterPod"), carryIn: Rice);
        d["HaulToGeneBank"] = Mk(Deliver, "Gene bank", Bl, target: Th("GeneBank"), carryIn: Th("Genepack"));
        d["HaulToGrowthVat"] = Mk(Deliver, "Growth vat", Bl, target: Th("GrowthVat"), carryIn: Rice);
        d["CarryToGeneExtractor"] = Mk(Carry, "Extractor", Bl, AnimFlags.SecondaryStartsOnLeft,
            target: Th("GeneExtractor"), actor: Ally);
        d["CarryToGrowthVat"] = Mk(Carry, "Growth vat", Bl, AnimFlags.SecondaryStartsOnLeft,
            target: Th("GrowthVat"), actor: SecondaryActorKind.Baby);
        d["CarryToSubcoreScanner"] = Mk(Carry, "Subcore scan", Bl, AnimFlags.SecondaryStartsOnLeft,
            target: Th("SubcoreSoftscanner"), actor: Ally);
        d["HaulMechsToCharger"] = Mk(Carry, "To charger", Bl, AnimFlags.SecondaryStartsOnLeft,
            target: Th("BasicRecharger"), after: Electric, actor: SecondaryActorKind.Mech);
        d["EmptyWasteContainer"] = Mk(Take, "Empty waste", Am,
            target: Th("BasicRecharger"), carryOut: Th("Wastepack"));
        d["HaulToWastepackAtomizer"] = Mk(Deliver, "Atomizer", Gr,
            target: Th("WastepackAtomizer"), carryIn: Th("Wastepack"));
        d["HaulToCarrier"] = Mk(Deliver, "Load mech", Bl, carryIn: Steel, actor: SecondaryActorKind.Mech);
        d["HaulToSubcoreScanner"] = Mk(Deliver, "Subcore scan", Bl, target: Th("SubcoreSoftscanner"), carryIn: Steel);
        d["TakeBioferriteOutOfHarvester"] = Mk(Take, "Bioferrite", Am,
            target: Th("BioferriteHarvester"), carryOut: Th("Bioferrite", null, "Steel"));
        d["EmptyEggBox"] = Mk(Take, "Collect eggs", Gr, target: Th("EggBox"), carryOut: Th("EggChickenUnfertilized"));
        d["TakeBeerOutOfFermentingBarrel"] = Mk(Take, "Take beer", Am,
            target: Th("FermentingBarrel"), carryOut: Th("Beer"));
        d["FillFermentingBarrel"] = Mk(Deliver, "Fill wort", Am,
            target: Th("FermentingBarrel"), carryIn: Th("Wort", null, "RawRice"));
        d["Strip"] = Mk(MiniAnimArchetype.StripPawn, "Strip", Am, Bar,
            carryOut: Parka, before: Des("Strip"), actor: Ally);
        d["HaulCorpses"] = Mk(Carry, "Haul corpse", Ne, AnimFlags.SecondaryStartsDowned | AnimFlags.SecondaryStartsOnLeft,
            target: Th("Grave"), actor: SecondaryActorKind.Corpse);
        d["DoBillsCremate"] = Mk(Deliver, "Cremate", Rd, AnimFlags.ShowFireOnTarget | AnimFlags.CremateCorpse,
            target: Th("ElectricCrematorium"), effect: Smoke, actor: SecondaryActorKind.Corpse);
        d["DoBillsHaulCampfire"] = Mk(Deliver, "Burn item", Rd, AnimFlags.ShowFireOnTarget,
            target: Th("Campfire"), carryIn: Parka, effect: Smoke);
        d["ExtractSkull"] = Mk(Take, "Extract skull", Rd, Bar,
            carryOut: Skull, before: Des("ExtractSkull"), actor: SecondaryActorKind.Corpse);
        d["EnterGeneExtractor"] = Mk(MiniAnimArchetype.SelfGoToBed, "Enter extr.", Bl,
            target: Th("GeneExtractor"), after: Cmd("LoadTransporter"));
        d["EnterGrowthVat"] = Mk(MiniAnimArchetype.SelfGoToBed, "Enter vat", Bl,
            target: Th("GrowthVat"), after: Heart);
        d["EnterSubcoreScanner"] = Mk(MiniAnimArchetype.SelfGoToBed, "Enter scan", Bl,
            target: Th("SubcoreSoftscanner"), after: Electric);

        // 12. Cleaning
        d["CleanFilth"] = Mk(MiniAnimArchetype.WalkAcrossTiles, "Clean filth", Bl, AnimFlags.TargetFadesOut,
            target: Th("Filth_Dirt", null, null, "Things/Filth/Grainy/GrainyA", 0xC85B4B41),
            target2: Th("Filth_Blood", null, null, "Things/Filth/PoolSoft/PoolSoftA", 0xDC9E1B1B),
            effect: M("AirPuff"));
        d["CleanClearSnow"] = Mk(MiniAnimArchetype.WalkAcrossTiles, "Clear snow", Bl, AnimFlags.TargetFadesOut,
            target: Tx("Other/Snow"), effect: M("ClearSnow"), effect2: M("SnowBit"));
        d["CleanClearPollution"] = Mk(MiniAnimArchetype.WalkAcrossTiles, "Clear toxic", Gr, AnimFlags.TargetFadesOut,
            target: Tx("Terrain/Surfaces/PollutionSoil", "Things/Filth/Grainy/GrainyA"),
            carryOut: Th("Wastepack"), effect: M("ToxicDamage"));

        // 13. Research
        d["Research"] = Mk(Bench, "Research", Bl, Bar,
            target: Th("SimpleResearchBench"), effect: M("ResearchPage"));
        d["GroundPenetratingScan"] = Mk(Bench, "Geo-scanner", Bl, Bar | AnimFlags.RadarPulse,
            target: Th("GroundPenetratingScanner"), effect: M("SemiSoftRingWhite"));
        d["LongRangeScan"] = Mk(Bench, "Long scan", Bl, Bar | AnimFlags.RadarPulse,
            target: Th("LongRangeMineralScanner"), effect: M("SemiSoftRingWhite"));
        d["Hack"] = Mk(Bench, "Hack", Bl, Bar,
            target: Th("HiTechResearchBench"), before: Cmd("Hack"), effect: Electric);
        d["StudyInteract"] = Mk(Bench, "Study", Bl, Bar,
            target: Th("VoidMonolith", null, "SimpleResearchBench"), before: Des("Study"),
            effect: M("ResearchPage"), effect2: Tx("Things/Mote/HoraxianSpark", "Things/Mote/SparkThrown"));
        d["StudyArchotechStructures"] = Mk(Bench, "Archotech", Bl, Bar,
            target: Th("VoidMonolith", null, "SimpleResearchBench"), before: Des("Study"), effect: M("ResearchPage"));
        d["CreateXenogerm"] = Mk(Bench, "Xenogerm", Bl, Bar,
            target: Th("GeneBank", null, "HiTechResearchBench"), carryIn: Th("Genepack"), carryOut: Th("Xenogerm"),
            effect: M("SparkThrownBlue"));

        return d;
    }

    // ---- resolution -----------------------------------------------------------

    private static readonly Dictionary<string, SubtaskAnimSpec> Resolved = new(StringComparer.Ordinal);

    public static SubtaskAnimSpec Resolve(string defName, string? workTypeDefName, string? giverClassName, string? fixedBillGiverDefName)
    {
        if (Explicit.TryGetValue(defName, out var known))
        {
            return known;
        }

        var key = defName + "|" + workTypeDefName + "|" + giverClassName + "|" + fixedBillGiverDefName;
        lock (Resolved)
        {
            if (Resolved.TryGetValue(key, out var cached))
            {
                return cached;
            }
            var spec = Classify(defName, workTypeDefName ?? string.Empty, giverClassName ?? string.Empty, fixedBillGiverDefName);
            Resolved[key] = spec;
            return spec;
        }
    }

    private static bool Has(string s, params string[] parts)
    {
        foreach (var p in parts)
        {
            if (s.Contains(p, StringComparison.OrdinalIgnoreCase)) return true;
        }
        return false;
    }

    private static SubtaskAnimSpec Classify(string id, string wt, string cls, string? billGiver)
    {
        var all = id + " " + cls;

        if (!string.IsNullOrEmpty(billGiver))
        {
            return Mk(Bench, "Work", Bl, Bar,
                target: Th(billGiver!, null, "SimpleResearchBench"), carryIn: Steel, carryOut: Component, effect: Spark);
        }
        if (Has(all, "Firefight", "FightFire") || wt == "Firefighter")
            return Mk(MiniAnimArchetype.Firefight, "Extinguish", Rd, effect: Tx("Things/Mote/FoamSpray/Foam_A"), effect2: M("FeedbackExtinguish"));
        if (Has(all, "Rescue", "CarryTo", "TakeToBed", "TakePrisoner"))
            return Mk(Carry, "Carry", Am, AnimFlags.SecondaryStartsOnLeft, target: HospitalBed, actor: Ally);
        if (Has(all, "GoToBed", "Cryptosleep", "EnterPod"))
            return Mk(MiniAnimArchetype.SelfGoToBed, "To bed", Gr, target: HospitalBed, after: MedicalRest);
        if (Has(all, "Tend", "FeedPatient", "Surgery", "Operat") || wt == "Doctor")
            return Mk(Visit, "Tending", Gr, Bar, target: HospitalBed, carryIn: Med, effect: Cross, before: Bleeding, after: TendedWell, actor: Ally);
        if (Has(all, "Prisoner", "Warden", "Slave", "Interrogat", "Chat") || wt == "Warden")
            return Mk(Stand, "Warden", Am, effect: Tx("Things/Mote/SpeechSymbols/ReduceWill"),
                before: Cmd("ForPrisoners"), actor: SecondaryActorKind.Prisoner);
        if (Has(all, "Baby", "Child", "Breastfeed") || wt == "Childcare")
            return Mk(Visit, "Childcare", Gr, target: Crib, effect: Heart, actor: SecondaryActorKind.Baby);
        if (Has(all, "Hunt"))
            return Mk(MiniAnimArchetype.HuntRanged, "Hunting", Rd, carryIn: Rifle, effect: Blood, actor: SecondaryActorKind.AnimalDeer);
        if (Has(all, "Fish"))
            return Mk(MiniAnimArchetype.Fishing, "Fishing", Bl, Bar | AnimFlags.ShowWaterBackground,
                target: Tr("WaterShallow", "Terrain/Surfaces/WaterShallowRamp"), effect: M("Splash"));
        if (Has(all, "Pen", "Tame", "Train", "Milk", "Shear", "Slaughter", "Animal") || wt == "Handling")
            return Mk(Rope, "Animals", Gr, target: Pen, effect: Heart, before: Ovl("Rope"), actor: SecondaryActorKind.AnimalCow);
        if (Has(all, "Grower", "Harvest", "Sow") || wt == "Growing")
            return Mk(MiniAnimArchetype.WalkAcrossTiles, "Sow/Harvest", Gr, AnimFlags.GroundStrip | AnimFlags.TargetBecomesSolid,
                target: Tx("Terrain/Surfaces/SoilRich"), target2: RicePlant, effect: Dust);
        if (Has(all, "Plant", "Tree", "Cut", "Prune") || wt == "PlantCutting")
            return Mk(Tree, "Plant work", Am, Bar | AnimFlags.TargetFadesOut, target: TreeOak, carryOut: Wood, effect: M("WoodBit"));
        if (Has(all, "Mine", "Drill") || wt == "Mining")
            return Mk(MiniAnimArchetype.MineOrDrill, "Mining", Am, Bar | AnimFlags.TargetShakes | AnimFlags.TargetFadesOut,
                target: Rock, carryOut: Steel, effect: Spark, effect2: Dust);
        if (Has(all, "Clean") || wt == "Cleaning")
            return Mk(MiniAnimArchetype.WalkAcrossTiles, "Cleaning", Bl, AnimFlags.TargetFadesOut,
                target: Th("Filth_Dirt"), target2: Th("Filth_Blood"), effect: M("AirPuff"));
        if (Has(all, "Strip"))
            return Mk(MiniAnimArchetype.StripPawn, "Strip", Am, Bar, carryOut: Parka, actor: Ally);
        if (Has(all, "Corpse", "Bury", "Cremat"))
            return Mk(Carry, "Haul corpse", Ne, AnimFlags.SecondaryStartsDowned | AnimFlags.SecondaryStartsOnLeft,
                target: Th("Grave"), actor: SecondaryActorKind.Corpse);
        if (Has(all, "Flick", "Switch", "Toggle"))
            return Mk(MiniAnimArchetype.FlickOrToggle, "Flick switch", Am,
                target: Tx("Things/Building/Power/PowerSwitch_Off"), target2: Tx("Things/Building/Power/PowerSwitch"), effect: Electric);
        if (Has(all, "Research", "Study", "Hack", "Scan") || wt == "Research" || wt == "DarkStudy")
            return Mk(Bench, "Research", Bl, Bar, target: Th("SimpleResearchBench"), effect: M("ResearchPage"));
        if (Has(all, "Cook", "Brew", "Butcher") || wt == "Cooking")
            return Mk(Bench, "Cooking", Am, Bar, target: Th("ElectricStove"), carryIn: Rice, carryOut: Meal, effect: M("CookBit"), effect2: Smoke);
        if (Has(all, "DoBill", "Craft", "Smith", "Tailor", "Sculpt") || wt is "Crafting" or "Smithing" or "Tailoring" or "Art")
            return Mk(Bench, "Crafting", Bl, Bar, target: Th("TableMachining"), carryIn: Steel, carryOut: Component, effect: Spark);
        if (Has(all, "Paint"))
            return Mk(Build, "Painting", Bl, Bar | AnimFlags.PaintEffect, target: Wall, carryIn: Th("Dye"), effect: M("Paint"));
        if (Has(all, "Construct", "Repair", "Build", "Deconstruct", "Smooth", "Roof", "Uninstall", "Fix") || wt == "Construction")
            return Mk(Build, "Construction", Am, Bar | AnimFlags.TargetBecomesSolid,
                target: Blueprint, target2: Wall, effect: Spark);
        if (Has(all, "Take", "Empty", "Unload", "Extract", "Open", "Eject"))
            return Mk(Take, "Take", Am, carryOut: Steel);
        if (Has(all, "Refuel", "Rearm", "Reload", "Fill", "Load"))
            return Mk(Deliver, "Refuel", Am, Bar, target: Th("WoodFiredGenerator"), carryIn: Wood, before: Ovl("OutOfFuel"));
        return Mk(Deliver, "Task", Bl, target: Stockpile, carryIn: Steel);
    }

    // ---- English fallback text -------------------------------------------------------

    public static string? GetKnownDescription(string defName) =>
        KnownDescriptions.TryGetValue(defName, out var s) ? s : null;

    public static string? GetClarifyingHint(string defName) =>
        ClarifyingHints.TryGetValue(defName, out var s) ? s : null;

    private static readonly Dictionary<string, string> KnownDescriptions = new(StringComparer.Ordinal)
    {
        ["FightFires"] = "Extinguish open fires on the map and on burning pawns.",
        ["PatientGoToBedEmergencyTreatment"] = "Immediately go to bed for life-threatening bleeding or illness.",
        ["PatientGoToBedTreatment"] = "Go to bed when routine tending is needed.",
        ["PatientGoToBedRecuperate"] = "Rest in bed to speed up healing.",
        ["DoctorTendEmergency"] = "Urgently tend patients facing imminent death.",
        ["DoctorTendToSelfEmergency"] = "Emergency self-tending when life is at risk.",
        ["DoctorTendToSelf"] = "Routine self-tending of own wounds and illnesses.",
        ["DoctorRescue"] = "Carry a downed ally from the ground to a bed.",
        ["DoctorTendToHumanlikes"] = "Routine tending of wounds and illnesses on colonists and guests.",
        ["DoctorFeedHumanlikes"] = "Feed bedridden patients who cannot eat on their own.",
        ["FeedHemogen"] = "Administer a hemogen pack to a patient.",
        ["DoctorTendToAnimals"] = "Tend injured and sick colony animals.",
        ["DoctorFeedAnimals"] = "Feed sick and injured animals.",
        ["DoBillsMedicalHumanOperation"] = "Perform surgeries and implants on humans.",
        ["DoBillsMedicalAnimalOperation"] = "Perform surgeries on animals.",
        ["TakeToBedToOperate"] = "Carry a patient to a bed scheduled for surgery.",
        ["VisitSickPawn"] = "Visit a sick pawn to cheer them up.",
        ["DoctorTendToEntities"] = "Tend contained anomalous entities.",
        ["ExtractBioferrite"] = "Extract bioferrite from contained entities.",

        ["BringBabyToSafety"] = "Carry a baby to a location with a safe temperature.",
        ["BreastfeedBaby"] = "Breastfeed a hungry baby.",
        ["BottleFeedBaby"] = "Feed a baby with baby food or milk.",
        ["CarryToBreastfeed"] = "Carry a hungry baby to its mother.",
        ["PlayWithBaby"] = "Play with a baby to boost mood and development.",
        ["ChildcarerTeach"] = "Teach a child at a school desk.",
        ["TakePrisonerToBed"] = "Carry a downed prisoner to a bed.",
        ["FeedPrisoner"] = "Hand-feed a bedridden prisoner.",
        ["DeliverFoodToPrisoner"] = "Bring food to a mobile prisoner's cell.",
        ["DeliverHemogenToPrisoner"] = "Deliver hemogen to a prisoner who needs it.",
        ["ChatWithPrisoner"] = "Talk to a prisoner to recruit or reduce resistance.",
        ["ConvertPrisoner"] = "Convert a prisoner to the colony's ideoligion.",
        ["InterrogatePrisoner"] = "Interrogate a prisoner to uncover information.",
        ["SuppressSlave"] = "Suppress a slave's will to prevent rebellion.",
        ["EnslavePrisoner"] = "Reduce a prisoner's will and enslave them.",
        ["ReleasePrisoner"] = "Release a prisoner to freedom.",
        ["BasicReleasePrisoner"] = "Release a prisoner to freedom.",
        ["EmancipateSlave"] = "Emancipate a slave.",
        ["ImprisonSlave"] = "Escort a slave to a cell and imprison them.",
        ["DoExecution"] = "Execute a prisoner.",
        ["ExecuteGuiltyColonist"] = "Execute a guilty colonist.",
        ["ExecuteSlave"] = "Execute a slave.",
        ["ActivitySuppression"] = "Suppress the activity level of a contained entity.",
        ["ExecuteEntity"] = "Destroy a contained entity.",
        ["ReleaseEntity"] = "Release a contained entity from its platform.",

        ["TakeRoamingAnimalsToPen"] = "Catch roaming animals and return them to a pen.",
        ["TakeToPen"] = "Lead animals into an assigned pen.",
        ["RebalanceAnimalsInPens"] = "Move animals between pens to match pen settings.",
        ["HandlingFeedPatientAnimals"] = "Feed resting sick animals.",
        ["Milk"] = "Milk dairy animals.",
        ["Shear"] = "Shear wool-bearing animals.",
        ["Slaughter"] = "Slaughter animals marked for slaughter.",
        ["Tame"] = "Tame wild animals.",
        ["Train"] = "Train tamed animals.",
        ["ReleaseToWild"] = "Release a tamed animal back into the wild.",
        ["HunterHunt"] = "Hunt marked wild animals.",
        ["Fish"] = "Fish in bodies of water.",

        ["DoBillsCook"] = "Cook meals at a stove according to bills.",
        ["DoBillsCookCampfire"] = "Cook meals at a campfire according to bills.",
        ["DoBillsButcherFlesh"] = "Butcher corpses for meat and leather.",
        ["DoBillsBrew"] = "Brew wort and beverages.",

        ["FixBrokenDownBuilding"] = "Replace a broken component in a malfunctioning building.",
        ["Repair"] = "Restore hit points of a damaged structure.",
        ["ConstructFinishFrames"] = "Finish building a frame once its materials are delivered.",
        ["ConstructDeliverResourcesToFrames"] = "Deliver missing resources to a frame in progress.",
        ["DeliverResourcesToFrames"] = "Assist builders by delivering resources to frames.",
        ["ConstructDeliverResourcesToBlueprints"] = "Deliver resources to a blueprint to begin construction.",
        ["DeliverResourcesToBlueprints"] = "Assist builders by delivering resources to blueprints.",
        ["BuildRoofs"] = "Build roofs over designated areas.",
        ["RemoveRoofs"] = "Remove roofs over designated areas.",
        ["Deconstruct"] = "Deconstruct buildings to recover part of their materials.",
        ["DeconstructForBlueprint"] = "Deconstruct old structures blocking a new blueprint.",
        ["Uninstall"] = "Uninstall a building so it can be relocated.",
        ["ConstructRemoveFloors"] = "Remove floor tiles.",
        ["ConstructRemoveFoundations"] = "Remove bridges and foundations.",
        ["ConstructSmoothFloors"] = "Smooth rough stone floors.",
        ["ConstructSmoothWalls"] = "Smooth rough stone walls.",
        ["FillIn"] = "Fill pits and craters with soil.",

        ["GrowerHarvest"] = "Harvest mature crops from growing zones.",
        ["GrowerSow"] = "Sow crops in growing zones.",
        ["PlantSeed"] = "Plant special seeds such as Gauranlen trees.",
        ["Replant"] = "Replant an extracted tree.",
        ["ExtractTree"] = "Extract trees with roots for relocation.",
        ["PlantsCut"] = "Chop trees and cut wild plants.",
        ["PruneGauranlenTree"] = "Prune a Gauranlen tree to strengthen dryad connection.",

        ["Mine"] = "Mine ore and dig tunnels through rock.",
        ["Drill"] = "Operate a deep drill.",

        ["RepairMech"] = "Repair damaged mechanoids.",
        ["DoBillsFabricationBench"] = "Assemble advanced items at a fabrication bench.",
        ["DoBillsMachiningTable"] = "Craft weapons and parts at a machining table.",
        ["DoBillsMakeWeapons"] = "Forge weapons at a smithy.",
        ["DoBillsMakeApparel"] = "Tailor apparel at a tailoring bench.",
        ["DoBillsProduceDrugs"] = "Synthesize drugs at a drug lab.",
        ["DoBillsRefinery"] = "Refine chemfuel at a biofuel refinery.",
        ["DoBillsMechGestator"] = "Gestate mechanoids in a mech gestator.",
        ["DoBillsSubcoreEncoder"] = "Encode mechanoid subcores.",
        ["DoBillsBioferriteShaper"] = "Craft items from bioferrite.",
        ["DoBillsSerumCentrifuge"] = "Synthesize serums in a lab.",
        ["DoBillsSmelter"] = "Smelt items in an electric smelter.",
        ["DoBillsStonecut"] = "Cut stone chunks into blocks.",
        ["DoBillsUseCraftingSpot"] = "Perform basic crafting at a crafting spot.",
        ["DoBillsSculpt"] = "Create sculptures at an art bench.",
        ["PaintBuilding"] = "Paint buildings and walls.",
        ["PaintFloor"] = "Paint floors.",
        ["RemovePaintBuilding"] = "Remove paint from buildings.",
        ["RemovePaintFloor"] = "Remove paint from floors.",

        ["Flick"] = "Flip power switches and toggles.",
        ["ChangeTreeMode"] = "Change the dryad caste of a Gauranlen tree.",
        ["RearmTurrets"] = "Rearm turrets with ammunition.",
        ["Refuel"] = "Refuel generators, stoves, and torches.",
        ["TakeEntityToHoldingPlatform"] = "Carry a captured entity to a holding platform.",
        ["TransferEntity"] = "Transfer a contained entity to another holding platform.",
        ["UnloadCarriers"] = "Unload pack animals and carrier mechs.",
        ["HelpGatheringItemsForCaravan"] = "Load items onto caravan pack animals.",
        ["LoadTransporters"] = "Load cargo into transport pods.",
        ["HaulToPortal"] = "Haul items through a portal.",
        ["CookFillHopper"] = "Fill nutrient paste hoppers with raw food.",
        ["HaulGeneral"] = "Haul items from the ground to stockpiles.",
        ["HaulMerge"] = "Merge incomplete item stacks in stockpiles.",
        ["Open"] = "Open containers and retrieve their contents.",
        ["EjectFuel"] = "Eject fuel from buildings.",
        ["HaulToBiosculpterPod"] = "Deliver nutrition to a biosculpter pod.",
        ["HaulToGeneBank"] = "Store genepacks in a gene bank.",
        ["HaulToGrowthVat"] = "Deliver nutrition to a growth vat.",
        ["CarryToGeneExtractor"] = "Carry a pawn to a gene extractor.",
        ["CarryToGrowthVat"] = "Carry a child to a growth vat.",
        ["CarryToSubcoreScanner"] = "Carry a pawn to a subcore scanner.",
        ["HaulMechsToCharger"] = "Carry discharged mechanoids to a recharger.",
        ["EmptyWasteContainer"] = "Empty wastepacks from containers.",
        ["HaulToWastepackAtomizer"] = "Haul wastepacks to an atomizer.",
        ["HaulToCarrier"] = "Load resources onto a carrier mechanoid.",
        ["HaulToSubcoreScanner"] = "Deliver resources to a subcore scanner.",
        ["TakeBioferriteOutOfHarvester"] = "Collect bioferrite from a harvester.",
        ["EmptyEggBox"] = "Collect eggs from a full egg box.",
        ["TakeBeerOutOfFermentingBarrel"] = "Take finished beer from a fermenting barrel.",
        ["FillFermentingBarrel"] = "Fill a fermenting barrel with wort.",
        ["Strip"] = "Strip apparel and gear from prisoners, downed pawns, and corpses.",
        ["HaulCorpses"] = "Haul corpses to graves, crematoriums, or stockpiles.",
        ["DoBillsCremate"] = "Cremate corpses at a crematorium.",
        ["DoBillsHaulCampfire"] = "Burn designated items at a campfire.",
        ["ExtractSkull"] = "Extract a skull from a corpse.",
        ["EnterGeneExtractor"] = "Enter a gene extractor.",
        ["EnterGrowthVat"] = "Enter a growth vat.",
        ["EnterSubcoreScanner"] = "Enter a subcore scanner.",

        ["CleanFilth"] = "Clean dirt, blood, and filth inside the home area.",
        ["CleanClearSnow"] = "Clear snow in designated snow-clearing areas.",
        ["CleanClearPollution"] = "Clear pollution and toxic wastepacks from the ground.",

        ["Research"] = "Conduct scientific research at a research bench.",
        ["GroundPenetratingScan"] = "Operate a ground-penetrating scanner to find deposits.",
        ["LongRangeScan"] = "Operate a long-range mineral scanner.",
        ["Hack"] = "Hack ancient terminals and structures.",
        ["StudyInteract"] = "Study anomalous entities and structures.",
        ["StudyArchotechStructures"] = "Study archotech structures.",
        ["CreateXenogerm"] = "Assemble a xenogerm from genepacks."
    };

    /// <summary>Short 1-line clarifications ONLY for similar or easily confused subtasks.</summary>
    private static readonly Dictionary<string, string> ClarifyingHints = new(StringComparer.Ordinal)
    {
        // Rest
        ["PatientGoToBedEmergencyTreatment"] = "go to bed immediately for life-threatening bleeding or illness",
        ["PatientGoToBedTreatment"] = "go to bed for routine tending",
        ["PatientGoToBedRecuperate"] = "rest in bed to heal faster",

        // Doctor
        ["DoctorTendEmergency"] = "urgent tending for life-threatening injuries or illness",
        ["DoctorTendToHumanlikes"] = "routine tending of wounds and illnesses on humans",
        ["DoctorRescue"] = "carry a downed ally from the ground to a bed",

        // Warden
        ["FeedPrisoner"] = "hand-feed a bedridden prisoner",
        ["DeliverFoodToPrisoner"] = "bring meals to a mobile prisoner's cell",
        ["BottleFeedBaby"] = "feed baby with a bottle or baby food",

        // Animals
        ["TakeRoamingAnimalsToPen"] = "rope roaming animals back into a pen",
        ["TakeToPen"] = "lead new or unpenned animals into a pen",
        ["RebalanceAnimalsInPens"] = "move animals between pens according to pen filters",

        // Construction
        ["FixBrokenDownBuilding"] = "replace a broken component in a malfunctioning building",
        ["Repair"] = "restore hit points of a damaged structure",
        ["ConstructFinishFrames"] = "build an active frame once materials are delivered",
        ["ConstructDeliverResourcesToFrames"] = "deliver remaining materials to a frame in progress",
        ["ConstructDeliverResourcesToBlueprints"] = "deliver materials to a blueprint to start construction",
        ["DeconstructForBlueprint"] = "deconstruct old structures blocking a new blueprint",

        // Farming
        ["GrowerHarvest"] = "harvest ripe crops from growing zones",
        ["GrowerSow"] = "sow crops in growing zones",
        ["PlantSeed"] = "plant special seeds (such as Gauranlen or Polux trees)",
        ["PlantsCut"] = "chop designated trees and cut wild plants",

        // Hauling
        ["HaulGeneral"] = "carry loose items to stockpiles",
        ["HaulMerge"] = "merge partial item stacks in stockpiles",
        ["DeliverResourcesToFrames"] = "assist builders by hauling materials to frames",
        ["DeliverResourcesToBlueprints"] = "assist builders by hauling materials to blueprints",
        ["Refuel"] = "refuel generators, stoves, and torches",
        ["UnloadCarriers"] = "unload pack animals and carrier mechs"
    };
}
