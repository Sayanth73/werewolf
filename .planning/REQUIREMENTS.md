# Requirements: Loup-Garou 3D — premier jalon jouable

**Defined:** 2026-09-25
**Core Value:** Permettre à des amis de vivre une partie complète, conviviale et riche en déduction, avec des règles fiables et des actions secrètes préservées.
**Statut :** 41 exigences approuvées par le créateur le 25 septembre 2026, avec la feuille de route en six phases. La phase 2 est livrée localement avec recette humaine ouverte ; les sept plans de phase 3 sont livrés et vérifiés localement, avec recette humaine ouverte. Les cinq rôles et leurs permissions sont livrés et vérifiés localement en phase 4. La phase 5 est en cours de livraison finale ; les essais humains restent distincts.

## Périmètre et référence

Le créateur a approuvé une première version jouable en parties privées de 6 à 12 joueurs, avec Villageois, Loup-Garou, Voyante, Sorcière et Petite Fille. Le jalon inclut le Capitaine, les communications et la caméra déjà convenus. Les cinq types de rôles n'ont pas à être présents dans chaque composition.

Les exigences `v1` ci-dessous désignent ce **premier jalon de tests entre amis**, pas une publication commerciale Steam prête à vendre. La publication Steam et l'ensemble des autres rôles restent des objectifs ultérieurs du projet.

Les règles viennent de la [référence du plugin](../docs/REFERENCE-LOUPGAROU.md), révision `8af24d1be5ae912a33c4508a68acf2b10d46928d`. Les permissions vocales viennent du [cadrage approuvé](PROJECT.md). Une anomalie identifiée dans la référence n'est pas une exigence à reproduire : toute adaptation pertinente doit être explicitée avant la fonctionnalité concernée.

## v1 Requirements

### Plateformes et scène

- [ ] **PLAT-01**: Un testeur Windows peut lancer une version autonome du jeu sans installer Unity.
- [ ] **PLAT-02**: Un testeur macOS peut lancer une version autonome du jeu sans installer Unity.
- [ ] **SCENE-01**: Le joueur voit la scène à la première personne depuis une place assise fixe autour du feu et peut orienter son regard sans se déplacer pendant la partie.
- [x] **SCENE-02**: Le joueur ne voit les autres personnages et leurs informations que lorsque sa phase, son état et son rôle l'y autorisent, selon la référence.
- [ ] **SCENE-03**: Pour une configuration de 6 à 12 participants, la scène présente exactement autant de bancs individuels et de places autour du feu que de participants ; les configurations à 6 et à 12 restent lisibles depuis la caméra assise.
- [ ] **SCENE-04**: Lorsque les personnages sont visibles, un joueur peut distinguer vers quel participant un autre joueur tourne son regard grâce à l'orientation de sa tête et de son cou, synchronisée entre les clients.

### Création visuelle et sources

- [ ] **ART-01**: Le créateur dispose des fichiers Blender modifiables des modèles visuels du jalon et peut faire réviser leurs formes, proportions et apparences avant réexport vers Unity.
- [ ] **ART-02**: Les modèles et textures visuels du jalon suivent le parcours de création du projet, avec sources et provenance conservées, sans modèles de pack ni textures de banque. Le personnage GLB fourni et retravaillé dans Blender est une exception autorisée pour le prototype et est identifié comme base importée, sans être présenté comme intégralement modelé de zéro.

La scène s'appuie sur le personnage actuel dans `art/blender/personnage-rig-v02/` et sur un village médiéval donnant de la profondeur autour de la place. La phase 1 vérifie SCENE-03 avec un effectif configuré localement ; la phase 2 réutilise cette disposition avec les participants connectés. SCENE-04 exige un regard lisible via tête/cou ; les yeux indépendants et les expressions faciales détaillées restent des améliorations ultérieures. La protection des actions secrètes s'applique aussi à ces mouvements pendant les phases de jeu.

### Parties privées

- [x] **LOBBY-01**: Un joueur peut créer un salon privé et obtenir son code de connexion.
- [x] **LOBBY-02**: Un ami peut rejoindre le bon salon en saisissant un code valide et reçoit un message explicite si le code est invalide ou le salon indisponible.
- [x] **LOBBY-03**: Un joueur peut partager une invitation à son salon et un ami peut l'utiliser pour rejoindre ce salon ; le support technique de cette invitation reste à choisir.
- [x] **LOBBY-04**: Les participants voient la même liste des joueurs présents et le salon refuse un treizième participant joueur.
- [x] **LOBBY-05**: L'hôte peut choisir une composition autorisée parmi les cinq types de rôles, dont le nombre total correspond aux participants ; une composition invalide empêche le lancement avec une explication.
- [x] **LOBBY-06**: L'hôte peut démarrer une partie avec 6 à 12 participants et une composition valide ; tous les participants rejoignent cette même partie.

