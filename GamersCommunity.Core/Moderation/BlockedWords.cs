namespace GamersCommunity.Core.Moderation;

/// <summary>
/// Words refused in every public chat, whatever its language.
/// </summary>
/// <remarks>
/// <para>
/// Every message is checked against every language, and only whole words match. So a word belongs here only when it
/// is innocent in none of the languages below, nor in a game; otherwise list a longer expression that holds it. Left
/// out for that reason: <c>retard</c> ("late" in French), <c>pedale</c> (a pedal), <c>negro</c> (the colour in
/// Spanish), <c>troia</c> (Troy), <c>hoer</c> ("listen" in German without its umlaut), <c>pic</c> (a picture),
/// <c>huesos</c> (bones), <c>kkk</c> (laughter in Brazil), <c>pd</c> (an item of League of Legends) and <c>aq</c> (a
/// raid of World of Warcraft). <c>pute</c> and <c>fdp</c> stay in spite of a German bird and a German party: French
/// chats see them too often.
/// </para>
/// <para>
/// Accents, capitals, look-alike digits and letters, spaced letters and the plural in <c>s</c> are handled by
/// <see cref="MessageRules"/>. Other plurals and inflections are listed.
/// </para>
/// </remarks>
public static class BlockedWords
{
    public static readonly IReadOnlyList<string> Default =
    [
        // French: hatred of an origin, a religion, an orientation or a disability.
        "bamboula", "bicot", "bougnoul", "bougnoule", "chinetoque", "chintok", "crouille", "negre", "negresse",
        "negrillon", "niakoue", "sale negro", "sale arabe", "sale chinois", "sale gitan", "sale juif",
        "sale juive", "sale musulman", "sale musulmane", "sale noir", "sale noire", "youpin", "youpine",
        "youtre", "fiotte", "gouinasse", "sale gouine", "sale pede", "sale tapette", "tafiole", "tarlouze",
        "mort aux arabes", "mort aux juifs", "mort aux musulmans", "mort aux noirs", "mort aux pedes",
        "gazer les juifs", "hitler avait raison", "vive hitler",

        // French: calls to suicide.
        "suicide toi", "suicidez vous", "va te suicider", "va te pendre", "pends toi", "tue toi",
        "ouvre toi les veines",

        // French: insults.
        "connard", "connasse", "encule", "enculee", "enfoire", "enfoiree", "fdp", "fils de pute",
        "fils de putain", "fils de chien", "sale batard", "sale conne", "grognasse", "petasse", "poufiasse",
        "pouffiasse", "pute", "salopard", "salope", "trou du cul", "trouduc", "nique ta mere", "niquetamere",
        "nique ta race", "nique ta soeur", "nique tes morts", "ntm", "suce ma bite", "ta gueule",
        "te faire enculer", "te faire foutre", "vous faire foutre", "vtff",

        // French: sexual content.
        "fellation", "partouze", "plan cul", "plans cul", "pedophile", "pedophilie", "pedopornographie",
        "pedopornographique", "sodomie", "zoophile", "zoophilie",

        // English: hatred of an origin, a religion, an orientation or a disability.
        "beaner", "gook", "kike", "nigga", "nigger", "raghead", "sandnigger", "towelhead", "wetback", "fag",
        "faggot", "shemale", "trannies", "tranny", "fucking retard", "retarded", "gas the jews",
        "kill all jews", "hitler was right", "heil hitler", "sieg heil", "white power",

        // English: calls to suicide.
        "kill yourself", "kill your self", "kill urself", "kys", "hang yourself", "neck yourself",
        "end your life", "slit your wrists",

        // English: insults.
        "arsehole", "asshole", "bitch", "bitches", "cocksucker", "cunt", "dickhead", "fuck off", "fuck u",
        "fuck you", "fuck your mother", "fuck yourself", "motherfucker", "skank", "slut", "stfu", "twat",
        "wanker", "whore",

        // English: sexual content.
        "blowjob", "bukkake", "camgirl", "child porn", "creampie", "cumshot", "deepthroat", "dick pic",
        "dickpic", "dildo", "escort girl", "futanari", "gangbang", "handjob", "hentai", "lolicon", "milf",
        "nudes", "rape you", "raped", "rapist", "rimjob", "rule34", "sexcam", "shotacon", "porn", "porno",
        "brazzers", "chaturbate", "onlyfans", "pornhub", "redtube", "xhamster", "xnxx", "xvideos", "youporn",

        // Spanish.
        "maricon", "maricones", "moro de mierda", "negro de mierda", "sudaca", "cabron", "cabrona", "cabrones",
        "chinga tu madre", "comeme la polla", "chupame la polla", "concha de tu madre", "conchatumadre",
        "culero", "gilipollas", "hijueputa", "jueputa", "malparida", "malparido", "mamaguevo", "mamahuevo",
        "pendeja", "pendejo", "puta", "que te jodan", "vete a la mierda", "matate", "suicidate",
        "pornografia infantil",

        // Portuguese.
        "boiola", "preto de merda", "viado", "pau no cu", "tomar no cu", "vai se foder", "vai te foder",
        "vai se matar", "buceta",

        // German.
        "judensau", "judenschwein", "juden vergasen", "neger", "schwuchtel", "schwuchteln", "untermenschen",
        "arschloch", "arschlocher", "arschloecher", "du hure", "fick deine mutter", "fick dich", "fotze",
        "fotzen", "halt die fresse", "halt s maul", "halts maul", "hurensohn", "hurensohne", "hurensoehne",
        "missgeburt", "missgeburten", "nutte", "nutten", "schlampe", "schlampen", "spast", "spasti",
        "verpiss dich", "wichser", "wixxer", "bring dich um", "geh sterben", "hang dich auf", "haeng dich auf",
        "kinderporno", "kinderpornografie",

        // Italian.
        "frocio", "froci", "negro di merda", "ricchione", "ricchioni", "terrone", "terroni", "coglione",
        "coglioni", "figlio di puttana", "dio cane", "diocane", "porco dio", "porcodio", "porca madonna",
        "mignotta", "mignotte", "puttana", "puttane", "rottinculo", "stronza", "stronze", "stronzi", "stronzo",
        "testa di cazzo", "fanculo", "vaffanculo", "zoccola", "zoccole", "ucciditi", "pompini", "pompino",
        "pedopornografia",

        // Dutch.
        "kutmarokkaan", "kutmarokkanen", "nikker", "vuile flikker", "hoerenkind", "hoerenzoon", "kankerhoer",
        "kankerhond", "kankerlijer", "klootzak", "klootzakken", "kuthoer", "kutwijf", "teringlijer",
        "tyfuslijer", "vieze slet", "vuile hoer", "hang jezelf op", "maak jezelf af", "pleeg zelfmoord",

        // Polish.
        "ciota", "cioty", "czarnuch", "czarnuchy", "jebac zydow", "zydzi do gazu", "chuj", "chuje", "chuju",
        "cwel", "dziwka", "dziwki", "huj", "jebana", "jebany", "kurwa", "kurwo", "kurwy", "pierdol sie",
        "pizda", "skurwiel", "skurwysyn", "skurwysynu", "skurwysyny", "spierdalaj", "wypierdalaj", "powies sie",
        "zabij sie",

        // Turkish.
        "ibne", "ibneler", "amcik", "amina koyayim", "amina koydugum", "amina koyim", "amk", "gavat",
        "gotveren", "kahpe", "kaltak", "orospu", "orospucocugu", "pezevenk", "pic kurusu", "sikerim", "sikeyim",
        "sikik", "siktir", "surtuk", "yarak", "yarrak", "yavsak", "intihar et", "kendini oldur",

        // Russian, in Cyrillic and as typed on a Latin keyboard.
        "жид", "жиды", "кацап", "кацапы", "ниггер", "ниггеры", "педик", "педики", "пидар", "пидарас",
        "пидарасы", "пидор", "пидорас", "пидорасы", "пидоры", "хач", "хачи", "хохлы", "черножопые",
        "черножопый", "чурка", "чурки", "бляди", "блядь", "гандон", "гандоны", "долбоеб", "долбоебы", "еблан",
        "иди нахуй", "мразь", "мудак", "мудаки", "пизда", "пошел нахуй", "пошла нахуй", "сука", "суки", "сучка",
        "ублюдки", "ублюдок", "уебан", "уебок", "хуесос", "хуесосы", "хуй", "шлюха", "шлюхи", "повесься",
        "убей себя", "убейся", "детское порно", "педофил", "порно", "порнуха", "cyka", "dolboeb", "eblan",
        "idi nahui", "idi nahuy", "mudak", "pidaras", "pidor", "pidoras", "suka",

        // Arabic, in its own script and as typed in France.
        "القحبة", "الشرموطة", "شرموط", "شرموطة", "شرموطه", "قحبة", "قحبه", "كس اختك", "كس امك", "اقتل نفسك",
        "charmouta", "sharmouta", "sharmoota", "sharmuta", "kahba", "kehba", "qahba", "9ahba", "9a7ba",
        "l9ahba", "manyouk", "zamel", "din mok", "dinmok", "dine mok", "din yemak", "dine yemak", "kos omak",
        "kos omk", "kos ommak", "koss omak", "nik mok", "nik mouk", "nik omok", "nik ommak", "tabon mok",
        "tabonmok", "taboun mok",
    ];
}
