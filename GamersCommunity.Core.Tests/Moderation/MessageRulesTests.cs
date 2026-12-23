using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Moderation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace GamersCommunity.Core.Tests.Moderation;

public class MessageRulesTests
{
    private readonly IMessageRules _rules = Build();

    [Theory]
    [InlineData("quelle salope")]
    [InlineData("SALOPES !")]
    [InlineData("s4l0pe")]
    [InlineData("saloooope")]
    [InlineData("s a l o p e")]
    [InlineData("f.d.p")]
    [InlineData("Enculé, va")]
    [InlineData("va te   suicider")]
    [InlineData("suicide-toi")]
    [InlineData("what a niggggger")]
    [InlineData("ｓａｌｏｐｅ")]
    [InlineData("sal\u200Bope")]
    [InlineData("s\u0430l\u043Epe")] // Cyrillic а and о.
    [InlineData("nique ta sœur")]
    [InlineData("¡HIJO DE PUTA!")]
    [InlineData("Maricón")]
    [InlineData("filhos da puta")]
    [InlineData("du Hurensöhne")]
    [InlineData("so eine Mißgeburt")]
    [InlineData("pezzo di stronzo")]
    [InlineData("vuile hoer")]
    [InlineData("jebać Żydów")]
    [InlineData("spierdalaj")]
    [InlineData("SİKTİR")]
    [InlineData("amına koyayım")]
    [InlineData("Ты пидорас")]
    [InlineData("иди на.хуй, с у к а")]
    [InlineData("пид\u006F\u0070")] // Latin o and p.
    [InlineData("9a7ba")]
    [InlineData("نِيك يا شَرْمُوطَة")]
    public void Blocked_words_are_found_behind_their_disguises(string body) =>
        Assert.Equal("MESSAGE_BLOCKED_WORD", Refusal(body));

    [Theory]
    [InlineData("Tank LF 3 for heroic raid, 480+ ilvl")]
    [InlineData("Je suis en retard, on kill le boss à 21h30")]
    [InlineData("Rush PD puis IE, je bite pas la strat")]
    [InlineData("Je viens du Niger, serveur Hyjal")]
    [InlineData("On dispute la finale, réputation max")]
    [InlineData("LF1M DPS.Need rio 3k.Go")]
    [InlineData("Dispo ce soir.top ou jungle")]
    [InlineData("Go tank/heal ou dps/heal")]
    [InlineData("ilvl 480.5/489.2, v11.0/v11.1")]
    [InlineData("???")]
    [InlineData("Ищу гильдию")]
    [InlineData("Нужен хил на 10го, 3k рио, DPSов хватает")]
    [InlineData("Busco hermandad, caballero negro o cazador, hueso y huesos")]
    [InlineData("Procuro guilda kkkkk, tanque preto")]
    [InlineData("Hoer auf, ich suche eine Gilde, geht um 20 Uhr los")]
    [InlineData("Cerco gilda, la guerra di Troia, sale e pepe")]
    [InlineData("Ik zoek een guild, wil een kamer huren")]
    [InlineData("Szukam gildii, wciskam pedał, łódź")]
    [InlineData("AQ40 bu akşam, tank arıyorum, pic at")]
    [InlineData("أبحث عن نقابة الليلة")]
    [InlineData("On va mourir, suicide de groupe pour reset le boss")]
    public void Ordinary_messages_pass(string body) => Assert.Null(Refusal(body));

    [Theory]
    [InlineData("https://evil.example/free")]
    [InlineData("viens sur discord.gg/abcd")]
    [InlineData("www.gold4you.biz")]
    [InlineData("gold4you.com pas cher")]
    [InlineData("t.me/gold")]
    [InlineData("HTTPS://EVIL.COM")]
    [InlineData("https://wowhead.com@evil.com/")]
    [InlineData("https://evil.com/wowhead.com")]
    [InlineData("https://notwowhead.com")]
    [InlineData("https://www.wowhead.com/item=1 et evil.com")]
    public void Links_to_unknown_sites_are_refused(string body) => Assert.Equal("MESSAGE_LINK", Refusal(body));

    [Theory]
    [InlineData("https://www.wowhead.com/item=19019")]
    [InlineData("wowhead.com")]
    [InlineData("Mon profil : https://raider.io/characters/eu/hyjal/Ada.")]
    public void Links_to_allowed_sites_pass(string body) => Assert.Null(Refusal(body));

    [Fact]
    public void The_same_message_is_refused_even_dressed_up()
    {
        Assert.Equal("MESSAGE_REPEATED", Refusal("LF GUILD !!!", "lf guild"));
        Assert.Equal("MESSAGE_REPEATED", Refusal("???", "???"));
        Assert.Null(Refusal("???", "!!!"));
        Assert.Null(Refusal("lf guild tonight", "lf guild"));
        Assert.Equal(TimeSpan.FromHours(1), _rules.RepeatWindow);
    }

    [Fact]
    public void Settings_add_to_the_lists_of_the_code()
    {
        var rules = Build(
            ("MessageRules:BlockedWords:0", "Pokéball"),
            ("MessageRules:AllowedWords:0", "kys"),
            ("MessageRules:AllowedLinkHosts:0", "twitch.tv"),
            ("MessageRules:RepeatWindowMinutes", "5"),
            ("GameRegistration:FrontUrl", "https://gc.example/games/chess"));

        Assert.Equal("MESSAGE_BLOCKED_WORD", Refusal(rules, "une pokeball"));
        Assert.Equal("MESSAGE_BLOCKED_WORD", Refusal(rules, "salope"));
        Assert.Null(Refusal(rules, "kys"));
        Assert.Null(Refusal(rules, "https://twitch.tv/ada et https://wowhead.com"));
        Assert.Null(Refusal(rules, "ma guilde : https://gc.example/chess-arena/guilds/1"));
        Assert.Equal(TimeSpan.FromMinutes(5), rules.RepeatWindow);
    }

    private static IMessageRules Build(params (string Key, string Value)[] settings) => new ServiceCollection()
        .AddMessageRules(
            new ConfigurationBuilder()
                .AddInMemoryCollection(settings.ToDictionary(s => s.Key, s => (string?)s.Value))
                .Build(),
            "wowhead.com",
            "raider.io")
        .BuildServiceProvider()
        .GetRequiredService<IMessageRules>();

    private string? Refusal(string body, params string[] recent) => Refusal(_rules, body, recent);

    private static string? Refusal(IMessageRules rules, string body, params string[] recent) =>
        (Record.Exception(() => rules.EnsureAllowed(body, recent)) as BadRequestException)?.Code;
}
