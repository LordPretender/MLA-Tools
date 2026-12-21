using static MlaTools.Constantes;

namespace MlaTools;

/// <summary>Dialogue des réglages d'une équipe du Générateur, un onglet par critère ; le minimum d'étoiles de l'équipe n'existe que dans le mode « meilleure équipe d'abord ».</summary>
internal sealed class FormReglageEquipe : FormDialogue
{
    private const string LibelleMinimum = "Étoiles mini pour l'équipe";
    private const string LibelleMinimumHeros = "Étoiles mini pour les héros";
    private const string MessageBientot = "Pas encore disponible.";
    private const string MessageFactionBannie = "Cette faction est bannie dans cette équipe.";
    private const string MessageFactionImposee = "Cette faction est imposée dans cette équipe.";
    private const string OngletHeros = "Héros";
    private const string OngletRoles = "Rôles";
    private const string OngletFactions = "Factions";
    private const string OngletEquipement = "Équipement";
    private const string OngletEtoiles = "Étoiles";
    private const string OngletDegats = "Dégâts";
    private const string LibelleDegatsPortee = "Portée";
    private const string LibelleDegatsType = "Type de dégâts";
    private const string LibelleDegatsZone = "Zone";
    private const string LibelleAucune = "(aucune contrainte)";
    private const string LibelleTags = "Tags de compétences (au moins un héros de l'équipe doit porter chaque tag coché)";
    private const string MessageDegats = "Exigé de tous les héros de l'équipe ; les critères choisis se cumulent.";
    private const string LibelleReinitialiser = "Réinitialiser";
    private const int LargeurChamp = 70;
    private const int LargeurListeDegats = 150;

    private readonly int _equipe;
    private readonly IReadOnlyList<HeroStocke> _heros;
    private readonly NumericUpDown? _minimum;
    private readonly NumericUpDown _minimumHeros;
    private readonly ListBox _imposes = new() { Dock = DockStyle.Fill, IntegralHeight = false };
    private readonly ListBox _bannis = new() { Dock = DockStyle.Fill, IntegralHeight = false };
    private readonly CheckedListBox _factionsImposees = ConstruireListeFactions();
    private readonly CheckedListBox _factionsBannies = ConstruireListeFactions();
    private readonly ComboBox _portee;
    private readonly ComboBox _typeDegats;
    private readonly ComboBox _zone;
    private readonly CheckedListBox _tags;
    // Remplir les listes coche des cases : ces cochages ne sont pas des saisies et ne doivent pas toucher aux réglages.
    private bool _remplissage;

    /// <param name="equipe">Index de l'équipe, à partir de 0.</param>
    /// <param name="etoilesMinimum">Minimum courant ; nul quand le réglage n'existe pas dans le mode courant.</param>
    /// <param name="reglages">Réglages de toutes les équipes ; le dialogue travaille sur une copie, rendue par <see cref="Reglages"/>.</param>
    /// <param name="heros">Héros de la base, pour nommer et choisir les héros imposés ou bannis.</param>
    /// <param name="tagsRecenses">Libellés des tags de compétences proposés pour le critère « au moins un ».</param>
    public FormReglageEquipe(int equipe, int? etoilesMinimum, ReglagesEquipes reglages, IReadOnlyList<HeroStocke> heros, IReadOnlyList<string> tagsRecenses)
        : base($"Réglages — Équipe {equipe + 1}", new Size(460, 380))
    {
        _equipe = equipe;
        _heros = heros;
        Reglages = reglages.Copier();
        _portee = ConstruireListeChoix(MoteurEquipes.Portees, Reglages.Portee(equipe));
        _typeDegats = ConstruireListeChoix(MoteurEquipes.TypesDegats, Reglages.TypeDegats(equipe));
        _zone = ConstruireListeChoix(MoteurEquipes.Zones, Reglages.Zone(equipe));
        _tags = ConstruireListeTags(tagsRecenses, Reglages.TagsAuMoinsUn(equipe));

        var onglets = new TabControl { Dock = DockStyle.Fill };
        onglets.TabPages.Add(ConstruireOngletHeros());
        onglets.TabPages.Add(ConstruireOngletVide(OngletRoles));
        onglets.TabPages.Add(ConstruireOngletFactions());
        onglets.TabPages.Add(ConstruireOngletVide(OngletEquipement));
        onglets.TabPages.Add(ConstruireOngletDegats());
        var tableEtoiles = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2 };
        if (etoilesMinimum is { } valeur)
        {
            _minimum = new NumericUpDown { Minimum = 0, Maximum = FormOptionsGeneration.EtoilesMinimumMax, Value = valeur, Width = LargeurChamp };
            OutilsDialogue.AjouterLigne(tableEtoiles, LibelleMinimum, _minimum);
        }
        _minimumHeros = new NumericUpDown { Minimum = 0, Maximum = FormOptionsGeneration.EtoilesMinimumMax, Value = Reglages.EtoilesMiniHeros(equipe), Width = LargeurChamp };
        OutilsDialogue.AjouterLigne(tableEtoiles, LibelleMinimumHeros, _minimumHeros);
        onglets.TabPages.Add(ConstruireOnglet(OngletEtoiles, tableEtoiles));

