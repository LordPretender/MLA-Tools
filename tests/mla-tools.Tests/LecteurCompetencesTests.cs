using Xunit;

namespace MlaTools.Tests;

public class LecteurCompetencesTests
{
    private const int NumeroCompetence = 2;

    private const int LargeurImage = 800;
    private const int HauteurImage = 450;
    private const int Fond = 40;
    private const int Trait = 120;
    private const int EpaisseurTrait = 2;
    private const int EcartSeparateurZone = 4;
    private const int EcartBordSeparateur = 71;
    private static readonly Zone ZonePopup = new(50, 200, 700, 60);
    private static readonly int SeparateurAttendu = ZonePopup.Y - EcartSeparateurZone;

    private static Bitmap ImageAvecTraits(params int[] lignes)
    {
        var image = new Bitmap(LargeurImage, HauteurImage);
        using var g = Graphics.FromImage(image);
        g.Clear(Color.FromArgb(Fond, Fond, Fond));
        using var pinceau = new SolidBrush(Color.FromArgb(Trait, Trait, Trait));
        foreach (var y in lignes)
        {
            g.FillRectangle(pinceau, ZonePopup.X, y, ZonePopup.Largeur, EpaisseurTrait);
        }
        return image;
    }

    [Theory]
    [InlineData(0)]
    [InlineData(33)]
    [InlineData(-25)]
    public void DecalageVertical_SeparateurEtBordPresents_RendLEcartAuxPositionsAttendues(int ecart)
    {
        var separateur = SeparateurAttendu + ecart;
        using var image = ImageAvecTraits(separateur - EcartBordSeparateur, separateur);

        Assert.Equal(ecart, LecteurCompetences.DecalageVertical(image, ZonePopup));
    }

    [Fact]
    public void DecalageVertical_AucunTrait_Zero()
    {
        using var image = ImageAvecTraits();

        Assert.Equal(0, LecteurCompetences.DecalageVertical(image, ZonePopup));
    }

    [Fact]
    public void DecalageVertical_UnTraitSansBord_Zero()
    {
        using var image = ImageAvecTraits(SeparateurAttendu + 20);

        Assert.Equal(0, LecteurCompetences.DecalageVertical(image, ZonePopup));
    }

    private const int HautTexte = 20;
    private const int HauteurTexte = 22;
    private static readonly Zone ZoneTags = new(0, 0, 600, 60);

    // Des rectangles blancs tiennent lieu de lettres : seule la répartition des pixels blancs compte.
    private static Bitmap ImagePastilles(params (int X, int Largeur)[] lettres)
    {
        var image = new Bitmap(ZoneTags.Largeur, ZoneTags.Hauteur);
        using var g = Graphics.FromImage(image);
        g.Clear(Color.Navy);
        foreach (var (x, largeur) in lettres)
        {
            g.FillRectangle(Brushes.White, x, HautTexte, largeur, HauteurTexte);
        }
        return image;
    }

    [Fact]
    public void DecouperPastilles_LettresProches_UneSeulePastille()
    {
        using var image = ImagePastilles((100, 30), (136, 20), (170, 30));

        var pastille = Assert.Single(Ocr.DecouperPastilles(image, ZoneTags));

        Assert.Equal(ZoneTags with { X = 89, Largeur = 122 }, pastille);
    }

    [Fact]
    public void DecouperPastilles_TextesEspaces_UnePastilleParTexteDeGaucheADroite()
    {
        using var image = ImagePastilles((100, 100), (232, 100), (364, 50));

        Assert.Equal([89, 221, 353], Ocr.DecouperPastilles(image, ZoneTags).Select(z => z.X));
    }

    [Fact]
    public void DecouperPastilles_SansTexteBlanc_ListeVide()
    {
        using var image = ImagePastilles();

        Assert.Empty(Ocr.DecouperPastilles(image, ZoneTags));
    }

    [Theory]
    [InlineData("AO E", true)]
    [InlineData("Se Déplacer", true)]
    [InlineData("Invocation", true)]
    [InlineData("Métamorphose", true)]
    [InlineData("Nou", false)]
    [InlineData("", false)]
    public void EstTagConnu_SelonLeTexteLu(string texte, bool attendu)
    {
        Assert.Equal(attendu, LecteurCompetences.EstTagConnu(texte));
    }

