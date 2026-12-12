> **Mise à jour prioritaire du 28 septembre 2026 :** ce document ne prescrit plus aucun skill de design. Les maquettes validées remplacent les anciens choix esthétiques de l’agent. Les références à des paragraphes de l’ancien skill sont caduques ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.

# Phase 5 — Carte de patterns vocaux

## Raccords reconfirmés sur la source finale 04

**Source lue : `1ddbb78`, 26 septembre 2026.** La carte historique ci-dessous reste utile pour les analogues, mais ses numéros de ligne, version6 et mentions de stubs ne décrivent plus le checkout. Cette section prévaut. Référence relue : `docs/REFERENCE-LOUPGAROU.md` puis chapitre04 §§1–6,8,10 ; préserver la séparation vision/texte/voix et ne produire aucun indice sonore d’action secrète. La matrice vocale propre à Unity est celle de05-CONTEXT D-01, déjà décidée.

- `LobbyProtocol.Version` vaut **10**. `FrameType` va jusqu’à `ChatAck=17` et `TlsPeer.ReceiveAsync` borne explicitement ce dernier type. L’invitation WW2 porte séparément le format2 et la version réseau. Ajouter les trames vocales implique une version11 et une borne d’enveloppe cohérente ; les deux paquets devront être reconstruits.
- `TlsPeer.SendIfAsync` est toujours un writer unique sous `SemaphoreSlim`, avec plafond64 écritures/256KiB et fermeture à saturation. Son prédicat est évalué avant allocation de séquence. Il faut conserver les commandes fiables et ajouter une file audio séparée, jetable, bornée, avec priorité aux commandes ; ne pas simplement envoyer50 trames/s dans ce quota. Les données déjà écrites dans TCP ne peuvent pas être retirées : la génération à réception complète le contrôle juste avant écriture.
- `LobbySession.Pump` traite événements critiques, horloge de règles puis au plus64 événements fiables ; `Queue` partage le plafond64/256KiB. Les voix nécessitent une entrée séparée, budget par émetteur et abandon avant d’atteindre cette file. Les dispatchs `ReadMember` et `ReadUpstream` restent les points d’entrée authentifiés. Un flux voix client ne contient aucun identifiant permettant de choisir son auteur ou ses destinataires.
- Les commandes normales `TrySetComposition`, `TryStartGame`, `TryVote`, `TryConsultRole`, `TryUseWitch`, `TryReturnToLobby`, `TrySendChat` existent et sont implémentées. `LobbySnapshot` contient Players/Composition/CompositionIssue ; son constructeur et `LobbyWire.Snapshot/ReadSnapshot`, `RebuildSnapshot`, admission et reset sont les raccords de l’option nuit. Le réglage est hôte seul et immuable en partie.
- `GameRules.PermissionChanging(long)` est appelé avant changements publics de phase/déconnexion/reset ; `LobbySession` y accroche regard et chat. `BroadcastGameViews` projette après mutation. Réutiliser une génération vocale de session monotone à travers retour salon et nouvelle partie, sans la dériver d’une révision privée. Les admissions/départs au salon doivent aussi changer cette génération.
- `GameProjection` fixe `ScenePeriod` depuis `Continuation.ScenePeriod` pendant CaptainSuccession ; une simple comparaison du nom de phase est incorrecte. À l’aube, ScenePeriod vaut Day. La matrice vocale ignore le rôle secret et `IsAsleep`, et traite Result comme commun. Lire uniquement Alive/Connected/ScenePeriod/Phase pour ses permissions.
- `ResetGameView` et `CloseCore` purgent les états privés ; `Fail(HostClosed)` peut conserver un résultat déjà reçu. La voix doit toujours s’arrêter à la fermeture, même si le résultat reste visible. `MultiplayerBootstrap` crée les composants dans `StartMultiplayer`, appelle `session.Pump` dans Update et les détruit à Shutdown : y raccorder le contrôleur audio.
- Le rendu actuel est `UiStyle`, `LobbyMenu`, `GamePresenter`, `GameChatPanel`, `SceneVoteInteraction`. référence visuelle validée relu par root : réutiliser navigation, réglages, état textuel, focus et transitions interruptibles. Les dimensions héritées ont été corrigées en04-05 : largeur720 et action primaire48px, cible minimale44px ; le tableau ancien05-UI-SPEC52px ne commande pas de recréer une incohérence. Le micro ne masque ni phase, ni réticule, ni compteurs.
- Aucun `Microphone`, codec de jeu, AudioSource vocal ou pont natif n’est livré par04. Le générateur FFmpeg synthétique est un oracle externe, pas une implémentation vocale. Les commandes réelles sont `run_tests.py --platform EditMode|PlayMode --filter ...`, `build.py --target all`, `game_probe.py --build-dir ... --scenario ... --presentation-audit` et `--self-test`.

