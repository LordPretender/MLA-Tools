using System.Globalization;

namespace MlaTools;

/// <summary>Critères du Générateur réglés par équipe (rang = index) : héros et factions imposés ou bannis, étoiles minimum par héros, avec les règles de cohérence qui les lient.</summary>
internal sealed class ReglagesEquipes
{
    private const char SeparateurEquipes = ';';
    private const char SeparateurRangEtIds = ':';
    private const char SeparateurIds = ',';
    private const char SeparateurMinimums = ',';

    // Clés communes à la table parametres (réglages en cours) et à l'instantané embarqué dans une composition.
    public const string CleEtoilesMinimum = "etoiles_min";
    public const string CleHerosImposes = "heros_imposes";
    public const string CleHerosBannis = "heros_bannis";
    public const string CleFactionsImposees = "factions_imposees";
    public const string CleFactionsBannies = "factions_bannies";
    public const string CleEtoilesMiniHeros = "etoiles_mini_heros";
    // La clé garde son ancien nom « global » : la renommer ferait perdre la valeur déjà enregistrée.
    public const string CleEtoilesMiniHerosComposition = "etoiles_mini_heros_global";
    public const string CleLienAmeActif = "lien_ame_actif";
    public const string ClePortee = "portee";
    public const string CleTypeDegats = "type_degats";
    public const string CleZone = "zone";
    public const string CleTagsAuMoinsUn = "tags_au_moins_un";
    public const string ValeurVraie = "1";
    public const string ValeurFausse = "0";

    private readonly Dictionary<int, HashSet<int>> _imposes = [];
    private readonly Dictionary<int, HashSet<int>> _bannis = [];
    private readonly Dictionary<int, int> _etoilesMiniHeros = [];
    private readonly Dictionary<int, HashSet<string>> _factionsImposees = [];
    private readonly Dictionary<int, HashSet<string>> _factionsBannies = [];
    private readonly Dictionary<int, string> _portees = [];
    private readonly Dictionary<int, string> _typesDegats = [];
    private readonly Dictionary<int, string> _zones = [];
    private readonly Dictionary<int, HashSet<string>> _tagsAuMoinsUn = [];

    private const int EtoilesMiniCompositionParDefaut = 0;
    private const bool LienAmeActifParDefaut = true;

    /// <summary>Niveau composition : seuil d'étoiles par héros valable pour toutes les équipes ; 0 = aucun. Hors <see cref="Reinitialiser"/> : il n'appartient à aucune équipe, seul <see cref="ReinitialiserComposition"/> le remet à zéro.</summary>
    public int EtoilesMiniHerosComposition { get; set; } = EtoilesMiniCompositionParDefaut;

    /// <summary>Niveau composition : faux dans un mode de jeu sans lien d'âme. Hors <see cref="Reinitialiser"/>, comme le seuil.</summary>
    public bool LienAmeActif { get; set; } = LienAmeActifParDefaut;

    /// <summary>Vrai quand le niveau composition s'écarte de ses valeurs par défaut.</summary>
    public bool ADesReglagesComposition => EtoilesMiniHerosComposition != EtoilesMiniCompositionParDefaut || LienAmeActif != LienAmeActifParDefaut;

    /// <summary>Remet le niveau composition à ses valeurs par défaut ; les réglages des équipes ne bougent pas.</summary>
    public void ReinitialiserComposition()
    {
        EtoilesMiniHerosComposition = EtoilesMiniCompositionParDefaut;
        LienAmeActif = LienAmeActifParDefaut;
    }

    public IReadOnlyCollection<int> Imposes(int equipe) => Lire(_imposes, equipe);

    /// <summary>Seuil propre à l'équipe, sans le seuil de la composition.</summary>
    public int EtoilesMiniHeros(int equipe) => _etoilesMiniHeros.GetValueOrDefault(equipe);

    // Le plus élevé des deux : une équipe peut durcir le seuil de la composition, jamais l'assouplir.
    private int EtoilesMiniHerosEffectif(int equipe) => Math.Max(EtoilesMiniHerosComposition, EtoilesMiniHeros(equipe));

    /// <summary>0 retire le seuil.</summary>
    public void FixerEtoilesMiniHeros(int equipe, int etoiles)
    {
        if (etoiles > 0)
        {
            _etoilesMiniHeros[equipe] = etoiles;
        }
        else
        {
            _etoilesMiniHeros.Remove(equipe);
        }
    }

    public IReadOnlyCollection<int> Bannis(int equipe) => Lire(_bannis, equipe);

