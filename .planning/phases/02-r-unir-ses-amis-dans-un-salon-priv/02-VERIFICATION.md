---
phase: 02-r-unir-ses-amis-dans-un-salon-priv
verified: 2026-09-26T06:17:00Z
status: human_needed
score: 4/5 must-haves verified
overrides_applied: 0
human_verification:
  - test: "Parcours réel entre deux machines Mac et Windows"
    expected: "Créer, copier le code complet, rejoindre, corriger une erreur, quitter puis revenir au menu avec des présences identiques sur les deux plateformes."
    why_human: "Les deux Players exécutés sont des processus Mac en loopback ; le paquet Windows a été construit mais jamais lancé sur Windows."
  - test: "Invitation à distance sur une connexion réellement joignable"
    expected: "Un ami hors du réseau local reçoit le code par un canal choisi par les joueurs et rejoint l'hôte dont l'adresse et le port sont accessibles ; une adresse inaccessible produit l'erreur prévue."
    why_human: "Le TCP/TLS direct ne résout pas le NAT ou le CGNAT et aucune liaison Internet entre foyers n'a été éprouvée."
  - test: "Salon de six puis douze personnes et regards vers deux voisins"
    expected: "Les clients voient la même liste et les mêmes places ; l'observateur distingue les deux cibles successives par la tête et le cou, sans avatar fantôme, puis constate le refus d'un treizième joueur."
    why_human: "Le plafond a été testé avec des sockets QA et la scène avec deux Players Mac ; l'expérience à six ou douze personnes, notamment la lecture de deux cibles par un observateur, manque encore."
  - test: "Accessibilité et rendu sur appareils réels"
    expected: "Au clavier et à la souris, focus visible et utilisable, textes et bouton de fermeture lisibles à 100 % et 150 %, navigation sans commande caméra simultanée ; le créateur peut juger le rendu."
    why_human: "Les captures et tests UGUI établissent la structure, mais le clavier physique du dernier build, le contraste mesuré sur écran et l'appréciation esthétique du créateur ne sont pas acquis."
---

> **Décision prioritaire du 28 septembre 2026 :** obligation Apple Design retirée pour tous les agents. Les mentions de ce skill ci-dessous sont historiques et ne doivent plus être exécutées. Les maquettes validées priment sur les anciens choix de style ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.


# Phase 2 : vérification du salon privé

**But :** « As a player, I want to create or join a private lobby with my friends and share our seats and gaze, so that we can gather around the campfire together. »

**Statut : `human_needed`.** Quatre critères du roadmap sont vérifiés par code et preuves locales. Le cinquième reste **UNCERTAIN** pour son observation complète avec six à douze vrais clients et deux cibles humaines distinctes. Aucun échec matériel du code du salon n'a été constaté ; la recette humaine et interplateforme reste ouverte. Cette conclusion ne vaut ni validation Internet, ni approbation esthétique du créateur.

Le but français initial est conservé dans `ROADMAP.md` juste sous la ligne `Goal`. La ligne `Goal` a été normalisée **uniquement en forme** selon le validateur MVP GSD (`user-story.validate: valid=true`) ; les cinq critères et le périmètre français n'ont pas changé. Il ne s'agit pas d'une nouvelle décision du créateur.

## Couverture du parcours utilisateur

