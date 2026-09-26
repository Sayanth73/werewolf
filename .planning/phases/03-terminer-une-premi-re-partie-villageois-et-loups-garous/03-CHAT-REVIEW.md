---
phase: 03-terminer-une-premi-re-partie-villageois-et-loups-garous
reviewed: 2026-09-26T08:35:21Z
re_reviewed: 2026-09-26T08:45:23Z
final_reviewed: 2026-09-26T08:48:40Z
depth: deep
snapshot: 6363e5b
diff_base: 21d89a9
fix_snapshot: 2c0ae66
ui_snapshot: 663e61c
final_snapshot: a3e427e
files_reviewed: 11
files_reviewed_list:
  - Unity/Assets/Scripts/Game/GameChat.cs
  - Unity/Assets/Scripts/Game/GameState.cs
  - Unity/Assets/Scripts/Game/GameProjection.cs
  - Unity/Assets/Scripts/Multiplayer/GameChatWire.cs
  - Unity/Assets/Scripts/Multiplayer/LobbySession.cs
  - Unity/Assets/Scripts/Multiplayer/TlsTransport.cs
  - Unity/Assets/Scripts/Multiplayer/LobbyProtocol.cs
  - Unity/Assets/Scripts/Multiplayer/GameChatPanel.cs
  - Unity/Assets/Scripts/Multiplayer/LobbyMenu.cs
  - Unity/Assets/Tests/EditMode/GameChatTests.cs
  - Unity/Assets/Tests/PlayMode/GameChatNetworkTests.cs
findings:
  critical: 0
  warning: 0
  info: 0
  total: 0
status: clean
---

# Phase 03-05 : revue adversariale du cœur chat figé

**Périmètre :** première lecture du cœur figé `6363e5b`, relecture du cœur `2c0ae66` et de l'interface `663e61c`, puis correction ciblée `a3e427e`, toujours avec `git show`/diff. Aucun test ni Player n'a été lancé pendant cette revue. Le compteur frontmatter décrit le dernier instantané : **aucun constat encore ouvert dans le périmètre chat examiné**. Les six constats initiaux restent ci-dessous pour la traçabilité.

## État des cinq constats initiaux au commit `2c0ae66`

| Constat | État | Motif vérifié |
|---|---|---|
| CR-01 Unicode décomposé | **Corrigé** | `TrySendChat` utilise la sortie NFC avant sérialisation ; `DecomposedUnicodeStaysConnectedAndArrivesNormalized` passe sur TLS. |
| CR-02 pages annulées à l'arrivée d'un autre membre | **Corrigé** | Le garde utilise `chatRecipientVersions` par destinataire ; rejoindre un second invité ne change plus la version du premier. Le test writer retenu et admission passe. |
| CR-03 limite 100 et ordre intercanal | **Corrigé** | `GetView` attribue un ordre 1–100 propre à la projection, le codec le transporte et chaque mise à jour renvoie tous les canaux lisibles ; le client trie avant `TakeLast(100)`. Le test de fusion passe. |
| CR-04 contexte d'ancien salon | **Corrigé** | `receivedChatContext` est distinct du contexte hôte et réinitialisé dans `CloseCore`; le test de réutilisation avec trois nouveaux hôtes passe. |
| CR-05 saturation de pages périmées | **Corrigé** | `ChatSendSlot` coalesce les lots par destinataire/canal ; un writer ne contient plus 17 jobs par message. Le test writer retenu avec cinq nouveaux messages passe. |

Les XML fournis attestent `GameChatNetworkTests` 6/6 (`20260926T083907Z-63086a1f`), son cas Morts/révocation 1/1 (`20260926T084232Z-0713212b`), `GameChatTests` 5/5 (`20260926T084011Z-d50b1db5`) et le cas UGUI 150 % 1/1 (`20260926T084044Z-daeb6c7d`). Ce sont des GREEN des instantanés corrigés ; aucun RED comportemental n'est attribué rétrospectivement aux tests ajoutés.

## Clôture du dernier constat au commit `a3e427e`

