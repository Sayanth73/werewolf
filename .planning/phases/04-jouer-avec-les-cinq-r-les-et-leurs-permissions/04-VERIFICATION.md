---
phase: 04-jouer-avec-les-cinq-r-les-et-leurs-permissions
verified: 2026-09-26T19:25:46Z
status: human_needed
score: 5/5 roadmap truths verified locally
overrides_applied: 0
human_verification:
  - test: "Recettes 04-HUMAN-UAT, cinq essais"
    expected: "Parties à six et douze, pouvoirs, Murmures, lisibilité et rythme validés par les personnes sur Mac/Windows."
    why_human: "Les deux Players Mac pilotés et les sessions TLS QA ne remplacent pas les gestes, la perception et l'avis du créateur ; Windows a été compilé, pas exécuté."
---

> **Décision prioritaire du 28 septembre 2026 :** obligation Apple Design retirée pour tous les agents. Les mentions de ce skill ci-dessous sont historiques et ne doivent plus être exécutées. Les maquettes validées priment sur les anciens choix de style ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.


# Phase 4 : vérification des cinq rôles et permissions

**Objectif :** As a player, I want to use an allowed composition of the five roles and their powers, so that our group can play without receiving another player's private information.

**Référence de fonctionnement :** `docs/REFERENCE-LOUPGAROU.md` ; `docs/reference-plugin/01-cycle-votes-et-victoire.md` §§2–5 ; `02-roles-village-et-liens.md` fiches Voyante, Sorcière et Petite Fille ; `04-visibilite-chats-et-interactions.md` §§1–6,8. La correction explicite du créateur est dans `.planning/DECISION-SORCIERE-ACTION-DIRECTE.md` : Vie/Mort, puis premier clic admissible sans confirmation. La règle Unity de refuser sans coût un poison sur cible déjà condamnée est une adaptation déclarée dans `04-CONTEXT.md`, distincte de l'anomalie du plugin.

## User Flow Coverage

| Étape du récit | Attendu | Preuve dans le code et les artefacts | Statut |
|---|---|---|---|
| Choisir une composition | Cinq types facultatifs, total exact, refus explicite des invalides | `GameComposition.Issue`, `GameRules.TryStart`, `LobbySession.TrySetComposition`, `LobbyMenu` ; captures six/douze à 960×540 montrant cinq rangées et contrôles par défilement ; tests composition | ✓ Vérifié localement |
| Jouer les pouvoirs | Voyante, Sorcière et Petite Fille dans le cycle réel | `GameRules` et `GameChat` ; tests réseau `GameFullNetworkTests` et sondes cinq rôles six/douze | ✓ Vérifié localement |
| Préserver les secrets | Chaque vue et canal limités à son destinataire | `GameProjection.ForRecipient`, `ChatPermissions.For`, `GameChat.ForRecipient`, flux `LobbySession`/wire ; sondes de six audiences | ✓ Vérifié localement |
| Terminer la partie | Morts et verdict cohérents entre pairs | Tests PlayMode et rapports `five-roles-six`/`five-roles-twelve` du build final | ✓ Vérifié localement |

## Vérités de la feuille de route

| # | Vérité | Statut | Preuve directe |
|---|---|---|---|
| 1 | Composition autorisée parmi cinq types, total exact, invalidité expliquée | ✓ VERIFIED | `GameRules.cs` distribue cinq rôles ; `LobbySession.cs` valide et publie `CompositionIssue` ; `LobbyMenu.cs` expose presets et compteurs ; suite EditMode 107/107 incluant composition et captures 960×540 ciblées. |
| 2 | Voyante : autre vivant, résultat personnel, aucune donnée à expiration | ✓ VERIFIED | `GameRules.ConsultRole` vérifie tour, échéance, rôle et cible ; `GameProjection` ne donne `SeerLastResult` qu'à `SeerResultOwner` ; fermeture à 15 s et tests/sondes Voyante. |
| 3 | Sorcière : deux ressources uniques, au plus une par tour, cibles/délais | ✓ VERIFIED | `GameRules.UseWitch` garde ressources, tour, délai, vraie attaque et vivant ; `SceneVoteInteraction` envoie au premier clic après sélection ; `LobbyMenu` bloque le geste résiduel ; tests/sondes Vie et Mort. |
| 4 | Petite Fille et droits de chat selon phase, révocation | ✓ VERIFIED | `ChatPermissions.For` donne Murmures en lecture seule pendant Wolves à la Petite Fille vivante ; `GameChat` produit alias sans auteur et filtre à la lecture ; `LobbySession` diffuse les permissions recalculées ; tests et sonde `murmurs-guest-960x540`. |
| 5 | Visibilité et actions secrètes sans indice pour les tiers | ✓ VERIFIED localement | `GameProjection` filtre avatars, regards, rôles, victime, potions, consultation et votes par destinataire ; cause publique `Night` commune ; projections sémantiquement égales évitent une révision tiers sur action privée ; tests confidentialité et deux Players. Perception réelle à confirmer en UAT. |

**Score : 5/5 vérités vérifiées localement.** Aucun échec métier observable dans le périmètre vérifié. Les cinq recettes humaines restent ouvertes.