| Étape attendue | Preuve de code et preuve locale | État |
| --- | --- | --- |
| L'hôte ouvre un salon et récupère son code | `LobbyMenu.BeginHost` appelle `LobbySession.HostAsync` ; certificat, ID de salon et secret éphémères construisent `HostInvitation` ; `CopyInvitation` copie la valeur complète. Deux Players du scénario menu final, `artifacts/multiplayer/20260926T061345Z-15764e6e/result.json`, réussissent. | VERIFIED |
| L'ami colle ce code pour rejoindre, ou reçoit une erreur exploitable | `LobbyMenu.ConnectAsync` appelle `JoinAsync`, qui vérifie le code, le certificat TLS épinglé et la réponse de l'hôte ; `ErrorText` distingue code erroné, salon plein, hôte injoignable et fermeture. Tests menu finaux 10/10 et scénario Player final réussis. | VERIFIED |
| Les joueurs retrouvent la même liste, avec au plus douze présences | L'hôte attribue les IDs et publie `LobbySnapshot` après admission ; les invités reçoivent `Welcome` puis `Snapshot` ; le menu affiche cette source. Scénario capacité final : un Player hôte, onze sockets QA admises, treizième refusé ; tests de capacité sur vraies sockets. | VERIFIED |
| Chacun occupe son siège et voit les autres se tourner | `LobbyScenePresenter` projette le snapshot vers `SeatRing.ConfigureParticipants`, avec l'ID local reçu dans `Welcome` ; `SeatedView` envoie le regard au plus à 10 Hz via la session, puis `ExternalGaze` interpole les vrais os `Head` et `Neck`. Deux Players Mac prouvent le même mapping et les orientations gauche/droite. La lecture complète à six/douze personnes et vers deux voisins attend l'essai humain. | UNCERTAIN — WARNING |

## Vérités observables du roadmap

| N° | Critère | État | Évidence et limite |
| --- | --- | --- | --- |
| 1 | Création, code et entrée d'un ami | VERIFIED | `LobbySession.cs:66-140`, `LobbyMenu.cs:245-277`, scénario menu final à deux PIDs distincts. Le code est une invitation longue contenant endpoint, secret et empreinte, conformément à `02-CONTEXT.md`. |
| 2 | Erreur explicite pour code invalide ou salon indisponible | VERIFIED | `LobbyProtocol.cs:62-110`, `LobbyMenu.cs:282-319`; `LobbyMenuTests` 10/10 dans `artifacts/tests/20260926T061241Z-85d6dc4a/results.xml`, captures d'erreur du scénario `20260926T060836Z-2bdc2dfa`. |
| 3 | Invitation partageable et utilisée pour joindre le bon salon | VERIFIED | `LobbyMenu.cs:333-335` copie la capacité complète ; `LobbyInvitation` l'encode et la parse ; `JoinAsync` contrôle l'ID de salon, le secret et le pin. Scénario menu final à deux Players. Aucun service d'envoi intégré n'est requis par le contexte approuvé. |
| 4 | Liste commune et refus du treizième joueur | VERIFIED | `LobbySession.cs:271-289,441-445`, `LobbyMenu.cs:535-549`; `artifacts/multiplayer/20260926T055133Z-47b70180/result.json` annonce 12 admis et 13e refusé, sur TLS réel ; les tests `LobbyCapacityTests` sont 5/5. Les onze autres invités du probe sont des sockets QA, pas des humains. |
| 5 | Places identiques pour six à douze et regard tête/cou lisible vers deux autres joueurs | UNCERTAIN — WARNING | Code de projection et test `NetworkSeats` 2/2 pour les dix effectifs 1,2,5,6…12 ; `NetworkGaze` 5/5 mesure les vrais os après intention TLS et vérifie l'avatar non ciblé. `artifacts/multiplayer/20260926T055125Z-fd3aee61/` compare deux Players Mac et fournit des captures gauche/droite. Un seul autre avatar est présent dans cette recette visuelle ; la scène 6–12 n'a pas été exercée entre 6–12 Players graphiques. Le filtrage de visibilité du cycle/pouvoirs appartient explicitement aux phases 3–4. |

**Score : 4/5 critères entièrement vérifiés, 1/5 à décision humaine.** L'incertitude du critère 5 porte sur la recette en groupe, pas sur un fichier manquant ni un branchement absent.

## Artefacts et câblage

Les dix artefacts des `must_haves.artifacts` des trois plans existent et ont passé `gsd-sdk query verify.artifacts` (3/3, 3/3 et 4/4). Cette vérification de forme a été complétée par lecture des sources :

