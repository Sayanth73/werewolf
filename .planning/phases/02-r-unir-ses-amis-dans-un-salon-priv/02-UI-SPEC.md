---
phase: 2
slug: r-unir-ses-amis-dans-un-salon-priv
status: approved
reviewed_at: 2026-09-26
shadcn_initialized: false
preset: none
created: 2026-09-26
---

> **Mise à jour prioritaire du 28 septembre 2026 :** ce document ne prescrit plus aucun skill de design. Les maquettes validées remplacent les anciens choix esthétiques de l’agent. Les références à des paragraphes de l’ancien skill sont caduques ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.


# Phase 2 — Contrat UI : réunir ses amis dans un salon privé

> Source de vérité visuelle et d'interaction pour la phase 2. Les choix ci-dessous sont des **décisions agent** dans la délégation du 26 septembre 2026 ; ils ne sont pas présentés comme une validation esthétique du créateur. Contrôle technique `gsd-ui-checker` effectué le 26 septembre 2026 : six dimensions PASS après précision des libellés d’annulation.

## Design System

| Property | Value |
|----------|-------|
| Tool | Unity 6000.3 UGUI existant, `Canvas`, `CanvasScaler`, `InputSystemUIInputModule`, `Button`, `InputField`, `Text`, `Image` ; aucun framework web |
| Preset | Non applicable : projet Unity, aucun `components.json` ; porte shadcn non applicable |
| Component library | UGUI natif et composants projet réutilisables |
| Icon library | Aucune ; libellés textuels explicites, symboles décoratifs facultatifs sans porter l'information |
| Font | `LegacyRuntime.ttf` déjà utilisé par `PreviewControls`; vérifier les glyphes français en Player Mac/Windows. Une police originale ou sous licence vérifiée pourra la remplacer ultérieurement sans changer les mesures |

**Sources :** `02-CONTEXT.md` fixe les écrans, la palette charbon/ivoire/ambre, le feedback et l'accessibilité ; `02-PATTERNS.md` et `PreviewControls.cs` établissent UGUI/Input System ; `AGENTS.md` impose la référence visuelle validée à la conception, à l'implémentation et à la revue. Les composants UGUI sont natifs : aucune documentation de bibliothèque externe n'est nécessaire à ce contrat.

**Règle de composition :** afficher le salon comme une couche solide et calme sur la scène Campfire actuelle. Garder le feu et les sièges visibles autour de l'interface, sans refaire les assets de scène. Les commandes principales occupent une seule colonne de lecture. Les détails réseau sont dans « Connexion avancée », repliée par défaut. Pas de faux joueur, de rôle, de vote ou de contrôle vocal dans cette phase.

## Spacing Scale

Valeurs déclarées en unités UI à l'échelle 1 du `CanvasScaler` (`ScaleWithScreenSize`, référence 1280 × 720) :

| Token | Value | Usage |
|-------|-------|-------|
| xs | 4 px | Écart icône/texte et séparations fines |
| sm | 8 px | Espacement interne compact, libellé/champ |
| md | 16 px | Écart entre contrôles et lignes de présence |
| lg | 24 px | Marge interne de panneau, groupes |
| xl | 32 px | Écart entre sections |
| 2xl | 48 px | Séparation des zones principales |
| 3xl | 64 px | Marge externe à 1280 × 720 |

**Exceptions :** hauteur minimale de contrôle/focus 44 px et cible cliquable minimale 44 × 44 px ; hauteur de bouton primaire 52 px ; trait de focus 2 px. Ces mesures servent l'accessibilité, sans introduire un autre pas d'espacement. Gouttière externe minimale 24 px si fenêtre réduite. Aucun texte tronqué : les panneaux défilent verticalement à résolution ou échelle de texte contrainte.

**Gabarit :** panneau d'accueil de largeur maximale 560 px ; salon en deux régions, présence 600 px maximum et invitation 400 px maximum, avec écart 32 px, retour à une seule colonne sous 1100 px. La scène reste un arrière-plan, sans élément d'interface au centre exact du regard en mode observation. Le salon peut occuper plus d'espace lorsque le pointeur est libre ; Échap le referme vers la vue puis le rouvre de façon cohérente.

## Typography