### Cycle, votes et résultat

- [x] **GAME-01**: Chaque participant reçoit son rôle par attribution aléatoire respectant la composition et peut consulter sa propre carte sans révéler celles des autres.
- [x] **GAME-02**: Les participants suivent une même chronologie commençant par une première nuit, puis alternant actions nocturnes, aube et journée avec vote ; aucun débat chronométré supplémentaire n'est imposé au-delà de la référence.
- [x] **GAME-03**: Une action non effectuée avant la fin de son délai suit l'expiration prévue pour le rôle ou le vote, puis la partie continue sans rester bloquée.
- [x] **GAME-04**: Les morts nocturnes sont résolues à l'aube après les pouvoirs concernés ; chaque victime ne meurt qu'une fois et son rôle est révélé selon la référence.
- [x] **VOTE-01**: Pendant un vote où il est participant, un vivant vise et clique sur un personnage admissible dans la scène, avec un repère central de ciblage. Il peut changer de cible ou annuler en recliquant la même personne ; les observateurs autorisés voient le compteur de voix au-dessus de sa tête. La sélection par fiche ne satisfait pas ce parcours (recadrage du créateur le 26 septembre 2026).
- [x] **VOTE-02**: Les joueurs élisent un Capitaine lorsque la référence le prévoit ; sa voix n'est pas doublée et il peut départager les égalités du vote d'élimination.
- [x] **VOTE-03**: À la mort du Capitaine, son successeur est choisi dans le délai et selon les règles de remplacement de la référence.
- [x] **VOTE-04**: Le vote d'élimination applique la pluralité, l'absence de vote, les égalités et les expirations de départage selon la référence.
- [x] **END-01**: La partie annonce la victoire du village ou des loups selon l'élimination du camp adverse, ou l'égalité si aucun camp ne subsiste ; la parité numérique seule ne termine pas la partie.
- [x] **END-02**: Chaque participant peut consulter l'issue de la partie et les gagnants, y compris les morts appartenant au camp vainqueur, sans qu'un nouveau tour soit lancé après la fin.

### Cinq rôles du premier jalon

- [x] **ROLE-01**: Le Villageois participe aux discussions et votes sans recevoir de pouvoir ou de tour nocturne individuel.
- [x] **ROLE-02**: Les Loups-Garous accèdent à leur concertation textuelle pendant leur tour et choisissent collectivement la cible nocturne selon les règles de sélection et de résolution de la référence.
- [x] **ROLE-03**: Chaque nuit, la Voyante peut consulter le rôle d'un autre vivant ; elle seule reçoit le résultat et l'expiration sans choix ne lui donne aucune information.
- [x] **ROLE-04**: La Sorcière dispose d'une potion de vie et d'une potion de mort pour la partie, peut utiliser au maximum une potion par tour ou ne rien faire, et applique les cibles et délais décrits dans la référence. Son interface ouvre Vie/Mort puis applique au premier clic sur une cible admissible, sans dialogue de confirmation (décision créateur du 26 septembre). Vérifiée localement dans04-03-SUMMARY ; recette humaine distincte.
- [x] **ROLE-05**: Pendant le tour des loups, la Petite Fille vivante peut lire leurs messages sous pseudonymes sans écrire dans leur canal, voir leurs identités ou recevoir leurs annonces de vote réservées.

### Canaux textuels et confidentialité

- [x] **TEXT-01**: Les vivants peuvent écrire dans le canal commun lorsque la phase le permet ; les morts peuvent le lire sans y écrire et disposent de leur propre canal d'écriture selon la référence.
- [x] **TEXT-02**: Chaque joueur peut lire et écrire seulement dans les canaux autorisés par sa phase et son rôle ; un accès exceptionnel comme celui de la Petite Fille est révoqué à sa fin et à la mort du joueur.
- [x] **SECRET-01**: Un joueur non autorisé ne reçoit ni rôle caché, ni résultat privé de pouvoir, ni contenu de canal secret ; masquer seulement ces données à l'écran ne suffit pas à protéger ces informations.
- [x] **SECRET-02**: Les sons, animations et indicateurs d'une action secrète ne révèlent pas son auteur ou sa cible aux joueurs non autorisés ; les paroles et réactions volontaires du vocal commun restent possibles.
- [x] **SECRET-03**: Une action reçue hors tour, depuis un mort, sur une cible interdite ou en répétition après sa résolution est refusée sans appliquer d'effet supplémentaire ni consommer une seconde ressource.

