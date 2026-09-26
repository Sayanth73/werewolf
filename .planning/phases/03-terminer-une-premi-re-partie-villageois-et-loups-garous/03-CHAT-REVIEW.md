---
phase: 03-terminer-une-premi-re-partie-villageois-et-loups-garous
reviewed: 2026-09-26T08:35:21Z
depth: deep
snapshot: 6363e5b
diff_base: 21d89a9
files_reviewed: 9
files_reviewed_list:
  - Unity/Assets/Scripts/Game/GameChat.cs
  - Unity/Assets/Scripts/Game/GameState.cs
  - Unity/Assets/Scripts/Game/GameProjection.cs
  - Unity/Assets/Scripts/Multiplayer/GameChatWire.cs
  - Unity/Assets/Scripts/Multiplayer/LobbySession.cs
  - Unity/Assets/Scripts/Multiplayer/TlsTransport.cs
  - Unity/Assets/Scripts/Multiplayer/LobbyProtocol.cs
  - Unity/Assets/Tests/EditMode/GameChatTests.cs
  - Unity/Assets/Tests/PlayMode/GameChatNetworkTests.cs
findings:
  critical: 5
  warning: 0
  info: 0
  total: 5
status: issues_found
---

# Phase 03-05 : revue adversariale du cœur chat figé

**Périmètre :** code et tests tels que présents dans `6363e5b`, lus avec `git show`. La nouvelle interface et les corrections en cours dans l'arbre de travail ne font pas partie de ce rapport. Aucun test ou Player n'a été exécuté pendant cette revue. Les résultats verts préexistants (EditMode 4/4, réseau 1/1) établissent seulement leurs scénarios couverts.

## Narrative Findings (AI reviewer)

### CR-01 — Une validation Unicode réussie déconnecte l'invité

**Classement : BLOCKER**  
**Fichiers :** `Unity/Assets/Scripts/Multiplayer/LobbySession.cs:98-109`, `Unity/Assets/Scripts/Multiplayer/GameChatWire.cs:54-55`, `Unity/Assets/Scripts/Multiplayer/LobbySession.cs:687-706`  
**Scénario :** un invité saisit `e\u0301` (e + accent combinant). `TryNormalizeText` l'accepte et produit `é` en NFC, mais `TrySendChat` ignore cette sortie et sérialise le texte décomposé. `ReadCommand` exige `clean == text`, lève `InvalidDataException`, puis `ReadMember` ferme la connexion. Le même texte envoyé localement par l'hôte est accepté ; c'est un défaut réseau observable avec une entrée conforme au contrat Unicode.  
**Correction :** réutiliser la chaîne normalisée `clean` lors de la création de `ChatCommand` (et couvrir le parcours TLS avec un caractère combiné et un emoji autorisé). La couche wire peut normaliser à l'écriture en défense supplémentaire.

### CR-02 — L'arrivée d'un membre annule définitivement les pages d'un autre

**Classement : BLOCKER**  
**Fichier :** `Unity/Assets/Scripts/Multiplayer/LobbySession.cs:159-188`  
**Scénario :** le premier invité rejoint le salon et ses trames `ChatAccess`/`ChatPage` attendent le writer TLS. Un second invité rejoint avant leur écriture. `BroadcastChatViews` voit seulement le second comme `pending`, incrémente `chatSendVersion` global et invalide les trames du premier via le `permit`. Le stamp du premier a pourtant déjà été inscrit en ligne 174 ; les diffusions suivantes le sautent et il reste sans droits ni historique chat. Le même défaut frappe des pages déjà en attente lors d'une mise à jour d'autres membres.  
**Correction :** garder une génération et un état d'envoi par destinataire, n'acter le stamp qu'après livraison complète, puis réémettre toute projection abandonnée. Une révocation doit toujours annuler les trames périmées après acquisition du writer.

### CR-03 — La vue du client peut masquer un canal autorisé et rompre l'ordre