Deux poids seulement : régulier 400 et gras 700 (`FontStyle.Normal`/`Bold` en UGUI). Les tailles ci-dessous sont les seules utilisées pour l'UI de phase 2 ; elles augmentent ensemble avec le réglage de taille du texte à 100 %, 125 % ou 150 %, sans modifier l'ordre de lecture.

| Role | Size | Weight | Line Height |
|------|------|--------|-------------|
| Aide / étiquette | 14 px | 400 ou 700 | 1.5 |
| Corps / champ / bouton | 16 px | 400 ou 700 | 1.5 |
| Titre de section / statut | 20 px | 700 | 1.3 |
| Titre d'écran | 28 px | 700 | 1.2 |

Employer alignement à gauche pour champs, erreurs, explications et présences. Noms de joueurs longs : une ligne à 24 caractères visibles maximum ; pseudo identique distingué par suffixe de présence stable et non secret. Éviter les capitales continues et les ellipses sur les actions. Dans UGUI, augmenter la hauteur des `RectTransform` selon la taille effective du texte ; ne pas réduire automatiquement la police sous ces valeurs.

## Color

Répartition cible de surfaces visibles, pas une règle de comptage des éléments :

| Role | Value | Usage |
|------|-------|-------|
| Dominant (60%) | charbon `#171B1E` | Voile de fond et panneaux principaux opaques |
| Secondary (30%) | ardoise `#293136` | Cartes de présence, champs et panneau avancé |
| Accent (10%) | ambre `#E4AD59` | Bouton primaire, focus clavier, statut connecté confirmé, action de copie réussie |
| Texte primaire | ivoire `#F6F0E4` | Titres, valeurs, actions sur fonds sombres |
| Texte secondaire | `#CBD3D0` | Aide, état d'attente et détails ; conserver une lecture nette |
| Destructive | `#E48777` | Quitter l'hébergement et erreurs bloquantes uniquement |

**Accent réservé à :** CTA de l'écran courant, contour de focus, indicateur « Connecté », confirmation ponctuelle après copie. Ne pas colorer tous les liens ou les lignes de joueurs en ambre. Employer un libellé en plus de toute couleur d'état. Champs invalides : bord destructif + message placé sous le champ ; ne jamais compter sur la couleur seule. Pour le contraste renforcé, rendre les panneaux entièrement opaques, éclaircir les textes secondaires vers ivoire, épaissir les contours de focus à 3 px et supprimer les décorations de faible contraste. Mesurer le contraste réel sur les rendus Player ; cible 4,5:1 pour texte courant, 3:1 pour grands textes et contours essentiels.

## Copywriting Contract

Tout le texte visible est en français et orienté action. Un jeton d'invitation est une capacité d'accès : le code complet n'apparaît que dans une zone dédiée du salon, jamais dans les notifications, logs, captures de preuve ni messages d'erreur. Sa copie est explicite et ne l'envoie à personne.

| Element | Copy |
|---------|------|
| Accueil titre | « Jouer entre amis » |
| Choix principaux | « Créer un salon » ; « Rejoindre un salon » |
| Champ pseudo | « Votre pseudo » ; aide « 1 à 24 caractères » |
| Champ invitation | « Code ou invitation » ; aide « Collez le code complet reçu de l'hôte » |
| CTA créer | « Créer le salon » |
| CTA rejoindre | « Rejoindre le salon » |
| Connexion avancée | « Connexion avancée » ; « Adresse annoncée » ; « Port TCP » ; aide « Pour des amis hors de votre réseau, l'adresse et le port de l'hôte doivent être accessibles. » |
| Attente création | « Ouverture du salon… » ; action « Annuler l’ouverture » |
| Attente connexion | « Connexion à l'hôte… » ; action « Annuler la connexion » |
| Salon titre | « Salon privé » ; compteur « {n}/12 joueurs présents » |
| Invitation | « Invitation » ; « Copier l'invitation » ; après copie « Invitation copiée » ; aide « Partagez-la seulement avec vos invités. » |
| Aucun autre invité | « Vous êtes seul dans le salon » ; « Copiez l'invitation pour faire venir vos amis. » |
| Moins de six | « En attente de joueurs : {n}/6 minimum » |
| Six à douze | « Groupe réuni : {n}/12 joueurs » |
| Lancement phase 2 | Bouton désactivé « Lancer la partie » ; aide persistante « La partie sera disponible dans la prochaine étape. » |
| Retour invité | « Quitter le salon » |
| Retour hôte | « Fermer le salon » ; confirmation « Fermer le salon ? Tous les invités seront déconnectés. » ; actions « Garder le salon ouvert » / « Fermer le salon » |
| Arrêt par l'hôte | « L'hôte a fermé le salon. Revenez à l'accueil pour créer ou rejoindre un salon. » |
| Erreur générique | « La connexion a échoué. Vérifiez l'invitation et l'accès à l'hôte, puis réessayez. » ; action « Réessayer la connexion » |

