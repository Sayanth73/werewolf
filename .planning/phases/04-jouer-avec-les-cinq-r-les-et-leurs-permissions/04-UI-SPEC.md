---
phase: 4
slug: jouer-avec-les-cinq-r-les-et-leurs-permissions
status: revised_pending_check
reviewed_at: 2026-09-26
shadcn_initialized: false
preset: none
created: 2026-09-26
---

# Phase 4 — Contrat UI : cinq rôles et permissions

> Extension ciblée de [03-UI-SPEC.md](../03-terminer-une-premi-re-partie-villageois-et-loups-garous/03-UI-SPEC.md). Tous ses écrans, votes, résultats, délais publics et règles d’accessibilité restent applicables. Choix de l’agent dans la délégation du 26 septembre 2026 ; aucune validation artistique personnelle ou preuve Player n’est présumée. Le skill obligatoire [apple-design](/Users/sayanth/.agents/skills/apple-design/SKILL.md) s’applique à la conception, à l’implémentation et à la revue, adapté à Unity UGUI et au clavier/souris Mac/Windows.

## Mise à jour du ciblage — 03-07

La décision du créateur dans DECISION-VOTE-DANS-LA-SCENE et le contrat03-VOTE-SCENE-PATTERNS prévalent : aucun scrutin par fiche/liste, Voyante par visée/clic, potion de mort par visée puis confirmation privée. Les boutons de choix de potion, confirmation, carte et résultat restent des contrôles de menu ; ils ne sélectionnent pas les personnages par liste. La succession nocturne conserve son sélecteur exceptionnel pour l’ancien Capitaine sans révéler d’avatar. Les règles, consommations, durées et permissions de04-CONTEXT restent inchangées. Les anciens six PASS de contrôle ci-dessous sont historiques ; ce delta attend son contrôle indépendant et ses preuves neuves, sans approbation artistique présumée.

## Design System

Actualisation du26septembre : la forme des menus, du HUD, du ciblage et des compteurs suit désormais `.planning/UI-REFONTE-2026-09-26.md` et ses composants effectivement livrés avant04-02. Conserver les copies, droits, confirmations et règles ci-dessous ; ne pas recréer les gros blocs et la barre pleine largeur des captures historiques. Les tailles de texte entraînent une adaptation du layout et non un agrandissement mécanique de toutes les zones vides. Le contrôle historique ci-dessous ne constitue pas une validation de cette refonte.

Chronologie en menu : le nouveau HUD de scène se masque quand un panneau est ouvert, pour ne pas le recouvrir. Conserver phase et temps restant lisibles dans les panneaux de pouvoir et de confirmation eux-mêmes, ainsi que dans la discussion pendant un tour temporisé. Le chrono provient de la même projection autoritaire et ne donne aucun droit supplémentaire. Prévoir cette présentation compacte dès04-02 puis04-03 et la contrôler dans04-05 à100/150%, plutôt que rétablir une barre superposée aux menus.

| Property | Value |
|---|---|
| Tool | Unity 6000.3 UGUI/Input System de phases 2–3 ; réutiliser ciblage de scène03-07, contrôles de pouvoir, carte, chat et composition |
| Preset | Non applicable : projet Unity, pas de shadcn |
| Component library | UGUI natif et composants projet |
| Icon library | Aucune ; libellés lisibles sans symbole |
| Font | Police de phase 2 (`LegacyRuntime.ttf` provisoire) ; vérifier les glyphes en Player |

La phase ajoute des contrôles de composition au salon et trois vues personnelles contextuelles. Le panneau d’action ne montre qu’un pouvoir disponible pendant le tour autorisé. La carte explique chaque pouvoir avec des mots ordinaires. La vue assise, le personnage et la direction médiévale stylisée restent tels quels ; aucun framework, décor, ciel ou effet public propre au rôle n’est ajouté.

## Spacing Scale

Même échelle UGUI `CanvasScaler` à 1280 × 720 que phases 2–3.

| Token | Value | Usage |
|---|---:|---|
| xs | 4 px | Écart court |
| sm | 8 px | Libellé/valeur |
| md | 16 px | Champ, ligne de rôle ou cible |
| lg | 24 px | Marge de panneau |
| xl | 32 px | Groupes de composition et pouvoirs |
| 2xl | 48 px | Zones principales |
| 3xl | 64 px | Marge externe normale |

Exceptions héritées : cible cliquable/focus au moins 44 × 44 px, bouton primaire haut de 52 px, focus 2 px ou 3 px en contraste renforcé, gouttière minimale 24 px. La composition défile si nécessaire ; son total et son motif d’invalidité restent visibles hors de la liste. Les cibles sont les personnages dans la scène, sans liste de sélection ; leurs marqueurs compacts suivent les bornes12 joueurs/150 % de03-VOTE-SCENE-PATTERNS. Panneau d’action au plus 560 px de large ; les boutons de potion, « Passer » et l’état du délai restent lisibles à 150 % de texte.