### Vocal intégré

- [ ] **VOICE-01**: Les vivants peuvent parler et s'entendre dans le vocal principal le jour et la nuit par défaut, même lorsque leur personnage dort.
- [ ] **VOICE-02**: Chaque joueur peut désactiver et réactiver son microphone dans le jeu et en voir l'état.
- [ ] **VOICE-03**: L'hôte peut activer avant la partie l'option « Couper le vocal pendant la nuit » ; elle est désactivée par défaut et, lorsqu'elle est active, le vocal principal est coupé la nuit puis rétabli le jour.
- [ ] **VOICE-04**: Un joueur éliminé continue à entendre le vocal des vivants lorsque celui-ci est ouvert.
- [ ] **VOICE-05**: Les morts peuvent parler entre eux dans un canal vocal que les vivants n'entendent pas.
- [ ] **VOICE-06**: À la fin de la partie, vivants et morts peuvent de nouveau se parler dans le même vocal commun.

### Recette entre amis

- [ ] **PLAY-01**: Un groupe mêlant Windows et macOS peut terminer une partie à 6 joueurs et une partie à 12 joueurs ; les clients s'accordent sur les votes, morts et résultat, et les preuves de ces essais sont conservées.

## Décisions à trancher avant les plans concernés

Ces points ne sont pas implicitement validés par la liste d'exigences et doivent devenir des règles précises avant leur implémentation :

| Point | Avant quel travail | Décision nécessaire |
|-------|-------------------|---------------------|
| Unity et compatibilité macOS | Premier projet et distributions | Version, architecture des machines de test et procédure de distribution |
| Réseau, hébergement, invitations et Steam | Salon en ligne | Services et transport, prérequis et coûts éventuels, format des invitations |
| Composition de partie | Lancement et attribution | Compositions autorisées de 6 à 12, multiplicité des pouvoirs et presets éventuels |
| Déconnexion et départ de l'hôte | Premier flux réseau complet | Continuer, interrompre ou permettre une reconnexion ; délais et conséquences |
| Cas ambigus ou anomalies | Pouvoir ou mécanisme concerné | Adaptations explicites, notamment votes résiduels, potions concurrentes et nettoyage des accès textuels |
| Présentation de la nuit et des spectateurs | Visibilité et caméra | Rendu des yeux fermés/obscurité, transitions, point de vue des morts |
| Service et contrôles du vocal | Intégration voix | Transmission, comportement sans micro, écoute simultanée vivants/morts et interaction avec l'option nocturne |
| Ressources visuelles et audio | Avant production ou import d'assets | Déclinaison de la DA médiévale stylisée approuvée (personnages expressifs, feu chaleureux, village mystérieux), références visuelles et droits d'usage des éléments retenus |

## v2 Requirements

Dans ce document, « v2 » signifie après ce premier jalon, sans date de livraison ou version commerciale imposée.

- **FUTURE-01**: Ajouter progressivement les autres rôles du plugin et leurs interactions, transformations et victoires particulières.
- **FUTURE-02**: Finaliser les ressources 3D/audio dans la direction médiévale stylisée choisie, à partir des références définies dès la première phase et des retours sur la version jouable.
- **FUTURE-03**: Préparer la version distribuable sur Steam avec les validations de publication, la distribution Windows/macOS et les droits nécessaires sur les éléments utilisés.

## Out of Scope

| Fonctionnalité | Motif |
|---------------|-------|
| Salons publics pour ce jalon | Parties privées choisies ; ouverture ultérieure non décidée |
| Déplacements libres pendant la partie | Place assise fixe confirmée |
| Vocal privé des loups | Échanges secrets textuels confirmés |
| Agents IA remplaçant des joueurs humains | Aucune demande ; les essais visent des parties entre amis |
| Parité numérique comme victoire automatique des loups | Contraire à la référence retenue |
| Copie automatique des anomalies et fuites d'information | La référence les distingue des règles souhaitées |

## Traceability