    /// <summary>Refusé quand le héros est déjà imposé à une autre équipe (jamais dans deux équipes) ou banni dans celle-ci.</summary>
    public bool Imposer(int equipe, int heroId)
    {
        if (_imposes.Any(e => e.Key != equipe && e.Value.Contains(heroId)) || Lire(_bannis, equipe).Contains(heroId))
        {
            return false;
        }
        Ensemble(_imposes, equipe).Add(heroId);
        return true;
    }

    /// <summary>Refusé quand le héros est imposé dans cette même équipe.</summary>
    public bool Bannir(int equipe, int heroId)
    {
        if (Lire(_imposes, equipe).Contains(heroId))
        {
            return false;
        }
        Ensemble(_bannis, equipe).Add(heroId);
        return true;
    }

    public IReadOnlyCollection<string> FactionsImposees(int equipe) => Lire(_factionsImposees, equipe);

    public IReadOnlyCollection<string> FactionsBannies(int equipe) => Lire(_factionsBannies, equipe);

    /// <summary>Refusé quand la faction est bannie dans cette même équipe. Une faction peut être imposée à plusieurs équipes.</summary>
    public bool ImposerFaction(int equipe, string faction)
    {
        if (Lire(_factionsBannies, equipe).Contains(faction))
        {
            return false;
        }
        Ensemble(_factionsImposees, equipe).Add(faction);
        return true;
    }

    /// <summary>Refusé quand la faction est imposée dans cette même équipe.</summary>
    public bool BannirFaction(int equipe, string faction)
    {
        if (Lire(_factionsImposees, equipe).Contains(faction))
        {
            return false;
        }
        Ensemble(_factionsBannies, equipe).Add(faction);
        return true;
    }

    /// <summary>Portée exigée de tous les héros de l'équipe, null quand aucune.</summary>
    public string? Portee(int equipe) => _portees.GetValueOrDefault(equipe);

    public string? TypeDegats(int equipe) => _typesDegats.GetValueOrDefault(equipe);

    public string? Zone(int equipe) => _zones.GetValueOrDefault(equipe);

    /// <summary>Une valeur hors <see cref="MoteurEquipes.Portees"/> (null compris) retire le critère.</summary>
    public void FixerPortee(int equipe, string? portee) => Fixer(_portees, equipe, portee, MoteurEquipes.Portees);

    /// <summary>Une valeur hors <see cref="MoteurEquipes.TypesDegats"/> (null compris) retire le critère.</summary>
    public void FixerTypeDegats(int equipe, string? type) => Fixer(_typesDegats, equipe, type, MoteurEquipes.TypesDegats);

    /// <summary>Une valeur hors <see cref="MoteurEquipes.Zones"/> (null compris) retire le critère.</summary>
    public void FixerZone(int equipe, string? zone) => Fixer(_zones, equipe, zone, MoteurEquipes.Zones);

    /// <summary>Tags normalisés (<see cref="Referentiel.NormaliserTag"/>) dont chacun doit être porté par au moins un héros de l'équipe.</summary>
    public IReadOnlyCollection<string> TagsAuMoinsUn(int equipe) => Lire(_tagsAuMoinsUn, equipe);

    /// <summary>Un tag sans lettre ni chiffre est ignoré.</summary>
    public void AjouterTagAuMoinsUn(int equipe, string tag)
    {
        var cle = Referentiel.NormaliserTag(tag);
        if (cle.Length > 0)
        {
            Ensemble(_tagsAuMoinsUn, equipe).Add(cle);
        }
    }

    public void RetirerTagAuMoinsUn(int equipe, string tag) => Lire(_tagsAuMoinsUn, equipe).Remove(Referentiel.NormaliserTag(tag));

    private static void Fixer(Dictionary<int, string> source, int equipe, string? valeur, string[] valides)
    {
        if (valeur is not null && valides.Contains(valeur))
        {
            source[equipe] = valeur;
        }
        else
        {
            source.Remove(equipe);
        }
    }

    public void RetirerFactionImposee(int equipe, string faction) => Lire(_factionsImposees, equipe).Remove(faction);

    public void RetirerFactionBannie(int equipe, string faction) => Lire(_factionsBannies, equipe).Remove(faction);

    public void RetirerImpose(int equipe, int heroId) => Lire(_imposes, equipe).Remove(heroId);

    public void RetirerBanni(int equipe, int heroId) => Lire(_bannis, equipe).Remove(heroId);