## Typography

Quatre tailles et deux poids repris sans ajout ; tout s’agrandit avec le réglage 100/125/150 %.

| Role | Size | Weight | Line Height |
|---|---:|---:|---:|
| Aide / étiquette | 14 px | 400 ou 700 | 1.5 |
| Corps / champ / bouton | 16 px | 400 ou 700 | 1.5 |
| Titre de section / statut | 20 px | 700 | 1.3 |
| Titre d’écran | 28 px | 700 | 1.2 |

Aligner à gauche les ressources, erreurs, noms et explications. Ne pas tronquer noms de cibles ou actions ; conserver la règle de pseudo 24 caractères et suffixe stable de phase 2. Ajuster les `RectTransform` au texte agrandi, sans diminuer la police.

## Color

Répartition des surfaces héritée, sans couleur spéciale qui trahirait un rôle.

| Role | Value | Usage |
|---|---|---|
| Dominant (60 %) | charbon `#171B1E` | Panneaux et voile nocturne |
| Secondary (30 %) | ardoise `#293136` | Carte, composition, cibles et canaux |
| Accent (10 %) | ambre `#E4AD59` | CTA courant, focus, résultat de pouvoir confirmé dans la seule vue privée |
| Destructive | `#E48777` | Départ irréversible et erreurs bloquantes |
| Texte primaire | ivoire `#F6F0E4` | Valeurs et commandes |
| Texte secondaire | `#CBD3D0` | Aide et état d’attente |

Accent réservé au CTA courant, au focus, à la sélection confirmée et au statut connecté confirmé. Une potion en attente n’emploie pas l’ambre de confirmation. Texte + forme d’état accompagnent toute couleur. Contraste cible sur Player : 4,5:1 texte courant, 3:1 grands textes et contours essentiels ; panneaux opaques, texte secondaire ivoire et focus 3 px en contraste renforcé.

## Copywriting Contract

Tous les textes sont en français. Aucun texte ne suppose qu’un clic local a consommé un pouvoir.

| Element | Copy |
|---|---|
| Composition | « Composition » ; presets « Villageois et Loups » / « Cinq rôles » / « Personnalisée » ; « Total : {total}/{connectés} joueurs » ; « Lancer la partie » |
| Composition invalide | « Ajustez la composition : {motif}. » ; selon le cas « Le total doit être égal aux {n} joueurs connectés. », « Il faut au moins un Loup-Garou et un membre du Village. » ou « Une seule Voyante, Sorcière ou Petite Fille au maximum. » |
| Variation d’effectif | Preset : « Composition ajustée pour {n} joueurs. » ; personnalisée : « Le groupe a changé. Vérifiez la composition avant de lancer. » |
| Carte Voyante | « Chaque nuit, découvrez le rôle d’un autre joueur vivant. Un seul choix par nuit. » |
| Voyante | « Visez un autre joueur vivant et cliquez pour consulter son rôle » ; « Révélation en cours… » ; « Rôle de {nom} : {rôle} » ; « Dernière consultation — Nuit {n} » ; sans choix « Vous n’avez consulté personne cette nuit. » |
| Carte Sorcière | « Vous avez une potion de vie et une potion de mort pour la partie. Utilisez au plus une potion par nuit, ou passez. » |
| Ressources Sorcière | « Potion de vie : {disponible/utilisée} » ; « Potion de mort : {disponible/utilisée} » ; « Victime des loups : {nom/aucune} » |
| Actions Sorcière | « Sauver {nom} » ; « Choisir une cible pour la potion de mort » ; « Passer ce tour » |
| Confirmation vie | « Utiliser la potion de vie pour sauver {nom} ? Vous n’en aurez plus après validation. » ; « Confirmer le sauvetage » / « Revenir aux choix » |
| Confirmation mort | « Utiliser la potion de mort contre {nom} ? Vous n’en aurez plus après validation. » ; « Confirmer la cible » / « Revenir aux choix » |
| Validation Sorcière | « Action en cours de validation… » puis « {potion} utilisée » uniquement après accusé/snapshot ; afficher les ressources confirmées par l’hôte |
| Refus de pouvoir — tour clos | Voyante/Sorcière : « Ce tour est terminé. Attendez la prochaine nuit. » ; fermer les choix devenus interdits ; conserver résultat et ressources confirmés, sans inviter à réessayer ce tour |
| Refus de pouvoir — cible invalide | Voyante/Sorcière, si le tour reste ouvert : « Cette cible n’est plus disponible. Choisissez un autre joueur. » ; revenir au ciblage de scène avec les droits actualisés ; aucune consommation ou révélation locale |
| Refus Sorcière — cible déjà condamnée | « Cette potion ne peut pas agir sur cette cible. Choisissez un autre joueur ou passez ce tour. » ; ressource inchangée seulement si confirmé par l’hôte |
| Refus Sorcière — ressource indisponible | « Cette potion n’est plus disponible. Consultez vos ressources restantes. » ; actualiser les actions depuis la projection reçue |
| Vie indisponible | « Aucune victime des loups à sauver cette nuit. » ; la commande Sauver est absente ou désactivée avec ce motif |
| Petite Fille | Carte : « Pendant le tour des loups, vous pouvez lire leurs murmures sans répondre ni voir qui parle. » ; canal « Murmures » ; « Lecture seule » ; vide « Aucun murmure reçu pendant ce tour. » |
| Sommeil | « Vous dormez. Le tour continue. » ; même texte pour Petite Fille, sans annonce qu’elle observe |