| Chaîne | Source réelle et circulation des données | État |
| --- | --- | --- |
| Scène → session → menu | `Campfire.unity` sérialise `MultiplayerBootstrap` et ses références `preview`, `seatedView`, `seatRing`; le bootstrap instancie `LobbySession`, `LobbyScenePresenter` et `LobbyMenu`. Le menu appelle les API réelles et affiche `PublicSnapshot`, sans liste factice. | WIRED / FLOWING |
| Menu → contrôles de caméra | `LobbyMenu.Show` appelle `SeatedView.SetMenuOpen(next != Screen.Vue)` ; le bootstrap désactive `PreviewControls` lors de l'entrée multijoueur. La navigation dans le menu ne pilote donc pas en parallèle l'ancienne vue de démonstration. | WIRED |
| Invitation → TLS → admission | `JoinAsync` parse la capacité, `TlsTransport.ConnectAsync` compare le SHA-256 exact du certificat avant `Hello`, puis `Admit` vérifie ID/secret et plafond. L'hôte génère le certificat avec clé privée via `SessionCertificate`; aucun transport en clair n'apparaît dans ce parcours. | WIRED / FLOWING |
| Runner QA → même session | `MultiplayerEvidence` n'est chargé que sous `--qa-multiplayer` et utilise `LobbySession.HostAsync/JoinAsync/PublicSnapshot`, comme le menu normal ; son rapport lit ces présences, sans injecter de liste. | WIRED / FLOWING |
| Snapshot → sièges | `LobbySession.RebuildSnapshot` numérote les membres autoritaires ; `LobbyScenePresenter.Update` trie les `SeatIndex` et appelle `SeatRing.ConfigureParticipants` avec `LocalPlayerId`. `SeatRing` construit des bancs et avatars réels, ancre la caméra au bon siège et supprime les anciennes instances après départ. | WIRED / FLOWING |
| Caméra → TLS → os distants | `LobbyScenePresenter.LateUpdate` lit `SeatedView.Yaw/Pitch`, `TrySendGaze` cadence l'intention ; l'hôte dérive l'émetteur de la connexion, valide séquence/angles et projette `GazeView` aux pairs admis ; `ApplyGaze` appelle `ExternalGaze.SetRemoteAngles`, puis `LateUpdate` tourne `Neck` et `Head`. | WIRED / FLOWING |

`gsd-sdk query verify.key-links` renvoie mécaniquement 0/9 et « Source file not found » parce que les champs `from` des plans sont des noms symboliques (`LobbySession.PublicSnapshot`, etc.), non des chemins de fichier attendus par l'outil. Le traçage manuel ci-dessus et les tests de sockets/Players lèvent cette limite de l'outil ; ce 0/9 n'est pas un constat de liens brisés.

## Contrôles comportementaux et preuves

| Contrôle | Résultat lu | Portée |
| --- | --- | --- |
| TDD réseau et menu | XML RED de protocole 4 échecs d'assertion, admission 1, menu 1 ; XML GREEN EditMode 7/7, PlayMode 36/36, puis suites ciblées `NetworkSeats` 2/2, `NetworkGaze` 5/5 et `LobbyMenuTests` final 10/10. | XML lus dans `artifacts/tests/` ; aucun test relancé pendant cette vérification. |
| Build fonctionnel et scènes | `artifacts/builds/20260926T055025Z-be5f458b/` : rapports Mac et Windows réussis ; scénarios TLS, menu, scène et capacité PASS dans `artifacts/multiplayer/20260926T055110Z-3538615b/`, `20260926T055114Z-5166556e/`, `20260926T055125Z-fd3aee61/` et `20260926T055133Z-47b70180/`. | Deux Players Mac distincts pour TLS/menu/scène ; capacité = un Player et douze sockets QA. |
| Build et menu finaux après corrections UI | `artifacts/builds/20260926T061301Z-dcfd587a/` : deux `BuildReport` réussis, zéro erreur ; `artifacts/multiplayer/20260926T061345Z-15764e6e/result.json` : deux Players Mac, `passed:true`, pin TLS et archive Mac concordante. | Le transport/la scène n'ont pas changé depuis la recette fonctionnelle précédente ; Windows seulement compilé. |
| Écarts UI ciblés | Le bouton destructif utilise désormais le texte charbon sur corail ; un bouton désactivé n'entre plus dans `focusOrder`/`initialFocus` (`LobbyMenu.cs:608,626-630`). Le build final et ses captures de salon sont présents. | Revue indépendante ciblée `apple-design` : les deux alertes antérieures sont fermées, score `02-UI-REVIEW.md` 22/24. Jugement esthétique et mesure physique du contraste encore humains. |