La revue des liaisons et les futurs tests devront couvrir les files différées à chaque frontière, le retour salon/nouvelle partie, l’hôte mort, la succession nocturne, le mute local et l’absence de métadonnées des morts chez les vivants. Aucun microphone réel n’a été activé pour cette cartographie.

## Carte historique de préparation (avant la livraison 04)

**Mapped:** 2026-09-26  
**Base conceptuelle :** socle livré en phase 3 (`824c1dd`) ; lecture d'un checkout vivant pendant 04-01, comprenant les contrats RED de composition de `e026022`, puis poursuivi par la phase 4. Ce n'est pas une photographie d'un SHA unique.  
**Statut:** cartographie en avance pendant 04-01 ; reconfirmer après les sept plans 04, avant de planifier 05. Les numéros de ligne renvoient aux fichiers lus pendant ce travail et sont indicatifs tant que la phase 4 continue. `05-RESEARCH.md` n'existe pas à cette date ; périmètre tiré de `05-CONTEXT.md`, `05-TECHNICAL-NOTES.md`, `05-UI-SPEC.md` et `04-PERMISSION-MATRIX.md`. Aucun codec, pont natif ou microphone de jeu n'existe encore.

## File Classification

Les chemins « à créer » sont des propositions de découpage pour le planner, pas des fichiers présents. Les noms peuvent changer après phase 4.

| Nouveau / modifié | Rôle | Flux | Analogue le plus proche | Qualité |
|---|---|---|---|---|
| `Unity/Assets/Scripts/Multiplayer/TlsTransport.cs` (modifier) | service transport | streaming, request-response | lui-même, `TlsPeer.SendIfAsync` | exact pour enveloppe ; priorité absente |
| `Unity/Assets/Scripts/Multiplayer/LobbySession.cs` (modifier) | service/routeur autoritaire | streaming, event-driven | lui-même, regard et chat | rôle + flux |
| `Unity/Assets/Scripts/Multiplayer/LobbyProtocol.cs` (modifier) | protocole/config | streaming | `GameChatWire.cs` | rôle |
| `Unity/Assets/Scripts/Multiplayer/LobbySession.cs` / `LobbyProtocol.cs` (modifier) | modèle/config salon | CRUD, request-response | `LobbySnapshot`, `LobbyWire` | rôle ; vérifier composition phase 4 |
| `Unity/Assets/Scripts/Game/VoicePermissions.cs` (à créer) | modèle de permissions | transform | `GameChat.cs:34-62`, `GameProjection.cs:30-70` | rôle + flux, matrice distincte |
| `Unity/Assets/Scripts/Multiplayer/VoiceWire.cs` (à créer) | codec de trame réseau | streaming, transform | `GameChatWire.cs`, `GameWire.cs` | rôle, pas de flux audio existant |
| `Unity/Assets/Scripts/Multiplayer/VoiceCodec.cs` (à créer) | utilitaire codec IMA-WAV | streaming, transform | aucun codec audio ; `GameChatWire.cs` seulement pour validation binaire | aucun analogue codec |
| `Unity/Assets/Scripts/Multiplayer/VoiceCapture.cs` (à créer) | service Unity micro | streaming, event-driven | `MultiplayerBootstrap.cs` pour cycle de vie | partiel ; capture absente |
| `Unity/Assets/Scripts/Multiplayer/VoicePlayback.cs` (à créer) | service Unity audio | streaming, event-driven | `GamePresenter.cs` pour composant Unity | partiel ; callback audio absent |
| `Unity/Assets/Scripts/Multiplayer/VoiceController.cs` (à créer) ou intégration au bootstrap | service orchestration | event-driven | `MultiplayerBootstrap.cs`, `GameChatPanel.cs` | rôle |
| `Unity/Assets/Plugins/macOS/VoiceMicrophonePermission.mm` (à créer si nécessaire) | utilitaire natif | request-response | aucun pont natif | aucun analogue |
| `Unity/Assets/Editor/Phase01Build.cs` (modifier) | config build | batch, file-I/O | lui-même | rôle ; usage description à ajouter |
| `Unity/Assets/Scripts/Multiplayer/LobbyUiPreferences.cs` (modifier) | store local | CRUD | lui-même | exact pour volume/périphérique ; mute de session séparé |
| `Unity/Assets/Scripts/Multiplayer/LobbyMenu.cs` (modifier) | composant UI | event-driven | lui-même | exact |
| `Unity/Assets/Scripts/Multiplayer/GamePresenter.cs` (modifier) | composant statut UI | event-driven | lui-même | rôle ; éviter de masquer phase/temps |
| `Unity/Assets/Tests/EditMode/VoicePermissionsTests.cs`, `VoiceCodecTests.cs` (à créer) | tests | transform | `GameChatTests.cs`, `GameProjectionTests.cs` | rôle ; vecteurs codec externes nécessaires |
| `Unity/Assets/Tests/PlayMode/VoiceNetworkTests.cs`, `VoiceUiTests.cs` (à créer) | tests | streaming, event-driven | `GameChatNetworkTests.cs`, `LobbyTransportTests.cs` | rôle + flux réseau ; audio réel inédit |
| `tools/unity/game_probe.py`, `tools/unity/build.py`, `docs/DEMO-PARTIE.md` ou nouvelle notice vocale (modifier/à créer) | preuve/build/docs | batch, file-I/O | mêmes outils, résumé `03-06-SUMMARY.md` | rôle |

