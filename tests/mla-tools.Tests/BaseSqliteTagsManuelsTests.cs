using Xunit;
using static MlaTools.Tests.HerosDeTest;

namespace MlaTools.Tests;

public class BaseSqliteTagsManuelsTests : IDisposable
{
    private const string Alpha = "Alpha";
    private const string Beta = "Beta";
    private const string TypeCompetence = "Compétence";
    private const string TagSoigner = "Soigner";
    private const string TagSoignerMinuscule = "soigner";
    private const string TagZone = "AoE";
    private const string TagSoutien = "Soutien";
    private const string TagBruit = "...";
    private const int PremiereCompetence = 1;
    private const int VersionAvantTagsManuels = 7;
    private const int VersionCourante = 9;
    private const string SqlRetourVersionAvantTagsManuels = """
        DROP INDEX ix_heros_tags_manuels_tag;
        DROP TABLE heros_tags_manuels;
        PRAGMA user_version = 7;
        """;

    private readonly BaseTemporaire _base = new();

    public void Dispose() => _base.Dispose();

    private int AjouterHero(string nom) => BaseSqlite.AjouterHero(UnHero(nom), _base.Chemin);

    [Fact]
    public void EcrireTagsManuels_PuisLire_RestitueLaListeDansLOrdre()
    {
        var hero = AjouterHero(Alpha);

        BaseSqlite.EcrireTagsManuels(hero, [TagZone, TagSoigner], _base.Chemin);

        Assert.Equal([TagZone, TagSoigner], BaseSqlite.LireTagsManuels(hero, _base.Chemin));
    }

    [Fact]
    public void EcrireTagsManuels_RemplaceLaListePrecedente()
    {
        var hero = AjouterHero(Alpha);
        BaseSqlite.EcrireTagsManuels(hero, [TagZone, TagSoigner], _base.Chemin);

        BaseSqlite.EcrireTagsManuels(hero, [TagSoutien], _base.Chemin);

        Assert.Equal([TagSoutien], BaseSqlite.LireTagsManuels(hero, _base.Chemin));
    }

    [Fact]
    public void EcrireTagsManuels_BruitEtFormeVoisine_SontEcartes()
    {
        var hero = AjouterHero(Alpha);

        BaseSqlite.EcrireTagsManuels(hero, [TagBruit, TagSoigner, TagSoignerMinuscule], _base.Chemin);

        Assert.Equal([TagSoigner], BaseSqlite.LireTagsManuels(hero, _base.Chemin));
    }

    [Fact]
    public void TagsParHero_FusionneManuelsEtRecenses_GardeLeLibelleRecense()
    {
        var alpha = AjouterHero(Alpha);
        var beta = AjouterHero(Beta);
        BaseSqlite.EnregistrerCompetence(alpha, PremiereCompetence, TypeCompetence, [TagSoigner], _base.Chemin);
        BaseSqlite.EcrireTagsManuels(alpha, [TagSoignerMinuscule, TagZone], _base.Chemin);
        BaseSqlite.EcrireTagsManuels(beta, [TagSoutien], _base.Chemin);

        var tags = BaseSqlite.TagsParHero(_base.Chemin);

        Assert.Equal([TagZone, TagSoigner], tags[alpha]);
        Assert.Equal([TagSoutien], tags[beta]);
    }

    [Fact]
    public void HerosAyantTag_TrouveLesHerosAvecTagManuel()
    {
        var alpha = AjouterHero(Alpha);
        var beta = AjouterHero(Beta);
        BaseSqlite.EnregistrerCompetence(beta, PremiereCompetence, TypeCompetence, [TagSoigner], _base.Chemin);
        BaseSqlite.EcrireTagsManuels(alpha, [TagSoigner], _base.Chemin);

        Assert.Equal([alpha, beta], BaseSqlite.HerosAyantTag(TagSoignerMinuscule, _base.Chemin));
    }

    [Fact]
    public void ListerTagsProposes_UnionDesTagsSansDoublon_TrieParTag()
    {
        var alpha = AjouterHero(Alpha);
        var beta = AjouterHero(Beta);
        BaseSqlite.EnregistrerCompetence(beta, PremiereCompetence, TypeCompetence, [TagSoigner], _base.Chemin);
        BaseSqlite.EcrireTagsManuels(alpha, [TagSoignerMinuscule, TagSoutien], _base.Chemin);

        Assert.Equal([TagSoigner, TagSoutien], BaseSqlite.ListerTagsProposes(_base.Chemin));
    }

    [Fact]
    public void NouveauRecensement_NeTouchePasLesTagsManuels()
    {
        var hero = AjouterHero(Alpha);
        BaseSqlite.EcrireTagsManuels(hero, [TagSoutien], _base.Chemin);

        BaseSqlite.EnregistrerCompetence(hero, PremiereCompetence, TypeCompetence, [TagZone], _base.Chemin);
        BaseSqlite.EnregistrerCompetence(hero, PremiereCompetence, TypeCompetence, [], _base.Chemin);

        Assert.Equal([TagSoutien], BaseSqlite.LireTagsManuels(hero, _base.Chemin));
    }

    [Fact]
    public void SupprimerHero_EmporteSesTagsManuels()
    {
        var hero = AjouterHero(Alpha);
        BaseSqlite.EcrireTagsManuels(hero, [TagSoutien], _base.Chemin);

        BaseSqlite.SupprimerHero(hero, _base.Chemin);

        Assert.Empty(BaseSqlite.ListerTagsProposes(_base.Chemin));
        Assert.Empty(BaseSqlite.TagsParHero(_base.Chemin));
    }

    [Fact]
    public void BaseVersionSept_MonteALaVersionCouranteEtGardeSesDonnees()
    {
        var hero = AjouterHero(Alpha);
        BaseSqlite.EnregistrerCompetence(hero, PremiereCompetence, TypeCompetence, [TagZone], _base.Chemin);
        _base.ExecuterSql(SqlRetourVersionAvantTagsManuels);
        Assert.Equal(VersionAvantTagsManuels, _base.LireVersion());

        var tags = BaseSqlite.TagsParHero(_base.Chemin);

        Assert.Equal([TagZone], tags[hero]);
        Assert.Empty(BaseSqlite.LireTagsManuels(hero, _base.Chemin));
        Assert.Equal(VersionCourante, _base.LireVersion());
    }
}