    public void Reinitialiser(int equipe)
    {
        _imposes.Remove(equipe);
        _bannis.Remove(equipe);
        _etoilesMiniHeros.Remove(equipe);
        _factionsImposees.Remove(equipe);
        _factionsBannies.Remove(equipe);
        _portees.Remove(equipe);
        _typesDegats.Remove(equipe);
        _zones.Remove(equipe);
        _tagsAuMoinsUn.Remove(equipe);
    }

    /// <summary>Vide les réglages de toutes les équipes ; le niveau composition, qui n'appartient à aucune équipe, reste.</summary>
    public void ReinitialiserToutes()
    {
        _imposes.Clear();
        _bannis.Clear();
        _etoilesMiniHeros.Clear();
        _factionsImposees.Clear();
        _factionsBannies.Clear();
        _portees.Clear();
        _typesDegats.Clear();
        _zones.Clear();
        _tagsAuMoinsUn.Clear();
    }

    /// <summary>Vrai dès qu'une équipe a au moins un critère ; le niveau composition n'en est pas un.</summary>
    public bool ADesReglages =>
        _imposes.Values.Any(e => e.Count > 0) || _bannis.Values.Any(e => e.Count > 0) || _etoilesMiniHeros.Count > 0
        || _factionsImposees.Values.Any(e => e.Count > 0) || _factionsBannies.Values.Any(e => e.Count > 0)
        || _portees.Count > 0 || _typesDegats.Count > 0 || _zones.Count > 0 || _tagsAuMoinsUn.Values.Any(e => e.Count > 0);

    /// <summary>Libellés des critères actifs d'une équipe, vide quand elle n'en a aucun.</summary>
    public IReadOnlyList<string> Resume(int equipe)
    {
        var resume = new List<string>();
        AjouterCompte(resume, Lire(_imposes, equipe).Count, "héros imposé", "héros imposés");
        AjouterCompte(resume, Lire(_bannis, equipe).Count, "héros banni", "héros bannis");
        AjouterCompte(resume, Lire(_factionsImposees, equipe).Count, "faction imposée", "factions imposées");
        AjouterCompte(resume, Lire(_factionsBannies, equipe).Count, "faction bannie", "factions bannies");
        if (EtoilesMiniHeros(equipe) > 0)
        {
            resume.Add(LibelleEtoilesHeros(EtoilesMiniHeros(equipe)));
        }
        AjouterCaracteristiques(resume, equipe);
        AjouterCompte(resume, Lire(_tagsAuMoinsUn, equipe).Count, "tag requis", "tags requis");
        return resume;
    }

    private void AjouterCaracteristiques(List<string> criteres, int equipe)
    {
        AjouterValeur(criteres, TitrePortee, Portee(equipe));
        AjouterValeur(criteres, TitreTypeDegats, TypeDegats(equipe));
        AjouterValeur(criteres, TitreZone, Zone(equipe));
    }

    private static void AjouterValeur(List<string> criteres, string titre, string? valeur)
    {
        if (valeur is not null)
        {
            criteres.Add($"{titre} : {valeur}");
        }
    }

    public static string LibelleEtoilesEquipe(int etoiles) => $"équipe ≥ {etoiles} étoiles";

    private static string LibelleEtoilesHeros(int etoiles) => $"héros ≥ {etoiles} étoiles";

    private static void AjouterCompte(List<string> resume, int nombre, string singulier, string pluriel)
    {
        if (nombre > 0)
        {
            resume.Add($"{nombre} {(nombre > 1 ? pluriel : singulier)}");
        }
    }

    /// <summary>Critères d'une équipe ; un héros qui n'existe plus (existe faux) est ignoré.</summary>
    public CriteresEquipe Criteres(int equipe, Func<int, bool> existe) =>
        new(Lire(_imposes, equipe).Where(existe).ToHashSet(), Lire(_bannis, equipe).Where(existe).ToHashSet(), EtoilesMiniHerosEffectif(equipe))
        {
            FactionsImposees = Lire(_factionsImposees, equipe).ToHashSet(),
            FactionsBannies = Lire(_factionsBannies, equipe).ToHashSet(),
            Portee = Portee(equipe),
            TypeDegats = TypeDegats(equipe),
            Zone = Zone(equipe),
            TagsAuMoinsUn = Lire(_tagsAuMoinsUn, equipe).ToHashSet(),
        };

