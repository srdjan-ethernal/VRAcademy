public enum PpeProp
{
    Clipboard, Helmet, Toolbox, Glasses, Earmuffs, ProtectionKit,
    DamagedGoggles, Goggles, MarkedBin, StorageShelf, Workbench, RejectTray
}

public sealed class PpeStep
{
    public readonly string Title, SerbianTitle, Prompt, SerbianPrompt, Feedback, SerbianFeedback;
    public readonly string[] Choices, SerbianChoices;
    public readonly PpeProp[] Props;
    public readonly int CorrectMask, PickCount;

    public PpeStep(string title, string serbianTitle, string prompt, string serbianPrompt,
        string[] choices, string[] serbianChoices, PpeProp[] props, int correctMask,
        string feedback, string serbianFeedback, int pickCount = 1)
    {
        Title = title;
        SerbianTitle = serbianTitle;
        Prompt = prompt;
        SerbianPrompt = serbianPrompt;
        Choices = choices;
        SerbianChoices = serbianChoices;
        Props = props;
        CorrectMask = correctMask;
        PickCount = pickCount;
        Feedback = feedback;
        SerbianFeedback = serbianFeedback;
    }
}

public sealed class PpeAttempt
{
    public const int PassScore = 80;
    public int StepIndex { get; private set; }
    public int CorrectCount { get; private set; }
    public int Score => CorrectCount * 100 / Steps.Length;
    public bool Finished => StepIndex == Steps.Length;
    public bool Passed => Finished && Score >= PassScore;
    public int? Answer { get; private set; }
    public PpeStep Current => Finished ? null : Steps[StepIndex];

    public static int CountSelections(int mask)
    {
        var count = 0;
        for (var remaining = (uint)mask; remaining != 0; remaining &= remaining - 1) count++;
        return count;
    }

    public bool Submit(int mask)
    {
        if (Finished || Answer.HasValue || mask <= 0 || mask >= (1 << Current.Choices.Length)
            || CountSelections(mask) != Current.PickCount) return false;
        Answer = mask;
        if (mask == Current.CorrectMask) CorrectCount++;
        return true;
    }

    public bool Advance()
    {
        if (Finished || !Answer.HasValue) return false;
        StepIndex++;
        Answer = null;
        return true;
    }

    public static readonly PpeStep[] Steps =
    {
        new PpeStep("Briefing point", "Priprema za rad",
            "Your shift starts in bay B-04. The guarded machine can generate chips and noise. Check the work requirements before taking equipment.",
            "Pocinjes smenu u zoni B-04. Masina sa stitnikom moze da stvara opiljke i buku. Proveri zahteve pre preuzimanja opreme.",
            new[] { "Take a hard hat", "Open the risk assessment", "Take yesterday's kit" },
            new[] { "Uzmi slem", "Otvori procenu rizika", "Uzmi jucerasnju opremu" },
            new[] { PpeProp.Helmet, PpeProp.Clipboard, PpeProp.Toolbox }, 0b010,
            "The task assessment and site procedure identify residual hazards, controls and required PPE.",
            "Procena rizika i pravila radnog mesta odredjuju preostale opasnosti, mere i potrebnu opremu."),
        new PpeStep("Equipment issue", "Preuzimanje opreme",
            "Work order B-04 specifies approved eye and hearing protection for the residual risks. Collect both items from the equipment bench.",
            "Radni nalog B-04 trazi odobrenu zastitu za oci i sluh zbog preostalih rizika. Uzmi oba predmeta sa stola.",
            new[] { "Safety glasses", "Hard hat", "Hearing protectors" },
            new[] { "Zastitne naocare", "Slem", "Stitnici za sluh" },
            new[] { PpeProp.Glasses, PpeProp.Helmet, PpeProp.Earmuffs }, 0b101,
            "Collect both specified items. PPE does not replace guards or other controls.",
            "Uzmi obe propisane vrste zastite. Licna zastita ne zamenjuje stitnike ni druge mere.", pickCount: 2),
        new PpeStep("Inspection bench", "Pregled opreme",
            "Use the inspection bench to check the issued goggles up close. Decide whether this pair should leave the bench for use.",
            "Na stolu za pregled proveri izdate naocare izbliza. Odluci da li taj par sme da se koristi.",
            new[] { "Use the issued goggles", "Quarantine and replace", "Keep them as a spare" },
            new[] { "Koristi izdate naocare", "Izdvoji ih i uzmi zamenu", "Sacuvaj ih kao rezervu" },
            new[] { PpeProp.DamagedGoggles, PpeProp.RejectTray, PpeProp.Goggles }, 0b010,
            "The left lens is cracked. Do not use or recirculate damaged PPE. Report it and obtain an approved, intact replacement.",
            "Socivo je napuklo. Ne koristi i ne vracaj ostecenu opremu u upotrebu. Prijavi ostecenje i uzmi odobrenu zamenu."),
        new PpeStep("Entry checkpoint", "Kontrola pred ulazom",
            "At the yellow boundary, the hearing protection shifts when worn with the eye protection. The machine is stopped. Decide before entering.",
            "Na zutoj liniji primecujes da se stitnici za sluh pomeraju kada ih nosis sa naocarama. Masina stoji. Odluci pre ulaska.",
            new[] { "Stop and adjust or replace it", "Enter with loose equipment", "Remove the equipment that gets in the way" },
            new[] { "Stani i podesi ili zameni opremu", "Udji sa labavom opremom", "Skini opremu koja smeta" },
            new[] { PpeProp.ProtectionKit, PpeProp.Goggles, PpeProp.Earmuffs }, 0b001,
            "Confirm the fit and compatibility of all required PPE as instructed before entering. Ask for help if you cannot achieve a proper fit.",
            "Pre ulaska proveri prianjanje i kompatibilnost sve potrebne opreme prema uputstvu. Zatrazi pomoc ako oprema ne prianja."),
        new PpeStep("Equipment return", "Vracanje opreme",
            "Your shift in B-04 is finished. The reusable PPE is intact and not contaminated. After the required care, choose where it goes.",
            "Zavrsio si smenu u zoni B-04. Visekratna oprema je ispravna i nije kontaminirana. Nakon propisanog odrzavanja izaberi gde je odlazes.",
            new[] { "Leave it on the bench", "Return it to the designated storage", "Discard it with general waste" },
            new[] { "Ostavi je na klupi", "Vrati je u predvidjeno skladiste", "Baci je u komunalni otpad" },
            new[] { PpeProp.Workbench, PpeProp.StorageShelf, PpeProp.MarkedBin }, 0b010,
            "Remove, care for and store reusable PPE as instructed by the site and manufacturer. Follow separate procedures for damaged or contaminated equipment.",
            "Skini, odrzavaj i odlozi visekratnu opremu po uputstvu poslodavca i proizvodjaca. Za ostecenu ili kontaminiranu opremu vaze posebne procedure.")
    };
}