La recette Player est une preuve locale issue du runner, pas une nouvelle exécution indépendante du vérificateur : la consigne de cette délégation interdisait de lancer Unity, des tests ou des builds. Aucun script `probe-*.sh` conventionnel ou déclaré n'a été trouvé. Les rapports `result.json` ont été lus avec leurs rapports `host.json`/`client.json` ; le scénario scène confirme mêmes IDs→places et positions, siège invité non zéro, angles appliqués −60°/+60°, perte de l'hôte et captures d'un avatar visible. Les archives finales portent le SHA-256 déclaré dans leurs manifests ; leur contenu n'a pas été réexécuté sur Windows.

## Exigences et analyse des écarts

| Exigence | Plans | État | Évidence |
| --- | --- | --- | --- |
| LOBBY-01 | 02-01, 02-02, 02-03 | SATISFIED localement | Création, code et copie par le Player normal. |
| LOBBY-02 | 02-01, 02-02, 02-03 | SATISFIED localement | Jointure par code et messages d'erreur testés. |
| LOBBY-03 | 02-01, 02-02, 02-03 | SATISFIED localement | Invitation complète copiée et consommée par le pair TLS. |
| LOBBY-04 | 02-01, 02-02, 02-03 | SATISFIED localement | Snapshot autoritaire, six/douze admissions QA et refus du treizième. |
| SCENE-04 | 02-03 | NEEDS HUMAN pour lisibilité en groupe | Tête/cou réellement animés après transport TLS ; observation à plusieurs avatars/personnes non effectuée. |

Aucune exigence de phase 2 n'est orpheline : les cinq IDs du roadmap et de `REQUIREMENTS.md` apparaissent dans les plans. Les futures permissions de visibilité relèvent des critères explicites des phases 3 et 4 ; les parties mixtes à 6 et 12 joueurs relèvent aussi de la recette finale en phase 6. Il ne faut pas attribuer ces capacités futures à la phase 2.

Le scan ciblé des scripts modifiés n'a trouvé aucun `TBD`, `FIXME` ou `XXX` non référencé. Le bouton « Lancer la partie » est volontairement désactivé avec une explication visible, puisque la partie est livrée en phase 3 ; ce n'est pas un faux parcours jouable. Les rapports `02-REVIEW.md` et `02-SECURITY.md` consignent respectivement zéro constat de code ouvert et 16/16 menaces de phase 2 fermées ; ces avis ont été confrontés aux sources et aux preuves ci-dessus, sans être pris seuls pour preuve de réussite.

## Vérifications humaines requises

1. **Deux machines Mac/Windows.** Faire créer, copier, rejoindre, provoquer une erreur, corriger, quitter et observer les mêmes présences. Lancer réellement le paquet Windows ; son `BuildReport` ne prouve pas l'exécution.
2. **Hôte hors LAN.** Essayer une adresse et un port réellement joignables avec l'invitation complète, puis une adresse inaccessible. L'Internet public et la traversée NAT ne sont pas prouvés par le loopback ; les réseaux CGNAT peuvent empêcher le direct TCP.
3. **Six puis douze amis.** Vérifier la concordance des places sur plusieurs clients et le refus du treizième. Demander à un joueur de regarder successivement deux autres participants et à un observateur de nommer la cible d'après la tête et le cou. Les sockets QA prouvent le plafond, pas la perception humaine ni douze rendus graphiques simultanés.
4. **Clavier, contraste et esthétique.** Sur le dernier build, parcourir les menus au clavier/souris à 100 % et 150 %, inspecter le focus, la lisibilité du bouton destructif et l'absence de déplacement caméra pendant la saisie. Recueillir séparément l'avis du créateur sur la présentation.

**Décision d'escalade :** conserver ces quatre recettes ouvertes comme avertissements humains. Le code fournit une base fonctionnelle pour les phases autorisées suivantes ; la phase 2 n'est pas déclarée intégralement validée sur Windows, Internet ou avec un groupe humain.

---

_Vérifié le 2026-09-26T06:17:00Z par Codex (gsd-verifier). Aucun commit créé par le vérificateur._