**Classement : BLOCKER**  
**Fichiers :** `Unity/Assets/Scripts/Multiplayer/LobbySession.cs:253-257`, `Unity/Assets/Scripts/Game/GameChat.cs:166-172`  
**Scénario :** l'hôte choisit les 100 derniers messages autorisés dans l'ordre d'arrivée global. Le client concatène ensuite les valeurs du dictionnaire `chatPages` dans l'ordre d'insertion des canaux et applique `Take(100)`. Un mort reçoit d'abord un message `Morts`, puis 100 messages `Commun` ; les mises à jour `Commun` ne remplacent pas la page `Morts` devenue trop ancienne. Sa vue garde donc l'ancien message `Morts` et perd le dernier `Commun`. Même sous 100 messages, les conversations peuvent être réordonnées par canal. Les DTO `ChatEntry` ne transportent pas `Order`, donc le client ne peut pas reproduire la vue de l'hôte.  
**Correction :** transmettre un ordre autorisé propre au destinataire, ou transporter une sélection unique de 100 entrées déjà ordonnées puis la publier telle quelle. Ne pas utiliser un compteur global partageable avec les non-membres d'un canal secret.

### CR-04 — Le compteur de pages d'un ancien salon bloque un nouvel hôte

**Classement : BLOCKER**  
**Fichiers :** `Unity/Assets/Scripts/Multiplayer/LobbySession.cs:127-136`, `Unity/Assets/Scripts/Multiplayer/LobbySession.cs:228-234`, `Unity/Assets/Scripts/Multiplayer/LobbySession.cs:906-925`  
**Scénario :** `chatContext` est incrémenté localement par `CloseCore`/`ResetChat`, y compris pour les tentatives de connexion ratées. Si la même instance invitée tente plusieurs salons puis rejoint un nouvel hôte, son contexte peut être supérieur au contexte 2 du nouvel hôte. `ApplyChatAccess` rejette alors chaque accès (`access.Context < chatContext`) et aucune page ne passe. La comparaison d'ordre n'a de sens qu'à l'intérieur d'une même session hôte.  
**Correction :** effacer/adopter le contexte reçu lors d'un nouveau `SessionId` validé et conserver la monotonie uniquement pendant cette session ; lier aussi les pages au `GameId` et à la génération de partie courante.

### CR-05 — Des envois autorisés peuvent fermer le pair par saturation de pages périmées

**Classement : BLOCKER**  
**Fichiers :** `Unity/Assets/Scripts/Multiplayer/LobbySession.cs:192-225`, `Unity/Assets/Scripts/Multiplayer/TlsTransport.cs:37-45`  
**Scénario :** chaque message renvoie jusqu'à 17 pages d'historique au même destinataire. Si le writer est retenu avec un historique de 100 messages, quatre nouveaux messages autorisés planifient 68 pages avant écriture. `SendIfAsync` compte ces pages avant de vérifier leur `permit` et dispose le socket dès le 65e write, alors que les anciennes générations seraient simplement abandonnées après la garde. Le plafond de cinq messages/5 s est respecté ; le client légitime est pourtant déconnecté.  
**Correction :** coalescer les historiques par destinataire/canal et ne garder que la dernière génération en attente, ou réserver la capacité uniquement aux trames encore valides sans fermer le pair à cause de pages devenues périmées. Tester un writer retenu avec historique plein et plusieurs messages successifs.

## Vérifications ciblées sans finding supplémentaire

L'acteur est dérivé de `Member.Id` sur la connexion TLS et aucun `AuthorId` n'entre dans `ChatCommand`. Les identifiants des messages sont propres à chaque canal, le codec rejette les enums inconnues et les suffixes, et `SendIfAsync` revérifie son garde sous le writer avant allocation de numéro de trame. Ces constats ne compensent pas les défauts ci-dessus. La couverture réseau figée ne teste que le chat Commun du salon ; l'élargissement des tests de confidentialité et de révocation est en cours d'exécution parallèle et son absence dans cet instantané n'est pas classée comme défaut autonome. La décision de l'agent principal a clarifié le cas du verdict : seul Commun reste ouvert à tous à la fin, Morts et Loups sont fermés jusqu'au salon ; il n'y a donc pas de finding sur `ChatPermissions.For(Result)`.

_Revue : 2026-09-26 ; snapshot `6363e5b` ; profondeur deep ; aucun fichier source modifié._
