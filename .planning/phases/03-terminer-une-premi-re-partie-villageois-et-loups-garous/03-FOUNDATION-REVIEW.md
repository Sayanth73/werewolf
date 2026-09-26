---
phase: 03-terminer-une-premi-re-partie-villageois-et-loups-garous
reviewed: 2026-09-26
depth: deep
base_commit: ea06087
closure_commits: [4cea49c, 65601c1]
files_reviewed: 12
files_reviewed_list:
  - Unity/Assets/Scripts/Game/GameState.cs
  - Unity/Assets/Scripts/Game/GameClock.cs
  - Unity/Assets/Scripts/Game/GameRules.cs
  - Unity/Assets/Scripts/Game/GameProjection.cs
  - Unity/Assets/Scripts/Multiplayer/GameWire.cs
  - Unity/Assets/Scripts/Multiplayer/LobbySession.cs
  - Unity/Assets/Scripts/Multiplayer/TlsTransport.cs
  - Unity/Assets/Scripts/Multiplayer/LobbyProtocol.cs
  - Unity/Assets/Scripts/Multiplayer/GamePresenter.cs
  - Unity/Assets/Scripts/Multiplayer/LobbyScenePresenter.cs
  - Unity/Assets/Tests/EditMode/GameStartTests.cs
  - Unity/Assets/Tests/PlayMode/GameStartNetworkTests.cs
findings:
  critical: 0
  warning: 0
  info: 0
  total: 0
status: clean
---

# Phase 03-01 : revue adversariale de la fondation

**Source du constat initial :** `ea06087`. **Fermeture ciblée :** `4cea49c` et `65601c1`, avec le SUMMARY `8b32d4b` et ses XML. Les deux constats initiaux sont fermés pour les scénarios décrits ci-dessous. Aucun test, build ou lancement Unity indépendant n'a été exécuté pendant cette revue.

## Constats historiques et fermeture

### CR-01 — Lancement possible avec un participant déjà parti

**Classification : BLOCKER**

**Fichiers :** `Unity/Assets/Scripts/Multiplayer/LobbySession.cs:72-82`, `:382-418`, `:420-430` ; `Unity/Assets/Scripts/Game/GameRules.cs:122-130`.

**Scénario :** le salon affiche six joueurs. Un invité envoie `Leave` ou coupe son socket ; `ReadMember` termine et place `Remove(member)` dans la file, mais l'hôte clique « Lancer » avant le prochain `Pump`. `TryStartGame` lit directement `PublicSnapshot.Players`, encore à six, et `ValidRoster` vérifie les IDs, sièges et noms sans vérifier la connexion effective. La partie est donc attribuée à six sièges alors qu'il n'y a plus que cinq participants ; le départ n'est appliqué qu'au `Pump` suivant. Les tests réseau lancent seulement après les admissions et ne couvrent pas cette intercalation.

**Correction :** avant de figer le roster, traiter les départs déjà reçus puis reconstruire la liste depuis les membres dont le pair est encore actif ; sérialiser ce contrôle avec l'admission et le lancement sur le fil d'autorité. Ajouter un test qui retient `Pump` après réception du départ, tente le lancement, puis vérifie le refus à cinq participants.

**Verdict : FERMÉ à `4cea49c`.** `ReadMember` marque maintenant `Departed` avant de mettre `Remove` en file, y compris dans son `finally`. `TryStartGame` retire les membres marqués ou au pair fermé avant de construire le roster effectif depuis `members` sur le fil d'autorité. Le test `DepartureQueuedBeforePumpBlocksSixPlayerStart` garde volontairement le snapshot à six avant `Pump`, reçoit le départ, puis vérifie que le lancement échoue à cinq. Son XML ciblé annonce 1/1 et le XML réseau final 8/8. Cela ferme la fenêtre déterministe du constat ; cela ne prétend pas détecter un socket distant dont la rupture n'a pas encore été reçue.

### WR-01 — `VersionMismatch` n'est pas renvoyé aux vrais clients de version 1

**Classification : WARNING**

**Fichiers :** `Unity/Assets/Scripts/Multiplayer/TlsTransport.cs:70-85`, `Unity/Assets/Scripts/Multiplayer/LobbySession.cs:313-354`, `:161-198`, `Unity/Assets/Scripts/Multiplayer/LobbyProtocol.cs:131-134`.

**Scénario :** une invitation `WW1` émise pour ce salon est ouverte par une ancienne version du jeu. Sa trame `Hello` porte l'enveloppe protocole 1. Le serveur version 2 la rejette dans `TlsPeer.ReceiveAsync` à la ligne 78 et ferme le socket dans `AcceptPeer`, avant que `Admit` puisse comparer `version` et envoyer `LobbyError.VersionMismatch`. L'ancien client voit une fermeture de connexion ; réciproquement, un nouveau client vers un hôte version 1 voit `HostClosed` ou `Unreachable`. Le diagnostic promis dans le plan et le SUMMARY n'est donc pas assuré par le chemin normal.

**Correction :** distinguer explicitement l'erreur de version dès la lecture de l'enveloppe de bienvenue, avec une réponse de rejet compatible avec l'ancienne trame ou un marqueur de version dans l'invitation permettant au client de refuser localement avant TLS. Tester une vraie trame version 1 face au serveur version 2, puis l'erreur présentée par le client.

**Verdict : FERMÉ à `65601c1` pour le client actuel.** L'invitation `WW2` encode une version de protocole indépendante du format. `LobbyInvitation.TryParse` vérifie le code complet et sa somme de contrôle, puis renvoie `VersionMismatch` pour un `WW1` valide (protocole 1) ou un `WW2` valide d'une autre version ; un code malformé reste `CodeInvalid`. `JoinAsync` et le menu reprennent ce motif avant TLS. Les tests vérifient ces deux chemins de diagnostic et la fermeture stricte d'une vraie enveloppe réseau 1. Un ancien binaire immuable ne sait pas interpréter `WW2` : la fermeture ne lui attribue pas un nouveau message d'erreur et ne rétablit pas une compatibilité protocolaire.

## Couverture et limites des preuves

Le RED `artifacts/tests/20260926T065119Z-e9df7b90/results.xml` annonce 7 tests exécutés et 3 échecs comportementaux. Le test ciblé après `4cea49c` annonce 1/1 (`20260926T065343Z-4a709aab`). Le XML réseau final `artifacts/tests/20260926T065752Z-2ccfc5ec/results.xml` indique 8/8, dont les tests de départ en file, invitations anciennes ou malformées, message du menu et enveloppe réseau 1. Le SUMMARY annonce aussi LobbyProtocol 5/5 et LobbyMenu 10/10 après correction. Ces résultats sont des preuves existantes consultées, sans exécution indépendante. Aucune conclusion n'est tirée sur les cycles, votes, chats ou résultats réservés aux plans 03-02 à 03-06, ni sur les essais humains Windows/Internet encore ouverts.

_Reviewer : Codex (gsd-code-reviewer). Revue de sources et preuves existantes uniquement._
