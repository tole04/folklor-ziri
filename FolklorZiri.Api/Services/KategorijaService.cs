using FolklorZiri.Api.Models;
using FolklorZiri.Api.Redis;
using StackExchange.Redis;

namespace FolklorZiri.Api.Services;

public class KategorijaService
{
    private readonly IDatabase _db;

    public KategorijaService(IConnectionMultiplexer redis)
    {
        _db = redis.GetDatabase();
    }

    // CREATE
    public async Task<Kategorija> KreirajAsync(long festivalId, KategorijaUnosDto dto)
    {
        ProveriUzrast(dto);
        await ProveriDaJePriprema(festivalId);

        long id = await _db.StringIncrementAsync(Kljucevi.SeqKategorija);
        var k = new Kategorija
        {
            Id = id,
            FestivalId = festivalId,
            Naziv = dto.Naziv,
            UzrastOd = dto.UzrastOd,
            UzrastDo = dto.UzrastDo
        };

        var tran = _db.CreateTransaction();
        _ = tran.HashSetAsync(Kljucevi.Kategorija(id), UHash(k));
        _ = tran.SortedSetAddAsync(Kljucevi.FestivalKategorije(festivalId), id, k.UzrastOd); // skor = uzrast → sortirano
        await tran.ExecuteAsync();

        return k;
    }

    // READ – sve kategorije jednog festivala, po uzrastu
    public async Task<List<Kategorija>> ZaFestivalAsync(long festivalId)
    {
        if (!await _db.KeyExistsAsync(Kljucevi.Festival(festivalId)))
            throw new PoslovnaGreska("Festival ne postoji.", 404);

        RedisValue[] idjevi = await _db.SortedSetRangeByRankAsync(Kljucevi.FestivalKategorije(festivalId));
        var zadaci = idjevi.Select(id => _db.HashGetAllAsync(Kljucevi.Kategorija((long)id))).ToArray();
        HashEntry[][] rezultati = await Task.WhenAll(zadaci);

        return rezultati.Where(h => h.Length > 0).Select(IzHasha).ToList();
    }

    // READ – jedna kategorija
    public async Task<Kategorija?> PoIdAsync(long id)
    {
        HashEntry[] hash = await _db.HashGetAllAsync(Kljucevi.Kategorija(id));
        return hash.Length == 0 ? null : IzHasha(hash);
    }

    // UPDATE
    public async Task<Kategorija?> IzmeniAsync(long id, KategorijaUnosDto dto)
    {
        var k = await PoIdAsync(id);
        if (k is null) return null;

        ProveriUzrast(dto);
        await ProveriDaJePriprema(k.FestivalId);

        var tran = _db.CreateTransaction();
        _ = tran.HashSetAsync(Kljucevi.Kategorija(id), new HashEntry[]
        {
            new("naziv", dto.Naziv),
            new("uzrastOd", dto.UzrastOd),
            new("uzrastDo", dto.UzrastDo)
        });
        _ = tran.SortedSetAddAsync(Kljucevi.FestivalKategorije(k.FestivalId), id, dto.UzrastOd);
        await tran.ExecuteAsync();

        return await PoIdAsync(id);
    }

    // DELETE
    public async Task<bool> ObrisiAsync(long id)
    {
        var k = await PoIdAsync(id);
        if (k is null) return false;

        await ProveriDaJePriprema(k.FestivalId);

        var tran = _db.CreateTransaction();
        _ = tran.KeyDeleteAsync(Kljucevi.Kategorija(id));
        _ = tran.SortedSetRemoveAsync(Kljucevi.FestivalKategorije(k.FestivalId), id);
        await tran.ExecuteAsync();

        return true;
    }

    // ---------- pravila ----------

    private static void ProveriUzrast(KategorijaUnosDto dto)
    {
        if (dto.UzrastOd >= dto.UzrastDo)
            throw new PoslovnaGreska("Uzrast 'od' mora biti manji od uzrasta 'do'.");
    }

    private async Task ProveriDaJePriprema(long festivalId)
    {
        RedisValue faza = await _db.HashGetAsync(Kljucevi.Festival(festivalId), "faza");   // HGET festival:{id} faza

        if (faza.IsNull)
            throw new PoslovnaGreska("Festival ne postoji.", 404);

        if (faza != nameof(FazaFestivala.Priprema))
            throw new PoslovnaGreska("Kategorije mogu da se menjaju samo dok je festival u pripremi.");
    }

    // ---------- pomoćne ----------

    private static HashEntry[] UHash(Kategorija k) => new HashEntry[]
    {
        new("id", k.Id),
        new("festivalId", k.FestivalId),
        new("naziv", k.Naziv),
        new("uzrastOd", k.UzrastOd),
        new("uzrastDo", k.UzrastDo)
    };

    private static Kategorija IzHasha(HashEntry[] hash)
    {
        var p = hash.ToDictionary(x => x.Name.ToString(), x => x.Value.ToString());
        return new Kategorija
        {
            Id = long.Parse(p["id"]),
            FestivalId = long.Parse(p["festivalId"]),
            Naziv = p["naziv"],
            UzrastOd = int.Parse(p["uzrastOd"]),
            UzrastDo = int.Parse(p["uzrastDo"])
        };
    }
}