Les `.meta` Unity des nouveaux assets et une éventuelle modification de `Werewolf.Runtime.asmdef` sont à vérifier selon le découpage retenu. Les asmdefs actuels sont `Unity/Assets/Scripts/Werewolf.Runtime.asmdef:1-6` (InputSystem, UGUI) et les deux asmdefs de tests sous `Unity/Assets/Tests/`.

## Pattern Assignments

### Transport et trames — `TlsTransport.cs`, `LobbyProtocol.cs`, `VoiceWire.cs`

**Source :** `Unity/Assets/Scripts/Multiplayer/TlsTransport.cs:14-16,35-90`, `LobbyProtocol.cs:152-153`, `GameChatWire.cs` / `GameWire.cs` (sérialisation explicite). L'enveloppe est `[longueur 4 octets][version][type][séquence 4 octets][payload]`. `MaxFrame=32768`, protocole courant `Version=6`; `ReceiveAsync` valide longueur, type et séquence avant de remettre le payload. Ajouter les types vocaux et mettre à jour la borne `FrameType.ChatAck` à `TlsTransport.cs:81` : l'oublier rejetterait toutes les trames nouvelles. Prévoir version du protocole et compatibilité des invitations avant gel du plan.

```csharp
// TlsTransport.cs:40-63 — validation et séquence seulement sous le writer
if (payload == null || payload.Length > LobbyProtocol.MaxFrame - 6) throw new InvalidDataException("Frame exceeds limit");
lock (queueGate) {
    if (pendingWrites >= 64 || pendingBytes + payload.Length > 256 * 1024)
    { Dispose(); throw new InvalidDataException("Outbound queue full"); }
    pendingWrites++; pendingBytes += payload.Length;
}
await writer.WaitAsync(token).ConfigureAwait(false);
if (permit != null && !permit()) return false;
var sequence = ++sendSequence;
using (token.Register(Dispose)) await stream.WriteAsync(frame, 0, frame.Length, token).ConfigureAwait(false);
```

**Écart critique :** ce writer FIFO unique ne donne actuellement aucune priorité aux commandes ; 64 écritures/256 KiB saturées ferment le peer. Les trames vocales doivent avoir une admission/file séparée, bornée et jetable, puis laisser passer commandes/votes/transitions. Le prédicat `permit` s'évalue sous writer juste avant numéro de séquence (`:38-60`) : à réutiliser pour la révocation, mais vérifier le cas d'une écriture TLS déjà commencée et l'ordre de réception. Les séquences doivent rester contiguës même si une frame audio est abandonnée. Ne pas pousser des frames audio dans la file Unity `LobbySession.Queue` de 64 événements (`LobbySession.cs:618-639`) sans budget séparé.

