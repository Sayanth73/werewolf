---
phase: 04-jouer-avec-les-cinq-r-les-et-leurs-permissions
plan: "01"
subsystem: lobby
tags: [unity, ugui, tls, composition, authority, tdd]
requires:
  - phase: 02-inviter-ses-amis-et-s-installer
    provides: Salon privé TLS, présences et snapshots publics
  - phase: 03-jouer-un-cycle-complet-et-voter
    provides: Autorité de démarrage, attribution privée et interface de salon
provides:
  - Composition publique immuable avec presets, personnalisation et motif de blocage partagé
  - Démarrage hôte validé contre les effectifs et les rôles réellement livrés
  - Interface UGUI de composition avec état et lancement fixes hors défilement
affects: [04-02, 04-03, 04-04, phase-5]
tech-stack:
  added: []
  patterns: [composition publique sans association joueur-rôle, capacité de rôles explicite, version de protocole incrémentée]
key-files:
  created:
    - Unity/Assets/Scripts/Game/GameComposition.cs
    - Unity/Assets/Tests/EditMode/GameCompositionTests.cs
    - Unity/Assets/Tests/PlayMode/GameCompositionNetworkTests.cs
  modified:
    - Unity/Assets/Scripts/Game/GameState.cs
    - Unity/Assets/Scripts/Game/GameRules.cs
    - Unity/Assets/Scripts/Multiplayer/LobbyProtocol.cs
    - Unity/Assets/Scripts/Multiplayer/LobbySession.cs
    - Unity/Assets/Scripts/Multiplayer/LobbyMenu.cs
key-decisions:
  - "La liste SupportedRoles reste Villageois/Loup en 04-01 ; les trois rôles spéciaux sont visibles mais leur lancement est refusé jusqu'à leurs plans complets."
  - "Le snapshot public contient uniquement cinq nombres, mode et motif ; la distribution reste dans les projections personnelles."
  - "Total, motif et lancement restent hors du défilement à toutes les tailles de texte."
patterns-established:
  - "L'édition de composition est locale à l'hôte et révisée dans LobbySnapshot ; aucun FrameType ni privilège client nouveau."
requirements-completed: [LOBBY-05]
duration: 16min
completed: 2026-09-26
---

> **Décision prioritaire du 28 septembre 2026 :** obligation Apple Design retirée pour tous les agents. Les mentions de ce skill ci-dessous sont historiques et ne doivent plus être exécutées. Les maquettes validées priment sur les anciens choix de style ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.


# Phase 4 Plan 1: Composition partagée du salon

**L'hôte règle les cinq effectifs, les invités voient la même composition, et le démarrage n'admet que des rôles dont la boucle de jeu est livrée.**

## Performance

- **Début :** 2026-09-26T12:05:35Z
- **Fin technique :** 2026-09-26T12:21:47Z (pause du créateur exclue)
- **Tâches :** 3/3
- **Fichiers source et tests touchés :** 11, dont trois nouveaux `.cs` et leurs `.meta`

## Livré

- `GameComposition` expose des compteurs en lecture seule, deux presets et un mode personnalisé. La validation décrit le nombre manquant/excédentaire, les camps obligatoires, les bornes et les capacités non encore jouables.
- `LobbySession` accepte l'édition seulement sur l'hôte avant la partie, adapte un preset aux arrivées/départs, conserve un choix personnalisé inchangé et diffuse un snapshot révisé. Le protocole passe de 6 à 7 ; une ancienne invitation WW2 est rejetée comme version incompatible.
- `GameRules` valide une seconde fois le roster et la composition, copie les effectifs dans un tirage privé et mélange les sièges indépendamment. Aucun mapping rôle-joueur ne rejoint le snapshot public.
- L'interface UGUI conserve total, motif exact et action de lancement dans une zone fixe au-dessus du contenu défilant. Les cinq compteurs et presets restent accessibles à l'hôte ; l'invité lit l'état sans commande d'édition. Hiérarchie, contraste, focus des boutons autorisés et texte 150 % suivent `apple-design`.

