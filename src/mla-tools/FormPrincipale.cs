using System.Globalization;
using System.Text.Json;
using static MlaTools.Constantes;

namespace MlaTools;

internal sealed class FormPrincipale : FormBase
{
    private const string LibelleCalibrer = "Calibrer";
    private const string NomEtapeSimple = "héros normal";
    private const string NomEtapeHybride = "héros hybride";
    private const string NomEtapeHybrideCapacite = "héros hybride à capacité spéciale";
    private const string NomEtapeFicheCompetences = "fiche des compétences et flèche suivante";
    private const string NomEtapePopup = "popup d'une compétence";
    private const string LibelleTesterFleche = "Tester la flèche";
    private const string LibelleOptionsReplie = "Options avancées ▸";
    private const string LibelleOptionsDeplie = "Options avancées ▾";
    private const string AideFenetre = "Dans le jeu, affichez la fiche « Info » d'un héros et réduisez la taille des héros (sans cela, les noms sont mal lus), puis choisissez la fenêtre du jeu.";
    private const string AideCalibrage = "À faire une fois, ou si l'affichage du jeu change : l'assistant vous guide étape par étape.";
    private const string AideLectureDisponible = "Lisez le héros affiché, ou parcourez la liste avec la flèche suivante.";
    private const string RaisonCalibrerDisposition = "Calibrez d'abord au moins une disposition.";
    private const string RaisonCalibrerFleche = "Calibrez d'abord au moins une disposition et la flèche suivante.";
    private const string RaisonCalibrerCompetences = "Pour lire les compétences, calibrez d'abord les compétences, la flèche et la popup.";
    private const string PreparationCommune = "La fenêtre du jeu doit avoir sa taille d'origine.";
    private const string PreparationSimple = "Dans le jeu, affichez la fiche « Info » d'un héros normal (une seule faction), onglet Héros, puis cliquez sur le bouton de cette fiche qui réduit la taille des héros.";
    private const string PreparationHybride = "Dans le jeu, affichez la fiche « Info » d'un héros hybride (deux factions), onglet Héros, puis cliquez sur le bouton de cette fiche qui réduit la taille des héros.";
    private const string PreparationHybrideCapacite = "Dans le jeu, affichez la fiche « Info » d'un héros hybride qui montre une capacité spéciale sous ses factions (ex. « Pause temporelle »), onglet Héros, puis cliquez sur le bouton de cette fiche qui réduit la taille des héros.";
    private const string PreparationFicheCompetences = "Dans le jeu, affichez la fiche « Info » d'un héros, onglet Compétence actif, sans popup ouverte : l'onglet, les 4 icônes de compétence et la flèche « > » (héros suivant) doivent être bien visibles.";
    private const string PreparationPopup = "Dans le jeu, affichez la fiche « Info » d'un héros, onglet Compétence actif, puis ouvrez la popup d'une compétence qui affiche au moins 2 tags.";
    private const string MessageChoisirFenetre = "Choisissez d'abord la fenêtre du jeu.";
    private const string MessageAucunTag = "Aucun tag de compétence n'est recensé : lisez des héros avec la case « Lire aussi les compétences » cochée, puis enregistrez-les.";
    private const string EtatFait = "fait";
    private const string EtatAFaire = "à faire";
    private const int NombreHerosParDefaut = 50;
    private const int PasDelaiMs = 100;
    private const int LargeurTexteAide = 520;
    private static readonly Color CouleurEtatComplet = Color.FromArgb(16, 124, 16);
    private static readonly Color CouleurEtatIncomplet = Color.FromArgb(196, 89, 17);

