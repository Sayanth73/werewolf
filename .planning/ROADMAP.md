# Roadmap: Loup-Garou 3D — premier jalon jouable

**Statut : ordre révisé et exécution autonome des phases 2 à 5 autorisés le 26 septembre 2026. Phase 1 partielle (01-01 à 01-03 livrés) ; village, lumière et recette visuelle différés après la phase 5.**
**Workflow status:** phases 2–5 autonomous run — 05-08 attend une session graphique déverrouillée ; phases 2–4 human UAT pending
**Granularity:** standard

## Overview

Ce jalon doit permettre à 6 à 12 amis sur Windows et macOS de terminer une partie privée avec les cinq types de rôles retenus et les communications convenues. La scène locale actuelle sert de base. L’ordre révisé réunit les joueurs, livre une première partie complète Villageois/Loups-Garous, ajoute les pouvoirs puis le vocal, reprend le village et la lumière, et termine par la recette entre amis. Il s'agit d'un jalon de tests, pas de la publication commerciale Steam.

Les 41 exigences de [REQUIREMENTS.md](REQUIREMENTS.md) et leur répartition ci-dessous sont approuvées. Unity 6000.3.17f1/URP est retenu pour la phase 1 ; les services réseau/vocal restent à définir dans les phases concernées. Les six plans de phase 1 traduisent son [contexte](phases/01-prendre-place-autour-du-feu/01-CONTEXT.md), avec contrôle des six exigences et des 17 décisions.

## Phases

- [ ] **Phase 1: Prendre place autour du feu** - Lancer le jeu sur les deux plateformes et regarder autour de soi depuis sa place assise.
- [ ] **Phase 2: Réunir ses amis dans un salon privé** - Créer et rejoindre le même salon par code ou invitation, se voir et percevoir les directions de regard.
- [ ] **Phase 3: Terminer une première partie Villageois et Loups-Garous** - Jouer le cycle complet avec secrets, votes, Capitaine et résultat.
- [ ] **Phase 4: Jouer avec les cinq rôles et leurs permissions** - Ajouter Voyante, Sorcière et Petite Fille ainsi que les compositions et présentations correspondantes.
- [ ] **Phase 5: Parler ensemble selon son état dans la partie** - Intégrer le vocal des vivants, celui des morts et l'option de silence nocturne.
- [ ] **Phase 6: Valider le jalon entre amis sur les deux plateformes** - Terminer et documenter des parties mixtes à 6 et à 12 joueurs.

## Phase Details

### Phase 1: Prendre place autour du feu

**Goal:** En tant que testeur sur Windows ou macOS, je veux lancer une version autonome et regarder autour de moi depuis ma place assise, afin de découvrir le village et les personnages autour du feu.
**Mode:** mvp
**Depends on:** Nothing (first phase)
**Requirements:** PLAT-01, PLAT-02, SCENE-01, SCENE-03, ART-01, ART-02
**Success Criteria** (what must be TRUE):

  1. Un testeur Windows lance une version autonome du jeu sans installer Unity.
  2. Un testeur macOS lance une version autonome du jeu sans installer Unity.
  3. Dans la vue à la première personne, le joueur peut orienter son regard autour du feu et reste à sa place assise fixe. Pour un effectif configuré localement de 6 à 12, il existe exactement autant de bancs et de places que de participants prévus ; les vues à 6 et à 12 permettent de distinguer les personnages autour du feu.
  4. Le créateur dispose des sources Blender modifiables des éléments visuels introduits et une modification de la source peut être réexportée et vue dans Unity.
  5. Les modèles et textures introduits suivent le parcours de création du projet, avec sources et provenance conservées ; aucun modèle de pack ou texture de banque n'est intégré. Le personnage GLB fourni constitue l'exception autorisée pour le prototype et reste documenté comme base importée retravaillée dans Blender.

**Plans:** 3/6 plans executed — suite différée après la phase 5

**Étape 1 — démarrage**

- [x] 01-01-PLAN.md — Premier Player Unity, entrée et outils de test/build.

**Étape 2 — après achèvement de l’étape 1**

- [x] 01-02-PLAN.md — Personnage assis, banc/feu et aller-retour Blender ; revue de l’assise.

**Étape 3 — après achèvement de l’étape 2**

- [x] 01-03-PLAN.md — Corps visible, regard à 360° et cercle de 6 à 12 places.

**Étape 4 — après achèvement de l’étape 3**

- [x] 01-04-PLAN.md — Place pavée, maisons à colombages, auberge et ruelles.