**Validation binaire :** `GameWire.cs:10-36` valide les identifiants et longueurs avant lecture ; `GameChatWire.cs` suit le même style d'écriture/lecture explicite. `VoiceWire` doit borner strictement taille, index de codec, numéro de trame et génération ; l'identité de l'émetteur vient du `Member` TLS, jamais d'un identifiant fourni par le client pour choisir audience/canal.

### Routage, permissions et révocation — `LobbySession.cs`, `VoicePermissions.cs`

**Source :** `Unity/Assets/Scripts/Game/GameChat.cs:34-62` sépare `Read` et `Write`, et `Unity/Assets/Scripts/Game/GameProjection.cs:30-37` dérive `ScenePeriod` de la continuation `CaptainSuccession` ; ne pas déduire le jour/nuit du seul `GamePhase`. `GameState.cs:44-88` est l'état d'autorité et `GameView` (`:105-157`) la projection client ; `GameSeat.Alive/Connected` (`:91-104`) donne l'état public. Le sommeil (`GameView.IsAsleep`) sert au visuel et **n'interdit pas** la voix vivante la nuit normale. `GamePhase.Result` revient au commun.

```csharp
// GameChat.cs:41-60 — motif de permission par acteur, non la matrice vocale
public static ChatPermissions For(GameState state, Guid actor, bool connected) {
    if (!connected) return new ChatPermissions(ChatChannel.None, ChatChannel.None);
    if (state == null) return new ChatPermissions(ChatChannel.Common, ChatChannel.Common);
    var self = state.Participants.FirstOrDefault(p => p.Id == actor);
    if (self == null || !self.Connected) return new ChatPermissions(ChatChannel.None, ChatChannel.None);
    // ... droits par phase et par état du participant
}
```

La **matrice vocale propre** doit appliquer `05-CONTEXT.md:14-27` : salon/fin tous↔tous ; vivant émet vers vivants **et morts** et n'entend que vivants ; mort émet uniquement vers morts, entend morts et vivants si principal ouvert ; nuit silencieuse supprime émission/réception principales des vivants mais préserve la discussion des morts. L'hôte local utilise la même projection que les invités (`04-PERMISSION-MATRIX.md:40-41`). Le choix hôte « couper la nuit » est OFF et figé au lancement ; il doit voyager dans le snapshot salon et rester conservé par l'autorité après démarrage, sans fuite de cible/potion secrète.

```csharp
// LobbySession.cs:317-322, 595-615 — révocation et routage du regard
private void RevokeGazeBeforeTransition(long nextEpoch) {
    Volatile.Write(ref gazeEpoch, checked((int)nextEpoch));
    gazeSendPermissions.Clear(); gazeReceivePermissions.Clear();
    lock (gazeGate) pendingGaze = null;
}
// AcceptGaze exige epoch courant, séquence croissante et permission émetteur ;
// SendSafe vers chaque destinataire revalide epoch, cycle de vie et deux permissions.
```

`LobbySession.cs:398-432` recalcule les permissions par participant et projette les vues ; `:155-156,163-207,263-304` révoque et purge le chat avec versions/predicates avant envoi et vérification à réception. `GameRules.PermissionChanging` branche déjà les deux révocations à `LobbySession.cs:466-467`. Pour la voix, raccorder la génération à chaque changement **public** (phase, mort, fin, départ) et vider également les frames vocales déjà en attente chez l'émetteur, l'hôte et le récepteur. `:769-793` dérive l'acteur du membre TLS ; `:721-768` / `:795-900` sont les deux dispatchs de trames à étendre. `:959-1005` distingue perte d'hôte, résultat déjà reçu, fermeture et purge ; le contrôleur vocal doit arrêter capture/lecture et disposer ses buffers à ces points. Une perte d'hôte avant résultat reste interruption, pas résultat inventé.

### Codec, capture, permission OS et lecture — fichiers à créer