**Erreurs précises, une seule à la fois près du champ ou dans la zone de statut :**

| Cause | Texte | Action disponible |
|-------|-------|-------------------|
| Pseudo vide / invalide | « Saisissez un pseudo de 1 à 24 caractères, sans caractères de contrôle. » | Corriger le pseudo |
| Code mal formé, incomplet ou checksum faux | « Ce code est incomplet ou contient une erreur. Collez l'invitation complète. » | Corriger le code |
| Hôte injoignable ou délai dépassé | « L'hôte est injoignable. Vérifiez son adresse, son port et sa connexion. » | « Réessayer la connexion » |
| Certificat différent | « L'identité de l'hôte ne correspond pas à l'invitation. Demandez une nouvelle invitation. » | Retour au champ, aucune acceptation forcée |
| Salon plein | « Ce salon compte déjà 12 joueurs. Demandez à l'hôte de vous prévenir lorsqu'une place se libère. » | Retour à l'accueil |
| Version incompatible | « Cette invitation utilise une autre version du jeu. Utilisez la même version que l'hôte. » | Retour à l'accueil |
| Salon terminé ou accès refusé | « Ce salon n'est plus disponible. Demandez une nouvelle invitation à l'hôte. » | Retour au champ |

Ne pas afficher de « Connexion réussie » avant admission effective et réception de la liste autoritaire. Une adresse LAN annoncée doit être décrite comme utilisable sur le même réseau, jamais comme garantie Internet. Aucune mention de « code court » résolu universellement.

## Interaction & State Contract

| Écran / état | Composants Unity | Comportement obligatoire |
|--------------|------------------|--------------------------|
| Accueil | Deux `Button`, titre, accès « Accessibilité » | Focus initial sur « Créer un salon » ; sélectionner une voie ouvre le formulaire correspondant sans perdre le contexte scène. |
| Création | `InputField` pseudo, « Connexion avancée » repliable, `InputField` adresse/port dans ce panneau, CTA, retour | Valider localement avant réseau ; adresse LAN détectée proposée clairement, modifiable ; port explicite. Pendant ouverture, désactiver seulement la soumission, garder « Annuler l’ouverture ». |
| Rejoindre | `InputField` pseudo, `InputField` code/invitation à longueur bornée, CTA, retour | Coller un jeton complet ; normaliser uniquement espaces de bord autorisés par le format. Ne jamais afficher le secret dans l'état d'erreur. Saisie conservée après échec pour correction. |
| Connexion | Statut textuel, indicateur simple, « Annuler la connexion » | Statut immédiat dès l'action. Échec ou annulation ramène au formulaire avec focus sur l'élément à corriger. Aucune animation ne bloque Annuler ou Échap. |
| Salon | Liste de présence issue de l'hôte, compteur, places, invitation côté hôte, statut, « Quitter/Fermer » | La liste est mise à jour à l'arrivée/départ ; chaque ligne affiche pseudo et place si attribuée. Ne montrer « connecté » qu'après état reçu. L'invité n'obtient pas le secret d'invitation via une vue UI superflue. |
| Vue autour du feu | Overlay salon réouvrable, avatars sur sièges reçus, regard tête/cou | La caméra et le corps restent sur la place locale réelle ; aucun bouton UI ne concurrence le contrôle caméra. Ouvrir le menu libère le pointeur, fermer le recapture seulement si approprié. |
| Accessibilité | Toggles mouvement réduit/contraste renforcé, taille de texte 100/125/150 %, retour | Préférences locales persistées ; effet visible immédiatement dans les menus, y compris le focus. |

