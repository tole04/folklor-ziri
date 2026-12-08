using System.Security.Cryptography;
using FolklorZiri.Api.Models;
using FolklorZiri.Api.Redis;
using StackExchange.Redis;

namespace FolklorZiri.Api.Services;

public class SudijaService
{
    private readonly IDatabase _db;

    // Bez slova/brojeva koji se lako pobrkaju (0/O, 1/I)
    private const string ZnakoviKoda = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    public SudijaService(IConnectionMultiplexer redis)
    {
        _db = redis.GetDatabase();
    }

    // CREATE
    public async Task<Sudija> KreirajAsync(long festivalId, SudijaUnosDto dto)
    {
        await Pravila.ProveriPripremuAsync(_db, festivalId, "Sudije");

        long id = await _db.StringIncrementAsync(Kljucevi.SeqSudija);

        // Samo jedan predsednik: SET festival:{id}:predsednik {sudijaId} NX
        if (dto.Predsednik)
        {
            bool postavljen = await _db.StringSetAsync(Kljucevi.FestivalPredsednik(festivalId), id, when: When.NotExists);
            if (!postavljen)
                throw new PoslovnaGreska("Festival već ima predsednika žirija.", 409);
        }

        var s = new Sudija
        {
            Id = id,
            FestivalId = festivalId,
            Ime = dto.Ime.Trim(),
            Prezime = dto.Prezime.Trim(),
            Oblast = dto.Oblast,
            Predsednik = dto.Predsednik
        };

        var tran = _db.CreateTransaction();
        _ = tran.HashSetAsync(Kljucevi.Sudija(id), UHash(s));
        _ = tran.SetAddAsync(Kljucevi.FestivalSudije(festivalId), id);
        await tran.ExecuteAsync();

        return s;
    }

    // READ – žiri jednog festivala (po oblasti, pa po prezimenu)
    public async Task<List<Sudija>> ZaFestivalAsync(long festivalId)
    {
        if (!await _db.KeyExistsAsync(Kljucevi.Festival(festivalId)))
            throw new PoslovnaGreska("Festival ne postoji.", 404);

        RedisValue[] idjevi = await _db.SetMembersAsync(Kljucevi.FestivalSudije(festivalId));
        var zadaci = idjevi.Select(id => _db.HashGetAllAsync(Kljucevi.Sudija((long)id))).ToArray();
        HashEntry[][] rezultati = await Task.WhenAll(zadaci);

        return rezultati.Where(h => h.Length > 0)
                        .Select(IzHasha)
                        .OrderBy(s => s.Oblast)
                        .ThenBy(s => s.Prezime)
                        .ToList();
    }

    // READ – jedan
    public async Task<Sudija?> PoIdAsync(long id)
    {
        HashEntry[] hash = await _db.HashGetAllAsync(Kljucevi.Sudija(id));
        return hash.Length == 0 ? null : IzHasha(hash);
    }

    // UPDATE
    public async Task<Sudija?> IzmeniAsync(long id, SudijaUnosDto dto)
    {
        var s = await PoIdAsync(id);
        if (s is null) return null;

        await Pravila.ProveriPripremuAsync(_db, s.FestivalId, "Sudije");

        // postaje predsednik → zauzmi mesto (NX)
        if (dto.Predsednik && !s.Predsednik)
        {
            bool postavljen = await _db.StringSetAsync(Kljucevi.FestivalPredsednik(s.FestivalId), id, when: When.NotExists);
            if (!postavljen)
                throw new PoslovnaGreska("Festival već ima predsednika žirija.", 409);
        }

        var tran = _db.CreateTransaction();
        // više nije predsednik → oslobodi mesto
        if (!dto.Predsednik && s.Predsednik)
            _ = tran.KeyDeleteAsync(Kljucevi.FestivalPredsednik(s.FestivalId));
        _ = tran.HashSetAsync(Kljucevi.Sudija(id), new HashEntry[]
        {
            new("ime", dto.Ime.Trim()),
            new("prezime", dto.Prezime.Trim()),
            new("oblast", dto.Oblast.ToString()),
            new("predsednik", dto.Predsednik)
        });
        await tran.ExecuteAsync();

        return await PoIdAsync(id);
    }