## Commits par tâche

1. **Tâche 1 — RED réseau et contrats :** `e026022` (`test`).
2. **Tâche 2 — édition hôte et attribution :** `1149fa4` (`feat`).
3. **Tâche 3 — matrices, roster et zone fixe :** `ae3d6dd` (`test`).

## Preuves automatiques

| Contrôle | Résultat | XML SHA-256 |
|---|---|---|
| RED PlayMode `GameCompositionNetworkTests` | 1 exécuté, 1 échec métier attendu : `Host must be able to edit public counts`; compilation réussie | `artifacts/tests/20260926T120535Z-1c024131/results.xml` · `5b1a5bec3ff40cd1ad14a8d170f6bbbd30a0b5fc3ca7295c20058a3ee7e66352` |
| GREEN PlayMode initial | 1/1 | `artifacts/tests/20260926T120729Z-e9a296e1/results.xml` · `5db80e0e10dfba519ffcc75eb826b64d182f6b15e1d3d0a98e182ab745cb3b1e` |
| EditMode `GameCompositionTests` | 10/10 ; presets 6–12, valeurs invalides, capacité, tirages indépendants | `artifacts/tests/20260926T120952Z-1c73814d/results.xml` · `f158645da02f4edab86b19c54842c0c32c24b8eda1351dca7de3a2ad422f7c35` |
| PlayMode `GameCompositionNetworkTests` final | 3/3 ; TLS hôte/invité, changement de groupe, statut UGUI à 150 % | `artifacts/tests/20260926T121219Z-9b807a34/results.xml` · `37f1d7fa28c2a993f9a80409ab27c067e94aedf19466f3541a80a443e1964300` |
| Régression PlayMode `GameStartNetworkTests` | 8/8 ; démarrage 6/12, invitation de version différente et menus existants | `artifacts/tests/20260926T121024Z-69203ec3/results.xml` · `6e1a5bf2d00b0219ac4b908532b01f8c943038e684881657bce9f5f11329b70d` |
| Régression EditMode `GameStartTests` | 15/15 | `artifacts/tests/20260926T120802Z-5bc5058e/results.xml` |

Les XML et logs sont des preuves locales. Ils ne constituent ni recette humaine Mac/Windows, ni essai Internet, ni approbation esthétique du créateur. La revue du code 04-01 est distincte de ces tests.

La revue statique indépendante [`04-COMPOSITION-REVIEW.md`](./04-COMPOSITION-REVIEW.md) sur `ae3d6dd` compte **0 constat critique, 0 avertissement et 0 information** dans le périmètre de ce plan. Elle ne rejoue pas Unity.

### Addendum de correction — codec des partenaires Loups

Une revue complémentaire a trouvé une régression de 04-01 que la revue initiale avait manquée : `GameComposition.Issue` autorisait `Custom(1 Villageois, 5 Loups)` mais `GameWire.WriteView` et `ReadView` limitaient encore les partenaires d'un Loup à deux. Le lancement était admis par l'autorité, puis la diffusion de la vue d'un Loup invité échouait. La revue liée ci-dessus est mise à jour avec **un BLOCKER résolu** ; son ancien bilan zéro ne décrit plus l'intégration complète.

Le codec accepte maintenant au plus `Seats.Count - 1` partenaires (borne structurelle 11), tous distincts, présents dans les sièges, différents du destinataire, et uniquement dans la vue d'un Loup. Lecture et écriture appliquent les mêmes contraintes ; le format réseau reste identique. Cela préserve la reconnaissance privée du groupe Loup décrite dans `docs/reference-plugin/03-roles-loups-et-solitaires.md` §2 et `04-visibilite-chats-et-interactions.md` §4. La composition 6–12 est l'adaptation Unity approuvée.

