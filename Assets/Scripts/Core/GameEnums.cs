namespace NaitikAndNitish.Core
{
    public enum GameState
    {
        MainMenu,
        Loading,
        FreeRoam,
        Job,
        Prison,
        HeistPlanning,
        HeistActive,
        HeistEscape,
        Ending,
        Paused
    }

    public enum CharacterType
    {
        Naitik,
        Nitish
    }

    public enum JobType
    {
        None,
        // Naitik jobs
        TaxiDriver,
        BuildingCleaner,
        SchoolTeacher,
        SchoolCleaner,
        SchoolStaff,
        Pickpocket,
        Burglar,
        // Nitish jobs (prison)
        KitchenDuty,
        TeachMinors,
        LibrarySort,
        Laundry,
        Snitch
    }

    public enum LocationType
    {
        OpenWorld,
        Bank,
        Prison,
        School,
        Temple,
        AmmuNation,
        House,
        Beach,
        Jungle,
        Interior
    }

    public enum SwipeDirection
{
    Left,
    Right,
    Up,
    Down
}

public enum EndingType
    {
        None,
        BoatEscape,
        CorruptOfficerDeal,
        StayInCity
    }

    public enum TimeOfDay
    {
        EarlyMorning,  // 4-6
        Morning,       // 6-10
        Midday,        // 10-14
        Afternoon,     // 14-18
        Evening,       // 18-22
        Night,         // 22-4
    }

    public enum WantedLevel
    {
        None = 0,
        Low = 1,      // Suspicious
        Medium = 2,   // Wanted
        High = 3,     // Hunted
        Critical = 4  // Manhunt
    }

    public enum InteractionType
    {
        None,
        Bed,          // Sleep / Pass time
        Sofa,         // Sit / Watch TV
        TV,           // Watch (mini-cutscene)
        Kitchen,      // Eat / Cook
        Door,         // Enter/Exit building
        JobBoard,     // Start job
        Shop,         // Buy equipment
        NPC,          // Dialogue
        Vehicle,      // Enter/Exit
        ATM,          // Bank account
        Vault,        // Heist
        Transformer,  // Heist
        Guard,        // Heist takedown
        Boat          // Escape
    }

    public enum StatType
    {
        Strength,
        Stealth,
        Intelligence,
        Driving,
        Charisma
    }

    public enum SkillType
    {
        // Naitik
        SilentTakedown,
        QuickHands,
        SilverTongue,
        LeadFoot,
        Ghost,
        // Nitish
        MasterChef,
        Professor,
        LawyerUp,
        InsideMan,
        GhostNitish
    }
}