La Voyante ne voit son résultat que dans son panneau personnel, après réponse autoritaire ; le jeu ne l’annonce pas publiquement. La Sorcière voit seule la victime loup en attente et ses potions. Une nouvelle intention refusée reçoit le texte correspondant ci-dessus. Une retransmission portant le même identifiant conserve sa réponse initiale et ne déclenche ni second effet ni nouvelle erreur après succès. Ni l’erreur d’un autre joueur ni une notification ne divulgue ces données.

## Interaction & State Contract

| État | Comportement prescrit |
|---|---|
| Salon / hôte | Deux presets calculés sur 6–12 connectés : « Villageois et Loups » conserve 2 loups pour 6–8 et 3 pour 9–12 ; « Cinq rôles » ajoute 1 Voyante, 1 Sorcière, 1 Petite Fille, le reste Villageois. L’édition « Personnalisée » permet 0 ou 1 de chaque rôle spécial, au moins 1 loup et 1 Village au total ; Villageois/Loups ajustables. Afficher cinq compteurs, total et motif exact ; le CTA reste indisponible tant que l’autorité juge la composition invalide. |
| Arrivée / départ au salon | Un preset suit le nouvel effectif et l’annonce ; une personnalisation reste intacte et indique à corriger. Ne jamais modifier silencieusement une composition personnalisée. Options figées au lancement. L’invité voit la composition publique, sans édition ni lancement. |
| Chronologie | HUD compact de03-07 dans la scène et phase/chrono intégrés aux panneaux ouverts ; tours présents dans l’ordre Voyante 15 s maximum → Loups 30 s maximum → Sorcière 30 s maximum, transitions de 3 s avant chaque tour et après le dernier vers l'aube. Un succès Voyante, une potion ou « Passer » ferme immédiatement le tour individuel avant la transition. Rôle absent/mort sauté ; Villageois/Petite Fille sans tour individuel. Le client n’ouvre une commande que si sa projection l’autorise, indépendamment de son compte à rebours local. |
| Voyante | Viser un autre vivant admissible et visible, puis cliquer dans la scène avec le resolveur03-07 ; navigation clavier identique, sans liste de noms. Sélection unique par nuit ; montrer un état d’envoi, puis le rôle de la cible seulement après confirmation autoritaire. Après succès et fermeture du tour, le dernier résultat reste consultable dans un panneau personnel en lecture seule ; Échap le ferme, « Voir le résultat » le rouvre pour elle, même après sa mort. Indiquer sa nuit d'origine pour distinguer une ancienne consultation d'une nouvelle. Une consultation suivante remplace ce résultat ; le retour au salon le purge. Expiration sans choix ne crée aucun résultat, et un résultat ancien n'est jamais présenté comme celui de la nuit expirée. |
| Sorcière | Afficher les deux ressources depuis l’autorité et l’unique victime loup reçue, même si la potion de vie a déjà servi. Son tour existe aussi après épuisement des deux potions, avec « Passer » et l'expiration disponibles. « Sauver » exige une vraie attaque et la ressource disponible ; « Mort » ouvre la visée de scène de tout vivant admissible, soi compris selon la projection. Le clic sur le personnage ouvre ensuite une confirmation privée avec cible et potion exactes ; aucun envoi de pouvoir à ce clic de préparation. « Sauver » utilise directement l’unique victime reçue pour sa confirmation. « Revenir aux choix » ou Échap annule cette préparation sans commande ni coût. Après confirmation, état envoi ; consommation, mort programmée et fermeture du tour uniquement après accusé/snapshot. « Passer ce tour » ferme aussi le tour après confirmation, sans consommation. |
| Refus Sorcière | Si cible devenue interdite, déjà condamnée, tour expiré ou commande rejetée, conserver les ressources selon snapshot, fermer la confirmation devenue caduque et expliquer le refus. Si le tour reste ouvert, permettre un autre choix. Un envoi répété avec le même identifiant ne crée ni deuxième effet ni nouvelle potion ; une intention nouvelle reçoit un nouvel identifiant. Aucun état local ne prétend que deux potions ont été utilisées la même nuit. |
| Petite Fille | « Murmures » visible seulement pendant droit de lecture ; messages anonymes « Murmure {n} » et texte, sans vrai pseudo, siège, identifiant, vote, cible, compte, saisie ou annonce privée. Aucun champ d’écriture ni activation Entrée. Après fin du tour/mort, plus de nouveaux messages ; historique déjà autorisé peut rester consultable dans une vue personnelle, sans rattrapage brut de la meute. |
| Vue nocturne | Tous masquent immédiatement les autres à l’entrée de nuit. Pendant leur propre tour, Voyante et Sorcière voient tous les vivants ; loups vivants voient tous les vivants pendant leur tour ; Petite Fille et morts restent visuellement endormis. Masquer réellement avatars et indicateurs non autorisés et ne pas transmettre leurs regards. À chaque changement de droit, purger regards en attente ; reprendre sur l’état courant autorisé sans rejouer une orientation de sélection. |

