using System.Reflection;
using Xunit;

namespace MlaTools.Tests;

public class FormReglageEquipeTests
{
    private const int Equipe = 0;
    private const string LibelleOk = "OK";
    private const string LibelleReinitialiser = "Réinitialiser";
    private const string LibelleAucune = "(aucune contrainte)";
    private const string MethodeClic = "OnClick";
    private const string TagSoin = "Soigner";
    private const string TagControle = "Contrôler";
    // Forme normalisée d'un tag réglé mais absent du recensement : la liste le propose sous cette forme.
    private const string TagDisparu = "disparu";

    [Fact]
    public void Les_listes_degats_reprennent_les_reglages_de_l_equipe()
    {
        var reglages = ReglagesAvecDegats();

        using var form = new FormReglageEquipe(Equipe, null, reglages, [], []);

        Assert.Equal(MoteurEquipes.PorteeDistance, Liste(form, MoteurEquipes.PorteeMelee).SelectedItem);
        Assert.Equal(MoteurEquipes.TypeMagique, Liste(form, MoteurEquipes.TypePhysique).SelectedItem);
        Assert.Equal(MoteurEquipes.ZoneDeZone, Liste(form, MoteurEquipes.ZoneMonocible).SelectedItem);
    }

    [Fact]
    public void Une_equipe_sans_critere_de_degats_affiche_aucune_contrainte()
    {
        using var form = new FormReglageEquipe(Equipe, null, new ReglagesEquipes(), [], []);

        Assert.Equal(LibelleAucune, Liste(form, MoteurEquipes.PorteeMelee).SelectedItem);
        Assert.Equal(LibelleAucune, Liste(form, MoteurEquipes.TypePhysique).SelectedItem);
        Assert.Equal(LibelleAucune, Liste(form, MoteurEquipes.ZoneMonocible).SelectedItem);
    }

    [Fact]
    public void La_validation_reporte_les_choix_et_traduit_aucune_contrainte_en_null()
    {
        using var form = new FormReglageEquipe(Equipe, null, ReglagesAvecDegats(), [], []);
        Liste(form, MoteurEquipes.PorteeMelee).SelectedItem = MoteurEquipes.PorteeMelee;
        Liste(form, MoteurEquipes.TypePhysique).SelectedItem = LibelleAucune;

        Cliquer(form, LibelleOk);

        Assert.Equal(MoteurEquipes.PorteeMelee, form.Reglages.Portee(Equipe));
        Assert.Null(form.Reglages.TypeDegats(Equipe));
        Assert.Equal(MoteurEquipes.ZoneDeZone, form.Reglages.Zone(Equipe));
    }

    [Fact]
    public void Reinitialiser_remet_les_listes_a_aucune_contrainte()
    {
        using var form = new FormReglageEquipe(Equipe, null, ReglagesAvecDegats(), [], []);

        Cliquer(form, LibelleReinitialiser);

        Assert.Equal(LibelleAucune, Liste(form, MoteurEquipes.PorteeMelee).SelectedItem);
        Assert.Equal(LibelleAucune, Liste(form, MoteurEquipes.TypePhysique).SelectedItem);
        Assert.Equal(LibelleAucune, Liste(form, MoteurEquipes.ZoneMonocible).SelectedItem);
    }

    [Fact]
    public void La_liste_des_tags_coche_les_tags_regles_et_propose_ceux_absents_du_recensement()
    {
        var reglages = new ReglagesEquipes();
        reglages.AjouterTagAuMoinsUn(Equipe, TagSoin);
        reglages.AjouterTagAuMoinsUn(Equipe, TagDisparu);

        using var form = new FormReglageEquipe(Equipe, null, reglages, [], [TagSoin, TagControle]);

        var liste = ListeTags(form);
        Assert.Equal(3, liste.Items.Count);
        Assert.Equal([TagSoin, TagDisparu], liste.CheckedItems.Cast<string>());
    }

    [Fact]
    public void Cocher_et_decocher_un_tag_met_a_jour_les_reglages_de_l_equipe()
    {
        using var form = new FormReglageEquipe(Equipe, null, new ReglagesEquipes(), [], [TagSoin, TagControle]);
        var liste = ListeTags(form);

        liste.SetItemChecked(liste.Items.IndexOf(TagControle), true);
        Assert.Equal([Referentiel.NormaliserTag(TagControle)], form.Reglages.TagsAuMoinsUn(Equipe));

        liste.SetItemChecked(liste.Items.IndexOf(TagControle), false);
        Assert.Empty(form.Reglages.TagsAuMoinsUn(Equipe));
    }

    [Fact]
    public void Reinitialiser_decoche_les_tags()
    {
        var reglages = new ReglagesEquipes();
        reglages.AjouterTagAuMoinsUn(Equipe, TagSoin);
        using var form = new FormReglageEquipe(Equipe, null, reglages, [], [TagSoin]);

        Cliquer(form, LibelleReinitialiser);

        Assert.Empty(ListeTags(form).CheckedItems);
        Assert.Empty(form.Reglages.TagsAuMoinsUn(Equipe));
    }

    private static ReglagesEquipes ReglagesAvecDegats()
    {
        var reglages = new ReglagesEquipes();
        reglages.FixerPortee(Equipe, MoteurEquipes.PorteeDistance);
        reglages.FixerTypeDegats(Equipe, MoteurEquipes.TypeMagique);
        reglages.FixerZone(Equipe, MoteurEquipes.ZoneDeZone);
        return reglages;
    }

    // Les listes se reconnaissent à une valeur qu'elles proposent : l'ordre des contrôles n'est pas un contrat.
    private static ComboBox Liste(Control racine, string valeurProposee) =>
        Descendants(racine).OfType<ComboBox>().Single(c => c.Items.Contains(valeurProposee));

    // Les deux listes de factions portent des noms de faction : la liste des tags se reconnaît à un tag qu'elle propose.
    private static CheckedListBox ListeTags(Control racine) =>
        Descendants(racine).OfType<CheckedListBox>().Single(c => c.Items.Contains(TagSoin));

    // Un formulaire jamais affiché n'est pas visible : PerformClick resterait sans effet, on déclenche donc le clic directement.
    private static void Cliquer(Control racine, string texte)
    {
        var bouton = Descendants(racine).OfType<Button>().Single(b => b.Text == texte);
        typeof(Button).GetMethod(MethodeClic, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(bouton, [EventArgs.Empty]);
    }

    private static IEnumerable<Control> Descendants(Control racine) =>
        racine.Controls.Cast<Control>().SelectMany(c => Descendants(c).Prepend(c));
}