| Contrôle complémentaire | Résultat | XML SHA-256 |
|---|---|---|
| RED EditMode `CustomFiveWolvesKeepFourDistinctPartnersOnPrivateWire` | 1 exécuté, échec métier attendu sur `Invalid view` après admission réussie | `artifacts/tests/20260926T141931Z-7bbfca3e/results.xml` · `129a2460fbbd016a8bf3ae4bb84b4d7c8d5c41fe43dabaaad09d732d07cb4447` |
| GREEN EditMode `GameStartTests` | 18/18 ; cinq et onze Loups, vues privées, rejets de partenaires malformés | `artifacts/tests/20260926T142130Z-11b24809/results.xml` · `70d3ee3a884455a12f195479ac4ca8a33b142649bcfb5155a8b4a2a905f658b9` |
| GREEN PlayMode `GameCompositionNetworkTests` | 4/4 ; cinq Loups et un Villageois via TLS, chaque Loup invité reçoit quatre partenaires, Villageois aucun | `artifacts/tests/20260926T142141Z-98ef999a/results.xml` · `cdea42105d47848a2f96ca2c215402499abd51b4e0baaeb3f929ba0b0fa183a7` |

Après ajustement de la trame malformée pour garder un index de siège cohérent avec l'identifiant dupliqué, le test négatif codec ciblé repasse 1/1 dans `artifacts/tests/20260926T142249Z-ab410c31/results.xml` (SHA-256 `94a0f7b4cbfea02b4eb586889514eb2c3e2915f05599c55386f32162a877cbb2`). Ces contrôles sont locaux ; ils ne remplacent pas les recettes humaines déjà ouvertes.

## Décisions et limites

- Les valeurs `Seer`, `Witch` et `LittleGirl` existent dans l'enum sans pouvoir jouable. `SupportedRoles` ne les autorise pas au démarrage de production ; les plans 04-02 à 04-04 ajouteront les boucles et permissions avant de les activer.
- Une composition personnalisée invalidée par un départ demeure visible avec son total et son motif. Le preset recalcule ses effectifs sur le roster courant.
- Aucun package, compte, service, artwork ou build final n'a été ajouté dans ce plan. La scène de vote direct relève de la décision séparée du créateur et sera traitée après 04-01.

## Déviations du plan

### Corrections automatiques

**1. [Règle 1 — bug] Preset sûr avant six joueurs**
- **Trouvé pendant :** tâche 2, admission d'un premier membre.
- **Problème :** appliquer directement le preset 6–12 à un salon de 1–5 produisait des effectifs négatifs.
- **Correction :** le preset transitoire garde des nombres non négatifs ; le preset complet est recalculé dès six joueurs.
- **Fichier :** `GameComposition.cs` ; **commit :** `1149fa4`.

**2. [Règle 2 — interface essentielle] Statut fixe à 150 %**
- **Trouvé pendant :** tâche 3, revue de la disposition du salon.
- **Problème :** placer total, motif et lancement après les compteurs dans la colonne défilante cachait le blocage et l'action sur un grand roster.
- **Correction :** zone fixe indépendante du viewport, contrôlée dans le test UGUI à 150 %.
- **Fichiers :** `LobbyMenu.cs`, `GameCompositionNetworkTests.cs` ; **commit :** `ae3d6dd`.

## Éléments à poursuivre

- Activer chaque rôle spécial uniquement après ses règles, permissions et tests de plan dédiés.
- Les recettes humaines ouvertes des phases 2 et 3 et la revue visuelle du créateur restent ouvertes ; le présent plan ne les ferme pas.

## Self-Check: PASSED

Les 11 fichiers Unity annoncés existent, ainsi que le SUMMARY. Les commits `e026022`, `1149fa4` et `ae3d6dd` sont présents dans Git. Les six XML cités existent ; le RED contient l'assertion métier attendue et les exécutions finales ciblées indiquent 10/10, 3/3, 8/8 et 15/15.