## Artefacts, liens et données

| Chaîne | Vérification |
|---|---|
| UI → `LobbySession` → `GameRules` | La composition et les intentions Voyante/Sorcière partent des gestes UI, puis utilisent commandes ordinaires contrôlées côté hôte. Aucun callback vide observé. |
| `GameRules` → `GameProjection` → wire → UI | L'état autoritaire alimente des vues par destinataire ; `GameProjection` retire les rôles des vivants tiers et réserve résultat Voyante, victime/potions et bulletins privés. `LobbyMenu` et `SceneVoteInteraction` consomment ces vues. |
| `GameChat` → `GameChatWire` → panneau | Les messages loups sont stockés côté hôte ; la Petite Fille reçoit un DTO Murmures avec alias et texte, sans auteur ; permissions de lecture/écriture sont recalculées selon état et phase. |
| QA → moteur livré | `GameEvidence.cs` et `game_probe.py` emploient le chemin normal des sessions ; les deux Players graphiques sont distingués des sockets QA. Les rapports conservés portent les résultats, pas les secrets bruts. |

La vérification a lu les méthodes effectives, pas seulement les noms des fichiers ou les SUMMARY. Le scan ciblé des fichiers de production de phase 04 n'a trouvé aucun `TBD`, `FIXME`, `XXX`, `TODO`, `HACK` ou `PLACEHOLDER` non suivi.

## Contrôles comportementaux et provenance

| Contrôle | Résultat |
|---|---|
| EditMode `artifacts/tests/20260926T184437Z-0d80e43f/results.xml` | 107/107, zéro échec/ignoré. |
| PlayMode `artifacts/tests/20260926T184533Z-16974d64/results.xml` | 103/103, zéro échec/ignoré. Le correctif UI `ad0cea4` a ensuite son contrôle LobbyMenu 10/10 ; `1ddbb78` n'affecte que les attentes QA. |
| `artifacts/game/20260926T190511Z-eebd584e` | Quinze rapports `result.json` avec `passed: true`, dont votes de scène, Voyante, Sorcière, Murmures, six et douze, sur le build `20260926T190050Z-4c47fa9c` issu de `1ddbb78`. Cette campagne n'a pas été rejouée sur le binaire suivant. |
| `artifacts/game/20260926T190426Z-a52e51b5` et `20260926T190831Z-ecba7233` | Parcours cinq rôles à six et douze sur le build précédent avec deux Players Mac et sessions TLS auxiliaires, rapports `passed: true` et verdict Village. |
| `artifacts/builds/20260926T192211Z-59a9fb89` ; sondes `20260926T192331Z-40ef52ff/five-roles-six` et `20260926T192353Z-57519d9e/five-roles-twelve` | Paquets macOS/Windows reconstruits et `verify-artifacts` PASS ; `source-provenance.json` rattache les deux au commit `38856bac2d0f90505dcb0fbe84f8f93b7a2bde3b`. Les deux sondes ciblées à 960×540 avec `--presentation-audit` sont `passed: true`, verdict Village. Le changement entre `1ddbb78` et `38856ba` touche seulement la capture QA dans `GameEvidence.cs`, selon le diff ciblé ; les règles, UI et transport runtime sont inchangés. Windows runtime et Internet non éprouvés. |

Les nouvelles captures du build `20260926T192211Z-59a9fb89` corrigent le cadrage : à six et douze en 960×540, `five-composition-100.png`/`150.png` montrent le titre, le mode et le début des compteurs ; les images `five-composition-bas-villageois-150.png`, `-bas-loups-150.png`, `-bas-sorciere-150.png` et `-bas-petite-fille-150.png` montrent successivement les cinq rangées et leurs boutons ± dans le viewport après défilement. L'invitation apparaît masquée sous la dernière rangée. Les rapports des deux sondes sont PASS. Le défaut de preuve visuelle à petite fenêtre est **clos au niveau automatisé**. La capture `murmurs-received-960x540.png` de la campagne antérieure montre un canal « Lecture seule » sous pseudonymes, sans identité de loup visible. L'inspection des PNG vérifie le rendu enregistré, pas une approbation esthétique Apple Design ni des interactions humaines.

## Exigences et suites

| Exigence | État |
|---|---|
| LOBBY-05, ROLE-03, ROLE-04, ROLE-05, TEXT-02, SCENE-02, SECRET-02 | Couvertes par les cinq vérités et les liens ci-dessus ; toutes sont déclarées par les plans 04-01…07, aucune orpheline. Vérifiées localement, recettes humaines encore nécessaires. |

**Vérification humaine requise :** les cinq scénarios détaillés de `04-HUMAN-UAT.md` sont `pending` : partie Mac/Windows à six puis douze, pouvoirs en scène, Petite Fille et morts, lisibilité/navigation, rythme et composition. Le vocal est explicitement prévu en phase 05 ; les essais mixtes complets Mac/Windows relèvent de la phase 06.

**Statut : `human_needed`.** Aucun bloqueur de code prouvé ; les cinq essais humains empêchent un statut `passed`.

_Vérifié le 2026-09-26T19:25:46Z par Codex, sans commit ni nouveau lancement Unity._