**Étape 5 — après achèvement de l’étape 4**

- [x] 01-05-PLAN.md — Jour/nuit et transitions lumineuses progressives.

**Étape 6 — après achèvement de l’étape 5**

- [ ] 01-06-PLAN.md — Paquets de test, revue du rendu et essais Mac/Windows réels.

**UI hint:** yes

**Context:** [01-CONTEXT.md](phases/01-prendre-place-autour-du-feu/01-CONTEXT.md) — décisions recueillies : lumière liée au cycle, transitions progressives, feu nocturne doux, corps visible, caméra stable à 360° sans repère central, place intime au cœur du village, pavés et façades à colombages.

Au début de cette phase, poursuivre la **DA médiévale stylisée approuvée** : personnages expressifs, feu chaleureux et village mystérieux. La première planche est la référence artistique approuvée ; le personnage actuel dans `art/blender/personnage-rig-v02/` est la base à conserver et à préparer pour Unity. Les anciens essais procéduraux rejetés ne constituent plus la base du personnage. Le concept de village et son [brief](../docs/art/VILLAGE-BRIEF.md) sont des propositions à préciser : détailler d'abord le feu, les bancs et les façades visibles depuis la place, avec de la profondeur vers le reste du village. La finition artistique définitive est ultérieure ; un décor visuellement vaste n'ajoute pas de déplacement libre au périmètre.

Choix techniques documentés dans [SKELETON.md](phases/01-prendre-place-autour-du-feu/SKELETON.md) et [01-RESEARCH.md](phases/01-prendre-place-autour-du-feu/01-RESEARCH.md) : Unity 6000.3.17f1/URP, premiers tests Apple silicon et Windows x64, exports Blender explicites et provenance conservée. La licence Unity et le module Windows Mono sont éprouvés par les builds du plan 01-01 ; le Player Mac est lancé avec preuve de rendu. Les exports artistiques et leur aller-retour ont été vérifiés au plan 01-02 ; la recette Windows réelle reste au plan 01-06.

Blender est l'outil de création retenu : suivre [le parcours des assets](../docs/art/ASSET-WORKFLOW.md), y compris l'exception documentée du personnage fourni. Les exigences de sources modifiables et de provenance s'appliquent aussi aux assets ajoutés dans les phases suivantes. Les modules créés pour le projet peuvent être réutilisés.

### Phase 2: Réunir ses amis dans un salon privé

**Goal:** As a player, I want to create or join a private lobby with my friends and share our seats and gaze, so that we can gather around the campfire together.
**Source française :** En tant que joueur, je peux créer ou rejoindre un salon privé avec mes amis, retrouver nos présences et nos places autour du feu et voir vers qui chacun regarde.
**Mode:** mvp
**Depends on:** Phase 1 (socle 01-01 à 01-03 uniquement ; 01-04 à 01-06 différés)
**Requirements:** LOBBY-01, LOBBY-02, LOBBY-03, LOBBY-04, SCENE-04
**Success Criteria** (what must be TRUE):

  1. Un joueur crée un salon privé, obtient son code et un ami rejoint ce salon avec ce code.
  2. Un code invalide ou un salon indisponible produit un message explicite dans l'interface.
  3. Un joueur partage une invitation et son ami l'utilise pour rejoindre le salon correspondant.
  4. Tous les participants voient la même liste de présence ; un treizième participant joueur ne peut pas entrer.
  5. Pour 6 à 12 participants connectés, les clients partagent la même disposition des bancs et la même association joueur/place. Quand un joueur regarde successivement deux autres participants, un observateur distingue vers lequel il se tourne grâce à la tête et au cou de l'avatar. Les mouvements sont cohérents entre les clients ; ce contrôle est repris avec les permissions de visibilité lors de l'ajout du cycle et des pouvoirs.

**Plans:** 3/3 plans exécutés et contrôlés localement ; recette humaine ouverte (`02-HUMAN-UAT.md`)

- [x] 02-01-PLAN.md — Connexion TLS et admission prouvées entre deux Players.
- [x] 02-02-PLAN.md — Menus du salon, retours réseau et accessibilité.
- [x] 02-03-PLAN.md — Places, regards synchronisés et vérification desktop.

**UI hint:** yes

Choix agent consignés dans 02-CONTEXT.md : hôte direct TCP/TLS, invitation avec adresse/secret/empreinte, sans cloud ni abonnement. Un hôte distant doit être joignable ; le NAT n’est pas résolu automatiquement. Départ invité retiré du salon ; départ de l’hôte ferme la session, sans reconnexion ni migration promises.