    [Fact]
    public void Construire_TagInconnu_GardeLeTagEtAlerte()
    {
        var competence = LecteurCompetences.Construire(NumeroCompetence, "Ulti", ["Nou"]);

        Assert.Equal(["Nou"], competence.Tags);
        Assert.Equal([$"Compétence {NumeroCompetence} : tag inconnu « Nou »"], competence.Alertes);
    }

    [Fact]
    public void Construire_UnePastilleVideParmiDAutres_Alerte()
    {
        var competence = LecteurCompetences.Construire(NumeroCompetence, "Ulti", ["", "AoE"]);

        Assert.Equal([$"Compétence {NumeroCompetence} : pastille illisible"], competence.Alertes);
    }

    [Fact]
    public void RetenirTags_PastilleDePlusieursMots_UnSeulTag()
    {
        Assert.Equal(["Contrôle total", "AoE"], LecteurCompetences.RetenirTags(["  Contrôle \r\n  total ", "AoE"]));
    }

    [Fact]
    public void RetenirTags_TexteSansLettreNiChiffre_EstIgnore()
    {
        Assert.Equal(["Soigner"], LecteurCompetences.RetenirTags(["Soigner", "|", "."]));
    }

    [Fact]
    public void RetenirTags_DoublonALaCasseEtAuxAccentsPres_GardeLePremier()
    {
        Assert.Equal(["Contrôler"], LecteurCompetences.RetenirTags(["Contrôler", "controler", "CONTROLER"]));
    }

    [Theory]
    [InlineData("A0E", "AoE")]
    [InlineData("Niveau 10", "Niveau 10")]
    public void RetenirTags_ZeroEntreDeuxLettres_DevientUnO(string lu, string attendu)
    {
        Assert.Equal([attendu], LecteurCompetences.RetenirTags([lu]));
    }

    [Theory]
    [InlineData("AoE")]
    [InlineData("AO E")]
    [InlineData("Ao E")]
    [InlineData("A0 E")]
    [InlineData("AOE")]
    public void RetenirTags_VarianteDeZoneEffet_LibelleUnique(string lu)
    {
        Assert.Equal(["AoE"], LecteurCompetences.RetenirTags([lu]));
    }

    [Fact]
    public void RetenirTags_DeuxVariantesDeZoneEffet_UnSeulTag()
    {
        Assert.Equal(["AoE"], LecteurCompetences.RetenirTags(["AO E", "AoE"]));
    }

    [Fact]
    public void RetenirTags_AucunePastille_ListeVide()
    {
        Assert.Empty(LecteurCompetences.RetenirTags([]));
    }

    [Fact]
    public void Construire_TypeEtTagsLus_SansAlerte()
    {
        var competence = LecteurCompetences.Construire(NumeroCompetence, "Ulti", ["Contrôler", "AoE"]);

        Assert.Equal(NumeroCompetence, competence.Numero);
        Assert.Equal("Ulti", competence.Type);
        Assert.Equal(["Contrôler", "AoE"], competence.Tags);
        Assert.Empty(competence.Alertes);
    }

    [Fact]
    public void Construire_TypeIllisible_GardeLesTagsEtAlerte()
    {
        var competence = LecteurCompetences.Construire(NumeroCompetence, "  ", ["Soigner"]);

        Assert.Equal("", competence.Type);
        Assert.Equal(["Soigner"], competence.Tags);
        Assert.Equal([$"Compétence {NumeroCompetence} : type illisible"], competence.Alertes);
    }

    [Fact]
    public void Construire_AucunTag_GardeLeTypeEtAlerte()
    {
        var competence = LecteurCompetences.Construire(NumeroCompetence, "Compétence", []);

        Assert.Equal("Compétence", competence.Type);
        Assert.Empty(competence.Tags);
        Assert.Equal([$"Compétence {NumeroCompetence} : aucun tag lu"], competence.Alertes);
    }

    [Fact]
    public void Construire_AucunePastilleDansLaPopup_GardeLeTypeSansAlerteDeTag()
    {
        var competence = LecteurCompetences.Construire(NumeroCompetence, "Passif", [], pastillesPresentes: false);

        Assert.Equal("Passif", competence.Type);
        Assert.Empty(competence.Tags);
        Assert.Empty(competence.Alertes);
    }

    [Fact]
    public void Construire_RienDeLisible_DeuxAlertes()
    {
        var competence = LecteurCompetences.Construire(NumeroCompetence, "", []);

        Assert.Equal(2, competence.Alertes.Count);
    }
}