**Navigation :** une seule instance d'`EventSystem` et de `InputSystemUIInputModule`. Tab et Maj+Tab parcourent les contrôles visibles dans l'ordre lecture ; Entrée/Espace activent le bouton sélectionné, Entrée dans le champ code soumet uniquement si valide ; Échap ferme la couche supérieure ou annule l'attente, puis revient à l'écran précédent. Focus visible sur boutons, champs et toggles, restauré au déclencheur après fermeture d'un sous-panneau. Empêcher `PreviewControls` de traiter simultanément F1/Échap et Tab pendant l'interface salon ; conserver ses commandes dans la démo QA uniquement. Ne jamais laisser le focus sur un contrôle caché ou désactivé.

**Feedback et mouvement :** état pressé visible dès pointer-down/entrée clavier, action engagée au relâchement ou à l'activation clavier ; les statuts asynchrones changent sans délai artificiel. Ouverture/fermeture de panneau par fondu de 160 ms, sans glissement de scène ni rebond ; une inversion reprend l'opacité affichée courante. En « Mouvement réduit », fondu de 80 ms ou changement instantané si les performances imposent, sans mouvement spatial. Les changements de présence utilisent un fondu discret de 120 ms, mais le texte et le compteur changent immédiatement et restent lisibles. Erreurs et confirmation ne dépendent ni d'un son ni d'une animation.

**Limites réseau visibles :** section avancée dédiée à l'adresse annoncée et au port de l'hôte. Si adresse privée, afficher « Adresse locale : accessible aux joueurs du même réseau ». Si une adresse publique est saisie, afficher « Les joueurs distants doivent pouvoir atteindre ce port sur votre réseau. » Une tentative échouée ne dit pas « vérifiez votre pare-feu » comme cause certaine ; NAT, CGNAT et autres causes restent possibles. Le code complet encode adresse, port, salon, secret et empreinte : aucun UI de « code court » distinct.

**Lancement futur :** la phase 2 montre le seuil 6–12 mais ne lance aucune partie. Le bouton de lancement est absent ou désactivé avec explication persistante ; s'il est présent, il reste désactivé même avec six joueurs. La phase 3 pourra remplacer cette indisponibilité par un vrai état de lancement soumis à composition valide. Ne pas mettre de compte à rebours, carte de rôle ni résultat fictif.

## Registry Safety

| Registry | Blocks Used | Safety Gate |
|----------|-------------|-------------|
| shadcn official | Aucun | Non applicable, Unity UGUI ; vérifié dans le dépôt le 2026-09-26 |
| Third-party | Aucun | Aucun bloc déclaré ni importé ; `ui_safety_gate=true`, vérifié le 2026-09-26 |

Le contrôle de sécurité de phase se fait aussi sur les données d'interface : ne jamais inscrire le jeton complet, son secret ou l'empreinte dans les logs, erreurs, captures de validation ou télémétrie. Un simple checksum ne vaut pas authentification. Une divergence de certificat ne propose aucun contournement.

## Sources & Decisions

| Source | Contraintes reprises |
|--------|----------------------|
| `02-CONTEXT.md` | Parcours créer/rejoindre, état réseau réel, limite 12, présences, regard, palette, accessibilité, hôte direct TLS et erreurs distinctes |
| `.planning/REQUIREMENTS.md` et `.planning/ROADMAP.md` | LOBBY-01 à 04 et SCENE-04 ; seuil 6–12, pas de partie avant phase 3 |
| `.planning/research/NETWORK-VOICE-OPTIONS.md` | Jeton long, limites NAT/CGNAT, adresse/port, empreinte de certificat et absence de cloud |
| `PreviewControls.cs` / `02-PATTERNS.md` | UGUI/Input System et coexistence à résoudre avec le menu de démo |
| référence visuelle validée | Hiérarchie, retour immédiat, transitions interruptibles, navigation familière, accessibilité et mouvement réduit |
| Décisions agent 2026-09-26 | Mesures, couleurs exactes, libellés, gabarit, seuils de contraste et durée des transitions |

## Checker Sign-Off

- [ ] Dimension 1 Copywriting: PASS
- [ ] Dimension 2 Visuals: PASS
- [ ] Dimension 3 Color: PASS
- [ ] Dimension 4 Typography: PASS
- [ ] Dimension 5 Spacing: PASS
- [ ] Dimension 6 Registry Safety: PASS

**Approval:** pending