### Phase 3: Terminer une première partie Villageois et Loups-Garous

**Goal:** As a member of a group of six to twelve friends, I want to finish a private game with Villagers and Werewolves, so that we can follow the reference rules while preserving our secrets.
**Source française :** De 6 à 12 amis peuvent terminer une partie privée complète avec Villageois et Loups-Garous, en suivant les règles du plugin et en préservant leurs secrets.
**Mode:** mvp
**Depends on:** Phase 2
**Requirements:** LOBBY-06, GAME-01, GAME-02, GAME-03, GAME-04, VOTE-01, VOTE-02, VOTE-03, VOTE-04, END-01, END-02, ROLE-01, ROLE-02, TEXT-01, SECRET-01, SECRET-03
**Success Criteria** (what must be TRUE):

  1. L'hôte lance la même partie pour 6 à 12 participants avec une composition valide limitée aux Villageois et Loups-Garous. Les cartes sont attribuées aléatoirement selon cette composition ; chacun consulte la sienne et aucun destinataire non autorisé ne reçoit de rôle caché, de résultat privé ou de contenu secret, même masqué à l'écran. Le Villageois n'a ni pouvoir ni tour nocturne individuel.
  2. Tous suivent la première nuit puis l'alternance nuit, aube et vote diurne sans débat chronométré ajouté. Pendant leur tour, les loups se concertent par texte et choisissent collectivement leur cible selon la référence. Les vivants écrivent dans le canal commun aux phases autorisées ; les morts le lisent sans y écrire et utilisent leur canal réservé.
  3. L'absence d'action déclenche l'expiration prévue sans bloquer la partie ; les victimes nocturnes meurent une seule fois à l'aube après résolution et leur rôle est révélé selon la référence. Les tentatives hors tour, venant d'un mort, visant une cible interdite ou répétant une action résolue sont refusées sans effet ou consommation supplémentaire.
  4. Un vivant choisit, change ou annule sa cible de vote, et les observateurs autorisés voient le changement. L'élection du Capitaine, son remplacement après sa mort et le vote d'élimination respectent délais, pluralité, absence de vote et égalités de la référence ; le Capitaine départage sans voix double.
  5. Chaque joueur consulte l'issue et les gagnants, y compris les morts du camp vainqueur. Seule l'élimination du camp adverse donne la victoire ; l'absence des deux camps donne l'égalité, la seule parité numérique ne termine pas la partie et aucun tour ne redémarre après sa fin.

**Plans:** 7/7 exécutés et vérifiés localement, dont03-07 vote direct/refonte UI ; recette humaine ouverte (`03-HUMAN-UAT.md`)

- [x] 03-01-PLAN.md — Lancement, cartes privées et places figées.
- [x] 03-02-PLAN.md — Nuit, attaque des loups, aube et confidentialité.
- [x] 03-03-PLAN.md — Élection du Capitaine et votes diurnes.
- [x] 03-04-PLAN.md — Successions, déconnexions, victoire et retour au salon.
- [x] 03-05-PLAN.md — Canaux textuels et permissions.
- [x] 03-06-PLAN.md — Parcours complet, preuves et paquets de test.

**UI hint:** yes

- [x] 03-07-PLAN.md — Visée/clic des personnages, compteurs au-dessus des têtes, refonte UI et preuve dans deux Players à6/12 ; vérification locale, avis et essais humains ouverts.

Restriction de cette tranche : seules les compositions Villageois/Loups-Garous validées pour 6 à 12 joueurs sont proposées et acceptées. Aucun rôle non encore disponible ne peut être sélectionné ou lancé. Le choix complet parmi les cinq types de rôles relève exclusivement de LOBBY-05 en phase 4. Les échanges de cette première tranche sont textuels ; le vocal intégré arrive en phase 5.

Ces décisions sont consignées dans 03-CONTEXT et les six plans contrôlés ; les précisions sur révisions privées et regards en attente ont passé une revue ciblée supplémentaire. La phase 2 fournit le socle local ; sa recette humaine reste ouverte sans interrompre la tranche autonome autorisée. La protection des informations et le refus des actions illégitimes sont acquis dès cette phase et doivent être conservés lors de chaque extension.

### Phase 4: Jouer avec les cinq rôles et leurs permissions