    public IReadOnlyList<CriteresEquipe> Pour(int nombreEquipes, Func<int, bool> existe) =>
        [.. Enumerable.Range(0, nombreEquipes).Select(i => Criteres(i, existe))];

    public ReglagesEquipes Copier()
    {
        var copie = new ReglagesEquipes { EtoilesMiniHerosComposition = EtoilesMiniHerosComposition, LienAmeActif = LienAmeActif };
        foreach (var (equipe, ids) in _imposes)
        {
            copie._imposes[equipe] = [.. ids];
        }
        foreach (var (equipe, ids) in _bannis)
        {
            copie._bannis[equipe] = [.. ids];
        }
        foreach (var (equipe, etoiles) in _etoilesMiniHeros)
        {
            copie._etoilesMiniHeros[equipe] = etoiles;
        }
        foreach (var (equipe, factions) in _factionsImposees)
        {
            copie._factionsImposees[equipe] = [.. factions];
        }
        foreach (var (equipe, factions) in _factionsBannies)
        {
            copie._factionsBannies[equipe] = [.. factions];
        }
        foreach (var (equipe, tags) in _tagsAuMoinsUn)
        {
            copie._tagsAuMoinsUn[equipe] = [.. tags];
        }
        foreach (var (equipe, portee) in _portees)
        {
            copie._portees[equipe] = portee;
        }
        foreach (var (equipe, type) in _typesDegats)
        {
            copie._typesDegats[equipe] = type;
        }
        foreach (var (equipe, zone) in _zones)
        {
            copie._zones[equipe] = zone;
        }
        return copie;
    }

    public string SerialiserImposes() => Serialiser(_imposes);

    public string SerialiserBannis() => Serialiser(_bannis);

    public string SerialiserFactionsImposees() => Serialiser(_factionsImposees);

    public string SerialiserFactionsBannies() => Serialiser(_factionsBannies);

    public string SerialiserEtoilesMiniHeros() =>
        SerialiserChoix(_etoilesMiniHeros, etoiles => etoiles.ToString(CultureInfo.InvariantCulture));

    public string SerialiserPortees() => SerialiserChoix(_portees, valeur => valeur);

    public string SerialiserTypesDegats() => SerialiserChoix(_typesDegats, valeur => valeur);

    public string SerialiserZones() => SerialiserChoix(_zones, valeur => valeur);

    public string SerialiserTagsAuMoinsUn() => Serialiser(_tagsAuMoinsUn);

    // Une seule valeur par rang, forme « rang:valeur ».
    private static string SerialiserChoix<T>(Dictionary<int, T> source, Func<T, string> texte) =>
        string.Join(SeparateurEquipes, source
            .OrderBy(e => e.Key)
            .Select(e => $"{e.Key.ToString(CultureInfo.InvariantCulture)}{SeparateurRangEtIds}{texte(e.Value)}"));

    /// <summary>Valeurs issues de la base : une partie illisible ou incohérente est ignorée, le reste est gardé.</summary>
    public static ReglagesEquipes Charger(
        string? imposes, string? bannis, string? etoilesMiniHeros = null, int etoilesMiniHerosComposition = 0, string? factionsImposees = null, string? factionsBannies = null, bool lienAmeActif = true,
        string? portees = null, string? typesDegats = null, string? zones = null, string? tagsAuMoinsUn = null)
    {
        var reglages = new ReglagesEquipes { EtoilesMiniHerosComposition = Math.Clamp(etoilesMiniHerosComposition, 0, FormOptionsGeneration.EtoilesMinimumMax), LienAmeActif = lienAmeActif };
        foreach (var (equipe, id) in Decoder(imposes))
        {
            reglages.Imposer(equipe, id);
        }
        foreach (var (equipe, id) in Decoder(bannis))
        {
            reglages.Bannir(equipe, id);
        }
        // Une faction inconnue (base éditée à la main ou liste qui a changé) est ignorée.
        foreach (var (equipe, faction) in DecoderJetons(factionsImposees).Where(j => Referentiel.Factions.Contains(j.Jeton)))
        {
            reglages.ImposerFaction(equipe, faction);
        }
        foreach (var (equipe, faction) in DecoderJetons(factionsBannies).Where(j => Referentiel.Factions.Contains(j.Jeton)))
        {
            reglages.BannirFaction(equipe, faction);
        }
        // Même forme « rang:valeur » que les listes d'identifiants, avec une seule valeur par rang.
        foreach (var (equipe, etoiles) in Decoder(etoilesMiniHeros))
        {
            reglages.FixerEtoilesMiniHeros(equipe, Math.Min(etoiles, FormOptionsGeneration.EtoilesMinimumMax));
        }
        // Une valeur hors liste (base éditée à la main) est ignorée par les Fixer.
        foreach (var (equipe, portee) in DecoderJetons(portees))
        {
            reglages.FixerPortee(equipe, portee);
        }
        foreach (var (equipe, type) in DecoderJetons(typesDegats))
        {
            reglages.FixerTypeDegats(equipe, type);
        }
        foreach (var (equipe, zone) in DecoderJetons(zones))
        {
            reglages.FixerZone(equipe, zone);
        }
        foreach (var (equipe, tag) in DecoderJetons(tagsAuMoinsUn))
        {
            reglages.AjouterTagAuMoinsUn(equipe, tag);
        }
        return reglages;
    }