`GameChatPanel.Send` mémorise désormais `pendingText`, et l'ACK accepté efface le brouillon seulement si son contenu correspond encore au texte soumis. Le RED comportemental `artifacts/tests/20260926T084453Z-7d6e3b69/results.xml` constate explicitement « Brouillon suivant » attendu mais chaîne vide sur l'ancien code ; le GREEN ciblé `20260926T084519Z-1e655c91` passe après correction. Les portes finales fournies sont `GameChatTests` 5/5 (`20260926T084633Z-c19a75a7`), `GameChatNetworkTests` 9/9 (`20260926T084645Z-16971e67`) et `GameDayNetworkTests` 2/2 (`20260926T084717Z-e009827c`). Le test réseau couvre aussi la séquence Commun A → deux messages Morts → Commun B sans trame/activité vers le vivant pendant Morts, avec IDs publics 1 puis 2, et le retour résultat → salon sous writer retenu.

## Historique du constat UI corrigé

### CR-06 (corrigé) — L'accusé efface un nouveau brouillon saisi pendant l'envoi

**Classement initial : BLOCKER — corrigé dans `a3e427e`**  
**Fichiers :** `Unity/Assets/Scripts/Multiplayer/GameChatPanel.cs:39-68`, `Unity/Assets/Scripts/Multiplayer/LobbyMenu.cs:621-628` (snapshot `663e61c`)  
**Scénario :** le joueur envoie « A » ; le bouton devient indisponible, mais le champ reste éditable. Il saisit « B » dans ce champ avant que l'ACK de « A » arrive. `SetDraft` enregistre « B », puis `OnAcknowledged(Accepted)` efface sans condition `drafts[pendingChannel]`. Le rafraîchissement reconstruit le champ vide : le nouveau brouillon local est perdu alors que « B » n'a jamais été envoyé. Le test de débit ne saisit aucun nouveau texte pendant l'ACK et ne couvre pas ce cas.  
**Correction :** mémoriser le texte effectivement soumis avec son `CommandId` et n'effacer le brouillon à l'ACK que s'il correspond toujours à ce texte ; conserver une saisie postérieure. Un test doit éditer le même canal entre envoi et accusé, puis vérifier que le brouillon plus récent reste présent après un ACK accepté.

## Historique des constats corrigés au snapshot `6363e5b`

### CR-01 (corrigé) — Une validation Unicode réussie déconnecte l'invité

**Classement initial : BLOCKER — corrigé dans `2c0ae66`**  
**Fichiers :** `Unity/Assets/Scripts/Multiplayer/LobbySession.cs:98-109`, `Unity/Assets/Scripts/Multiplayer/GameChatWire.cs:54-55`, `Unity/Assets/Scripts/Multiplayer/LobbySession.cs:687-706`  
**Scénario :** un invité saisit `e\u0301` (e + accent combinant). `TryNormalizeText` l'accepte et produit `é` en NFC, mais `TrySendChat` ignore cette sortie et sérialise le texte décomposé. `ReadCommand` exige `clean == text`, lève `InvalidDataException`, puis `ReadMember` ferme la connexion. Le même texte envoyé localement par l'hôte est accepté ; c'est un défaut réseau observable avec une entrée conforme au contrat Unicode.  
**Correction :** réutiliser la chaîne normalisée `clean` lors de la création de `ChatCommand` (et couvrir le parcours TLS avec un caractère combiné et un emoji autorisé). La couche wire peut normaliser à l'écriture en défense supplémentaire.

### CR-02 (corrigé) — L'arrivée d'un membre annule définitivement les pages d'un autre

**Classement initial : BLOCKER — corrigé dans `2c0ae66`**  
**Fichier :** `Unity/Assets/Scripts/Multiplayer/LobbySession.cs:159-188`  
**Scénario :** le premier invité rejoint le salon et ses trames `ChatAccess`/`ChatPage` attendent le writer TLS. Un second invité rejoint avant leur écriture. `BroadcastChatViews` voit seulement le second comme `pending`, incrémente `chatSendVersion` global et invalide les trames du premier via le `permit`. Le stamp du premier a pourtant déjà été inscrit en ligne 174 ; les diffusions suivantes le sautent et il reste sans droits ni historique chat. Le même défaut frappe des pages déjà en attente lors d'une mise à jour d'autres membres.  
**Correction :** garder une génération et un état d'envoi par destinataire, n'acter le stamp qu'après livraison complète, puis réémettre toute projection abandonnée. Une révocation doit toujours annuler les trames périmées après acquisition du writer.

### CR-03 (corrigé) — La vue du client peut masquer un canal autorisé et rompre l'ordre