**Goal:** As a player, I want to use an allowed composition of the five roles and their powers, so that our group can play without receiving another player's private information.
**Source française :** Le groupe peut choisir une composition autorisée parmi les cinq types de rôles et vivre leurs pouvoirs sans recevoir d'informations réservées à d'autres joueurs.
**Mode:** mvp
**Depends on:** Phase 3
**Requirements:** LOBBY-05, ROLE-03, ROLE-04, ROLE-05, TEXT-02, SCENE-02, SECRET-02
**Success Criteria** (what must be TRUE):

  1. L'hôte choisit une composition autorisée parmi Villageois, Loup-Garou, Voyante, Sorcière et Petite Fille, sans obligation de les inclure tous. Le total correspond aux participants ; une composition invalide empêche le lancement avec une explication.
  2. Chaque nuit, la Voyante peut consulter le rôle d'un autre vivant ; elle seule reçoit ce résultat et l'expiration sans choix ne lui donne aucune information.
  3. La Sorcière dispose d'une potion de vie et d'une potion de mort pour toute la partie, utilise au maximum une potion par tour ou s'abstient, avec les cibles et délais prévus par la référence.
  4. La Petite Fille vivante lit les messages des loups sous pseudonymes pendant leur tour, sans écrire, voir leurs identités ou recevoir leurs annonces de vote réservées. Pour tous les joueurs, les droits de lecture et d'écriture suivent phase et rôle ; tout accès exceptionnel cesse à sa fin ou à la mort du joueur.
  5. La vue de chaque joueur ne montre les personnages et informations qu'aux moments autorisés par son rôle et son état. Aucun son, animation ou indicateur d'action secrète ne révèle son auteur ou sa cible à un joueur non autorisé.

**Plans:** 7/7 exécutés et revus localement — sept plans séquentiels contrôlés (`04-PLAN-CHECK.md`)

- [x] 04-01-PLAN.md — Composition publique, édition et validation hôte.
- [x] 04-02-PLAN.md — Voyante, résultat privé et reprise après succession.
- [x] 04-03-PLAN.md — Sorcière, choix puis clic direct sans confirmation, ressources uniques et morts simultanées à l’aube. Vérifiée localement, 26 septembre.
- [x] 04-04-PLAN.md — Murmures anonymes, Petite Fille et révocation des accès.
- [x] 04-05-PLAN.md — Visibilité, transitions et accessibilité des pouvoirs.
- [x] 04-06-PLAN.md — Confidentialité des six audiences et écritures différées.
- [x] 04-07-PLAN.md — Partie complète, preuves et paquets desktop.
**UI hint:** yes

Ces choix sont cadrés dans 04-CONTEXT, 04-PERMISSION-MATRIX et 04-UI-SPEC : compositions de 6 à 12 joueurs, multiplicité, potions, révocation des accès, nuit et point de vue des morts. Les plans techniques utilisent le mapping des APIs de phase 3 ; la livraison et les revues de 03-06 sont terminées, avec cinq recettes humaines toujours ouvertes ; ses API de preuve sont remappées dans 04-PATTERNS, à confronter aux évolutions avant 04-07. Les nouveaux pouvoirs s'insèrent dans son cycle et sa résolution à l'aube, en conservant ses garanties de confidentialité.

### Phase 5: Parler ensemble selon son état dans la partie

**Goal:** As a player, I want to talk through integrated voice with the agreed living, dead and night permissions, so that we can enjoy the whole game together.
**Source française :** Les joueurs peuvent discuter en vocal pendant la partie, avec les permissions des vivants et des morts et le réglage nocturne convenus.
**Mode:** mvp
**Depends on:** Phase 4
**Requirements:** VOICE-01, VOICE-02, VOICE-03, VOICE-04, VOICE-05, VOICE-06
**Success Criteria** (what must be TRUE):

  1. Par défaut, les vivants parlent et s'entendent le jour comme la nuit, y compris lorsque leur personnage dort.
  2. Chaque joueur peut couper puis réactiver son microphone dans le jeu et voir son état dans l'interface.
  3. L'hôte peut activer avant le lancement « Couper le vocal pendant la nuit », désactivé par défaut ; ce réglage coupe le vocal principal la nuit et le rétablit le jour.
  4. Après son élimination, un joueur continue à entendre les vivants lorsque leur vocal est ouvert et peut parler avec les morts dans un canal inaudible aux vivants.
  5. À la fin de la partie, morts et vivants se retrouvent dans le même vocal commun.

**Plans:** 8 plans séquentiels, contrôlés sans constat ouvert le 26 septembre 2026.

