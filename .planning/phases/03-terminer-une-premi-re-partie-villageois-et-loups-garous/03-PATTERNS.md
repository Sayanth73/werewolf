> **Mise à jour prioritaire du 28 septembre 2026 :** ce document ne prescrit plus aucun skill de design. Les maquettes validées remplacent les anciens choix esthétiques de l’agent. Les références à des paragraphes de l’ancien skill sont caduques ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.

# Phase 3 — Carte des patterns existants

**Cartographié :** 2026-09-26  
**Portée :** 15 fichiers proposés à créer ou modifier ; 12 ont un analogue partiel ou fort, 3 aucun analogue métier. Les noms des nouveaux fichiers sont des propositions pour le plan, pas des API existantes.  
**État observé initialement :** le premier relevé contenait 02-01 et 02-02. Les références de lignes ci-dessous décrivent cette version. **Actualisation après implémentation 02-03 :** les interfaces de scène/regard sont confirmées au commit `9083710` ; voir l'addendum en fin de fichier, prioritaire sur les mentions « prévu » du relevé initial.

## File Classification

| Fichier proposé | Rôle | Flux | Analogue actuel | Qualité |
|---|---|---|---|---|
| `Unity/Assets/Scripts/Game/GameState.cs` | model | event-driven | `Multiplayer/LobbyProtocol.cs` (DTO immuables) | partiel ; aucune règle |
| `Unity/Assets/Scripts/Game/GameRules.cs` | service | event-driven | aucun | aucun moteur de règles |
| `Unity/Assets/Scripts/Game/GameVoting.cs` | service | event-driven | aucun | aucun scrutin |
| `Unity/Assets/Scripts/Game/GameProjection.cs` | service | transform | `Multiplayer/LobbySession.cs` (snapshot) | partiel ; vue lobby publique seulement |
| `Unity/Assets/Scripts/Game/GameClock.cs` | utility | event-driven | `Multiplayer/LobbySession.cs` (injection d'horloge budget) | partiel |
| `Unity/Assets/Scripts/Multiplayer/GameWire.cs` | utility | request-response | `Multiplayer/LobbySession.cs` (`LobbyWire`) | fort pour binaire, aucun payload privé |
| `Unity/Assets/Scripts/Multiplayer/LobbySession.cs` | service | request-response / event-driven | même fichier | exact pour cycle socket, extension substantielle |
| `Unity/Assets/Scripts/Multiplayer/TlsTransport.cs` | service | streaming | même fichier | exact ; conserver transport TLS |
| `Unity/Assets/Scripts/Multiplayer/LobbyProtocol.cs` | model / utility | transform | même fichier | fort pour types publics et validation |
| `Unity/Assets/Scripts/Multiplayer/LobbyMenu.cs` | component | event-driven | même fichier | exact pour UGUI ; ajout CTA hôte |
| `Unity/Assets/Scripts/Multiplayer/GamePresenter.cs` | component | event-driven | `Multiplayer/LobbyMenu.cs` et `MultiplayerBootstrap.cs` | rôle similaire ; nouveaux écrans |
| `Unity/Assets/Scripts/Multiplayer/LobbyScenePresenter.cs` | component | event-driven | `MultiplayerBootstrap.cs` / `SeatRing.cs` | **prévu en 02-03**, à remapper |
| `Unity/Assets/Tests/EditMode/GameRulesTests.cs` et `GameProjectionTests.cs` | test | event-driven / transform | `EditMode/LobbyProtocolTests.cs` | test pur similaire ; logique nouvelle |
| `Unity/Assets/Tests/PlayMode/GameNetworkTests.cs` | test | request-response | `PlayMode/LobbyTransportTests.cs` | fort pour sockets réelles |
| `tools/unity/game_probe.py` (ou extension `multiplayer_probe.py`) | test / utility | batch / file-I/O | `multiplayer_probe.py` | fort pour Players et rapports |

Le plan peut répartir ces responsabilités différemment, mais doit conserver les frontières : moteur déterministe sans `UnityEngine`, autorité chez l'hôte, projection **avant** sérialisation, transport existant et présentateur Unity consommateur de sa seule vue.

## Pattern Assignments

### `GameState.cs`, `GameRules.cs`, `GameVoting.cs`, `GameClock.cs` — moteur pur

**Analogue partiel :** `Unity/Assets/Scripts/Multiplayer/LobbyProtocol.cs:20-34` expose des valeurs simples sans `UnityEngine` :

```csharp
public sealed class PlayerPresence
{
    public readonly Guid PlayerId;
    public readonly string Nickname;
    public readonly int SeatIndex;
    public PlayerPresence(Guid id, string nickname, int seatIndex) { PlayerId = id; Nickname = nickname; SeatIndex = seatIndex; }
}
public sealed class LobbySnapshot
{
    public readonly long Revision;
    public readonly Guid HostPlayerId;
    public readonly IReadOnlyList<PlayerPresence> Players;
}
```

**Horloge injectable partielle :** `LobbySession.cs:46-47,298-306` utilise `BudgetClock` et calcule les crédits depuis le temps observé. Pour la partie, définir une horloge **monotone** injectable et des `Tick(now)` ; `DateTime.UtcNow` du budget réseau n'est pas une horloge de règles appropriée.

```csharp
public Func<DateTime> BudgetClock { get; set; } = () => DateTime.UtcNow;
var now = BudgetClock();
var elapsed = Math.Max(0, (now - member.LastCommand).TotalSeconds);
```

**À construire sans analogue :** état de partie avec ID de partie/tour, révision et échéance ; commandes portant un ID stable ; déduplication bornée ; échéance vérifiée **avant** mutation ; tirage cryptographique de production et source déterministe de test ; résolution atomique de l'aube ; scrutins (annulation par nouveau clic, égalités et zéro vote), succession, déconnexions et victoires. Voir `03-CONTEXT.md:15-39` ; ne pas copier le `Random` implicite ou des règles du plugin Java. Le modèle doit garder sièges/participants figés et distinguer `alive`, `connected`, `winner`, `survivor`.

### `GameProjection.cs` — vues par destinataire

**Analogue partiel :** `LobbySession.cs:201-220,337-341` produit un snapshot lobby puis l'envoie aux pairs. C'est un patron de diffusion publique, **pas** un patron sûr pour les secrets du jeu :

```csharp
members.Add(member); revision++; RebuildSnapshot();
_ = SendWelcome(member);
var snapshot = LobbyWire.Snapshot(PublicSnapshot);
foreach (var other in members.Where(x => x.Peer != null && x != member))
    _ = SendSafe(other, FrameType.Snapshot, snapshot);
```

Créer plutôt une projection depuis l'état autoritaire **pour chaque `PlayerId` destinataire**, avec DTO séparés pour public / personnel / loups / morts / chat et droits explicites. `03-CONTEXT.md:41-46` et `03-UI-SPEC.md:118` exigent absence des champs interdits dans les octets, y compris regard nocturne, vote loup et mort en attente. Ne jamais utiliser un `GameState` complet sérialisé puis masqué par UGUI. Recalculer les droits lors de phase, mort, déconnexion et résultat.

### `GameWire.cs`, `LobbyProtocol.cs`, `TlsTransport.cs` — wire et validation

**Encodage/lecture à suivre :** `LobbySession.cs:372-431` (`LobbyWire`) emploie UTF-8 strict, `MemoryStream`/`BinaryWriter`, lit des bornes avant d'instancier et exige consommation complète :

```csharp
private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);
using (var stream = new MemoryStream()) using (var writer = new BinaryWriter(stream))
{
    writer.Write(snapshot.Revision); writer.Write(snapshot.HostPlayerId.ToByteArray());
    writer.Write((byte)snapshot.Players.Count);
}
// ReadSnapshot: count < 1 || count > 12 => InvalidDataException;
// stream.Position != stream.Length => InvalidDataException.
```

`LobbyProtocol.cs:126-149` est l'analogue de validation textuelle : normalisation Form C, rejet contrôles/format/markup/surrogates et borne UTF-8. La limite chat de phase 3 est **240 éléments textuels**, avec budget et historique propres (`03-CONTEXT.md:42-43`) ; ne pas réemployer telle quelle la limite pseudo 24/96.

`TlsTransport.cs:14,32-78` possède seulement `Hello`, `Welcome`, `Snapshot`, `Reject`, `Ping`, `Pong`, `Leave`. Son `ReceiveAsync` rejette tout type hors `[1,7]` à la ligne 71. Toute commande/vue de jeu nécessite l'extension coordonnée de `FrameType`, du parseur et des deux chemins de lecture, avec bornes `MaxFrame` et séquences conservées :

```csharp
if (payload == null || payload.Length > LobbyProtocol.MaxFrame - 6)
    throw new InvalidDataException("Frame exceeds limit");
if (frame[0] != LobbyProtocol.Version || frame[1] < 1 || frame[1] > 7)
    throw new InvalidDataException("Invalid frame envelope");
if (sequence != receiveSequence + 1)
    throw new InvalidDataException("Invalid frame sequence");
```

Un changement de wire doit ajuster `LobbyProtocol.Version` (`LobbyProtocol.cs:124`) et préserver la gestion des invitations incompatibles. `TlsPeer.SendAsync` sérialise les écritures par `SemaphoreSlim` et borne la file (`TlsTransport.cs:20-60`) : ne pas ouvrir un second transport.

### `LobbySession.cs` — commandes autoritaires et cycle de vie

**Entrée socket sûre :** `LobbySession.cs:227-249` reçoit depuis le `Member` déjà admis, applique `ConsumeCommand`, puis ferme sur type client interdit ; `Admit` lie l'identité à la connexion (`:184-208`). Pour les futures commandes, passer le `member.Id` issu de cette association à la règle, jamais un expéditeur fourni par payload.

```csharp
var frame = await member.Peer.ReceiveAsync(token);
if (!ConsumeCommand(member)) throw new InvalidDataException("Command budget exceeded");
if (frame.Type == FrameType.Leave) break;
// ... type client autorisé seulement ; sinon InvalidDataException.
```

**Thread Unity :** `LobbySession.cs:129-146,257-283` met les changements en file, `Pump()` les applique sur le thread principal, protège des générations périmées et ignore les révisions obsolètes :

```csharp
while (budget-- > 0 && events.TryDequeue(out var item))
{
    lock (eventGate) { queuedCount--; queuedBytes -= item.bytes; }
    item.action();
}
if (!Queue(current, () => { if (snapshot.Revision > PublicSnapshot.Revision) PublicSnapshot = snapshot; },
        frame.Payload.Length)) throw new InvalidDataException("Queue full");
```

**Sortie/départ :** `LobbySession.cs:250-256,343-368` retire immédiatement les invités du lobby et vide l'état à fermeture. La phase 3 doit notifier le moteur **avant** de perdre l'identité du membre, garder l'historique des déconnectés dans l'état de partie et refuser les nouveaux entrants pendant le jeu ; perte de l'hôte = interruption distincte d'une victoire. `LobbySession.PublicSnapshot`, `LocalPlayerId`, `HostInvitation`, `State` sont les surfaces existantes (`:40-47`). Il n'existe actuellement ni ID de partie, ni API `StartGame`, ni retour collectif, ni projection privée.

### `LobbyMenu.cs`, `GamePresenter.cs`, `MultiplayerBootstrap.cs` — UGUI

**UI réutilisable :** `LobbyMenu.cs:67-105` crée `Canvas` overlay, `CanvasScaler` 1280×720, viewport défilant et panneau charbon. `:144-168,170-203` gère fondu depuis alpha courant, Tab/Maj+Tab, focus visible et Échap. `:308-323` suspend la caméra via `SeatedView.SetMenuOpen` et reconstruit les contrôles selon l'écran. `:508-573` désactive `supportRichText`, adapte tailles aux préférences, encadre focus et enregistre l'ordre clavier. `LobbyUiPreferences.cs:6-29` conserve mouvement réduit, contraste et échelle 100/125/150 %. Appliquer obligatoirement la référence visuelle validée dans les plans et exécutions UI, avec `03-UI-SPEC.md:100-118`.

```csharp
group.alpha = Mathf.MoveTowards(group.alpha, targetAlpha, Time.unscaledDeltaTime / duration);
group.interactable = targetAlpha > .5f; group.blocksRaycasts = targetAlpha > .5f;
view?.SetMenuOpen(next != Screen.Vue);
text.supportRichText = false;
```

`LobbyMenu.cs:483-493` contient un `Lancer la partie` désactivé et sans action : remplacer uniquement après validation autoritaire. Le présentateur de partie montre l'état `envoi en cours` immédiatement, mais ne colore le vote comme confirmé qu'après vue/accusé hôte ; garde le brouillon chat lors d'un refus ; supprime du focus les actions révoquées. Carte de rôle et chat secret viennent du DTO destinataire seul. `MultiplayerBootstrap.cs:31-62` garantit un `EventSystem`/`InputSystemUIInputModule`, possède `LobbySession` et appelle `Pump()` chaque frame ; y raccorder le présentateur sans second `EventSystem`.

### `LobbyScenePresenter.cs` et scène/caméra — raccord 02-03 **prévu**

`02-03-PLAN.md:77-82,87-105` annonce `SeatRing.ConfigureParticipants(IReadOnlyList<string>, string)`, `ClearParticipants`, `LobbyScenePresenter`, `GazeReceived`, `ExternalGaze.SetRemoteAngles` et `TrySendGaze`. Ce sont des contrats du plan, pas des signatures constatées. Aujourd'hui, `SeatRing.cs:23-35,49-75` choisit `seats[0]` comme local et `Configure(int)` limité à 6…12 ; `ExternalGaze.cs:22-40` lit directement `SeatedView` ; `MultiplayerBootstrap.cs:42` désactive le ring. Le plan 3 doit relire ces fichiers et les tests/summary 02-03 après livraison.

Pour la visibilité jour/nuit, appliquer droits d'avatar **et** distribution du regard côté projection. `03-CONTEXT.md:45-51` impose qu'un dormeur ne reçoive pas le regard nocturne caché ; cacher seulement `Renderer` local ne suffit pas. La caméra reste fixée au siège après mort. `SeatedView.cs:73-109` fournit le patron actuel pour suspendre pointeur/caméra lorsque menu ou saisie est actif.

### Tests et probes

**EditMode :** `LobbyProtocolTests.cs:10-31,34-52` combine `[TestCase]`, round trip, corruption et rejet de caractères invisibles ; utiliser la même structure pour règles déterministes et test des DTO/octet interdits. Les tests de moteur doivent couvrir 6/12, délais injectés, tous abstentions, raccourcissement irréversible, égalités/tirages, mort unique, succession, déconnexion et parité non terminale (`03-CONTEXT.md:53-56`).

**Vraies sockets :** `LobbyTransportTests.cs:18-56` ouvre une TLS réelle, envoie une trame client falsifiée, pompe l'hôte avec échéance bornée et vérifie l'état. `:86-125` teste admission concurrente. Réutiliser ce patron pour usurpation, duplicata, commande tardive et vues privées des clients loup/villageois/mort, avec assertion sur payload reçu avant affichage.

**Players et rapports :** `MultiplayerEvidence.cs:37-79,115-124` installe un composant QA via argument, produit un rapport allowlist sans invitation ni secret et quitte avec code. `tools/unity/multiplayer_probe.py:17-45,49-123` vérifie schéma strict, fichier invitation privé 0600, deux processus Player distincts, rapports et nettoyage. Étendre ces outils après 02-03 pour partie 6/12 sur sockets réelles et résultat, en distinguant clients QA, deux Players Mac graphiques, build Windows et essai humain Windows/Internet. Aucun test/build n'a été lancé pendant cette cartographie.

## Shared Patterns et risques de raccordement

1. **Identité/autorité.** `LobbySession.cs:184-208,227-249` lie membre à socket TLS ; toutes commandes de jeu doivent partir de cette identité et être validées par phase, tour, échéance et droits avant mutation. Le budget réseau 20/s burst 40 (`:298-306`) reste un garde transport, pas la déduplication métier ni la limite chat 5/5 s.
2. **Projections.** `LobbyWire.Snapshot` est public et commun (`LobbySession.cs:201-206,398-431`). Ajouter une vue propre à chaque destinataire ; tester octets réels. À la mort/déconnexion, recalculer droits avant prochain envoi. Aucune fuite via regard, chat, notification, erreur ou preuve.
3. **Transport.** `TlsTransport.cs:14,63-78` refuse tous nouveaux types de trame tant que l'enveloppe reste `[1,7]`. Étendre parseurs hôte et client en même temps ; conserver TLS, bornes et files. `LobbySession.cs:193-206` accepte actuellement jusqu'à 12 tant que l'hôte est ouvert : verrouiller l'admission pendant la partie sans casser retour au salon.
4. **UI.** `LobbyMenu.cs:492` est encore un CTA inerte ; le plan doit relier disponibilité et refus à l'état autoritaire. Conserver préférences et focus de phase 2 et inclure explicitement la référence visuelle validée dans chaque plan/tâche UI.
5. **Travail concurrent 02-03.** Les API scènes/regard seront probablement modifiées ; relire les signatures réelles avant tout PLAN 03, ainsi que son SUMMARY et ses preuves. Éviter de définir une seconde source de sièges, regard ou transport.

## No Analog Found

| Fichier | Raison | Source de contrat |
|---|---|---|
| `GameRules.cs` | Aucune machine d'états de partie, résolution nocturne ou victoire en C# | `03-CONTEXT.md:20-39`; `FIVE-ROLE-RULES.md:28-36,58-60` |
| `GameVoting.cs` | Aucun scrutin, annulation/départage/succession dans le dépôt | mêmes documents |
| `GameProjection.cs` (partie secrète) | Seul snapshot lobby public existe ; aucun DTO privé/permission | `03-CONTEXT.md:41-46`; `03-UI-SPEC.md:118` |

## Metadata

**Recherche :** `Unity/Assets/Scripts/{Multiplayer,Seating,Camera}`, `Unity/Assets/Tests/{EditMode,PlayMode}`, `tools/unity`, `03-CONTEXT.md`, `03-UI-SPEC.md`, `02-03-PLAN.md`, `FIVE-ROLE-RULES.md`.  
**Analogs forts lus :** `LobbySession.cs`, `LobbyProtocol.cs`, `TlsTransport.cs`, `LobbyMenu.cs`, `MultiplayerBootstrap.cs`, plus sources scène/test/probe de raccordement.  
**Limite temporelle :** snapshot de lecture pendant exécution de phase 2 ; relire les interfaces 02-03 après leur livraison. Aucun fichier source modifié.

## Addendum — interfaces 02-03 confirmées

Relecture de l'orchestrateur au commit `9083710` (le commit suivant `5ce7f89` ne modifie que les tests) :

- `SeatRing.ConfigureParticipants(IReadOnlyList<string> playerIds, string localId)` retourne `bool`. `SetNetworkManaged(bool)` et `ClearParticipants()` sont livrés ; `SeatInstance.PlayerId` est une chaîne. Le changement de roster préserve yaw/pitch et réapplique réellement la rotation par `SeatedView.SetOrientation` après rattachement du rig.
- Les identités réseau restent des `Guid` dans `LobbySession` ; le pont de scène emploie exclusivement `Guid.ToString("N")`. Conserver cette conversion pour les sièges de partie, la recherche des avatars et le regard.
- `LobbyScenePresenter.Initialize(LobbySession, SeatRing)` s'abonne à `GazeReceived`. `Update` applique les présences par `SeatIndex` et révision ; `LateUpdate` prélève le `SeatedView` normal. Étendre ce pont pour le roster figé et les permissions, sans en créer un deuxième.
- `LobbySession.TrySendGaze(float yaw, float pitch)` retourne `bool` et borne sa cadence. `GazeReceived` est `Action<LobbySession.GazeSample>` ; cet immutable contient `Guid PlayerId`, `int Sequence`, `float Yaw/Pitch`. Le client ne choisit pas l'identité émettrice.
- `ExternalGaze.ConfigureRemote()` active la source distante ; `SetRemoteAngles(float,float)` retourne `bool`, `AppliedYaw/AppliedPitch` exposent la pose interpolée. Interpolation sur temps réel monotone écoulé, plafonné à0,25s entre frames. La caméra reste indépendante des os.
- `FrameType` est désormais défini dans `TlsTransport.cs` avec `GazeIntent=8` et `GazeView=9` après les types1–7. `LobbyProtocol` possède les codecs `GazeIntent/TryReadGazeIntent` et `GazeView/TryReadGazeView`. Les allusions initiales à la borne7 sont obsolètes ; les trames jeu devront étendre la borne actuelle de manière coordonnée.
- Le scénario de preuve ne doit pas envoyer une commande gaze isolée en concurrence avec l'échantillonnage normal : il oriente `SeatedView`, attend la pose stabilisée reçue et capture ensuite. Les captures vides du premier essai sont rejetées. Les preuves finales et leurs limites sont dans `02-03-SUMMARY.md`.

La passe de correction UI suivante peut encore modifier `LobbyMenu`, sans changer ces signatures. Avant03-01, lire son bilan et le SUMMARY02-03 ; aucune API de partie n'existe encore à la date de cet addendum.

## Addendum — interfaces03-01 à03-04 confirmées pour le chat

Relecture de l'orchestrateur des sources `be9f520` (cœur03-04) et `c29da48` (UI03-04). Cet addendum remplace les hypothèses historiques ci-dessus pour le raccord03-05. Les corrections de revue03-04 doivent être terminées et leur SUMMARY lu avant l'exécution suivante.

| Surface réelle | Raccord03-05 et invariant |
|---|---|
| `GameRules`, `GameProjection`, `GameView` dans `GameState.cs` | Le moteur pur, les tours/échéances et les projections existent. Définir droits lecture/écriture séparés, calculés depuis la phase réelle et `ScenePeriod` pendant succession. Ne pas confondre `Result` avec un scrutin actif. |
| `LobbySession.GameViewChanged : Action<GameView>` et `LocalGameView` | La valeur `null` signale le retour au salon. Le salon a son propre contexte d'autorisation ; ne pas conditionner tout le chat à une partie active. |
| `TryReturnToLobby()` / `ResetGameView()` | Retour hôte après résultat, connexions conservées, ancien GameId retiré, `gameLifecycle` incrémenté, caches de vues/regards vidés et epoch remis à0. Étendre le reset aux historiques/cursors/pages chat et aux accusés périmés ; aucune réutilisation de pages d'une partie précédente. |
| `Member.Id` dans `LobbySession` | Seule source de l'auteur entrant. L'hôte local doit subir les mêmes validations et projections que les invités. Aucun AuthorId accepté dans une intention client. |
| `GameRules.PermissionChanging` / `RevokeGazeBeforeTransition` | Révocation avant mutation. Un garde d'epoch seul ne suffit pas au rematch : inclure le cycle de partie/session. Un message privé ne doit pas changer l'epoch public ni la révision d'une vue non concernée. |
| `TlsPeer.SendIfAsync` dans `TlsTransport.cs` | Le garde s'exécute après acquisition du writer et avant allocation de la séquence. Une page privée révoquée est abandonnée sans trou de séquence ni fermeture. Conserver les bornes64 écritures/256Kio, et paginer sous `MaxFrame - 6`. |
| `FrameType` dans `TlsTransport.cs` | Types1…13 jusqu'à `LobbyReset`, protocole5. Étendre explicitement enum, borne nommée de réception, codecs et dispatch dans les deux sens ; refus strict des inconnus et consommation complète du payload. Incrémenter la version pour le nouveau wire ; le format d'invitation WW2 reste inchangé si sa structure reste identique. |
| `LobbyMenu` / `GamePresenter` | `LobbyMenu` gère l'écran Partie/Résultat, focus, Tab, Échap, retour au salon et `SeatedView.SetMenuOpen`. `GamePresenter` affiche seulement phase/temps. Intégrer `GameChatPanel` dans ce propriétaire d'input existant, sans seconde écoute clavier concurrente. |
| `GameEndNetworkTests` | Analogue réel pour six sessions TLS, fin, retour sur les mêmes connexions, revanche et filtrage des anciens GameId. Étendre ces scénarios aux queues/historiques chat et observer les octets reçus avant parsing. |

La matrice de permissions et les limites restent celles de03-CONTEXT/D-05 et03-05-PLAN : Commun/Morts/Loups,240 éléments textuels/4096 octets,5 messages/5s par connexion,100 entrées cumulées par vue. Les nouveaux types et signatures chat sont à créer ; cette carte n'affirme pas qu'ils sont déjà livrés.