    /// <summary>Niveaux composition et équipe sous la forme clé/valeur ; toutes les clés sont présentes, même sans réglage.</summary>
    public Dictionary<string, string> VersParametres(IReadOnlyList<int> etoilesMinimum) => new()
    {
        [CleEtoilesMinimum] = string.Join(SeparateurMinimums, etoilesMinimum),
        [CleHerosImposes] = SerialiserImposes(),
        [CleHerosBannis] = SerialiserBannis(),
        [CleFactionsImposees] = SerialiserFactionsImposees(),
        [CleFactionsBannies] = SerialiserFactionsBannies(),
        [CleEtoilesMiniHeros] = SerialiserEtoilesMiniHeros(),
        [CleEtoilesMiniHerosComposition] = EtoilesMiniHerosComposition.ToString(CultureInfo.InvariantCulture),
        [CleLienAmeActif] = LienAmeActif ? ValeurVraie : ValeurFausse,
        [ClePortee] = SerialiserPortees(),
        [CleTypeDegats] = SerialiserTypesDegats(),
        [CleZone] = SerialiserZones(),
        [CleTagsAuMoinsUn] = SerialiserTagsAuMoinsUn(),
    };

    /// <summary>Inverse de <see cref="VersParametres"/> hors minimums d'équipe ; une clé absente donne la valeur par défaut.</summary>
    public static ReglagesEquipes DepuisParametres(IReadOnlyDictionary<string, string> parametres) =>
        Charger(parametres.GetValueOrDefault(CleHerosImposes), parametres.GetValueOrDefault(CleHerosBannis), parametres.GetValueOrDefault(CleEtoilesMiniHeros),
            LireNombre(parametres.GetValueOrDefault(CleEtoilesMiniHerosComposition)), parametres.GetValueOrDefault(CleFactionsImposees),
            parametres.GetValueOrDefault(CleFactionsBannies), parametres.GetValueOrDefault(CleLienAmeActif) != ValeurFausse,
            parametres.GetValueOrDefault(ClePortee), parametres.GetValueOrDefault(CleTypeDegats), parametres.GetValueOrDefault(CleZone),
            parametres.GetValueOrDefault(CleTagsAuMoinsUn));

    /// <summary>Minimum d'étoiles de chaque équipe (rang = index), 0 pour une valeur illisible ; null quand la clé est absente.</summary>
    public static List<int>? LireMinimums(IReadOnlyDictionary<string, string> parametres) =>
        parametres.TryGetValue(CleEtoilesMinimum, out var texte)
            ? [.. texte.Split(SeparateurMinimums).Select(t => Math.Min(LireNombre(t), FormOptionsGeneration.EtoilesMinimumMax))]
            : null;

    public const string AucunReglageEnregistre = "Aucun réglage enregistré";
    private const string AucunReglageEquipe = "aucun réglage";
    private const string SeparateurCriteres = " · ";
    private const string SeparateurValeurs = ", ";
    private const string TitrePortee = "portée";
    private const string TitreTypeDegats = "type de dégâts";
    private const string TitreZone = "cibles";

    /// <summary>Lignes de consultation d'un instantané : le niveau composition puis une ligne par équipe. Un héros qui n'existe plus (nom null) n'est pas cité.</summary>
    public static IReadOnlyList<string> Decrire(IReadOnlyDictionary<string, string> instantane, int nombreEquipes, Func<int, string?> nomHero)
    {
        if (instantane.Count == 0)
        {
            return [AucunReglageEnregistre];
        }

        var reglages = DepuisParametres(instantane);
        var minimums = LireMinimums(instantane) ?? [];
        var composition = $"Composition : lien d'âme {(reglages.LienAmeActif ? "actif" : "inactif")}";
        if (reglages.EtoilesMiniHerosComposition > 0)
        {
            composition += SeparateurCriteres + LibelleEtoilesHeros(reglages.EtoilesMiniHerosComposition);
        }
        return [composition, .. Enumerable.Range(0, nombreEquipes)
            .Select(i => $"Équipe {i + 1} : {reglages.DecrireEquipe(i, i < minimums.Count ? minimums[i] : 0, nomHero)}")];
    }