- [x] 05-01 — Codec indépendant et lecture AudioSource synthétique
- [x] 05-02 — Transport TLS audio borné, priorité aux commandes
- [x] 05-03 — Permissions vivants/morts et option nocturne
- [x] 05-04 — Consentement desktop et pont natif Mac
- [x] 05-05 — Capture au geste et raccord des contrôles
- [x] 05-06 — Périphérique, volume et interface accessible
- [x] 05-07 — Révocations, retards et charge de douze voix
- [ ] 05-08 — Preuves Players, revue et livraison Mac/Windows
**UI hint:** yes

Ces choix sont cadrés dans 05-CONTEXT, 05-TECHNICAL-NOTES et 05-UI-SPEC : voix sur le transport TLS existant, micro au geste, écoute sans microphone, droits distincts des vivants/morts et option nocturne. Les plans techniques s’appuient sur les APIs et preuves finales de phase 4 ; voir 05-PATTERNS, 05-PLAN-AUDIT et 05-PLAN-CHECK. Les plans05-01…07 sont réalisés et revus localement ;05-08 porte la livraison et la revue finale. Le vocal n'introduit pas de canal secret pour les loups ; leurs échanges secrets restent textuels. Les révélations et réactions volontaires des joueurs dans le vocal commun restent possibles.

### Phase 6: Valider le jalon entre amis sur les deux plateformes

**Goal:** Un groupe d'amis mêlant Windows et macOS peut terminer les parties de référence à 6 et à 12 joueurs avec des résultats cohérents et des preuves conservées.
**Mode:** mvp
**Depends on:** Phase 5
**Requirements:** PLAY-01
**Success Criteria** (what must be TRUE):

  1. Un groupe mêlant Windows et macOS termine une partie privée à 6 joueurs ; les clients s'accordent sur les votes, les morts et le résultat, et les preuves de l'essai sont conservées.
  2. Un groupe mêlant Windows et macOS termine une partie privée à 12 joueurs avec le même accord entre clients et des preuves conservées.

**Plans:** TBD

Avant la recette, préciser les machines et personnes disponibles et la forme des preuves. Cette phase vérifie transversalement les capacités livrées, sans réaffecter leurs exigences ni attendre la recette finale pour les vérifier. Elle n'inclut ni publication Steam finale ni finition artistique définitive ; la direction visuelle aura été discutée dès la phase 1.

## Coverage

Les exigences sont affectées à la phase qui en livre le périmètre complet. Une capacité peut être amorcée dans une tranche précédente et doit rester vraie ensuite ; cela ne crée pas une seconde affectation.

| Phase | Exigences affectées |
|-------|---------------------|
| 1 | 6 |
| 2 | 5 |
| 3 | 16 |
| 4 | 7 |
| 5 | 6 |
| 6 | 1 |
| **Total** | **41/41** |

Aucune exigence orpheline ou affectée deux fois. La table détaillée se trouve dans la section Traceability de [REQUIREMENTS.md](REQUIREMENTS.md). Cette couverture documentaire approuvée ne constitue pas une validation fonctionnelle ; les plans et leur vérification viennent ensuite.

## Progress

**Priorité du 27 septembre :** reprise immédiate de 01-04/05 demandée par le créateur ; 05-08 reste ouvert, aucune recette humaine ni phase 6 engagée implicitement. Voir `DECISION-REPRISE-VILLAGE-2026-09-27.md`.

Ordre révisé le 26 septembre 2026 : **socle 01-01…03 → 2 → 3 → 4 → 5 → reprise 01-04…06 → 6**. La tranche 2–5 est autorisée en autonomie ; contextes, plans et vérifications restent obligatoires, avec choix courants délégués à l’agent.

| Phase | Plans Complete | Status | Completed |
|-------|----------------|--------|-----------|
| 1. Prendre place autour du feu | 5/6 | Village/lumière livrés localement ; recette et art à revoir | - |
| 2. Réunir ses amis dans un salon privé | 3/3 | Livré localement — human_needed | - |
| 3. Terminer une première partie Villageois et Loups-Garous | 7/7 | Vote direct et refonte UI vérifiés localement ; human_needed | - |
| 4. Jouer avec les cinq rôles et leurs permissions | 7/7 | Livré et vérifié localement — human_needed | - |
| 5. Parler ensemble selon son état dans la partie | 7/8 | Paquets candidats prêts ; derniers essais graphiques ouverts | - |
| 6. Valider le jalon entre amis sur les deux plateformes | 0/TBD | Not started | - |

---
*Dernière mise à jour : 2026-09-26 — priorité multijoueur/règles/vocal, tranche autonome 2–5 ; graphismes reportés.*
