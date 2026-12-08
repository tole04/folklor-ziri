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
}