## Correctif caméra de la démo bots

Utiliser désormais `artifacts/builds/20260930T083058Z-7ecbe1b3/macos/WerewolfPhase01.app`. Ancienne démo surélevée à 3,11 m par addition des offsets ; fix commun StandingDemo au pivot, hauteur 1,63 m. Test de rotation/reconfiguration passé, cadrage réel inspecté et scénario loup complet passé. Détails dans docs/demos/BOTS-JOUABLES.md. Audio inchangé.

## Dernière demande — démo bots jouable, 30 septembre

Le créateur juge les sons peu audibles mais demande de NE PAS les modifier avant son essai. Démo Mac séparée livrée : `artifacts/builds/20260930T082055Z-77b3d2d7/macos/WerewolfPhase01.app` (archive tar.gz voisine). Cinq bots, scénarios maire/loup/sorcière, départ loup ; Échap → Menu → bas du panneau, ou F6/F7/F8. Voir `docs/demos/BOTS-JOUABLES.md`. Trois parties QA complètes passées, loopback 1/1, menu/redémarrage contrôlés dans le Player. Sons inchangés. Ne pas confondre avec le build Steam multijoueur. Attendre son retour sonore avant nouveau mix.

# Reprise prioritaire — vrai multijoueur Internet

Dernière mise à jour : 29 septembre 2026. Dépôt : `/Users/sayanth/Desktop/werewolf`.

## Audio v02 — 30 septembre, dernière livraison

Le créateur a autorisé la liste sonore complète en autonomie. Intégration et35WAV originaux générés : vote/changement/annulation, pouvoirs, transitions, résultat, notifications, menus, ambiances et foley de jour. Quatre volumes, baisse de musique pendant la parole et intervalles silencieux. Voir `docs/art/AUDIO-V02.md` pour couverture/limites et référence plugin04 §§1–5,8,10.

**Derniers paquets** : `artifacts/builds/20260930T073606Z-1d219895/` (Mac tar.gz / Windows zip). Archives vérifiées ;17/17 tests audio/menus passés (XML dans `artifacts/tests/20260930T073245Z-a3633b6a` ; wrapper mal compte le filtre composé, détails dans la note). Player Mac et réglages100/150% inspectés après correction du texte tronqué. Aperçu42s `art/audio/soundscape-preview.mp3`, montage hors Player.

Prochaine validation : écoute du créateur, équilibre avec vrais micros et essai Steam avec amis sur deux réseaux. Windows non exécuté. Aucun engagement payant ni publication. Préserver le checkout sale ; ne pas confondre cette passe avec une recette Steam à distance ni une approbation artistique.

## Ajout sonore v01 — dernière livraison

Le créateur a autorisé effets et musique. Première passe intégrée : feu/vent, jour/nuit, musique originale synthétisée, retours locaux et volumes séparés ; musique abaissée pendant la parole autorisée. Détails et référence plugin04 §§1–5,8,10 dans `docs/art/AUDIO-V01.md`. Les actions secrètes ne doivent produire aucun indice sonore chez les voisins.

**Derniers paquets incluant Steam et audio** : `artifacts/builds/20260929T203312Z-5d10def2/`, Mac `macos/WerewolfPhase01.tar.gz`, Windows `windows/WerewolfPhase01.zip`. Archives vérifiées ; test PlayMode audio passé ; nouveau Player Mac crée réellement un salon privé480 (`artifacts/audio-v01/smoke.json`). Les preuves Steam ci-dessous restent historiques.

Aperçu26s : `art/audio/soundscape-preview.mp3` (montage hors Player). Générateur reproductible `tools/audio/generate_soundscape.py`,12WAV originaux. Avis sonore du créateur, mix avec micros humains et revue visuelle du panneau de volumes restent ouverts. Sons2D, pas de sons de pas dans cette passe. Ne pas déclarer la recette Internet/Windows terminée.

## Livraison Steam 480 — état actuel à reprendre en priorité