**Aucun analogue audio propre au projet.** Les recherches `Microphone`, `AudioClip`, `AudioSource`, `OnAudioFilterRead`, `NSMicrophoneUsageDescription` n'ont trouvé aucune implémentation vocale. `Unity/Assets/Plugins/` ne contient que BouncyCastle pour TLS ; aucun pont AVFoundation. `05-TECHNICAL-NOTES.md:5-31` donne les contraintes vérifiées : permission macOS à distinguer via statut système si Unity ne l'expose pas, callback natif sur queue arbitraire, offset `AudioClip.GetData` en frames, rebouclage de buffer et rééchantillonnage mono 16 kHz. Garder le callback audio sans API de scène Unity ni réseau. `VoiceCodec` doit fixer IMA-WAV original (ordre des nibbles, état par trame, endian, saturation) ; les blocs 321 échantillons/164 octets se décodent avec FFmpeg mais son **encodeur** installé refuse 164 octets. Tester chaque sens contre vecteurs indépendants ; un seul aller-retour C# ne suffit pas. Aucun microphone ambiant ne doit être activé pendant cette cartographie.

**Cycle de vie analogue :** `MultiplayerBootstrap.cs:63-84` construit session/menu/presenter, appelle `session.Pump()` dans `Update`, et ferme via `Shutdown` à destruction/quitter. `GamePresenter.cs:21-30,69-75,109-113` s'abonne/désabonne à `GameViewChanged`. Un contrôleur vocal doit démarrer la session muette, recevoir les vues autoritaires et ne marquer le micro actif qu'après permission + périphérique + capture effective + droit courant. Le mute arrête capture/envoi et vide les files ; réactivation redémarre sans ancien son. Les erreurs micro ne ferment ni partie ni chat.

### Interface et préférences — `LobbyMenu.cs`, `GamePresenter.cs`, `LobbyUiPreferences.cs`

**Skill obligatoire :** la référence visuelle validée, adapté à UGUI et clavier/souris. `LobbyUiPreferences.cs:13-29` montre `PlayerPrefs`, préfixe QA isolé, setter + `Changed` ; y ranger volume et préférence périphérique si pertinent. Le mute de **chaque session** commence coupé selon `05-CONTEXT.md:29-33` ; ne pas le rendre actif par persistance. `LobbyMenu.cs:422-465` préserve écran/focus/scroll lors des reconstructions ; `:873-883` montre les contrôles d'accessibilité, `:910-938` les boutons avec focus. `GamePresenter.cs:42-68` crée la barre à résolution 1280×720 ; `:76-107` emploie `ScenePeriod` pour le voile et garde phase/temps lisibles. Placer état micro permanent sans recouvrir ce contenu ; contrôle aussi dans menu/réglages. Libellés textuels coupé/actif/en attente/refusé/absent/nuit silencieuse, volume 0–100 %, Tab/Maj+Tab/Entrée/Espace/flèches/Échap, focus visible et texte 150 % selon `05-UI-SPEC.md:41-54,73-109`. L'état « actif » doit refléter capture et droit réel ; préférence active pendant silence nocturne se nomme « Micro activé — vocal coupé pendant la nuit ».

### Builds et tests

`Unity/Assets/Editor/Phase01Build.cs:72-105` est l'entrée Mac/Windows ; `tools/unity/build.py:35-95` vérifie les paquets, archive et SHA. Vérifier `NSMicrophoneUsageDescription` dans le `.app` Mac final et la procédure d'autorisation Windows ; ne pas supposer que le build prouve la permission. Si un pont natif est requis, conserver source et build reproductible, puis contrôler présence et architecture dans le Player. `docs/DEMO-PARTIE.md` et `03-06-SUMMARY.md:44-52,72-77` distinguent tests TLS/Players locaux des essais humains.

**Analogue EditMode :** `Unity/Assets/Tests/EditMode/GameChatTests.cs:47-72` teste matrice par phase/mort/résultat ; `GameProjectionTests.cs:13-70` compare vue/bytes de destinataires. Ajouter tests de matrice vocale et codec avec vecteurs indépendants.

**Analogue PlayMode :** `Unity/Assets/Tests/PlayMode/LobbyTransportTests.cs:18-56,127-184,186-233` teste vrais sockets, trames invalides et annulation. `GameChatNetworkTests.cs:237-352` montre canal mort absent du socket vivant et writer retenu pendant révocation ; `GameFullNetworkTests.cs:150-175` accroche `TlsPeer.ReceivedPayload` avant parsing. Étendre aux octets vocaux interdits, générations obsolètes, priorité vote/transition sous douze clients synthétiques et pipeline AudioSource. Mesurer débit/file/mémoire/latence ; deux Players Mac à signal synthétique ne valent pas une conversation humaine. Garder essais micros Mac/Windows et réseaux distincts dans UAT.