Répartition approuvée dans [ROADMAP.md](ROADMAP.md). Chaque exigence `v1` appartient à une seule phase ; ses vérifications ultérieures, notamment lors de la recette finale, ne créent pas une seconde affectation. Les coches indiquent une fonctionnalité vérifiée dans le périmètre de preuve indiqué ; elles ne constituent pas une recette humaine Windows/Internet. SCENE-04 reste ouverte pour sa lisibilité en groupe. Voir 02-VERIFICATION et 02-HUMAN-UAT. Le statut Pending signifie que l'exigence reste à réaliser ; les phases suivent discussion, planification, exécution et vérification.

| Requirement | Phase | Status |
|-------------|-------|--------|
| PLAT-01 | Phase 1 | Pending |
| PLAT-02 | Phase 1 | Pending |
| SCENE-01 | Phase 1 | Livré localement (01-03) ; recette finale à venir |
| SCENE-02 | Phase 4 | Vérifié localement — 04-05, permissions immédiates et Players |
| SCENE-03 | Phase 1 | Livré localement (01-03) ; recette finale à venir |
| SCENE-04 | Phase 2 | Livré/testé localement ; lisibilité en groupe à vérifier |
| ART-01 | Phase 1 | Pending |
| ART-02 | Phase 1 | Pending |
| LOBBY-01 | Phase 2 | Vérifié localement ; recette Mac/Windows/Internet ouverte |
| LOBBY-02 | Phase 2 | Vérifié localement ; recette Mac/Windows/Internet ouverte |
| LOBBY-03 | Phase 2 | Vérifié localement ; recette Mac/Windows/Internet ouverte |
| LOBBY-04 | Phase 2 | Vérifié localement ; recette Mac/Windows/Internet ouverte |
| LOBBY-05 | Phase 4 | Vérifié localement — 04-01 à 04-04, cinq rôles admis |
| LOBBY-06 | Phase 3 | Vérifié localement en 03-01/06 ; recette humaine ouverte |
| GAME-01 | Phase 3 | Vérifié localement en 03-01/06 ; recette humaine ouverte |
| GAME-02 | Phase 3 | Vérifié localement en 03-02/03/06 ; vérification globale et recette humaine ouvertes |
| GAME-03 | Phase 3 | Vérifié localement en 03-02/03/06 ; vérification globale et recette humaine ouvertes |
| GAME-04 | Phase 3 | Vérifié localement en 03-02/04/06 ; vérification globale et recette humaine ouvertes |
| VOTE-01 | Phase 3 | Vérifiée localement03-07 — visée/clic, changement/annulation et compteurs sur deux Players6/12 ; recette humaine ouverte |
| VOTE-02 | Phase 3 | Complete |
| VOTE-03 | Phase 3 | Complete |
| VOTE-04 | Phase 3 | Complete |
| END-01 | Phase 3 | Complete |
| END-02 | Phase 3 | Complete |
| ROLE-01 | Phase 3 | Complete |
| ROLE-02 | Phase 3 | Complete |
| ROLE-03 | Phase 4 | Vérifié localement04-02 — autorité, TLS, deux Players et rendu100/150% ; recette humaine ouverte |
| ROLE-04 | Phase 4 | Vérifiée localement — 04-03 |
| ROLE-05 | Phase 4 | Vérifié localement — 04-04, autorité/TLS/Players |
| TEXT-01 | Phase 3 | Complete |
| TEXT-02 | Phase 4 | Vérifié localement — 03-05 et 04-04, révocations comprises |
| SECRET-01 | Phase 3 | Complete |
| SECRET-02 | Phase 4 | Vérifié localement — 04-06, six audiences, octets et révocations |
| SECRET-03 | Phase 3 | Complete |
| VOICE-01 | Phase 5 | Pending |
| VOICE-02 | Phase 5 | Pending |
| VOICE-03 | Phase 5 | Pending |
| VOICE-04 | Phase 5 | Pending |
| VOICE-05 | Phase 5 | Pending |
| VOICE-06 | Phase 5 | Pending |
| PLAY-01 | Phase 6 | Pending |

**Coverage:**

- v1 requirements: 41 total
- Mapped to phases: 41 — répartition approuvée
- Unmapped: 0
- Duplicate assignments: 0

---
*Dernière mise à jour : 2026-09-25 — exigences et feuille de route approuvées par le créateur (« oui ») ; passage à la discussion de phase 1.*
