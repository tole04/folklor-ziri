namespace FolklorZiri.Api.Redis;

public static class Kljucevi
{
    // Festivali
    public const string SeqFestival = "seq:festival";
    public const string Festivali = "festivali";
    public static string Festival(long id) => $"festival:{id}";

    // Kategorije
    public const string SeqKategorija = "seq:kategorija";
    public static string Kategorija(long id) => $"kategorija:{id}";
    public static string FestivalKategorije(long festivalId) => $"festival:{festivalId}:kategorije";

    // Ansambli
    public const string SeqAnsambl = "seq:ansambl";
    public const string Ansambli = "ansambli";
    public const string AnsambliPoNazivu = "ansambli:naziv";
    public static string Ansambl(long id) => $"ansambl:{id}";

    // Sudije
    public const string SeqSudija = "seq:sudija";
    public static string Sudija(long id) => $"sudija:{id}";
    public static string FestivalSudije(long festivalId) => $"festival:{festivalId}:sudije";
    public static string FestivalPredsednik(long festivalId) => $"festival:{festivalId}:predsednik";

    // Pristupni kodovi (sa TTL-om)
    public static string Kod(string kod) => $"kod:{kod}";
    public static string SudijaKod(long sudijaId) => $"sudija:{sudijaId}:kod";
}