        // Le seuil par héros vit dans Reglages avec les autres critères : il s'y reporte à la validation seulement.
        var boutons = ConstruireBoutons(() =>
        {
            Reglages.FixerEtoilesMiniHeros(_equipe, (int)_minimumHeros.Value);
            Reglages.FixerPortee(_equipe, ValeurChoisie(_portee));
            Reglages.FixerTypeDegats(_equipe, ValeurChoisie(_typeDegats));
            Reglages.FixerZone(_equipe, ValeurChoisie(_zone));
            DialogResult = DialogResult.OK;
        });
        var reinitialiser = new Button { Text = LibelleReinitialiser, AutoSize = true };
        reinitialiser.Click += (_, _) => Reinitialiser();
        boutons.Controls.Add(reinitialiser);
        Controls.Add(onglets);
        Controls.Add(boutons);
        RemplirListes();
    }

    /// <summary>Réglages de toutes les équipes tels que saisis.</summary>
    public ReglagesEquipes Reglages { get; }

    /// <summary>Minimum saisi ; nul quand le réglage n'était pas proposé.</summary>
    public int? EtoilesMinimum => _minimum is null ? null : (int)_minimum.Value;
    private static TabPage ConstruireOnglet(string titre, Control contenu)
    {
        var page = new TabPage(titre) { Padding = new Padding(10) };
        page.Controls.Add(contenu);
        return page;
    }

    private static TabPage ConstruireOngletVide(string titre) =>
        ConstruireOnglet(titre, new Label { Text = MessageBientot, Dock = DockStyle.Top, AutoSize = true, ForeColor = Color.DimGray });

    private TabPage ConstruireOngletHeros()
    {
        var table = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 3 };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        table.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        table.Controls.Add(new Label { Text = "Héros imposés", AutoSize = true }, 0, 0);
        table.Controls.Add(new Label { Text = "Héros bannis", AutoSize = true }, 1, 0);
        table.Controls.Add(_imposes, 0, 1);
        table.Controls.Add(_bannis, 1, 1);
        table.Controls.Add(BarreListe(AjouterImpose, () => Retirer(_imposes, Reglages.RetirerImpose)), 0, 2);
        table.Controls.Add(BarreListe(AjouterBanni, () => Retirer(_bannis, Reglages.RetirerBanni)), 1, 2);
        return ConstruireOnglet(OngletHeros, table);
    }

    private static ComboBox ConstruireListeChoix(IEnumerable<string> valeurs, string? courante)
    {
        var liste = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = LargeurListeDegats };
        liste.Items.Add(LibelleAucune);
        liste.Items.AddRange([.. valeurs]);
        liste.SelectedItem = courante ?? LibelleAucune;
        return liste;
    }

    // Le libellé « aucune contrainte » n'est pas une valeur du moteur : il se traduit en null.
    private static string? ValeurChoisie(ComboBox liste) => liste.SelectedItem is string valeur && valeur != LibelleAucune ? valeur : null;

    // Un tag déjà réglé mais absent du recensement reste proposé (sous sa forme normalisée) : un critère actif ne doit jamais être invisible.
    private static CheckedListBox ConstruireListeTags(IEnumerable<string> recenses, IEnumerable<string> reglees)
    {
        var liste = new CheckedListBox { Dock = DockStyle.Fill, IntegralHeight = false, CheckOnClick = true };
        var libelles = recenses.ToList();
        var cles = libelles.Select(Referentiel.NormaliserTag).ToHashSet();
        liste.Items.AddRange([.. libelles, .. reglees.Where(t => !cles.Contains(t))]);
        return liste;
    }

    private TabPage ConstruireOngletDegats()
    {
        var table = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2 };
        OutilsDialogue.AjouterLigne(table, LibelleDegatsPortee, _portee);
        OutilsDialogue.AjouterLigne(table, LibelleDegatsType, _typeDegats);
        OutilsDialogue.AjouterLigne(table, LibelleDegatsZone, _zone);
        _tags.ItemCheck += (_, e) => BasculerTag(e);
        // Ordre d'ajout = ordre d'amarrage : la liste, qui remplit le reste, se pose en premier ; le texte d'aide reste tout en haut.
        var page = ConstruireOnglet(OngletDegats, _tags);
        page.Controls.Add(new Label { Text = LibelleTags, Dock = DockStyle.Top, AutoSize = true });
        page.Controls.Add(table);
        page.Controls.Add(new Label { Text = MessageDegats, Dock = DockStyle.Top, AutoSize = true, ForeColor = Color.DimGray });
        return page;
    }

    private void BasculerTag(ItemCheckEventArgs e)
    {
        if (_remplissage)
        {
            return;
        }
        var tag = (string)_tags.Items[e.Index];
        if (e.NewValue == CheckState.Checked)
        {
            Reglages.AjouterTagAuMoinsUn(_equipe, tag);
        }
        else
        {
            Reglages.RetirerTagAuMoinsUn(_equipe, tag);
        }
    }

    private static CheckedListBox ConstruireListeFactions()
    {
        var liste = new CheckedListBox { Dock = DockStyle.Fill, IntegralHeight = false, CheckOnClick = true };
        liste.Items.AddRange([.. Referentiel.Factions]);
        return liste;
    }

    private TabPage ConstruireOngletFactions()
    {
        var table = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2 };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        table.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        table.Controls.Add(new Label { Text = "Factions imposées (au moins un héros)", AutoSize = true }, 0, 0);
        table.Controls.Add(new Label { Text = "Factions bannies (héros dont toutes les factions le sont)", AutoSize = true }, 1, 0);
        table.Controls.Add(_factionsImposees, 0, 1);
        table.Controls.Add(_factionsBannies, 1, 1);
        _factionsImposees.ItemCheck += (_, e) => BasculerFaction(_factionsImposees, e, Reglages.ImposerFaction, Reglages.RetirerFactionImposee, MessageFactionBannie);
        _factionsBannies.ItemCheck += (_, e) => BasculerFaction(_factionsBannies, e, Reglages.BannirFaction, Reglages.RetirerFactionBannie, MessageFactionImposee);
        return ConstruireOnglet(OngletFactions, table);
    }

    private void BasculerFaction(CheckedListBox liste, ItemCheckEventArgs e, Func<int, string, bool> enregistrer, Action<int, string> retirer, string messageRefus)
    {
        if (_remplissage)
        {
            return;
        }
        var faction = (string)liste.Items[e.Index];
        if (e.NewValue != CheckState.Checked)
        {
            retirer(_equipe, faction);
        }
        else if (!enregistrer(_equipe, faction))
        {
            e.NewValue = e.CurrentValue;
            MessageBox.Show(this, messageRefus, TitreApplication, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private static FlowLayoutPanel BarreListe(Action ajouter, Action retirer)
    {
        var barre = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
        var boutonAjouter = new Button { Text = "Ajouter", AutoSize = true };
        var boutonRetirer = new Button { Text = "Retirer", AutoSize = true };
        boutonAjouter.Click += (_, _) => ajouter();
        boutonRetirer.Click += (_, _) => retirer();
        barre.Controls.Add(boutonAjouter);
        barre.Controls.Add(boutonRetirer);
        return barre;
    }

    private void AjouterImpose() => Ajouter("Imposer un héros", Reglages.Imposes(_equipe), Reglages.Imposer, "Ce héros est déjà imposé à une autre équipe ou banni ici.");

    private void AjouterBanni() => Ajouter("Bannir un héros", Reglages.Bannis(_equipe), Reglages.Bannir, "Ce héros est imposé dans cette équipe.");

    private void Ajouter(string titre, IReadOnlyCollection<int> dejaChoisis, Func<int, int, bool> enregistrer, string messageRefus)
    {
        var candidats = _heros.Where(h => !dejaChoisis.Contains(h.Id)).OrderBy(h => h.Hero.Nom, StringComparer.CurrentCultureIgnoreCase).ToList();
        using var choix = new FormChoixHero(titre, candidats);
        if (choix.ShowDialog(this) != DialogResult.OK || choix.Resultat is not { } id)
        {
            return;
        }
        if (!enregistrer(_equipe, id))
        {
            MessageBox.Show(this, messageRefus, TitreApplication, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        RemplirListes();
    }

    private void Retirer(ListBox liste, Action<int, int> retirer)
    {
        if (liste.SelectedItem is not Entree entree)
        {
            return;
        }
        retirer(_equipe, entree.Id);
        RemplirListes();
    }

    private void Reinitialiser()
    {
        Reglages.Reinitialiser(_equipe);
        if (_minimum is not null)
        {
            _minimum.Value = 0;
        }
        _minimumHeros.Value = 0;
        _portee.SelectedItem = LibelleAucune;
        _typeDegats.SelectedItem = LibelleAucune;
        _zone.SelectedItem = LibelleAucune;
        RemplirListes();
    }

    private void RemplirListes()
    {
        Remplir(_imposes, Reglages.Imposes(_equipe));
        Remplir(_bannis, Reglages.Bannis(_equipe));
        _remplissage = true;
        Cocher(_factionsImposees, Reglages.FactionsImposees(_equipe).Contains);
        Cocher(_factionsBannies, Reglages.FactionsBannies(_equipe).Contains);
        var tagsRegles = Reglages.TagsAuMoinsUn(_equipe);
        // Les tags se stockent normalisés : l'élément affiché, lui, garde son libellé lu.
        Cocher(_tags, libelle => tagsRegles.Contains(Referentiel.NormaliserTag(libelle)));
        _remplissage = false;
    }

    private static void Cocher(CheckedListBox liste, Func<string, bool> estCoche)
    {
        for (var i = 0; i < liste.Items.Count; i++)
        {
            liste.SetItemChecked(i, estCoche((string)liste.Items[i]));
        }
    }

    private void Remplir(ListBox liste, IEnumerable<int> ids)
    {
        liste.Items.Clear();
        liste.Items.AddRange([.. ids
            .Select(id => new Entree(id, _heros.FirstOrDefault(h => h.Id == id)?.Hero.Nom ?? $"#{id}"))
            .OrderBy(e => e.Nom, StringComparer.CurrentCultureIgnoreCase)]);
    }

    private sealed record Entree(int Id, string Nom)
    {
        public override string ToString() => Nom;
    }
}
