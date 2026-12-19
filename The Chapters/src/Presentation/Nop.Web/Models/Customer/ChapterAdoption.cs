namespace Nop.Web.Models.Customer;

public static class ChapterAdoption
{
    public const string PledgeVersion = "2";
    public const string PledgeKeyPrefix = "TheChapters.AdoptionPledge.";
    internal static SemaphoreSlim SaveGate { get; } = new(1, 1);

    public static IReadOnlyList<AdoptableCat> Cats { get; } =
    [
        new("loulou", "Loulou", "لولو", "Domestic shorthair", "قصيرة الشعر", 4, "adoption-loulou.jpg",
            "A curious kitten who likes gentle play and quiet naps.", "بسّة فضولية بتحب اللعب الخفيف والقيلولة بمكان هادي."),
        new("misk", "Misk", "مسك", "Scottish Fold", "سكوتش فولد", 10, "adoption-misk.jpg",
            "A young cat who likes company and a calm corner of her own.", "بسّة صغيرة بتحب الرفقة وزاوية هادية إلها."),
        new("sukkar", "Sukkar", "سكّر", "Persian Chinchilla", "شانسيلا فارسية", 17, "adoption-sukkar.jpg",
            "A gentle cat who enjoys a soft brush and slow introductions.", "بسّة هادية بتحب التمشيط والتعارف بهدوء."),
        new("nour", "Nour", "نور", "Persian Chinchilla", "شانسيلا فارسية", 18, "chapter-cozy-days.jpg",
            "Nour likes window seats and a quiet home.", "نور بتحب تقعد عند الشباك وبتفضّل البيت الهادي."),
        new("toot", "Toot", "توت", "Scottish Fold", "سكوتش فولد", 8, "adoption-portraits.png",
            "Toot likes short play sessions and plenty of rest.", "توت بتحب تلعب شوي وبعدين تاخد قيلولة.", PortraitPosition: "top-left"),
        new("ghayma", "Ghayma", "غيمة", "Domestic shorthair", "قصيرة الشعر", 5, "adoption-portraits.png",
            "Ghayma is curious and likes to explore slowly.", "غيمة فضولية وبتحب تكتشف المكان على مهلها.", PortraitPosition: "top-right"),
        new("ward", "Ward", "ورد", "Persian Chinchilla", "شانسيلا فارسية", 7, "chapters-window-hero.jpg",
            "Ward loves a warm spot and watching the room.", "ورد بتحب القعدة بمكان دافي وتتفرّج حواليها."),
        new("nawa", "Nawa", "نوى", "Himalayan", "هيمالايا", 11, "chapter-forever-story.jpg",
            "Nawa warms up to people at her own pace.", "نوى بتحب تتعرّف عالناس على مهلها."),
        new("tamra", "Tamra", "تمرة", "Domestic shorthair", "قصيرة الشعر", 6, "adoption-portraits.png",
            "Tamra likes sunny afternoons and quiet company.", "تمرة بتحب شمس العصر والرفقة الهادية.", PortraitPosition: "bottom-right"),
        new("simsim", "Simsim", "سمسم", "Scottish Fold", "سكوتش فولد", 9, "chapter-growing-up.jpg",
            "Simsim likes to explore one little corner at a time.", "سمسم بتحب تستكشف كل زاوية شوي شوي.")
    ];

    public static string PledgeKey(string id) => PledgeKeyPrefix + id;

    public static string GetOath(bool arabic) => arabic
        ? "أقسم بالله العظيم أني رح أنتبه على البسة وأحطها بعيوني"
        : "I swear to take good care of this cat and keep her safe";

    public static bool MatchesOath(string oath, bool arabic)
        => oath.Length <= 180 && string.Equals(oath.Trim(), GetOath(arabic), StringComparison.Ordinal);

    public static IReadOnlyList<string> GetPledgeTerms(string version, bool arabic) => version switch
    {
        "2" => [GetOath(arabic)],
        "1" when arabic =>
        [
            "أوفّر لقطّتي بيت آمن، وأكل مناسب، ومي نظيفة كل يوم.",
            "أتأكد من رعايتها عند البيطري وقت الحاجة.",
            "أعاملها بلطف، وإذا ما قدرت أكمل رعايتها أرتّب إلها بيت آمن."
        ],
        "1" =>
        [
            "Provide a safe home, suitable food and clean water every day.",
            "Arrange veterinary care whenever needed.",
            "Treat her gently and arrange a safe home if I can no longer care for her."
        ],
        _ => []
    };

    public static string GetStatusLabel(AdoptionStatus status, bool arabic) => status switch
    {
        AdoptionStatus.Shipped => arabic ? "تم الشحن" : "Shipped",
        AdoptionStatus.Approved => arabic ? "تمت الموافقة" : "Approved",
        AdoptionStatus.Rejected => arabic ? "مرفوض" : "Rejected",
        _ => arabic ? "قيد المراجعة" : "Pending review"
    };
}