Le créateur a autorisé l'intégration, installé Steam et connecté son compte. **Implémentation et builds livrés ; vraie création de salon Steam réussie sur Mac, mais aucun essai P2P entre deux comptes à distance encore réalisé.** La prochaine étape est cet essai avec un ami, puis une partie 6–12 ; ne pas recommencer l'intégration ni prétendre la recette Internet terminée.

- Paquets identiques Mac arm64/Windows x64 : `artifacts/builds/20260929T111432Z-135341d3/`. Vérification des deux archives et signatures locales passée. Mac tar.gz SHA256 `1637f6c5cdaa79b34cd86e770a1cf89ab8c4a595eddb6f9b6cc4fb674e7f6c57`; Windows zip `51bc88ba4725579124d72b24bf6af741d706c651768a9fa318016317f6e82ae0`.
- Notice : `docs/STEAM-TEST-GRATUIT.md`. Steam ouvert avec comptes distincts, lancer NOTRE jeu avant accepter invitation (480 peut sinon lancer SpaceWar). Créer salon → Steam ; invités via overlay ou liste d'amis intégrée (colonne droite, section Invitation). Code WG480 seul ne remplace pas l'invitation privée.
- Steamworks.NET embarqué `Unity/Packages/com.rlabrecque.steamworks.net` 2025.164.1, commit c21a8f0e31c56ae8707130967faf491f7dd7c0d8, natif Mac arm64/x86_64 inspecté. Env SteamAppId/SteamGameId et fichier480 dans paquets, profil développement uniquement.
- `SteamOnline.cs` : initialisation/callbacks, salons privés, identité Steam authentifiée et appartenance, délai borné d'adhésion, nettoyage des callbacks tardifs, aucune migration d'hôte. `SteamStream.cs` : flux fiable borné, ordonnanceur main-thread.
- `TlsTransport.cs` : constructeur Stream conservant API TLS, interface IPermittedFrameStream évalue droit et crée séquence juste avant émission. Voix groupée (jusqu'à44 petits blocs) pour éviter limitation1bloc/image, droits/âge recontrôlés par bloc. Voix fiable Steam : mesure latence réelle Internet encore requise.
- `LobbySession.Steam.cs` branche règles existantes au transport. `LobbyMenu.cs` parcours Steam et invitations, mode direct conservé. `SteamEvidence.cs` opt-in `--qa-steam-smoke --qa-report <path>` : création privée, capture et fermeture, aucune invitation à des tiers.
- Tests : EditMode158/158 `artifacts/tests/20260929T111355Z-f71299ad`; Lobby35/35 `20260929T110909Z-923ef0dd`; VoiceNetwork12/12 `20260929T111042Z-5a376521` (ces régressions TCP ne prouvent pas le réseau Steam Internet).
- Preuve native : `artifacts/steam/20260929/smoke.json`, initialized=true, hosted=true, Joined ; capture `steam-menu.png`. Mac Player lancé et arrêté proprement. Windows non exécuté. Source supplémentaire des fichiers nouveaux dans build/steam-source-manifest.json.
- Aucun paiement, publication, compte tiers ni message envoyé à des amis. Aucun commit/reset : préserver l'ensemble du checkout sale. Pas de processus de build/Player laissé actif par cette passe.

Les mentions « non implémenté » plus bas décrivent le point de départ historique. Elles sont remplacées par cet état. Garder les recettes humaines et les phases anciennes ouvertes. Référence préservée : docs/reference-plugin/04 §§1–6,10 ; HUD en partie inchangé, maquettes v01/v02 prioritaires.

## Précision prioritaire — tester sans payer Steam Direct

Le créateur demande ensuite : « y a pas moyen de tester sans payer cela ? ». Ne pas faire de l’achat d’un App ID un préalable à toute expérimentation réseau. Steam fournit l’exemple SpaceWar, App ID **480**, utilisable pour le développement de l’intégration ; Steamworks.NET documente aussi le fonctionnement avec 480 puis le remplacement par l’App ID propre. Préparer un profil de développement distinct pour ces essais, avec Steam ouvert et des comptes distincts. Partager les builds de test directement, sans prétendre les publier sur la fiche SpaceWar. Les salons doivent être privés, avec filtrage/identifiant du projet et vérification de compatibilité pour ne pas mêler les tests d’autres développeurs utilisant le même App ID. Ne mettre aucun secret de rôle dans ces métadonnées.

Vérifier réellement initialisation, salons et transport sur Windows/macOS et deux réseaux avant de promettre une partie à six. L’App ID480 n’est ni l’identité de production de notre jeu, ni une preuve que toutes les fonctionnalités/permissions de son futur App ID sont validées. Il n’annule pas le travail d’intégration encore à faire. L’absence de compte partenaire bloque les opérations liées à notre propre application/sa distribution Steam, pas nécessairement les tests de développement SpaceWar. La formulation précédente de l’agent sur le paiement comme prérequis des essais était trop large.

Sources : https://partner.steamgames.com/doc/sdk/api/example et https://steamworks.github.io/faq/ (section SpaceWar). Autre possibilité sans frais Steam Direct : intégrer un relais indépendant avec quota gratuit, par exemple Unity Relay, après validation du quota vocal et adaptation du transport TCP actuel ; pas un branchement immédiat ni une gratuité illimitée. Ne pas multiplier les intégrations sans nécessité.

## Demande actuelle, à traiter avant de nouvelles retouches artistiques

Le créateur veut jouer avec ses amis, chacun chez soi. Après présentation de Tailscale pour un essai immédiat et de Steam pour la version durable, il répond :

> « je veux faire direct la vrai version car j'aimerais jouer avec mes amis à distance juste j'aurais bientot plus de crédits tu peux créer un fichier pour la prochaine IA qui va prendre le relais pendant que tu fais ce que tu fais »

Objectif : construire le vrai parcours en ligne intégré au jeu, avec salons privés/invitations, sans imposer Tailscale ou une configuration de box aux amis. La direction retenue dans cet échange est Steamworks : salons Steam et Steam Networking Sockets/Steam Datagram Relay. Ce n’est PAS encore implémenté. L’autorisation d’avancer ne vaut ni paiement, ni abonnement, ni publication publique, ni acceptation de contrats au nom du créateur.

**Réponse explicite du créateur le 29 septembre : « Non, pas encore » — il n’a pas encore de compte développeur Steamworks ni d’App ID pour ce jeu.** Ne pas lui redemander cette même information. Ne demander aucun mot de passe/secret dans le chat. On peut préparer et tester l’architecture locale avant cet accès ; on ne peut pas prétendre valider la distribution/l’identité Steam propre au jeu sans les prérequis. Les essais de développement SpaceWar sont une voie distincte à examiner en priorité (voir la précision en tête de fichier).

## Lecture obligatoire

1. `AGENTS.md` : règles communes, autorisations et décisions prioritaires.
2. `docs/REFERENCE-LOUPGAROU.md`, puis les passages pertinents à CHAQUE étape.
3. Pour cette mission : `docs/reference-plugin/04-visibilite-chats-et-interactions.md` §§1–6,8,10 (secrets, vues, permissions, départs ; le vocal est une adaptation Unity), `01-cycle-votes-et-victoire.md` pour la partie, `03-roles-loups-et-solitaires.md` §2 pour la reconnaissance privée des loups.
4. `.planning/PROJECT.md`, `.planning/ROADMAP.md`, `.planning/STATE.md`. Le STATE contient un historique ancien ; cette note et les décisions récentes priment pour la priorité, sans effacer les recettes ouvertes.
5. Toute interface doit suivre les maquettes validées `docs/art/concepts/hud-v01/vote-du-village.png`, `hud-v02/` et `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`. **L’obligation Apple Design a été explicitement supprimée.**

Conserver : 6–12 joueurs, cinq rôles (Villageois, Loup, Voyante, Sorcière, Petite Fille), vote sur avatar par visée/clic, compteurs sur les têtes, événements/chat bas gauche, commandes privées `/loup`, `/couple` selon les droits effectivement implémentés. Ne pas ajouter de rôles. Sorcière : potion puis premier clic admissible, sans confirmation ; vie uniquement victime des loups, mort selon règle existante. Ne pas transformer une migration réseau en refonte de règles ou de HUD.

## Ce qui fonctionne et ce qui ne l’est pas encore

- Unity **6000.3.17f1**, URP. Cibles Windows x64 et Mac Apple Silicon. Le créateur a accès à un PC Windows pour les essais.
- Partie, rôles, votes, chat, voix et animations existent. Les bancs locaux utilisent de vrais Players et des pairs TLS automatisés : cela ne prouve PAS une partie Internet avec six personnes et leurs micros.
- Réseau actuel : **TCP/TLS direct**, hôte joueur. Le port par défaut est 7777. L’invitation contient notamment endpoint et empreinte du certificat. Aucun relais, annuaire de salons Internet, traversal NAT ou Steamworks ajouté à ce stade.
- `Unity/Packages/manifest.json` ne contient pas de dépendance Steam. Ne pas confondre la bibliothèque open source GameNetworkingSockets avec l’accès opérationnel aux relais Steam.
- Le départ de l’hôte interrompt actuellement la session. Un relais n’est pas un serveur de jeu et ne fournit pas automatiquement une migration d’hôte.
- La tranche Steam avait été différée ; la demande du 29 septembre autorise maintenant sa préparation/intégration réseau. Elle ne clôt pas artificiellement 01-06, 05-08, les recettes humaines ou toute la phase6.

## Carte technique pour commencer sans tout réexplorer

`Unity/Assets/Scripts/Multiplayer/` :

- **LobbySession.cs** : autorité de session, `HostAsync` vers ligne774, `JoinAsync` vers818, admission1036, lecture upstream1194, heartbeat1362. Couplage direct à `TlsPeer` (pairs, pendingPeers, upstream, voix, regard). Le choix de transport doit être isolé ici progressivement.
- **TlsTransport.cs** : `FrameType` (Hello, Welcome, Snapshot, GameCommand/View, chats, Voice*, Gesture*, etc.), `TlsPeer`, `TlsTransport`. SslStream/TcpClient, envoi sérialisé, limites de files, `SendIfAsync` et vérification des permissions au moment d’émettre. La voix est une file bornée, par émetteur/époque, purge et rejet des trames trop anciennes. Ne pas perdre ces garanties dans un adaptateur Steam.
- **LobbyProtocol.cs**, **GameWire.cs**, **GameChatWire.cs**, **GestureWire.cs**, **VoiceWire.cs** : réutiliser les payloads et limites après examen. Le framing de flux TCP ne doit pas être confondu avec les messages de Steam Networking.
- **LobbyMenu.cs** : actuellement pseudo/adresse/port et invitation. Le parcours Steam doit cacher les manipulations IP à l’utilisateur, sans abandonner le mode direct de diagnostic.
- **VoiceController.cs**, **VoiceCapture.cs**, **VoicePlayback.cs**, **VoiceCodec.cs**, **VoiceSpeechEnvelope.cs** ; règles dans `Unity/Assets/Scripts/Game/VoicePermissions.cs`. Le micro est volontairement coupé à l’ouverture ; les seules données vocales autorisées pilotent aussi la bouche. Ne pas diffuser le vocal ou les secrets à tout le lobby.
- **GameEvidence.cs**, **GameEvidenceHud.cs**, **GameEvidenceMovie.cs** : pilotes QA opt-in, pas des joueurs automatiques du salon normal.

Le moteur de règles/projection se trouve dans `Unity/Assets/Scripts/Game/`. Conserver la projection par destinataire AVANT émission ; les métadonnées publiques d’un salon Steam ne doivent jamais contenir de rôle secret, vote nocturne ou permission privée.

## Étapes de réalisation proposées à la prochaine IA

1. Tenir compte de l’absence confirmée de compte Steamworks/App ID et vérifier les dépendances/bibliothèques réellement disponibles. Faire un petit plan GSD de cette tranche Internet et actualiser la progression sans écraser l’historique. Pas de nouvelle campagne générale de design.
2. Définir un contrat de pair/transport indépendant de TCP, extraire progressivement `TlsPeer` derrière ce contrat en conservant une implémentation TLS testable. Préserver commandes fiables, backpressure, heartbeat, révocation de voix/regard, erreurs et fermeture. Les tests du mode existant doivent rester verts.
3. Choisir un binding Steam maintenu après lecture de sa documentation officielle ; vérifier précisément les bibliothèques natives **macOS arm64** et Windows x64. Ne pas promettre cette compatibilité par supposition. Choisir/pinner une version, documenter licence et source. L’App ID de démonstration 480 ne vaut pas une validation privée/production du jeu.
4. Intégrer initialisation Steam, callbacks, identité authentifiée, salons privés/invitations et transport P2P via Steam Networking Sockets/SDR. L’hôte garde le moteur autoritaire existant. Rejeter les pairs non admis ; ne pas faire confiance à un SteamID fourni dans le payload client. Un lobby organise les invitations, il ne remplace pas le transport de partie.
5. Adapter « Créer / Rejoindre » à l’expérience finale et aux maquettes. Un code court personnalisable est un travail de résolution de salon à concevoir : Steam ne crée pas magiquement le code de notre UI. Prioriser une invitation Steam réellement fonctionnelle ; documenter si le code reste à terminer, ne pas afficher un faux succès.
6. Transporter règles, chat, regard, gestes et voix avec les droits existants. Séparer si utile les données éphémères de la file fiable, en préservant les séquences/époques ; ne pas changer naïvement les garanties du protocole. L’absence de micro ne doit pas empêcher de jouer.
7. Produire des paquets Mac/Windows du MÊME état et vérifier ouverture/architecture/bibliothèques natives. Configurer l’accès privé de test Steam avec le créateur ; ne pas publier de store/release publique sans instruction.
8. Vérifier d’abord deux comptes sur deux réseaux distincts, puis une vraie partie 6–12 : rejoindre, lancer, jour/nuit, votes, pouvoirs, vocal, mort, fin et retour salon. Tester absence de Steam, versions différentes, invitation périmée, départ de l’hôte, refus d’accès. Mesurer la qualité vocale Internet. Rapporter séparément les tests simulés et ces tests réels.

Définition de réussite : des amis sous Windows/Mac installent une version correspondante, rejoignent à distance via le parcours intégré sans régler leur box, et terminent une partie avec voix et secrets corrects. Un build réussi ou un mock de Steam ne suffit pas.

## Dernière livraison réelle à préserver

Dernier Player Mac :
`artifacts/builds/20260929T073041Z-7ae2763a/macos/WerewolfPhase01.app`

Archive : même dossier, `WerewolfPhase01.tar.gz`.
SHA-256 : `00c8a986ce0a9b1ced540c03ba474ff71a1e7015884a5b8f9bf14812791271cb`.
**Aucun build Windows équivalent n’a été produit lors de cette dernière passe loup.** Les anciens Windows ne prouvent pas la parité avec ce binaire.

Dernier travail : loup détaillé raccordé aux animations du villageois ; le créateur a signalé que pointer tirait sur la cuisse. Poids bras/cuisse corrigés dans Blender, sans décimation ; source `art/blender/loup-rig-v04/loup-rig-v04.blend`. Ne pas revenir au loup réduit ou à l’ancienne tête accessoire.

- Rapport : `docs/art/LOUP-ANIMATIONS-2026-09-29.md`.
- Runtime : `WolfMotionRetarget.cs`, `RoleAppearance.cs`.
- Asset : `Unity/Assets/Resources/StandingWolf.prefab`, exports et matériaux `StandingWolf`/`Wolf`.
- Tests finaux : `artifacts/tests/20260929T073002Z-43d7209b/results.xml`, **3/3** : droits d’apparence, animation/bouche/pas/pointage, absence de déformation de cuisse sous bras levé.
- Vidéo : `artifacts/art/wolf-integration-v01/movie-v04/personnage-parole-gestes.mp4` ; extrait `pointage-corrige.mp4`. Parole synthétique préenregistrée, pas preuve d’un micro humain sur Internet.
- Contrôle six sessions TLS : `artifacts/art/wolf-integration-v01/appearance-final/` ; apparition privée la nuit et retour en villageois au jour confirmés. Ne valide pas une partie distante complète.
- Un premier banc HUD global s’est arrêté sur **« village vote rejected »** : `artifacts/art/wolf-integration-v01/game-wolf/result.txt`. Le parcours ciblé d’apparence final réussit, mais ne clôt PAS cette anomalie du banc global. À distinguer d’un bug de jeu avéré ; reproduire/investiguer avant une recette complète.
- Géométrie du corps : 1 493 564 triangles conservés. Performances Internet/12 loups et approbation esthétique non établies. Yeux sans rotation indépendante, bouche par amplitude, pas phonèmes.

## Exécution, crédits et environnement

- Le dépôt contient BEAUCOUP de modifications/non-suivis de sessions précédentes. Ne jamais reset/clean/revert en masse. Aucun commit réalisé pour la passe loup. Les nouveaux assets lourds et Blender peuvent être ignorés par Git : conserver les fichiers physiques.
- Une seule utilisation de Unity à la fois, verrou `artifacts/tests/.unity-project.lock`. Une seule personne sur l’index Git. Aucun processus de build/capture de notre dernière passe encore actif.
- Tests : `python3 tools/unity/run_tests.py --platform PlayMode --filter WolfMotionTests` ; adapter le filtre au changement réseau, faire les tests fonctionnels existants pertinents. Le wrapper attend un filtre texte correspondant aux fullnames, pas une expression arbitraire.
- Build : `python3 tools/unity/build.py --target macos` (ou `windows`). Unity : `/Applications/Unity/Hub/Editor/6000.3.17f1/Unity.app/Contents/MacOS/Unity`.
- Sandbox : Unity peut demander une exécution autorisée hors sandbox pour ses sockets locaux/licence. Premier essai sandbox bloqué UPM/EPERM ; cela ne prouve pas un défaut du projet. Ne tuer que les processus identifiés comme lancés par cette mission.
- Blender CLI plante dans cet environnement ; le MCP Blender live fonctionne. Inspecter version/scène avant action. Ne pas modifier les assets pour une mission réseau.
- Économiser les crédits : lectures ciblées, pas de recréation du contexte artistique, pas de captures répétées sans changement, tâches bornées. Astra réflexion, Sol medium pour code/tests si délégation utile conformément à AGENTS ; pas de sous-agent pour une question simple.
- Ce fichier est une reprise, pas une annonce d’arrêt ni une preuve d’intégration Steam. Mettre à jour « Travail effectué » ci-dessous à chaque reprise significative.

## Sources officielles consultées le 29 septembre 2026

- SDR : https://partner.steamgames.com/doc/features/multiplayer/steamdatagramrelay
- Salons : https://partner.steamgames.com/doc/features/multiplayer/matchmaking
- Préparation application/frais : https://partner.steamgames.com/doc/gettingstarted/appfee

Steam Direct : la documentation officielle consultée indique 100 USD (ou équivalent) par nouvelle application, taxes éventuelles en sus selon le pays. Ce n’est pas un abonnement mensuel. Le créateur n’a pas encore autorisé ce paiement ; ne pas le réaliser ni présenter Steam comme une voie entièrement gratuite. Vérifier les conditions/applicabilité au compte avant toute action externe ; pas de paiement implicite. Aucun abonnement, upload Steam, compte créé ou SDK installé dans cette passe.

## Travail effectué pour la nouvelle priorité Internet

- Création de ce fichier de reprise et repérage des points de transport.
- Vérification du couplage `LobbySession` ↔ `TlsPeer`/`TlsTransport` et de l’absence de dépendance Steam dans le manifest Unity.
- Réponse Steamworks/App ID reçue : le créateur n’en a pas encore. Préparer localement le transport, puis coordonner les prérequis avec lui ; ne pas tenter une publication réelle ou inventer un App ID.
- **Aucune modification du code réseau de production à ce stade.** Prochain travail indépendant des accès : plan de tranche et extraction testée du contrat de transport.