## Shared Patterns et garde-races

1. **Autorité :** `LobbySession.cs:785-793` utilise `member.Id` de TLS comme acteur. Routeur vocal décide seul audience, jamais le payload client.
2. **Révocation :** `TlsTransport.cs:38-60` permet d'abandonner avant séquence ; `LobbySession.cs:155-156,317-322,398-432` invalide permissions avant diffusion. Purger les buffers audio de toute couche sur changement public et vérifier les anciennes générations à l'hôte **et** à réception.
3. **Séparation des fils :** `LobbySession.Pump` (`:618-639`) exécute l'autorité dans Unity ; lecture TLS et callback audio ne doivent pas appeler la scène. Un tampon audio sûr relie les threads ; aucune opération réseau dans callback audio.
4. **Bornes :** `TlsPeer` et `LobbySession.Queue` ont déjà des plafonds (`TlsTransport.cs:42-47`, `LobbySession.cs:632-639`). L'audio doit abandonner les frames anciennes/saturées sans fermer une session de jeu saine ni retarder les commandes.
5. **Secret :** aucune activité des morts chez les vivants, aucune génération liée aux actions privées. Vérifier les payloads et le nombre de trames au socket avant parsing comme `GameChatNetworkTests.cs:305-315`.
6. **UI :** source unique de permission dans projection autoritaire ; statut immédiat mais pas de faux succès, focus conservé et mouvement réduit. Appliquer référence visuelle validée à tout plan et tâche UI de phase 5.

## No Analog Found

| Fichier proposé | Raison | Source de remplacement |
|---|---|---|
| `VoiceCodec.cs` | aucun codec audio | `05-TECHNICAL-NOTES.md:13-31`, vecteurs IMA-WAV indépendants |
| `VoiceCapture.cs`, `VoicePlayback.cs` | aucun micro/callback AudioSource de jeu | docs/notes techniques phase 5, tests Unity ciblés |
| `VoiceMicrophonePermission.mm` | aucun pont natif | `05-TECHNICAL-NOTES.md:5-7,21-25`, SDK AVFoundation local |
| Priorité audio dans `TlsPeer` | writer actuel unique | conserver enveloppe/séquences existantes, concevoir file prioritaire distincte |

## Reconfirmation obligatoire après tous les plans 04

- Relever `HEAD`, `git status` et le résumé final 04 ; revoir `LobbySession`, `LobbyProtocol`/`LobbyWire`, `GameState`, `GameView`, `GameProjection`, `GameRules` et `GameWire`. Pendant la lecture du checkout 04-01 RED (`e026022`), `GameComposition` était déjà présent dans `LobbyProtocol.cs:33-40`, `LobbySession.TrySetComposition` était encore un stub (`:356`) et `LobbyWire.Snapshot` ne sérialisait pas la composition (`:1034-1066`). Ces observations ont pu changer dès le commit d'implémentation 04-01 et ne décrivent pas un état final.
- Vérifier les nouvelles phases de pouvoirs, l'époque de permission, `ScenePeriod` pendant succession, l'ordre `PermissionChanging` → purge → broadcast, décès/départ/résultat/retour salon, et la nouvelle forme des snapshots/options hôte.
- Vérifier dispatchs et version du protocole, limites de trame/files/commandes, tests de writer retenu, chemins UI/paramètres créés par 04 et captures Player. Ajuster ensuite les chemins proposés et le nombre de plans 05.
- Cette carte ne certifie ni codec, pont natif, capture, permission OS, priorité réseau, build vocal ou résultat d'essai humain.

## Metadata

**Analogues forts lus :** `TlsTransport`, `LobbySession`, `GameChat`/`GameProjection`, `LobbyMenu`/`MultiplayerBootstrap`, tests TLS/chat ; recherche limitée à `Unity/Assets/Scripts`, `Unity/Assets/Tests`, `Unity/Assets/Editor`, `Unity/Assets/Plugins` et `tools/unity`. **Classification :** 18 lignes de groupes/fichiers proposés dans le tableau ; plusieurs lignes regroupent plus d'un fichier et certaines citent deux rôles d'un même fichier. Les analogues partiels ne démontrent pas une implémentation audio existante. **Date :** 2026-09-26.