**Classement initial : BLOCKER — corrigé dans `2c0ae66`**  
**Fichiers :** `Unity/Assets/Scripts/Multiplayer/LobbySession.cs:253-257`, `Unity/Assets/Scripts/Game/GameChat.cs:166-172`  
**Scénario :** l'hôte choisit les 100 derniers messages autorisés dans l'ordre d'arrivée global. Le client concatène ensuite les valeurs du dictionnaire `chatPages` dans l'ordre d'insertion des canaux et applique `Take(100)`. Un mort reçoit d'abord un message `Morts`, puis 100 messages `Commun` ; les mises à jour `Commun` ne remplacent pas la page `Morts` devenue trop ancienne. Sa vue garde donc l'ancien message `Morts` et perd le dernier `Commun`. Même sous 100 messages, les conversations peuvent être réordonnées par canal. Les DTO `ChatEntry` ne transportent pas `Order`, donc le client ne peut pas reproduire la vue de l'hôte.  
**Correction :** transmettre un ordre autorisé propre au destinataire, ou transporter une sélection unique de 100 entrées déjà ordonnées puis la publier telle quelle. Ne pas utiliser un compteur global partageable avec les non-membres d'un canal secret.

### CR-04 (corrigé) — Le compteur de pages d'un ancien salon bloque un nouvel hôte

**Classement initial : BLOCKER — corrigé dans `2c0ae66`**  
**Fichiers :** `Unity/Assets/Scripts/Multiplayer/LobbySession.cs:127-136`, `Unity/Assets/Scripts/Multiplayer/LobbySession.cs:228-234`, `Unity/Assets/Scripts/Multiplayer/LobbySession.cs:906-925`  
**Scénario :** `chatContext` est incrémenté localement par `CloseCore`/`ResetChat`, y compris pour les tentatives de connexion ratées. Si la même instance invitée tente plusieurs salons puis rejoint un nouvel hôte, son contexte peut être supérieur au contexte 2 du nouvel hôte. `ApplyChatAccess` rejette alors chaque accès (`access.Context < chatContext`) et aucune page ne passe. La comparaison d'ordre n'a de sens qu'à l'intérieur d'une même session hôte.  
**Correction :** effacer/adopter le contexte reçu lors d'un nouveau `SessionId` validé et conserver la monotonie uniquement pendant cette session ; lier aussi les pages au `GameId` et à la génération de partie courante.

### CR-05 (corrigé) — Des envois autorisés peuvent fermer le pair par saturation de pages périmées

**Classement initial : BLOCKER — corrigé dans `2c0ae66`**  
**Fichiers :** `Unity/Assets/Scripts/Multiplayer/LobbySession.cs:192-225`, `Unity/Assets/Scripts/Multiplayer/TlsTransport.cs:37-45`  
**Scénario :** chaque message renvoie jusqu'à 17 pages d'historique au même destinataire. Si le writer est retenu avec un historique de 100 messages, quatre nouveaux messages autorisés planifient 68 pages avant écriture. `SendIfAsync` compte ces pages avant de vérifier leur `permit` et dispose le socket dès le 65e write, alors que les anciennes générations seraient simplement abandonnées après la garde. Le plafond de cinq messages/5 s est respecté ; le client légitime est pourtant déconnecté.  
**Correction :** coalescer les historiques par destinataire/canal et ne garder que la dernière génération en attente, ou réserver la capacité uniquement aux trames encore valides sans fermer le pair à cause de pages devenues périmées. Tester un writer retenu avec historique plein et plusieurs messages successifs.

## Vérifications ciblées sans finding supplémentaire

L'acteur est dérivé de `Member.Id` sur la connexion TLS et aucun `AuthorId` n'entre dans `ChatCommand`. Les identifiants des messages sont propres à chaque canal, le codec rejette les enums inconnues et les suffixes, et `SendIfAsync` revérifie son garde sous le writer avant allocation de numéro de trame. Le réseau corrigé a aussi des tests de confidentialité Morts/Loups et de révocation sous writer. La décision de l'agent principal a clarifié le verdict : seul Commun reste ouvert à tous à la fin, Morts et Loups sont fermés jusqu'au salon ; il n'y a donc pas de finding sur `ChatPermissions.For(Result)`.

_Revue initiale : `6363e5b` ; relecture cœur : `2c0ae66` ; relecture UI : `663e61c` ; dernière correction : `a3e427e` ; profondeur deep ; aucun fichier source modifié._
