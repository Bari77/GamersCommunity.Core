namespace GamersCommunity.Core.Moderation;

/// <summary>
/// Words refused in every public chat, in French and in English.
/// </summary>
/// <remarks>
/// Only whole words match, so a word belongs here only when it has no innocent meaning in either language or in
/// a game: <c>retard</c> means "late" in French, <c>pedale</c> is a pedal, <c>pd</c> is an item of League of Legends. Accents, capitals,
/// look-alike digits, spaced letters and the plural in <c>s</c> are handled by <see cref="MessageRules"/>.
/// </remarks>
public static class BlockedWords
{
    public static readonly IReadOnlyList<string> Default =
    [
        // Hatred of an origin, a religion, an orientation or a disability.
        "bamboula", "bicot", "bougnoul", "bougnoule", "negre", "negresse", "negro", "sale arabe", "sale juif",
        "sale noir", "youpin", "youtre", "nigger", "nigga", "kike", "wetback", "raghead", "sandnigger",
        "fiotte", "sale pede", "tarlouze", "tafiole", "gouinasse", "fag", "faggot", "tranny",
        "retarded",
        "heil hitler", "sieg heil", "white power", "gas the jews", "mort aux juifs", "mort aux arabes",

        // Calls to suicide.
        "kill yourself", "kys", "suicide toi", "va te suicider", "va te pendre",

        // Insults.
        "connard", "connasse", "encule", "enculee", "enfoire", "fdp", "fils de pute", "nique ta mere", "ntm",
        "pute", "putes", "salope", "ta gueule", "va te faire foutre",
        "bitch", "cunt", "motherfucker", "slut", "whore",

        // Sexual content.
        "blowjob", "gangbang", "hentai", "porn", "porno", "pornhub", "pedophile", "pedopornographie",
        "child porn", "onlyfans", "sexcam",
    ];
}
