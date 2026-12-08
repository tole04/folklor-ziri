namespace FolklorZiri.Api.Redis;

// Sva imena ključeva na jednom mestu – da nigde ne pogrešimo u kucanju
public static class Kljucevi
{
    public const string SeqFestival = "seq:festival";
    public const string Festivali = "festivali";
    public static string Festival(long id) => $"festival:{id}";
}