    // DELETE
    public async Task<bool> ObrisiAsync(long id)
    {
        var s = await PoIdAsync(id);
        if (s is null) return false;

        await Pravila.ProveriPripremuAsync(_db, s.FestivalId, "Sudije");

        RedisValue kod = await _db.StringGetAsync(Kljucevi.SudijaKod(id));

        var tran = _db.CreateTransaction();
        _ = tran.KeyDeleteAsync(Kljucevi.Sudija(id));
        _ = tran.SetRemoveAsync(Kljucevi.FestivalSudije(s.FestivalId), id);
        _ = tran.KeyDeleteAsync(Kljucevi.SudijaKod(id));
        if (!kod.IsNull)
            _ = tran.KeyDeleteAsync(Kljucevi.Kod(kod.ToString()));
        if (s.Predsednik)
            _ = tran.KeyDeleteAsync(Kljucevi.FestivalPredsednik(s.FestivalId));
        await tran.ExecuteAsync();

        return true;
    }

    // ---------- PRISTUPNI KODOVI (TTL) ----------

    public async Task<PristupniKod> GenerisiKodAsync(long sudijaId, int trajanjeSati)
    {
        _ = await PoIdAsync(sudijaId) ?? throw new PoslovnaGreska("Sudija ne postoji.", 404);

        if (trajanjeSati is < 1 or > 72)
            throw new PoslovnaGreska("Trajanje koda mora biti između 1 i 72 sata.");

        var trajanje = TimeSpan.FromHours(trajanjeSati);

        // poništi stari kod, ako postoji
        RedisValue stari = await _db.StringGetAsync(Kljucevi.SudijaKod(sudijaId));
        if (!stari.IsNull)
            await _db.KeyDeleteAsync(Kljucevi.Kod(stari.ToString()));

        // napravi novi; SET kod:{kod} {sudijaId} EX {sekunde} NX – NX za slučaj da se slučajno poklopi sa postojećim
        string kod;
        do
        {
            kod = RandomNumberGenerator.GetString(ZnakoviKoda, 6);
        }
        while (!await _db.StringSetAsync(Kljucevi.Kod(kod), sudijaId, expiry: trajanje, when: When.NotExists));

        await _db.StringSetAsync(Kljucevi.SudijaKod(sudijaId), kod, expiry: trajanje);

        return new PristupniKod(kod, sudijaId, (int)trajanje.TotalMinutes);
    }

    public async Task<PristupniKod?> TrenutniKodAsync(long sudijaId)
    {
        RedisValue kod = await _db.StringGetAsync(Kljucevi.SudijaKod(sudijaId));
        if (kod.IsNull) return null;

        TimeSpan? preostalo = await _db.KeyTimeToLiveAsync(Kljucevi.Kod(kod.ToString()));   // TTL kod:{kod}
        return new PristupniKod(kod.ToString(), sudijaId, (int)(preostalo?.TotalMinutes ?? 0));
    }

    public async Task<Sudija> PrijavaAsync(string kod)
    {
        RedisValue sudijaId = await _db.StringGetAsync(Kljucevi.Kod(kod.Trim().ToUpperInvariant()));
        if (sudijaId.IsNull)
            throw new PoslovnaGreska("Kod nije ispravan ili je istekao.", 401);

        return await PoIdAsync((long)sudijaId)
               ?? throw new PoslovnaGreska("Kod nije ispravan ili je istekao.", 401);
    }

    // ---------- pomoćne ----------

    private static HashEntry[] UHash(Sudija s) => new HashEntry[]
    {
        new("id", s.Id),
        new("festivalId", s.FestivalId),
        new("ime", s.Ime),
        new("prezime", s.Prezime),
        new("oblast", s.Oblast.ToString()),
        new("predsednik", s.Predsednik)
    };

    private static Sudija IzHasha(HashEntry[] hash)
    {
        var p = hash.ToDictionary(x => x.Name.ToString(), x => x.Value.ToString());
        return new Sudija
        {
            Id = long.Parse(p["id"]),
            FestivalId = long.Parse(p["festivalId"]),
            Ime = p["ime"],
            Prezime = p["prezime"],
            Oblast = Enum.Parse<Oblast>(p["oblast"]),
            Predsednik = p["predsednik"] == "1"
        };
    }
}
