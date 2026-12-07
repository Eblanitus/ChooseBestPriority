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

        // 1. Пожарный
        d["FightFires"] = Mk(MiniAnimArchetype.Firefight, "Тушение", Rd, AnimFlags.UrgentSpeed,
            effect: Tx("Things/Mote/FoamSpray/Foam_A"), effect2: M("FeedbackExtinguish"));

        // 2. Отдых
        d["PatientGoToBedEmergencyTreatment"] = Mk(MiniAnimArchetype.SelfGoToBed, "Срочно в койку", Rd, AnimFlags.UrgentSpeed,
            target: HospitalBed, before: Bleeding, after: MedicalRest);
        d["PatientGoToBedTreatment"] = Mk(MiniAnimArchetype.SelfGoToBed, "На перевязку", Am,
            target: HospitalBed, before: TendedNeed, after: TendedNeed);
        d["PatientGoToBedRecuperate"] = Mk(MiniAnimArchetype.SelfGoToBed, "Восстановление", Gr,
            target: WoodBed, effect: M("SleepZ"), after: TendedWell);

        // 3. Врач
        d["DoctorTendEmergency"] = Mk(Visit, "Срочная помощь", Rd, AnimFlags.UrgentSpeed | Bar,
            target: HospitalBed, carryIn: Med, effect: Cross, before: Bleeding, after: BandageWell, actor: Ally);
        d["DoctorTendToSelfEmergency"] = Mk(MiniAnimArchetype.TendSelf, "Самопомощь!", Rd, AnimFlags.UrgentSpeed | Bar,
            carryIn: Med, effect: Cross, before: Bleeding, after: BandageWell);
        d["DoctorTendToSelf"] = Mk(MiniAnimArchetype.TendSelf, "Самолечение", Gr, Bar,
            carryIn: Herbal, effect: Cross, before: TendedNeed, after: TendedWell);
        d["DoctorRescue"] = Mk(Carry, "Спасение", Rd,
            AnimFlags.SecondaryStartsDowned | AnimFlags.SecondaryStartsOnLeft | AnimFlags.UrgentSpeed,
            target: HospitalBed, before: M("IncapIcon"), after: MedicalRest, actor: Ally);
        d["DoctorTendToHumanlikes"] = Mk(Visit, "Лечение", Gr, Bar,
            target: HospitalBed, carryIn: Med, effect: Cross, before: TendedNeed, after: TendedWell, actor: Ally);
        d["DoctorFeedHumanlikes"] = Mk(Visit, "Кормление", Gr,
            target: HospitalBed, carryIn: Meal, effect: Heart, actor: Ally);
        d["FeedHemogen"] = Mk(Visit, "Гемоген", Rd,
            target: HospitalBed, carryIn: Th("HemogenPack", null, "MedicineIndustrial"), effect: Cross, actor: Ally);
        d["DoctorTendToAnimals"] = Mk(Stand, "Леч. животных", Gr, Bar,
            target: SleepSpot, carryIn: Herbal, effect: Cross, before: Bleeding, after: TendedWell, actor: SecondaryActorKind.AnimalMuffalo);
        d["DoctorFeedAnimals"] = Mk(Stand, "Корм. животных", Gr,
            target: SleepSpot, carryIn: Rice, effect: Heart, actor: SecondaryActorKind.AnimalMuffalo);
        d["DoBillsMedicalHumanOperation"] = Mk(Visit, "Операция", Bl, Bar,
            target: HospitalBed, carryIn: Med, effect: Cross, before: Ui("SurgicalInspection") with { FallbackTex = "UI/Commands/AsMedical" },
            after: TendedWell, actor: Ally);
        d["DoBillsMedicalAnimalOperation"] = Mk(Stand, "Опер. животным", Bl, Bar,
            target: SleepSpot, carryIn: Med, effect: Cross, before: Cmd("AsMedical"), after: TendedWell, actor: SecondaryActorKind.AnimalCow);
        d["TakeToBedToOperate"] = Mk(Carry, "На операцию", Bl, AnimFlags.SecondaryStartsOnLeft,
            target: HospitalBed, after: Cmd("AsMedical"), actor: Ally);
        d["VisitSickPawn"] = Mk(Visit, "Навестить", Bl,
            target: HospitalBed, effect: Tx("Things/Mote/SpeechSymbols/KindWords"), after: Heart, actor: Ally);
        d["DoctorTendToEntities"] = Mk(Stand, "Леч. аномалий", Am, Bar,
            target: HoldingPlatform, carryIn: Med, effect: Cross, before: Bleeding, after: TendedWell, actor: SecondaryActorKind.Entity);
        d["ExtractBioferrite"] = Mk(Stand, "Биоферрит", Am, Bar,
            target: HoldingPlatform, carryOut: Th("Bioferrite", null, "Steel"),
            effect: Tx("Things/Mote/HoraxianSpark", "Things/Mote/SparkThrown"), actor: SecondaryActorKind.Entity);

        // 4. Староста
        d["BringBabyToSafety"] = Mk(Carry, "В безопасность", Am, AnimFlags.SecondaryStartsOnLeft | AnimFlags.UrgentSpeed,
            target: Crib, before: Cmd("TempLower"), after: Heart, actor: SecondaryActorKind.Baby);
        d["BreastfeedBaby"] = Mk(Visit, "Кормление", Gr,
            target: Crib, effect: Heart, actor: SecondaryActorKind.Baby);
        d["BottleFeedBaby"] = Mk(Visit, "Из бутылочки", Gr,
            target: Crib, carryIn: Th("BabyFood", null, "Milk"), effect: Heart, actor: SecondaryActorKind.Baby);
        d["CarryToBreastfeed"] = Mk(Carry, "К матери", Gr, AnimFlags.SecondaryStartsOnLeft,
            target: WoodBed, after: Heart, actor: SecondaryActorKind.Baby);
        d["PlayWithBaby"] = Mk(Visit, "Игра с малышом", Bl,
            target: Th("ToyBox", null, "Crib"), effect: M("MusicNote"), after: Heart, actor: SecondaryActorKind.Baby);
        d["ChildcarerTeach"] = Mk(Stand, "Обучение", Bl, Bar,
            target: Th("SchoolDesk", "WoodLog", "SimpleResearchBench"), effect: M("ResearchPage"), after: Heart, actor: SecondaryActorKind.Child);
        d["TakePrisonerToBed"] = Mk(Carry, "В камеру", Am, AnimFlags.SecondaryStartsDowned | AnimFlags.SecondaryStartsOnLeft,
            target: WoodBed, before: Tx("UI/Icons/Prisoner"), after: Cmd("ForPrisoners"), actor: SecondaryActorKind.Prisoner);
        d["FeedPrisoner"] = Mk(Visit, "Корм. с рук", Am,
            target: WoodBed, carryIn: Meal, effect: Heart, before: Cmd("ForPrisoners"), actor: SecondaryActorKind.Prisoner);
        d["DeliverFoodToPrisoner"] = Mk(Deliver, "Еда в камеру", Am, AnimFlags.DropItemOnGround,
            carryIn: Meal, before: Cmd("ForPrisoners"), actor: SecondaryActorKind.Prisoner);
        d["DeliverHemogenToPrisoner"] = Mk(Deliver, "Гемоген плен.", Rd, AnimFlags.DropItemOnGround,
            carryIn: Th("HemogenPack", null, "MedicineIndustrial"), before: Cmd("ForPrisoners"), actor: SecondaryActorKind.Prisoner);
        d["ChatWithPrisoner"] = Mk(Stand, "Вербовка", Bl,
            effect: Tx("Things/Mote/SpeechSymbols/PrisonerRecruit"), before: Cmd("ForPrisoners"), actor: SecondaryActorKind.Prisoner);
        d["ConvertPrisoner"] = Mk(Stand, "Обращение", Bl,
            effect: Tx("Things/Mote/SpeechSymbols/BuildRapport"), before: Cmd("ForPrisoners"), actor: SecondaryActorKind.Prisoner);
        d["InterrogatePrisoner"] = Mk(Stand, "Допрос", Am,
            effect: Tx("Things/Mote/SpeechSymbols/ReduceWill"), before: Cmd("ForPrisoners"), actor: SecondaryActorKind.Prisoner);
        d["SuppressSlave"] = Mk(Stand, "Подавление", Am,
            effect: Tx("Things/Mote/SpeechSymbols/ReduceWill"), before: Cmd("ForSlaves"), actor: SecondaryActorKind.Slave);
        d["EnslavePrisoner"] = Mk(Stand, "Порабощение", Am,
            effect: Tx("Things/Mote/SpeechSymbols/ReduceWill"), before: Cmd("ForPrisoners"), after: Cmd("ForSlaves"),
            actor: SecondaryActorKind.Prisoner);
        d["ReleasePrisoner"] = Mk(MiniAnimArchetype.ReleaseActor, "Освободить", Gr,
            effect: Heart, before: Ovl("Locked"), actor: SecondaryActorKind.Prisoner);
        d["BasicReleasePrisoner"] = d["ReleasePrisoner"];
        d["EmancipateSlave"] = Mk(MiniAnimArchetype.ReleaseActor, "Освободить", Gr,
            effect: Heart, before: Cmd("ForSlaves"), actor: SecondaryActorKind.Slave);
        d["ImprisonSlave"] = Mk(Carry, "В заключение", Am, AnimFlags.SecondaryStartsOnLeft,
            target: WoodBed, before: Cmd("ForSlaves"), after: Cmd("ForPrisoners"), actor: SecondaryActorKind.Slave);
        d["DoExecution"] = Mk(Stand, "Казнь", Rd, AnimFlags.TargetFadesOut,
            carryIn: Sword, effect: M("FeedbackMelee"), after: Tx("Things/Mote/BattleSymbols/Skull"), actor: SecondaryActorKind.Prisoner);
        d["ExecuteGuiltyColonist"] = Mk(Stand, "Казнь", Rd, AnimFlags.TargetFadesOut,
            carryIn: Sword, effect: M("FeedbackMelee"), after: Tx("Things/Mote/BattleSymbols/Skull"), actor: Ally);
        d["ExecuteSlave"] = Mk(Stand, "Казнь", Rd, AnimFlags.TargetFadesOut,
            carryIn: Sword, effect: M("FeedbackMelee"), after: Tx("Things/Mote/BattleSymbols/Skull"), actor: SecondaryActorKind.Slave);
        d["ActivitySuppression"] = Mk(Stand, "Подавление", Am, Bar,
            target: HoldingPlatform, effect: Tx("Things/Mote/EnergyCrackleA", "Things/Mote/ElectricalSpark"), actor: SecondaryActorKind.Entity);
        d["ExecuteEntity"] = Mk(Stand, "Казнь сущн.", Rd, AnimFlags.TargetFadesOut,
            target: HoldingPlatform, carryIn: Sword, effect: M("FeedbackMelee"),
            after: Tx("Things/Mote/BattleSymbols/Skull"), actor: SecondaryActorKind.Entity);
        d["ReleaseEntity"] = Mk(MiniAnimArchetype.ReleaseActor, "Выпустить", Am,
            target: HoldingPlatform, before: Ovl("Locked"), actor: SecondaryActorKind.Entity);

        // 5. Животновод
        d["TakeRoamingAnimalsToPen"] = Mk(Rope, "Вернуть в загон", Gr,
            target: Pen, effect: Heart, before: Ovl("Rope"), actor: SecondaryActorKind.AnimalMuffalo);
        d["TakeToPen"] = Mk(Rope, "Отвести в загон", Gr,
            target: Pen, effect: Heart, before: Ovl("Rope"), actor: SecondaryActorKind.AnimalCow);
        d["RebalanceAnimalsInPens"] = Mk(Rope, "Перевод загонов", Bl, AnimFlags.TwoPens,
            target: Pen, before: Ovl("Rope"), actor: SecondaryActorKind.AnimalMuffalo);
        d["HandlingFeedPatientAnimals"] = Mk(Stand, "Корм. больных", Gr,
            target: SleepSpot, carryIn: Rice, effect: Heart, actor: SecondaryActorKind.AnimalCow);
        d["Milk"] = Mk(Take, "Дойка", Gr, Bar,
            carryOut: Th("Milk"), effect: M("AirPuff"), actor: SecondaryActorKind.AnimalCow);
        d["Shear"] = Mk(Take, "Стрижка", Gr, Bar,
            carryOut: Th("WoolMuffalo"), effect: Dust, actor: SecondaryActorKind.AnimalMuffalo);
        d["Slaughter"] = Mk(Stand, "Забой", Rd, AnimFlags.TargetFadesOut,
            carryIn: Sword, carryOut: Meat, effect: Blood, before: Des("Slaughter"), actor: SecondaryActorKind.AnimalCow);
        d["Tame"] = Mk(Stand, "Приручение", Gr,
            carryIn: Rice, effect: Tx("Things/Mote/SpeechSymbols/AnimalChat"), before: Des("Tame"), after: Heart,
            actor: SecondaryActorKind.AnimalDeer);
        d["Train"] = Mk(Stand, "Дрессировка", Bl,
            effect: Tx("Things/Mote/SpeechSymbols/TrainAttempt"), before: Ui("Trainables/Obedience"), after: Heart,
            actor: SecondaryActorKind.AnimalHusky);
        d["ReleaseToWild"] = Mk(MiniAnimArchetype.ReleaseActor, "На волю", Am,
            before: Des("ReleaseToTheWild"), actor: SecondaryActorKind.AnimalDeer);
        d["HunterHunt"] = Mk(MiniAnimArchetype.HuntRanged, "Охота", Rd,
            carryIn: Rifle, effect: Blood, before: Des("Hunt"), actor: SecondaryActorKind.AnimalDeer);
        d["Fish"] = Mk(MiniAnimArchetype.Fishing, "Рыбалка", Bl, Bar | AnimFlags.ShowWaterBackground,
            target: Tr("WaterShallow", "Terrain/Surfaces/WaterShallowRamp"),
            carryOut: Th("Fish_Salmon", null, "Fish_Bass", null), effect: M("Splash"));

        // 6. Повар
        d["DoBillsCook"] = Mk(Bench, "Готовка", Am, Bar,
            target: Th("ElectricStove"), carryIn: Rice, carryOut: Meal, effect: M("CookBit"), effect2: Smoke);
        d["DoBillsCookCampfire"] = Mk(Bench, "На костре", Am, Bar | AnimFlags.ShowFireOnTarget,
            target: Th("Campfire"), carryIn: Rice, carryOut: Meal, effect: Smoke);
        d["DoBillsButcherFlesh"] = Mk(Bench, "Разделка", Rd, Bar | AnimFlags.CarryInRotated,
            target: Th("TableButcher", "WoodLog"), carryIn: Tx("Things/Pawn/Animal/Deer/Deer_east"), carryOut: Meat, effect: Blood);
        d["DoBillsBrew"] = Mk(Bench, "Пивоварение", Am, Bar,
            target: Th("Brewery", "WoodLog"), carryIn: Rice, carryOut: Th("Wort", null, "Beer"), effect: Smoke);

        // 7. Строитель
        d["FixBrokenDownBuilding"] = Mk(Build, "Починка", Rd, Bar,
            target: Th("WoodFiredGenerator"), carryIn: Component, before: Ovl("BrokenDown"), effect: Electric);
        d["Repair"] = Mk(Build, "Ремонт", Am, Bar, target: Wall, effect: Spark);
        d["ConstructFinishFrames"] = Mk(Build, "Стройка", Gr, Bar | AnimFlags.TargetBecomesSolid,
            target: Blueprint, target2: Wall, effect: Spark);
        d["ConstructDeliverResourcesToFrames"] = Mk(Deliver, "Ресурсы в каркас", Bl, target: Blueprint, target2: Wall, carryIn: Steel);
        d["DeliverResourcesToFrames"] = d["ConstructDeliverResourcesToFrames"];
        d["ConstructDeliverResourcesToBlueprints"] = Mk(Deliver, "Ресурсы в чертёж", Bl, target: Blueprint, carryIn: Wood);
        d["DeliverResourcesToBlueprints"] = d["ConstructDeliverResourcesToBlueprints"];
        d["BuildRoofs"] = Mk(Build, "Крыша", Bl, Bar | AnimFlags.TargetBecomesSolid,
            target: Ovl("DiagonalStripesTile"), before: Des("BuildRoofArea"), effect: Dust);
        d["RemoveRoofs"] = Mk(Build, "Снос крыши", Am, Bar | AnimFlags.TargetFadesOut,
            target: Ovl("DiagonalStripesTile"), before: Des("NoRoofArea"), effect: Dust);
        d["Deconstruct"] = Mk(Build, "Разборка", Am, Bar | AnimFlags.TargetFadesOut,
            target: Wall, carryOut: Th("BlocksGranite", null, "Steel"), before: Des("Deconstruct"), effect: Dust);
        d["DeconstructForBlueprint"] = Mk(Build, "Расчистка", Am, Bar | AnimFlags.SwapToSecondaryTarget,
            target: Wall, target2: Blueprint, before: Des("Deconstruct"), effect: Dust);
        d["Uninstall"] = Mk(Build, "Демонтаж", Bl, Bar | AnimFlags.CarryTargetAway,
            target: WoodBed, before: Des("Uninstall"), effect: Dust);
        d["ConstructRemoveFloors"] = Mk(Build, "Снять пол", Am, Bar | AnimFlags.SwapToSecondaryTarget | AnimFlags.GroundStrip,
            target: Tx("Terrain/Surfaces/TileStone"), target2: Tx("Terrain/Surfaces/Soil"), before: Des("RemoveFloor"), effect: Dust);
        d["ConstructRemoveFoundations"] = Mk(Build, "Снять мост", Am,
            Bar | AnimFlags.SwapToSecondaryTarget | AnimFlags.GroundStrip,
            target: Tx("Terrain/Surfaces/Bridge_MenuIcon"), target2: Tr("WaterShallow", "Terrain/Surfaces/WaterShallowRamp"),
            before: Des("RemoveBridge"), effect: M("WoodBit"));
        d["ConstructSmoothFloors"] = Mk(Build, "Гладкий пол", Bl, Bar | AnimFlags.SwapToSecondaryTarget | AnimFlags.GroundStrip,
            target: Tx("Terrain/Surfaces/RoughStone"), target2: Tx("Terrain/Surfaces/SmoothStone"),
            before: Des("SmoothSurface"), effect: Dust);
        d["ConstructSmoothWalls"] = Mk(Build, "Гладкая стена", Bl, Bar | AnimFlags.SwapToSecondaryTarget,
            target: Th("ChunkGranite"), target2: Tx("Things/Building/Linked/Wall/RockSmooth_MenuIcon"),
            before: Des("SmoothSurface"), effect: Dust);
        d["FillIn"] = Mk(Build, "Засыпать", Am, Bar | AnimFlags.SwapToSecondaryTarget,
            target: Des("FillCrater"), target2: Tx("Terrain/Surfaces/Soil"), effect: Dust);

        // 8. Фермер
        d["GrowerHarvest"] = Mk(MiniAnimArchetype.WalkAcrossTiles, "Сбор урожая", Gr, AnimFlags.GroundStrip | AnimFlags.TargetFadesOut,
            target: Tx("Terrain/Surfaces/SoilRich"), target2: RicePlant, carryOut: Rice, effect: M("Harvest"));
        d["GrowerSow"] = Mk(MiniAnimArchetype.WalkAcrossTiles, "Посев", Gr, AnimFlags.GroundStrip | AnimFlags.TargetBecomesSolid,
            target: Tx("Terrain/Surfaces/SoilRich"), target2: RicePlant, effect: Dust);
        d["PlantSeed"] = Mk(Tree, "Посадка семян", Gr, AnimFlags.TargetBecomesSolid,
            target: TreeGauranlen, carryIn: Th("GauranlenSeed", null, "RawRice"), effect: M("Harvest"));
        d["Replant"] = Mk(Tree, "Пересадка", Gr, AnimFlags.TargetBecomesSolid,
            target: TreeOak, carryIn: Wood, before: Des("ReplantTree"), effect: Dust);
        d["ExtractTree"] = Mk(Tree, "Выкопать", Am, Bar | AnimFlags.CarryTargetAway,
            target: TreeOak, before: Des("ExtractTree"), effect: Dust);
        d["PlantsCut"] = Mk(Tree, "Вырубка", Am, Bar | AnimFlags.TargetFadesOut | AnimFlags.TargetShakes,
            target: TreeOak, carryOut: Wood, before: Des("HarvestWood"), effect: M("WoodBit"));
        d["PruneGauranlenTree"] = Mk(Tree, "Уход за древом", Gr, Bar,
            target: TreeGauranlen, effect: M("WoodBit"), effect2: M("Harvest"));

        // 9. Шахтёр
        d["Mine"] = Mk(MiniAnimArchetype.MineOrDrill, "Копка", Am, Bar | AnimFlags.TargetShakes | AnimFlags.TargetFadesOut,
            target: Rock, carryOut: Steel, before: Des("Mine"), effect: Spark, effect2: Dust);
        d["Drill"] = Mk(MiniAnimArchetype.MineOrDrill, "Глубинный бур", Am, Bar | AnimFlags.TargetShakes,
            target: Th("DeepDrill"), carryOut: Steel, effect: Dust, effect2: Spark);

        // 10. Ремесло
        d["RepairMech"] = Mk(Build, "Ремонт меха", Bl, Bar,
            target: Th("Mech_Constructoid", null, "Turret_MiniTurret"), before: Ovl("BrokenDown"), effect: Electric);
        d["DoBillsFabricationBench"] = Mk(Bench, "Сборка", Bl, Bar,
            target: Th("FabricationBench"), carryIn: Steel, carryOut: Component, effect: Spark);
        d["DoBillsMachiningTable"] = Mk(Bench, "Механика", Bl, Bar,
            target: Th("TableMachining"), carryIn: Steel, carryOut: Rifle, effect: Spark);
        d["DoBillsMakeWeapons"] = Mk(Bench, "Ковка", Am, Bar,
            target: Th("ElectricSmithy"), carryIn: Steel, carryOut: Sword, effect: Spark);
        d["DoBillsMakeApparel"] = Mk(Bench, "Пошив", Gr, Bar,
            target: Th("ElectricTailoringBench"), carryIn: Th("Cloth"), carryOut: Parka, effect: Dust);
        d["DoBillsProduceDrugs"] = Mk(Bench, "Синтез", Bl, Bar,
            target: Th("DrugLab"), carryIn: Rice, carryOut: Th("GoJuice", null, "SmokeleafJoint"), effect: Smoke);
        d["DoBillsRefinery"] = Mk(Bench, "Переработка", Am, Bar,
            target: Th("BiofuelRefinery"), carryIn: Wood, carryOut: Fuel, effect: Smoke);
        d["DoBillsMechGestator"] = Mk(Bench, "Гестатор", Bl, Bar,
            target: Th("MechGestator"), carryIn: Steel, carryOut: Th("Mech_Lifter", null, "ComponentIndustrial"), effect: Electric);
        d["DoBillsSubcoreEncoder"] = Mk(Bench, "Ядро меха", Bl, Bar,
            target: Th("SubcoreEncoder", null, "SubcoreSoftscanner"), carryIn: Steel, carryOut: Component, effect: Electric);
        d["DoBillsBioferriteShaper"] = Mk(Bench, "Биоферрит", Rd, Bar,
            target: Th("BioferriteShaper"), carryIn: Th("Bioferrite", null, "Steel"), carryOut: Sword,
            effect: Tx("Things/Mote/HoraxianSpark", "Things/Mote/SparkThrown"));
        d["DoBillsSerumCentrifuge"] = Mk(Bench, "Сыворотка", Am, Bar,
            target: Th("SerumCentrifuge"), carryIn: Th("Bioferrite", null, "Steel"), carryOut: Med, effect: Smoke);
        d["DoBillsSmelter"] = Mk(Bench, "Плавка", Am, Bar | AnimFlags.ShowFireOnTarget,
            target: Th("ElectricSmelter"), carryIn: Th("ChunkSlagSteel", null, "Steel"), carryOut: Steel, effect: Spark);
        d["DoBillsStonecut"] = Mk(Bench, "Камнетёс", Ne, Bar,
            target: Th("TableStonecutter", "WoodLog"), carryIn: Th("ChunkGranite"), carryOut: Th("BlocksGranite"), effect: Dust);
        d["DoBillsUseCraftingSpot"] = Mk(Bench, "Ремесло", Am, Bar,
            target: Th("CraftingSpot"), carryIn: Wood, carryOut: Th("Bow_Short", "WoodLog", "WoodLog"), effect: M("WoodBit"));
        d["DoBillsSculpt"] = Mk(Bench, "Скульптура", Bl, Bar,
            target: Th("TableSculpting", "WoodLog"), carryIn: Th("BlocksGranite"), carryOut: Th("SculptureSmall", "BlocksGranite"),
            effect: Dust);
        d["PaintBuilding"] = Mk(Build, "Покраска стен", Bl, Bar | AnimFlags.PaintEffect,
            target: Wall, carryIn: Th("Dye"), before: Des("Paint_Top"), effect: M("Paint"));
        d["PaintFloor"] = Mk(Build, "Покраска пола", Bl, Bar | AnimFlags.PaintEffect | AnimFlags.GroundStrip,
            target: Tx("Terrain/Surfaces/TileStone"), carryIn: Th("Dye"), before: Des("PaintFloor_Top"), effect: M("Paint"));
        d["RemovePaintBuilding"] = Mk(Build, "Смыть краску", Am, Bar | AnimFlags.PaintEffect | AnimFlags.RemoveOverlay,
            target: Wall, before: Des("RemovePaint"), effect: M("AirPuff"));
        d["RemovePaintFloor"] = Mk(Build, "Смыть с пола", Am,
            Bar | AnimFlags.PaintEffect | AnimFlags.RemoveOverlay | AnimFlags.GroundStrip,
            target: Tx("Terrain/Surfaces/TileStone"), before: Des("RemovePaint"), effect: M("AirPuff"));

        // 11. Носильщик
        d["Flick"] = Mk(MiniAnimArchetype.FlickOrToggle, "Переключатель", Am,
            target: Tx("Things/Building/Power/PowerSwitch_Off"), target2: Tx("Things/Building/Power/PowerSwitch"),
            before: Ovl("PowerOff"), effect: Electric);
        d["ChangeTreeMode"] = Mk(MiniAnimArchetype.FlickOrToggle, "Режим дриад", Gr,
            target: TreeGauranlen, effect: M("Meditate"));
        d["RearmTurrets"] = Mk(Deliver, "Перезарядка", Am, Bar,
            target: Th("Turret_MiniTurret"), carryIn: Steel, before: Ovl("OutOfFuel"));
        d["Refuel"] = Mk(Deliver, "Заправка", Am, Bar,
            target: Th("WoodFiredGenerator"), carryIn: Wood, before: Ovl("OutOfFuel"));
        d["TakeEntityToHoldingPlatform"] = Mk(Carry, "На платформу", Rd, AnimFlags.SecondaryStartsDowned | AnimFlags.SecondaryStartsOnLeft,
            target: HoldingPlatform, actor: SecondaryActorKind.Entity);
        d["TransferEntity"] = Mk(Carry, "Перенос сущн.", Am, AnimFlags.SecondaryStartsOnLeft,
            target: HoldingPlatform, actor: SecondaryActorKind.Entity);
        d["UnloadCarriers"] = Mk(Take, "Разгрузка", Bl, AnimFlags.ShowPackOnAnimal,
            carryOut: Steel, actor: SecondaryActorKind.AnimalMuffalo);
        d["HelpGatheringItemsForCaravan"] = Mk(Deliver, "В караван", Bl, AnimFlags.ShowPackOnAnimal,
            carryIn: Meal, before: Ui("ColonistBar/FormingCaravan"), actor: SecondaryActorKind.AnimalMuffalo);
        d["LoadTransporters"] = Mk(Deliver, "В капсулу", Bl,
            target: Tx("Things/Special/DropPod", "Things/Special/DropPod"), carryIn: Steel, before: Cmd("LoadTransporter"));
        d["HaulToPortal"] = Mk(Deliver, "Через портал", Bl, target: Cmd("EnterCave"), carryIn: Steel);
        d["CookFillHopper"] = Mk(Deliver, "В дозатор", Gr, target: Th("Hopper"), carryIn: Rice);
        d["HaulGeneral"] = Mk(Deliver, "На склад", Bl, target: Stockpile, carryIn: Steel);
        d["HaulMerge"] = Mk(MiniAnimArchetype.HaulMerge, "Объединение", Bl,
            target: Stockpile, carryIn: Steel, effect: M("Harvest"));
        d["Open"] = Mk(Take, "Открыть", Am,
            target: Th("Door", "Steel"), carryOut: Steel, before: Ovl("Locked"), effect: M("SparkFlash"));
        d["EjectFuel"] = Mk(Take, "Слив топлива", Am,
            target: Th("PodLauncher", null, "WoodFiredGenerator"), carryOut: Fuel, before: Des("EjectFuel"));
        d["HaulToBiosculpterPod"] = Mk(Deliver, "В биоскульптор", Bl, target: Th("BiosculpterPod"), carryIn: Rice);
        d["HaulToGeneBank"] = Mk(Deliver, "В банк генов", Bl, target: Th("GeneBank"), carryIn: Th("Genepack"));
        d["HaulToGrowthVat"] = Mk(Deliver, "В чан роста", Bl, target: Th("GrowthVat"), carryIn: Rice);
        d["CarryToGeneExtractor"] = Mk(Carry, "Экстрактор", Bl, AnimFlags.SecondaryStartsOnLeft,
            target: Th("GeneExtractor"), actor: Ally);
        d["CarryToGrowthVat"] = Mk(Carry, "В чан роста", Bl, AnimFlags.SecondaryStartsOnLeft,
            target: Th("GrowthVat"), actor: SecondaryActorKind.Baby);
        d["CarryToSubcoreScanner"] = Mk(Carry, "В сканер ядер", Bl, AnimFlags.SecondaryStartsOnLeft,
            target: Th("SubcoreSoftscanner"), actor: Ally);
        d["HaulMechsToCharger"] = Mk(Carry, "На зарядку", Bl, AnimFlags.SecondaryStartsOnLeft,
            target: Th("BasicRecharger"), after: Electric, actor: SecondaryActorKind.Mech);
        d["EmptyWasteContainer"] = Mk(Take, "Вынос отходов", Am,
            target: Th("BasicRecharger"), carryOut: Th("Wastepack"));
        d["HaulToWastepackAtomizer"] = Mk(Deliver, "В атомайзер", Gr,
            target: Th("WastepackAtomizer"), carryIn: Th("Wastepack"));
        d["HaulToCarrier"] = Mk(Deliver, "Ресурсы меху", Bl, carryIn: Steel, actor: SecondaryActorKind.Mech);
        d["HaulToSubcoreScanner"] = Mk(Deliver, "В сканер ядер", Bl, target: Th("SubcoreSoftscanner"), carryIn: Steel);
        d["TakeBioferriteOutOfHarvester"] = Mk(Take, "Сбор биофер.", Am,
            target: Th("BioferriteHarvester"), carryOut: Th("Bioferrite", null, "Steel"));
        d["EmptyEggBox"] = Mk(Take, "Сбор яиц", Gr, target: Th("EggBox"), carryOut: Th("EggChickenUnfertilized"));
        d["TakeBeerOutOfFermentingBarrel"] = Mk(Take, "Забрать пиво", Am,
            target: Th("FermentingBarrel"), carryOut: Th("Beer"));
        d["FillFermentingBarrel"] = Mk(Deliver, "Залить сусло", Am,
            target: Th("FermentingBarrel"), carryIn: Th("Wort", null, "RawRice"));
        d["Strip"] = Mk(MiniAnimArchetype.StripPawn, "Снять одежду", Am, Bar,
            carryOut: Parka, before: Des("Strip"), actor: Ally);
        d["HaulCorpses"] = Mk(Carry, "Перенос трупа", Ne, AnimFlags.SecondaryStartsDowned | AnimFlags.SecondaryStartsOnLeft,
            target: Th("Grave"), actor: SecondaryActorKind.Corpse);
        d["DoBillsCremate"] = Mk(Deliver, "Кремация", Rd, AnimFlags.ShowFireOnTarget | AnimFlags.CremateCorpse,
            target: Th("ElectricCrematorium"), effect: Smoke, actor: SecondaryActorKind.Corpse);
        d["DoBillsHaulCampfire"] = Mk(Deliver, "Сжигание", Rd, AnimFlags.ShowFireOnTarget,
            target: Th("Campfire"), carryIn: Parka, effect: Smoke);
        d["ExtractSkull"] = Mk(Take, "Извлечь череп", Rd, Bar,
            carryOut: Skull, before: Des("ExtractSkull"), actor: SecondaryActorKind.Corpse);
        d["EnterGeneExtractor"] = Mk(MiniAnimArchetype.SelfGoToBed, "В экстрактор", Bl,
            target: Th("GeneExtractor"), after: Cmd("LoadTransporter"));
        d["EnterGrowthVat"] = Mk(MiniAnimArchetype.SelfGoToBed, "В чан роста", Bl,
            target: Th("GrowthVat"), after: Heart);
        d["EnterSubcoreScanner"] = Mk(MiniAnimArchetype.SelfGoToBed, "В сканер ядер", Bl,
            target: Th("SubcoreSoftscanner"), after: Electric);

        // 12. Уборщик
        d["CleanFilth"] = Mk(MiniAnimArchetype.WalkAcrossTiles, "Уборка грязи", Bl, AnimFlags.TargetFadesOut,
            target: Th("Filth_Dirt", null, null, "Things/Filth/Grainy/GrainyA", 0xC85B4B41),
            target2: Th("Filth_Blood", null, null, "Things/Filth/PoolSoft/PoolSoftA", 0xDC9E1B1B),
            effect: M("AirPuff"));
        d["CleanClearSnow"] = Mk(MiniAnimArchetype.WalkAcrossTiles, "Расчистка снега", Bl, AnimFlags.TargetFadesOut,
            target: Tx("Other/Snow"), effect: M("ClearSnow"), effect2: M("SnowBit"));
        d["CleanClearPollution"] = Mk(MiniAnimArchetype.WalkAcrossTiles, "Очистка земли", Gr, AnimFlags.TargetFadesOut,
            target: Tx("Terrain/Surfaces/PollutionSoil", "Things/Filth/Grainy/GrainyA"),
            carryOut: Th("Wastepack"), effect: M("ToxicDamage"));

        // 13. Учёный
        d["Research"] = Mk(Bench, "Исследование", Bl, Bar,
            target: Th("SimpleResearchBench"), effect: M("ResearchPage"));
        d["GroundPenetratingScan"] = Mk(Bench, "Геосканер", Bl, Bar | AnimFlags.RadarPulse,
            target: Th("GroundPenetratingScanner"), effect: M("SemiSoftRingWhite"));
        d["LongRangeScan"] = Mk(Bench, "Дальний сканер", Bl, Bar | AnimFlags.RadarPulse,
            target: Th("LongRangeMineralScanner"), effect: M("SemiSoftRingWhite"));
        d["Hack"] = Mk(Bench, "Взлом", Bl, Bar,
            target: Th("HiTechResearchBench"), before: Cmd("Hack"), effect: Electric);
        d["StudyInteract"] = Mk(Bench, "Изучение", Bl, Bar,
            target: Th("VoidMonolith", null, "SimpleResearchBench"), before: Des("Study"),
            effect: M("ResearchPage"), effect2: Tx("Things/Mote/HoraxianSpark", "Things/Mote/SparkThrown"));
        d["StudyArchotechStructures"] = Mk(Bench, "Архотех", Bl, Bar,
            target: Th("VoidMonolith", null, "SimpleResearchBench"), before: Des("Study"), effect: M("ResearchPage"));
        d["CreateXenogerm"] = Mk(Bench, "Ксеногерм", Bl, Bar,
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
            return Mk(Bench, "Работа", Bl, Bar,
                target: Th(billGiver!, null, "SimpleResearchBench"), carryIn: Steel, carryOut: Component, effect: Spark);
        }
        if (Has(all, "Firefight", "FightFire") || wt == "Firefighter")
            return Mk(MiniAnimArchetype.Firefight, "Тушение", Rd, effect: Tx("Things/Mote/FoamSpray/Foam_A"), effect2: M("FeedbackExtinguish"));
        if (Has(all, "Rescue", "CarryTo", "TakeToBed", "TakePrisoner"))
            return Mk(Carry, "Перенос", Am, AnimFlags.SecondaryStartsOnLeft, target: HospitalBed, actor: Ally);
        if (Has(all, "GoToBed", "Cryptosleep", "EnterPod"))
            return Mk(MiniAnimArchetype.SelfGoToBed, "В койку", Gr, target: HospitalBed, after: MedicalRest);
        if (Has(all, "Tend", "FeedPatient", "Surgery", "Operat") || wt == "Doctor")
            return Mk(Visit, "Лечение", Gr, Bar, target: HospitalBed, carryIn: Med, effect: Cross, before: Bleeding, after: TendedWell, actor: Ally);
        if (Has(all, "Prisoner", "Warden", "Slave", "Interrogat", "Chat") || wt == "Warden")
            return Mk(Stand, "Работа с пленными", Am, effect: Tx("Things/Mote/SpeechSymbols/ReduceWill"),
                before: Cmd("ForPrisoners"), actor: SecondaryActorKind.Prisoner);
        if (Has(all, "Baby", "Child", "Breastfeed") || wt == "Childcare")
            return Mk(Visit, "Уход за детьми", Gr, target: Crib, effect: Heart, actor: SecondaryActorKind.Baby);
        if (Has(all, "Hunt"))
            return Mk(MiniAnimArchetype.HuntRanged, "Охота", Rd, carryIn: Rifle, effect: Blood, actor: SecondaryActorKind.AnimalDeer);
        if (Has(all, "Fish"))
            return Mk(MiniAnimArchetype.Fishing, "Рыбалка", Bl, Bar | AnimFlags.ShowWaterBackground,
                target: Tr("WaterShallow", "Terrain/Surfaces/WaterShallowRamp"), effect: M("Splash"));
        if (Has(all, "Pen", "Tame", "Train", "Milk", "Shear", "Slaughter", "Animal") || wt == "Handling")
            return Mk(Rope, "Животные", Gr, target: Pen, effect: Heart, before: Ovl("Rope"), actor: SecondaryActorKind.AnimalCow);
        if (Has(all, "Grower", "Harvest", "Sow") || wt == "Growing")
            return Mk(MiniAnimArchetype.WalkAcrossTiles, "Посев/сбор", Gr, AnimFlags.GroundStrip | AnimFlags.TargetBecomesSolid,
                target: Tx("Terrain/Surfaces/SoilRich"), target2: RicePlant, effect: Dust);
        if (Has(all, "Plant", "Tree", "Cut", "Prune") || wt == "PlantCutting")
            return Mk(Tree, "Работа с растениями", Am, Bar | AnimFlags.TargetFadesOut, target: TreeOak, carryOut: Wood, effect: M("WoodBit"));
        if (Has(all, "Mine", "Drill") || wt == "Mining")
            return Mk(MiniAnimArchetype.MineOrDrill, "Копка", Am, Bar | AnimFlags.TargetShakes | AnimFlags.TargetFadesOut,
                target: Rock, carryOut: Steel, effect: Spark, effect2: Dust);
        if (Has(all, "Clean") || wt == "Cleaning")
            return Mk(MiniAnimArchetype.WalkAcrossTiles, "Уборка", Bl, AnimFlags.TargetFadesOut,
                target: Th("Filth_Dirt"), target2: Th("Filth_Blood"), effect: M("AirPuff"));
        if (Has(all, "Strip"))
            return Mk(MiniAnimArchetype.StripPawn, "Снять одежду", Am, Bar, carryOut: Parka, actor: Ally);
        if (Has(all, "Corpse", "Bury", "Cremat"))
            return Mk(Carry, "Перенос трупа", Ne, AnimFlags.SecondaryStartsDowned | AnimFlags.SecondaryStartsOnLeft,
                target: Th("Grave"), actor: SecondaryActorKind.Corpse);
        if (Has(all, "Flick", "Switch", "Toggle"))
            return Mk(MiniAnimArchetype.FlickOrToggle, "Переключатель", Am,
                target: Tx("Things/Building/Power/PowerSwitch_Off"), target2: Tx("Things/Building/Power/PowerSwitch"), effect: Electric);
        if (Has(all, "Research", "Study", "Hack", "Scan") || wt == "Research" || wt == "DarkStudy")
            return Mk(Bench, "Исследование", Bl, Bar, target: Th("SimpleResearchBench"), effect: M("ResearchPage"));
        if (Has(all, "Cook", "Brew", "Butcher") || wt == "Cooking")
            return Mk(Bench, "Готовка", Am, Bar, target: Th("ElectricStove"), carryIn: Rice, carryOut: Meal, effect: M("CookBit"), effect2: Smoke);
        if (Has(all, "DoBill", "Craft", "Smith", "Tailor", "Sculpt") || wt is "Crafting" or "Smithing" or "Tailoring" or "Art")
            return Mk(Bench, "Изготовление", Bl, Bar, target: Th("TableMachining"), carryIn: Steel, carryOut: Component, effect: Spark);
        if (Has(all, "Paint"))
            return Mk(Build, "Покраска", Bl, Bar | AnimFlags.PaintEffect, target: Wall, carryIn: Th("Dye"), effect: M("Paint"));
        if (Has(all, "Construct", "Repair", "Build", "Deconstruct", "Smooth", "Roof", "Uninstall", "Fix") || wt == "Construction")
            return Mk(Build, "Строительство", Am, Bar | AnimFlags.TargetBecomesSolid,
                target: Blueprint, target2: Wall, effect: Spark);
        if (Has(all, "Take", "Empty", "Unload", "Extract", "Open", "Eject"))
            return Mk(Take, "Забрать", Am, carryOut: Steel);
        if (Has(all, "Refuel", "Rearm", "Reload", "Fill", "Load"))
            return Mk(Deliver, "Заправка", Am, Bar, target: Th("WoodFiredGenerator"), carryIn: Wood, before: Ovl("OutOfFuel"));
        return Mk(Deliver, "Задача", Bl, target: Stockpile, carryIn: Steel);
    }

    // ---- Russian text -------------------------------------------------------

    public static string? GetKnownDescription(string defName) =>
        KnownDescriptions.TryGetValue(defName, out var s) ? s : null;

    public static string? GetClarifyingHint(string defName) =>
        ClarifyingHints.TryGetValue(defName, out var s) ? s : null;

    private static readonly Dictionary<string, string> KnownDescriptions = new(StringComparer.Ordinal)
    {
        ["FightFires"] = "Тушение открытого огня на карте и на горящих поселенцах.",
        ["PatientGoToBedEmergencyTreatment"] = "Немедленно лечь в койку при угрозе жизни: кровотечение, тяжёлая болезнь.",
        ["PatientGoToBedTreatment"] = "Лечь в койку, когда поселенцу нужна обычная перевязка.",
        ["PatientGoToBedRecuperate"] = "Отлёживаться в койке ради ускоренного заживления.",
        ["DoctorTendEmergency"] = "Срочная перевязка пациентов, которым грозит смерть.",
        ["DoctorTendToSelfEmergency"] = "Экстренная перевязка самого себя при угрозе жизни.",
        ["DoctorTendToSelf"] = "Обычное лечение собственных ран и болезней.",
        ["DoctorRescue"] = "Перенести сбитого союзника с земли в кровать.",
        ["DoctorTendToHumanlikes"] = "Плановое лечение ран и болезней у поселенцев и гостей.",
        ["DoctorFeedHumanlikes"] = "Кормление лежачих пациентов, которые не могут есть сами.",
        ["FeedHemogen"] = "Ввести пациенту пакет гемогена.",
        ["DoctorTendToAnimals"] = "Лечение раненых и больных животных колонии.",
        ["DoctorFeedAnimals"] = "Кормление больных и раненых животных.",
        ["DoBillsMedicalHumanOperation"] = "Хирургические операции и имплантация на людях.",
        ["DoBillsMedicalAnimalOperation"] = "Хирургические операции на животных.",
        ["TakeToBedToOperate"] = "Отнести пациента в койку, где назначена операция.",
        ["VisitSickPawn"] = "Навестить больного, чтобы поднять ему настроение.",
        ["DoctorTendToEntities"] = "Лечение удерживаемых аномальных сущностей.",
        ["ExtractBioferrite"] = "Извлечение биоферрита из удерживаемых сущностей.",

        ["BringBabyToSafety"] = "Унести малыша в место с безопасной температурой.",
        ["BreastfeedBaby"] = "Грудное кормление малыша.",
        ["BottleFeedBaby"] = "Кормление малыша из бутылочки детским питанием.",
        ["CarryToBreastfeed"] = "Отнести голодного малыша к матери.",
        ["PlayWithBaby"] = "Игры с малышом на радость и развитие.",
        ["ChildcarerTeach"] = "Обучение ребёнка за школьной партой.",
        ["TakePrisonerToBed"] = "Отнести сбитого пленника в койку.",
        ["FeedPrisoner"] = "Покормить лежачего пленника с рук.",
        ["DeliverFoodToPrisoner"] = "Принести еду в камеру ходячему пленнику.",
        ["DeliverHemogenToPrisoner"] = "Принести гемоген пленнику, которому он нужен.",
        ["ChatWithPrisoner"] = "Беседа с пленником: вербовка или смягчение сопротивления.",
        ["ConvertPrisoner"] = "Обращение пленника в идеологию колонии.",
        ["InterrogatePrisoner"] = "Допрос пленника для выяснения его личности.",
        ["SuppressSlave"] = "Подавление воли раба, чтобы предотвратить бунт.",
        ["EnslavePrisoner"] = "Превращение пленника в раба.",
        ["ReleasePrisoner"] = "Выпустить пленника на свободу.",
        ["BasicReleasePrisoner"] = "Выпустить пленника на свободу.",
        ["EmancipateSlave"] = "Освободить раба.",
        ["ImprisonSlave"] = "Отнести раба в камеру и сделать его пленником.",
        ["DoExecution"] = "Казнь пленника.",
        ["ExecuteGuiltyColonist"] = "Казнь провинившегося поселенца.",
        ["ExecuteSlave"] = "Казнь раба.",
        ["ActivitySuppression"] = "Подавление активности удерживаемой сущности.",
        ["ExecuteEntity"] = "Уничтожение удерживаемой сущности.",
        ["ReleaseEntity"] = "Выпустить удерживаемую сущность с платформы.",

        ["TakeRoamingAnimalsToPen"] = "Поймать убежавших животных и вернуть в загон.",
        ["TakeToPen"] = "Отвести животных в назначенный загон.",
        ["RebalanceAnimalsInPens"] = "Перевести животных из загона в загон по настройкам.",
        ["HandlingFeedPatientAnimals"] = "Накормить лежащих больных животных.",
        ["Milk"] = "Дойка молочных животных.",
        ["Shear"] = "Стрижка шерстяных животных.",
        ["Slaughter"] = "Забой животных, отмеченных на убой.",
        ["Tame"] = "Приручение диких животных.",
        ["Train"] = "Дрессировка прирученных животных.",
        ["ReleaseToWild"] = "Выпустить животное на волю.",
        ["HunterHunt"] = "Охота на диких животных.",
        ["Fish"] = "Рыбалка на водоёмах.",

        ["DoBillsCook"] = "Приготовление блюд на плите по заказам.",
        ["DoBillsCookCampfire"] = "Приготовление блюд на костре по заказам.",
        ["DoBillsButcherFlesh"] = "Разделка туш на мясо и кожу.",
        ["DoBillsBrew"] = "Варка сусла и напитков.",

        ["FixBrokenDownBuilding"] = "Заменить сгоревший компонент в сломанном механизме.",
        ["Repair"] = "Восстановить прочность повреждённой постройки.",
        ["ConstructFinishFrames"] = "Достроить уже заложенный каркас, когда ресурсы принесены.",
        ["ConstructDeliverResourcesToFrames"] = "Донести недостающие ресурсы в начатый каркас.",
        ["DeliverResourcesToFrames"] = "Помощь строителям: донести ресурсы до каркаса.",
        ["ConstructDeliverResourcesToBlueprints"] = "Принести ресурсы на чертёж для начала стройки.",
        ["DeliverResourcesToBlueprints"] = "Помощь строителям: принести ресурсы на чертёж.",
        ["BuildRoofs"] = "Строительство крыши над отмеченной областью.",
        ["RemoveRoofs"] = "Снос крыши над отмеченной областью.",
        ["Deconstruct"] = "Разборка построек с возвратом части ресурсов.",
        ["DeconstructForBlueprint"] = "Разобрать старое, что мешает новому чертежу.",
        ["Uninstall"] = "Демонтаж постройки для переноса на другое место.",
        ["ConstructRemoveFloors"] = "Снятие напольного покрытия.",
        ["ConstructRemoveFoundations"] = "Снятие мостов и фундаментов.",
        ["ConstructSmoothFloors"] = "Сглаживание каменного пола.",
        ["ConstructSmoothWalls"] = "Сглаживание необработанных каменных стен.",
        ["FillIn"] = "Засыпка ям и воронок землёй.",

        ["GrowerHarvest"] = "Сбор созревшего урожая с грядок.",
        ["GrowerSow"] = "Посев культур на грядках.",
        ["PlantSeed"] = "Посадка особых семян, например деревьев гауранлена.",
        ["Replant"] = "Пересадка срубленного дерева.",
        ["ExtractTree"] = "Выкапывание деревьев с корнем для пересадки.",
        ["PlantsCut"] = "Вырубка деревьев и срезка диких растений.",
        ["PruneGauranlenTree"] = "Уход за деревом гауранлена, чтобы укрепить связь с дриадами.",

        ["Mine"] = "Добыча руды и прокладка туннелей в породе.",
        ["Drill"] = "Работа на глубинном буре.",

        ["RepairMech"] = "Ремонт повреждённых механоидов.",
        ["DoBillsFabricationBench"] = "Сборка сложных изделий на фабрикаторе.",
        ["DoBillsMachiningTable"] = "Изготовление оружия и деталей на станке.",
        ["DoBillsMakeWeapons"] = "Ковка оружия на кузнице.",
        ["DoBillsMakeApparel"] = "Пошив одежды на швейном столе.",
        ["DoBillsProduceDrugs"] = "Синтез препаратов в лаборатории.",
        ["DoBillsRefinery"] = "Переработка биотоплива на заводе.",
        ["DoBillsMechGestator"] = "Выращивание механоидов в гестаторе.",
        ["DoBillsSubcoreEncoder"] = "Кодирование ядер механоидов.",
        ["DoBillsBioferriteShaper"] = "Изготовление предметов из биоферрита.",
        ["DoBillsSerumCentrifuge"] = "Приготовление сывороток в лаборатории.",
        ["DoBillsSmelter"] = "Переплавка предметов в печи.",
        ["DoBillsStonecut"] = "Обработка камня в блоки.",
        ["DoBillsUseCraftingSpot"] = "Простое ремесло на месте для крафта.",
        ["DoBillsSculpt"] = "Создание скульптур на столе скульптора.",
        ["PaintBuilding"] = "Покраска построек и стен.",
        ["PaintFloor"] = "Покраска пола.",
        ["RemovePaintBuilding"] = "Смыть краску с построек.",
        ["RemovePaintFloor"] = "Смыть краску с пола.",

        ["Flick"] = "Переключение рубильников и выключателей.",
        ["ChangeTreeMode"] = "Смена режима дриад у дерева гауранлена.",
        ["RearmTurrets"] = "Перезарядка турелей боеприпасами.",
        ["Refuel"] = "Заправка генераторов, печей и факелов топливом.",
        ["TakeEntityToHoldingPlatform"] = "Отнести пойманную сущность на платформу удержания.",
        ["TransferEntity"] = "Перенести удерживаемую сущность на другую платформу.",
        ["UnloadCarriers"] = "Разгрузка вьючных животных и механоидов.",
        ["HelpGatheringItemsForCaravan"] = "Погрузка вещей на вьючных животных каравана.",
        ["LoadTransporters"] = "Погрузка грузов в транспортные капсулы.",
        ["HaulToPortal"] = "Перенос предметов через портал.",
        ["CookFillHopper"] = "Заполнение дозаторов питательной пасты сырой едой.",
        ["HaulGeneral"] = "Обычный перенос вещей с земли на склады.",
        ["HaulMerge"] = "Объединение неполных стопок на складах.",
        ["Open"] = "Открыть контейнеры и забрать их содержимое.",
        ["EjectFuel"] = "Слив топлива из построек.",
        ["HaulToBiosculpterPod"] = "Доставка материалов в биоскульптор.",
        ["HaulToGeneBank"] = "Отнести генный пакет в банк генов.",
        ["HaulToGrowthVat"] = "Доставка питания в чан роста.",
        ["CarryToGeneExtractor"] = "Отнести человека в экстрактор генов.",
        ["CarryToGrowthVat"] = "Отнести ребёнка в чан роста.",
        ["CarryToSubcoreScanner"] = "Отнести человека в сканер ядер.",
        ["HaulMechsToCharger"] = "Отвести разряженных механоидов на зарядку.",
        ["EmptyWasteContainer"] = "Вынос отходов из контейнеров.",
        ["HaulToWastepackAtomizer"] = "Доставка отходов в атомайзер.",
        ["HaulToCarrier"] = "Погрузка ресурсов на механоида-носильщика.",
        ["HaulToSubcoreScanner"] = "Доставка ресурсов в сканер ядер.",
        ["TakeBioferriteOutOfHarvester"] = "Забрать биоферрит из сборщика.",
        ["EmptyEggBox"] = "Собрать яйца из ящика, когда он полон.",
        ["TakeBeerOutOfFermentingBarrel"] = "Забрать готовое пиво из бочки.",
        ["FillFermentingBarrel"] = "Залить сусло в бродильную бочку.",
        ["Strip"] = "Снять одежду и снаряжение с пленных, раненых и трупов.",
        ["HaulCorpses"] = "Перенос трупов в могилы, крематорий или на склад.",
        ["DoBillsCremate"] = "Кремация трупов в крематории.",
        ["DoBillsHaulCampfire"] = "Сжигание вещей по заказу на костре.",
        ["ExtractSkull"] = "Извлечь череп из трупа.",
        ["EnterGeneExtractor"] = "Войти в экстрактор генов.",
        ["EnterGrowthVat"] = "Войти в чан роста.",
        ["EnterSubcoreScanner"] = "Войти в сканер ядер.",

        ["CleanFilth"] = "Уборка грязи, крови и мусора в домашней области.",
        ["CleanClearSnow"] = "Расчистка снега в зонах уборки.",
        ["CleanClearPollution"] = "Очистка земли от загрязнения и токсичных отходов.",

        ["Research"] = "Научные исследования за столом исследователя.",
        ["GroundPenetratingScan"] = "Работа на георадаре для поиска залежей.",
        ["LongRangeScan"] = "Работа на дальнем сканере минералов.",
        ["Hack"] = "Взлом древних систем и построек.",
        ["StudyInteract"] = "Изучение аномальных сущностей и построек.",
        ["StudyArchotechStructures"] = "Изучение архотех-структур.",
        ["CreateXenogerm"] = "Создание ксеногерма из генных пакетов."
    };

    /// <summary>Short 1-line clarifications ONLY for similar or easily confused subtasks.</summary>
    private static readonly Dictionary<string, string> ClarifyingHints = new(StringComparer.Ordinal)
    {
        // Отдых
        ["PatientGoToBedEmergencyTreatment"] = "лечь в кровать при угрозе жизни (кровотечение, тяжёлая болезнь)",
        ["PatientGoToBedTreatment"] = "лечь в кровать для обычной перевязки",
        ["PatientGoToBedRecuperate"] = "отлёживаться в кровати ради ускоренного заживления",

        // Врач
        ["DoctorTendEmergency"] = "экстренная перевязка при угрозе жизни",
        ["DoctorTendToHumanlikes"] = "обычное лечение ран и болезней у людей",
        ["DoctorRescue"] = "перенести сбитого союзника с земли в кровать",

        // Староста
        ["FeedPrisoner"] = "кормить лежачего пленника с рук",
        ["DeliverFoodToPrisoner"] = "просто принести еду в камеру ходячему пленнику",
        ["BottleFeedBaby"] = "кормление из бутылочки или смесью",

        // Животновод
        ["TakeRoamingAnimalsToPen"] = "вернуть сбежавших животных обратно в загон",
        ["TakeToPen"] = "отвести новых или непривязанных животных в загон",
        ["RebalanceAnimalsInPens"] = "перераспределить животных между загонами по фильтрам",

        // Строитель
        ["FixBrokenDownBuilding"] = "заменить сгоревший компонент в сломанном механизме",
        ["Repair"] = "восстановить прочность повреждённой постройки",
        ["ConstructFinishFrames"] = "возводить уже заложенный каркас (когда ресурсы принесены)",
        ["ConstructDeliverResourcesToFrames"] = "донести недостающие ресурсы в начатый каркас",
        ["ConstructDeliverResourcesToBlueprints"] = "принести ресурсы на чертёж для начала стройки",
        ["DeconstructForBlueprint"] = "разобрать старое, что мешает новому чертежу",

        // Фермер
        ["GrowerHarvest"] = "сбор созревшего урожая только с грядок",
        ["GrowerSow"] = "посадка обычных культур на грядках",
        ["PlantSeed"] = "посадка особых семян (например, деревьев гауранлен/поллукс)",
        ["PlantsCut"] = "рубка деревьев и срезка диких растений по приказу",

        // Носильщик
        ["HaulGeneral"] = "обычный перенос вещей с земли на склады",
        ["HaulMerge"] = "объединять неполные стопки на складах",
        ["DeliverResourcesToFrames"] = "помощь строителям: поднос ресурсов к стройке",
        ["DeliverResourcesToBlueprints"] = "помощь строителям: поднос ресурсов к стройке",
        ["Refuel"] = "заправка генераторов, печей и факелов",
        ["UnloadCarriers"] = "разгрузка вьючных животных и мехов"
    };
}