**Focus et accès.** Une seule instance `EventSystem`/`InputSystemUIInputModule`. Dans un menu, Tab/Maj+Tab parcourent uniquement ses contrôles visibles et autorisés ; Entrée/Espace activent. Dans la scène de ciblage, Tab/Maj+Tab parcourt les personnages admissibles visibles dans le champ, les flèches orientent la caméra sans translation, Entrée/Espace active la cible ; le mouvement souris reprend la visée centrale. LobbyMenu reste le seul propriétaire d’activation, SceneVoteInteraction est réutilisé avec un seul mode de pouvoir ou de vote actif ; Échap revient du dialogue de potion au choix, puis ferme le panneau supérieur. Après fermeture, restaurer le focus au déclencheur si encore autorisé, sinon au premier contrôle permis. Les zones de saisie ne pilotent ni caméra ni action. Menu ouvert : aucun clic sur la scène ou cible cachée. Garder mouvement réduit, contraste renforcé et taille 100/125/150 % de phase 2 ; transitions de panneau via le ressort amorti UiStyle de03-07, reprises depuis la valeur et la vitesse courantes, sans bloquer les entrées ; transition statique ou court fondu en mouvement réduit.

**Confidentialité.** Les annonces publiques peuvent nommer le tour appelé, jamais l’identité active. Petite Fille reçoit des messages anonymisés côté hôte ; la présentation « Murmure {n} » ne dérive ni du siège ni de l’ordre d’arrivée. Aucun effet de sélection, son, mouvement de tête/bras, marqueur de cible ou notification ne fuit vers un dormeur. Permission appliquée avant le fondu jour/nuit provisoire de 3 s ; le fondu n’allonge pas le tour. Vérifier octets/DTO des projections Voyante, Loup, Sorcière, Petite Fille, Villageois et mort, notamment avant/après transition et mort. Masquer seulement l’UI ne remplit pas ce contrat.

## Registry Safety

| Registry | Blocks Used | Safety Gate |
|---|---|---|
| shadcn officiel | Aucun | Non applicable : Unity UGUI ; état du projet vérifié le 2026-09-26 |
| Tiers | Aucun | Aucun bloc tiers déclaré dans ce contrat ; vérifié le 2026-09-26 |

## Sources & Decisions

| Source | Décisions utilisées |
|---|---|
| `04-CONTEXT.md` | Compositions, pouvoirs, murmures, vues, transitions et protections de secret |
| `03-UI-SPEC.md` | Carte, phase/temps, envoi vs confirmation, votes, chat, nuit, résultat et navigation |
| `02-UI-SPEC.md` | UGUI, échelle, tokens, palette, focus et accessibilité |
| `apple-design` | Hiérarchie, retour immédiat, confirmations ciblées, transitions interruptibles et adaptation aux capacités |

Les APIs et composants réels seront mappés après livraison de la phase 3. Ce document n’atteste ni équilibre des presets, ni test humain Mac/Windows, ni validation esthétique du créateur.

## Checker Sign-Off

- [x] Dimension 1 Copywriting: PASS
- [x] Dimension 2 Visuals: PASS
- [x] Dimension 3 Color: PASS
- [x] Dimension 4 Typography: PASS
- [x] Dimension 5 Spacing: PASS
- [x] Dimension 6 Registry Safety: PASS

**Approval historique :** approved — contrôle technique gsd-ui-checker du contrat antérieur. **Delta ciblage03-07 : contrôle à refaire** ; aucune validation artistique personnelle du créateur.