    private string DecrireEquipe(int equipe, int etoilesMinimum, Func<int, string?> nomHero)
    {
        var criteres = new List<string>();
        if (etoilesMinimum > 0)
        {
            criteres.Add(LibelleEtoilesEquipe(etoilesMinimum));
        }
        if (EtoilesMiniHeros(equipe) > 0)
        {
            criteres.Add(LibelleEtoilesHeros(EtoilesMiniHeros(equipe)));
        }
        AjouterListe(criteres, "héros imposés", Imposes(equipe).Select(nomHero).OfType<string>());
        AjouterListe(criteres, "héros bannis", Bannis(equipe).Select(nomHero).OfType<string>());
        AjouterListe(criteres, "factions imposées", FactionsImposees(equipe));
        AjouterListe(criteres, "factions bannies", FactionsBannies(equipe));
        AjouterCaracteristiques(criteres, equipe);
        AjouterListe(criteres, "tags requis", TagsAuMoinsUn(equipe));
        return criteres.Count > 0 ? string.Join(SeparateurCriteres, criteres) : AucunReglageEquipe;
    }

    private static void AjouterListe(List<string> criteres, string titre, IEnumerable<string> valeurs)
    {
        var triees = valeurs.Order(StringComparer.CurrentCultureIgnoreCase).ToList();
        if (triees.Count > 0)
        {
            criteres.Add($"{titre} : {string.Join(SeparateurValeurs, triees)}");
        }
    }

    private static int LireNombre(string? texte) =>
        int.TryParse(texte, NumberStyles.None, CultureInfo.InvariantCulture, out var valeur) ? valeur : 0;

    // Un ensemble absent se lit comme vide, sans être créé.
    private static HashSet<T> Lire<T>(Dictionary<int, HashSet<T>> source, int equipe) =>
        source.TryGetValue(equipe, out var valeurs) ? valeurs : [];

    private static HashSet<T> Ensemble<T>(Dictionary<int, HashSet<T>> source, int equipe)
    {
        if (!source.TryGetValue(equipe, out var valeurs))
        {
            valeurs = [];
            source[equipe] = valeurs;
        }
        return valeurs;
    }

    private static string Serialiser(Dictionary<int, HashSet<int>> source) =>
        Serialiser(source, id => id.ToString(CultureInfo.InvariantCulture));

    private static string Serialiser(Dictionary<int, HashSet<string>> source) =>
        Serialiser(source, faction => faction);

    private static string Serialiser<T>(Dictionary<int, HashSet<T>> source, Func<T, string> texte) where T : IComparable<T> =>
        string.Join(SeparateurEquipes, source
            .Where(e => e.Value.Count > 0)
            .OrderBy(e => e.Key)
            .Select(e => $"{e.Key.ToString(CultureInfo.InvariantCulture)}{SeparateurRangEtIds}{string.Join(SeparateurIds, e.Value.Order().Select(texte))}"));

    private static IEnumerable<(int Equipe, int Id)> Decoder(string? texte)
    {
        foreach (var (equipe, jeton) in DecoderJetons(texte))
        {
            if (int.TryParse(jeton, NumberStyles.None, CultureInfo.InvariantCulture, out var heroId))
            {
                yield return (equipe, heroId);
            }
        }
    }

    // Forme « rang:valeur,valeur;rang:valeur » ; une valeur reste du texte, c'est à l'appelant de la valider.
    private static IEnumerable<(int Equipe, string Jeton)> DecoderJetons(string? texte)
    {
        foreach (var groupe in (texte ?? string.Empty).Split(SeparateurEquipes, StringSplitOptions.RemoveEmptyEntries))
        {
            var parties = groupe.Split(SeparateurRangEtIds);
            if (parties.Length != 2 || !int.TryParse(parties[0], NumberStyles.None, CultureInfo.InvariantCulture, out var equipe))
            {
                continue;
            }
            foreach (var jeton in parties[1].Split(SeparateurIds))
            {
                yield return (equipe, jeton);
            }
        }
    }
}
