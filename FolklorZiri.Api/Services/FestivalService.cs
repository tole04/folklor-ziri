using System.Globalization;
using FolklorZiri.Api.Models;
using FolklorZiri.Api.Redis;
using StackExchange.Redis;

namespace FolklorZiri.Api.Services;

public class FestivalService
{
    private readonly IDatabase _db;

    public FestivalService(IConnectionMultiplexer redis)
    {
        _db = redis.GetDatabase();
    }

    // CREATE
    public async Task<Festival> KreirajAsync(FestivalUnosDto dto)
    {
        // novi ID: INCR seq:festival
        long id = await _db.StringIncrementAsync(Kljucevi.SeqFestival);

        var festival = new Festival
        {
            Id = id,
            Naziv = dto.Naziv,
            Grad = dto.Grad,
            Datum = dto.Datum,
            Faza = FazaFestivala.Priprema
        };

        // Transakcija (MULTI/EXEC): ili se izvrše obe komande ili nijedna
        var tran = _db.CreateTransaction();
        _ = tran.HashSetAsync(Kljucevi.Festival(id), UHash(festival));                  // HSET festival:{id} ...
        _ = tran.SortedSetAddAsync(Kljucevi.Festivali, id, SkorDatuma(festival.Datum));  // ZADD festivali {datum} {id}
        await tran.ExecuteAsync();

        return festival;
    }

    // READ – svi festivali, sortirani po datumu
    public async Task<List<Festival>> SviAsync()
    {
        // ZRANGE festivali 0 -1 → svi ID-jevi po datumu
        RedisValue[] idjevi = await _db.SortedSetRangeByRankAsync(Kljucevi.Festivali);

        // HGETALL za svaki festival – šalju se svi odjednom, ne jedan po jedan
        var zadaci = idjevi.Select(id => _db.HashGetAllAsync(Kljucevi.Festival((long)id))).ToArray();
        HashEntry[][] rezultati = await Task.WhenAll(zadaci);

        return rezultati.Where(h => h.Length > 0).Select(IzHasha).ToList();
    }

    // READ – jedan festival
    public async Task<Festival?> PoIdAsync(long id)
    {
        HashEntry[] hash = await _db.HashGetAllAsync(Kljucevi.Festival(id));   // HGETALL festival:{id}
        return hash.Length == 0 ? null : IzHasha(hash);
    }

    // UPDATE – menja naziv, grad i datum (faza se menja posebno, kasnije)
    public async Task<Festival?> IzmeniAsync(long id, FestivalUnosDto dto)
    {
        if (!await _db.KeyExistsAsync(Kljucevi.Festival(id)))
            return null;

        var tran = _db.CreateTransaction();
        _ = tran.HashSetAsync(Kljucevi.Festival(id), new HashEntry[]
        {
            new("naziv", dto.Naziv),
            new("grad", dto.Grad),
            new("datum", dto.Datum.ToString("yyyy-MM-dd"))
        });
        _ = tran.SortedSetAddAsync(Kljucevi.Festivali, id, SkorDatuma(dto.Datum));  // novi datum → novo mesto u listi
        await tran.ExecuteAsync();

        return await PoIdAsync(id);
    }

    // DELETE – briše festival, njegove kategorije i sudije
    public async Task<bool> ObrisiAsync(long id)
    {
        RedisValue[] kategorije = await _db.SortedSetRangeByRankAsync(Kljucevi.FestivalKategorije(id));
        RedisValue[] sudije = await _db.SetMembersAsync(Kljucevi.FestivalSudije(id));

        var tran = _db.CreateTransaction();
        var obrisan = tran.KeyDeleteAsync(Kljucevi.Festival(id));
        _ = tran.SortedSetRemoveAsync(Kljucevi.Festivali, id);

        _ = tran.KeyDeleteAsync(Kljucevi.FestivalKategorije(id));
        foreach (var k in kategorije)
            _ = tran.KeyDeleteAsync(Kljucevi.Kategorija((long)k));

        _ = tran.KeyDeleteAsync(Kljucevi.FestivalSudije(id));
        _ = tran.KeyDeleteAsync(Kljucevi.FestivalPredsednik(id));
        foreach (var s in sudije)
        {
            _ = tran.KeyDeleteAsync(Kljucevi.Sudija((long)s));
            _ = tran.KeyDeleteAsync(Kljucevi.SudijaKod((long)s));
        }
        // kodovi "kod:XXXXXX" ističu sami (TTL), a prijava ionako proverava da li sudija postoji

        await tran.ExecuteAsync();
        return await obrisan;
    }

    // ---------- pomoćne metode ----------

    // Datum kao broj za sortiranje: 2027-01-15 → 20270115
    private static double SkorDatuma(DateOnly d) => d.Year * 10000 + d.Month * 100 + d.Day;

    private static HashEntry[] UHash(Festival f) => new HashEntry[]
    {
        new("id", f.Id),
        new("naziv", f.Naziv),
        new("grad", f.Grad),
        new("datum", f.Datum.ToString("yyyy-MM-dd")),
        new("faza", f.Faza.ToString())
    };

    private static Festival IzHasha(HashEntry[] hash)
    {
        var p = hash.ToDictionary(x => x.Name.ToString(), x => x.Value.ToString());
        return new Festival
        {
            Id = long.Parse(p["id"]),
            Naziv = p["naziv"],
            Grad = p["grad"],
            Datum = DateOnly.ParseExact(p["datum"], "yyyy-MM-dd", CultureInfo.InvariantCulture),
            Faza = Enum.Parse<FazaFestivala>(p["faza"])
        };
    }
}
