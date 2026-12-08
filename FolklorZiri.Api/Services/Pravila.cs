using FolklorZiri.Api.Models;
using FolklorZiri.Api.Redis;
using StackExchange.Redis;

namespace FolklorZiri.Api.Services;

public static class Pravila
{
    public static async Task ProveriPripremuAsync(IDatabase db, long festivalId, string sta)
    {
        RedisValue faza = await db.HashGetAsync(Kljucevi.Festival(festivalId), "faza");

        if (faza.IsNull)
            throw new PoslovnaGreska("Festival ne postoji.", 404);

        if (faza != nameof(FazaFestivala.Priprema))
            throw new PoslovnaGreska($"{sta} mogu da se menjaju samo dok je festival u pripremi.");
    }
}