    private bool _rafraichissementEnCours;
    private readonly Font _police;
    private readonly List<(IntPtr Fenetre, string Titre)> _fenetresListees = [];
    private readonly ComboBox _selecteurFenetre = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 340 };
    private readonly Button _boutonRafraichir = new() { Text = "Rafraîchir", AutoSize = true };
    private readonly Button _boutonCalibrer = new() { Text = LibelleCalibrer + "…", AutoSize = true };
    private readonly Label _etatCalibrage = new() { AutoSize = true, Margin = new Padding(12, 8, 3, 0) };
    private readonly Label _aideLecture = new() { AutoSize = true, MaximumSize = new Size(LargeurTexteAide, 0), Margin = new Padding(0, 0, 0, 6) };
    private readonly Button _boutonLire = new() { Text = "Lire le héros affiché", AutoSize = true };
    private readonly Button _boutonLireTous = new() { Text = "Lire les héros", AutoSize = true };
    private readonly LinkLabel _lienOptions = new() { Text = LibelleOptionsReplie, AutoSize = true };
    private readonly FlowLayoutPanel _panneauOptions = new() { AutoSize = true, WrapContents = false, Margin = new Padding(0), Visible = false };
    private readonly CheckBox _lireCompetences = new() { Text = "Lire aussi les compétences (recensement des tags)", AutoSize = true, Checked = true };
    private readonly NumericUpDown _nombreHeros = new()
    {
        Minimum = 1,
        Maximum = Scanner.LimiteHeros,
        Value = NombreHerosParDefaut,
        Width = 60,
    };
    private readonly NumericUpDown _delaiApresClic = new()
    {
        Minimum = Navigation.DelaiMinMs,
        Maximum = Navigation.DelaiMaxMs,
        Increment = PasDelaiMs,
        Value = Navigation.DelaiParDefautMs,
        Width = 70,
    };

    public FormPrincipale()
    {
        _police = new Font(OutilsDialogue.NomPolice, OutilsDialogue.TaillePolice);
        Font = _police;
        BackColor = OutilsDialogue.FondFenetre;
        Text = TitreApplication;
        // Redimensionnable : le plancher est la plus petite taille où les trois blocs tiennent sans défilement horizontal.
        ClientSize = new Size(560, 470);
        MinimumSize = SizeFromClientSize(new Size(540, 400));
        var menu = ConstruireMenu();
        Controls.Add(ConstruireColonne());
        Controls.Add(menu);
        MainMenuStrip = menu;
        AbonnerEvenements();
    }

    private MenuStrip ConstruireMenu()
    {
        var menu = new MenuStrip();
        var outils = new ToolStripMenuItem("Outils");
        outils.DropDownItems.Add("Tags de compétences recensés", null, (_, _) => AfficherTagsCompetences());
        outils.DropDownItems.Add(LibelleTesterFleche, null, (_, _) => TesterFleche());
        menu.Items.Add(outils);
        return menu;
    }

    private static Label Aide(string texte) =>
        new() { Text = texte, AutoSize = true, MaximumSize = new Size(LargeurTexteAide, 0), Margin = new Padding(0, 0, 0, 6) };

    private TableLayoutPanel ConstruireColonne()
    {
        // Une colonne pleine largeur dont chaque ligne suit son contenu : maximisée, les groupes s'étirent sans disperser les boutons.
        var colonne = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(12), AutoScroll = true };
        colonne.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        var ligneFenetre = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0) };
        ligneFenetre.Controls.Add(_selecteurFenetre);
        ligneFenetre.Controls.Add(_boutonRafraichir);
        colonne.Controls.Add(OutilsDialogue.Groupe("1. Fenêtre du jeu", OutilsDialogue.Pile(Aide(AideFenetre), ligneFenetre)));

        var ligneCalibrage = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0) };
        ligneCalibrage.Controls.Add(_boutonCalibrer);
        ligneCalibrage.Controls.Add(_etatCalibrage);
        colonne.Controls.Add(OutilsDialogue.Groupe("2. Calibrage", OutilsDialogue.Pile(Aide(AideCalibrage), ligneCalibrage)));

        var ligneLireTous = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 0, 0, 6) };
        ligneLireTous.Controls.Add(_boutonLireTous);
        ligneLireTous.Controls.Add(new Label { Text = "Nombre de héros à lire :", AutoSize = true, Margin = new Padding(12, 8, 3, 0) });
        ligneLireTous.Controls.Add(_nombreHeros);

        _panneauOptions.Controls.Add(new Label { Text = "Délai après chaque clic (ms) :", AutoSize = true, Margin = new Padding(3, 8, 3, 0) });
        _panneauOptions.Controls.Add(_delaiApresClic);
        colonne.Controls.Add(OutilsDialogue.Groupe("3. Lecture",
            OutilsDialogue.Pile(_aideLecture, ligneLireTous, _boutonLire, _lireCompetences, _lienOptions, _panneauOptions)));
        return colonne;
    }

    private void AbonnerEvenements()
    {
        _boutonRafraichir.Click += (_, _) => RafraichirFenetres();
        _boutonCalibrer.Click += (_, _) => LancerAssistantCalibrage();
        _boutonLire.Click += OnLireHeros;
        _boutonLireTous.Click += OnLireTous;
        _selecteurFenetre.SelectedIndexChanged += (_, _) =>
        {
            if (!_rafraichissementEnCours)
            {
                MettreAJourEtats();
            }
        };
        _lireCompetences.CheckedChanged += (_, _) => MettreAJourEtats();
        _lienOptions.LinkClicked += (_, _) =>
        {
            _panneauOptions.Visible = !_panneauOptions.Visible;
            _lienOptions.Text = _panneauOptions.Visible ? LibelleOptionsDeplie : LibelleOptionsReplie;
        };
        Load += (_, _) =>
        {
            RestaurerReglagesLecture();
            RafraichirFenetres();
        };
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _police.Dispose();
        }
    }

    private ConfigZones LireConfig()
    {
        try
        {
            return ConfigZones.Charger();
        }
        catch (Exception ex) when (EstErreurAttendue(ex))
        {
            AfficherAvertissement(ex.Message);
            return new ConfigZones();
        }
    }

    private static bool EstErreurAttendue(Exception ex) =>
        BaseSqlite.EstErreurAcces(ex) || ex is JsonException;

    // Une base illisible ou une valeur absente laisse les valeurs par défaut : ces réglages ne valent pas un blocage.
    private void RestaurerReglagesLecture()
    {
        Dictionary<string, string> parametres;
        try
        {
            parametres = BaseSqlite.LireParametres(BaseSqlite.CheminParDefaut);
        }
        catch (Exception ex) when (EstErreurAttendue(ex))
        {
            return;
        }

        Restaurer(_nombreHeros, parametres, BaseSqlite.CleNombreHerosALire);
        Restaurer(_delaiApresClic, parametres, BaseSqlite.CleDelaiApresClic);
        if (parametres.TryGetValue(BaseSqlite.CleLireCompetences, out var lireCompetences))
        {
            _lireCompetences.Checked = lireCompetences == BaseSqlite.MarqueurPresent;
        }
    }

    private static void Restaurer(NumericUpDown champ, Dictionary<string, string> parametres, string cle)
    {
        if (parametres.TryGetValue(cle, out var texte) && int.TryParse(texte, NumberStyles.Integer, CultureInfo.InvariantCulture, out var valeur))
        {
            champ.Value = Math.Clamp(valeur, champ.Minimum, champ.Maximum);
        }
    }

    private void MemoriserReglagesLecture()
    {
        try
        {
            BaseSqlite.EcrireParametre(BaseSqlite.CleNombreHerosALire, _nombreHeros.Value.ToString(CultureInfo.InvariantCulture), BaseSqlite.CheminParDefaut);
            BaseSqlite.EcrireParametre(BaseSqlite.CleDelaiApresClic, _delaiApresClic.Value.ToString(CultureInfo.InvariantCulture), BaseSqlite.CheminParDefaut);
            BaseSqlite.EcrireParametre(BaseSqlite.CleLireCompetences, _lireCompetences.Checked ? BaseSqlite.MarqueurPresent : BaseSqlite.MarqueurAbsent, BaseSqlite.CheminParDefaut);
        }
        catch (Exception ex) when (EstErreurAttendue(ex))
        {
            AfficherAvertissement($"Réglages de lecture non mémorisés : {ex.Message}");
        }
    }

    private void AfficherTagsCompetences()
    {
        IReadOnlyList<TagRecense> tags;
        try
        {
            tags = BaseSqlite.ListerTagsDistincts(BaseSqlite.CheminParDefaut);
        }
        catch (Exception ex) when (EstErreurAttendue(ex))
        {
            AfficherAvertissement(ex.Message);
            return;
        }

        if (tags.Count == 0)
        {
            AfficherAvertissement(MessageAucunTag);
            return;
        }

        using var formulaire = new FormTagsCompetences(tags);
        formulaire.ShowDialog(this);
    }

    private void AfficherAvertissement(string message) =>
        MessageBox.Show(this, message, TitreApplication, MessageBoxButtons.OK, MessageBoxIcon.Warning);

    private void RafraichirFenetres()
    {
        var titreVoulu = (string?)_selecteurFenetre.SelectedItem;
        if (titreVoulu is null)
        {
            var memorise = LireConfig().TitreFenetre;
            titreVoulu = memorise.Length > 0 ? memorise : null;
        }

        // Vider puis remplir la liste déclenche SelectedIndexChanged à chaque étape, et chaque mise à jour relit le calibrage sur disque.
        _rafraichissementEnCours = true;
        try
        {
            _fenetresListees.Clear();
            _selecteurFenetre.Items.Clear();
            foreach (var fenetre in FenetreCapture.ListerFenetres().Where(f => f.Fenetre != Handle))
            {
                _fenetresListees.Add(fenetre);
                _selecteurFenetre.Items.Add(fenetre.Titre);
            }

            _selecteurFenetre.SelectedIndex = titreVoulu is null ? -1 : _selecteurFenetre.Items.IndexOf(titreVoulu);
        }
        finally
        {
            _rafraichissementEnCours = false;
        }
        MettreAJourEtats();
    }

    private void MettreAJourEtats()
    {
        var config = LireConfig();
        var etapes = EtapesCalibrage();
        var faites = etapes.Count(e => e.Fait(config));
        _etatCalibrage.Text = $"{faites}/{etapes.Count} étapes {EtatFait}";
        _etatCalibrage.ForeColor = faites == etapes.Count ? CouleurEtatComplet : CouleurEtatIncomplet;

        // Un bouton grisé n'affiche pas d'infobulle : la raison s'écrit dans l'aide du bloc.
        var raisonLire = RaisonBlocage(config, false);
        var raisonLireTous = RaisonBlocage(config, true);
        _boutonLire.Enabled = raisonLire is null;
        _boutonLireTous.Enabled = raisonLireTous is null;
        _aideLecture.Text = raisonLire ?? raisonLireTous ?? AideLectureDisponible;
    }

    // Null quand la lecture est possible ; sinon ce qu'il reste à faire.
    private string? RaisonBlocage(ConfigZones config, bool parcourir)
    {
        if (_selecteurFenetre.SelectedIndex < 0)
        {
            return MessageChoisirFenetre;
        }
        if (config.Dispositions.Count == 0)
        {
            return RaisonCalibrerDisposition;
        }
        if (parcourir && !config.Globales.ContainsKey(Dispositions.ZoneFlecheSuivante))
        {
            return RaisonCalibrerFleche;
        }
        return _lireCompetences.Checked && !Dispositions.ZonesGlobales.All(config.Globales.ContainsKey) ? RaisonCalibrerCompetences : null;
    }

    private sealed record EtapeCalibrage(string Nom, string Preparation, Func<ConfigZones, bool> Fait, Func<Bitmap, string, bool> Lancer);

    private List<EtapeCalibrage> EtapesCalibrage() =>
    [
        EtapeDisposition(NomEtapeSimple, PreparationSimple, Dispositions.Simple),
        EtapeDisposition(NomEtapeHybride, PreparationHybride, Dispositions.Hybride),
        EtapeDisposition(NomEtapeHybrideCapacite, PreparationHybrideCapacite, Dispositions.HybrideCapacite),
        EtapeLot(NomEtapeFicheCompetences, PreparationFicheCompetences, Dispositions.LotFicheCompetences),
        EtapeLot(NomEtapePopup, PreparationPopup, Dispositions.LotPopup),
    ];

    private EtapeCalibrage EtapeDisposition(string nom, string preparation, string disposition) =>
        new(nom, preparation, config => config.Dispositions.ContainsKey(disposition),
            (image, titre) => Calibration.Lancer(image, titre, disposition, this));

    private EtapeCalibrage EtapeLot(string nom, string preparation, string[] lot) =>
        new(nom, preparation, config => lot.All(config.Globales.ContainsKey),
            (image, titre) => Calibration.LancerGlobales(image, titre, lot, this));

    // Retourne null après avoir signalé le problème à l'utilisateur.
    private Bitmap? CapturerJeu(out string titre)
    {
        titre = "";
        if (FenetreChoisie() is not { } fenetre)
        {
            return null;
        }

        titre = _fenetresListees[_selecteurFenetre.SelectedIndex].Titre;
        Bitmap? image = null;
        var erreur = MasquerPendant(() =>
        {
            FenetreCapture.AmenerAuPremierPlan(fenetre);
            image = FenetreCapture.Capturer(fenetre);
        });

        if (image is null)
        {
            AfficherAvertissement(erreur!);
        }
        return image;
    }

    // Retourne null après avoir averti l'utilisateur.
    private IntPtr? FenetreChoisie()
    {
        if (_selecteurFenetre.SelectedIndex < 0)
        {
            AfficherAvertissement(MessageChoisirFenetre);
            return null;
        }
        return _fenetresListees[_selecteurFenetre.SelectedIndex].Fenetre;
    }

    // Cette fenêtre se réduit pour ne pas apparaître dans la capture du jeu ni recevoir le clic à sa place.
    // Hide() sur une fenêtre ouverte par ShowDialog la ferme : le Show() suivant lève alors ObjectDisposedException.
    // Retourne le message d'erreur attendue, ou null si l'action a réussi.
    private string? MasquerPendant(Action action)
    {
        WindowState = FormWindowState.Minimized;
        try
        {
            action();
            return null;
        }
        catch (InvalidOperationException ex)
        {
            return ex.Message;
        }
        finally
        {
            WindowState = FormWindowState.Normal;
        }
    }

    private void TesterFleche()
    {
        if (FenetreChoisie() is not { } fenetre)
        {
            return;
        }

        var config = LireConfig();
        var erreur = MasquerPendant(() => Navigation.CliquerFleche(fenetre, config));
        if (erreur is not null)
        {
            AfficherAvertissement(erreur);
        }
    }

    private async void OnLireHeros(object? sender, EventArgs e)
    {
        var config = LireConfig();
        if (RaisonBlocage(config, false) is { } raison)
        {
            AfficherAvertissement(raison);
            return;
        }

        // Les compétences exigent des clics dans le jeu : le scan d'un seul héros (sans clic sur la flèche) les lit.
        if (_lireCompetences.Checked)
        {
            if (FenetreChoisie() is { } fenetreJeu)
            {
                await ScannerEtAfficherAsync(_boutonLire, fenetreJeu, config, 1);
            }
            return;
        }

        using var image = CapturerJeu(out _);
        if (image is null)
        {
            return;
        }

        _boutonLire.Enabled = false;
        try
        {
            var hero = await LecteurHeros.LireAsync(image, config);
            using var formulaire = new FormHeros([hero]);
            formulaire.ShowDialog(this);
        }
        catch (Exception ex) when (EstErreurAttendue(ex))
        {
            AfficherAvertissement(ex.Message);
        }
        finally
        {
            MettreAJourEtats();
        }
    }

    private async void OnLireTous(object? sender, EventArgs e)
    {
        var config = LireConfig();
        if (RaisonBlocage(config, true) is { } raison)
        {
            AfficherAvertissement(raison);
            return;
        }
        if (FenetreChoisie() is not { } fenetre)
        {
            return;
        }

        await ScannerEtAfficherAsync(_boutonLireTous, fenetre, config, (int)_nombreHeros.Value);
    }

    private async Task ScannerEtAfficherAsync(Button bouton, IntPtr fenetre, ConfigZones config, int nombre)
    {
        MemoriserReglagesLecture();
        bouton.Enabled = false;
        var (resultat, erreur) = await LancerScanAsync(fenetre, config, nombre, (int)_delaiApresClic.Value, _lireCompetences.Checked);
        MettreAJourEtats();

        if (erreur is not null)
        {
            AfficherAvertissement(erreur);
        }
        else if (resultat is not null)
        {
            AfficherResultatScan(resultat);
        }
    }

    // Cette fenêtre se réduit pour ne pas apparaître dans les captures ni recevoir les clics.
    // Hide() sur une fenêtre ouverte par ShowDialog la ferme, d'où l'ObjectDisposedException au Show() suivant.
    private async Task<(ResultatScan? Resultat, string? Erreur)> LancerScanAsync(IntPtr fenetre, ConfigZones config, int nombre, int delaiApresClicMs, bool lireCompetences)
    {
        WindowState = FormWindowState.Minimized;
        using var arret = new CancellationTokenSource();
        using var fenetreArret = new FormArret(arret);
        fenetreArret.Show();
        try
        {
            var progression = new Progress<int>(fenetreArret.MettreAJour);
            return (await Scanner.LireTousAsync(fenetre, config, nombre, delaiApresClicMs, lireCompetences, progression, arret.Token), null);
        }
        catch (Exception ex) when (EstErreurAttendue(ex))
        {
            return (null, ex.Message);
        }
        finally
        {
            fenetreArret.Close();
            WindowState = FormWindowState.Normal;
        }
    }

    private void AfficherResultatScan(ResultatScan resultat)
    {
        var aRevoir = resultat.Heros.Count(h => h.Alertes.Count > 0);
        var motif = resultat.Motif switch
        {
            MotifArret.RetourAuPremier => "retour au premier héros, la liste est complète",
            MotifArret.ClicSansEffet => "le clic sur la flèche n'a pas changé de héros (fin de liste ?)",
            MotifArret.NombreAtteint => "nombre de héros demandé atteint",
            _ => "arrêt demandé",
        };
        MessageBox.Show(this, $"Scan terminé : {motif}.\n{resultat.Heros.Count} héros lus, dont {aRevoir} à revoir.", TitreApplication);

        if (resultat.Heros.Count == 0)
        {
            return;
        }
        using var formulaire = new FormHeros(resultat.Heros.ToList());
        formulaire.ShowDialog(this);
    }

    private void LancerAssistantCalibrage()
    {
        if (FenetreChoisie() is null)
        {
            return;
        }

        var etapes = EtapesCalibrage();
        for (var i = 0; i < etapes.Count; i++)
        {
            var etape = etapes[i];
            var fait = etape.Fait(LireConfig());
            var action = fait ? "refaire" : "calibrer";
            var message = $"Étape {i + 1}/{etapes.Count} : {etape.Nom} ({(fait ? EtatFait : EtatAFaire)})\n\n{etape.Preparation}\n{PreparationCommune}\n\n"
                + $"Oui : {action} (l'écran sera capturé), Non : passer cette étape, Annuler : arrêter.";
            var reponse = MessageBox.Show(this, message, TitreApplication, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Information,
                fait ? MessageBoxDefaultButton.Button2 : MessageBoxDefaultButton.Button1);

            if (reponse == DialogResult.Cancel || (reponse == DialogResult.Yes && !CalibrerEtape(etape)))
            {
                break;
            }
        }
        MettreAJourEtats();
    }

    // Retourne false si l'assistant doit s'arrêter (capture ou lecture impossible).
    private bool CalibrerEtape(EtapeCalibrage etape)
    {
        var image = CapturerJeu(out var titre);
        if (image is null)
        {
            return false;
        }

        try
        {
            etape.Lancer(image, titre);
            return true;
        }
        catch (Exception ex) when (EstErreurAttendue(ex))
        {
            AfficherAvertissement(ex.Message);
            return false;
        }
    }
}
