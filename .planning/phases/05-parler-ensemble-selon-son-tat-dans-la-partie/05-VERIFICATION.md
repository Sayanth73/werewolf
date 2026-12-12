---
phase: 05-parler-ensemble-selon-son-tat-dans-la-partie
verified: null
prepared: 2026-09-27
status: awaiting_environment
verification_complete: false
status_is_provisional: true
source_commit: 4c5de91
candidate_source_commit: 2d3d0fd
score: 5/5 criteria with prior local evidence; phase verification incomplete
requirements_with_prior_local_evidence: [VOICE-01, VOICE-02, VOICE-03, VOICE-04, VOICE-05, VOICE-06]
requirements_finalized: []
pending_evidence: [remaining-player-scenarios-on-candidate, final-small-window-channel-captures, final-qa-delta-review, 05-08-SUMMARY, final-05-DELIVERY-REVIEW, final-05-UI-REVIEW]
environment_blocker: locked-macos-graphical-session
decision_coverage:
  honored: 4
  total: 5
  pending: [D-05-final-delivery]
  not_honored: []
---

> **Décision prioritaire du 28 septembre 2026 :** obligation Apple Design retirée pour tous les agents. Les mentions de ce skill ci-dessous sont historiques et ne doivent plus être exécutées. Les maquettes validées priment sur les anciens choix de style ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.


# Phase 05 — Vérification du vocal intégré

**Objectif ROADMAP :** les joueurs peuvent discuter en vocal pendant la partie, avec les permissions des vivants et des morts et le réglage nocturne convenus.

**État provisoire : attente de l'environnement graphique.** Les cinq critères disposent de preuves logicielles locales antérieures ; la campagne finale est incomplète et le candidat QA `2d3d0fd` n'a pas encore de lancement graphique réussi. La vérification n'est **pas terminée**, le plan reste **7/8** et aucune exigence VOICE n'est clôturée. `awaiting_environment` est un état intermédiaire explicite : il ne vaut ni `passed` ni un résultat GSD final `human_needed`. Ce dernier ne pourra être conclu qu'après les contrôles locaux restants ; les essais physiques resteront alors ouverts.

## Méthode et référence

Vérification à rebours de l'objectif selon `verify-phase.md`, `verification-patterns.md` et `templates/verification-report.md` de GSD. Les **cinq critères ROADMAP** sont le contrat prioritaire ; les frontmatters des huit plans précisent les artefacts et liens nécessaires. Les sept SUMMARY existants, `05-CONTEXT`, `05-TECHNICAL-NOTES`, `05-TYPOGRAPHY-REVIEW`, le rapport UI provisoire et `05-REVIEW` ont été confrontés aux appels du code committé et aux preuves XML/JSON.

`AGENTS.md` et `docs/REFERENCE-LOUPGAROU.md`, puis `docs/reference-plugin/04-visibilite-chats-et-interactions.md` §§1–6, 8, 10 : droits de vue, identité, texte et vocal distincts ; morts et audiences conservés ; aucun indice sonore d'action secrète. Le vocal est l'adaptation Unity **D-01**, absente du plugin. La décision Sorcière reste choix Vie/Mort puis premier clic admissible sans confirmation. Apple Design a été lu personnellement, §15 compris ; la vérification visuelle est attribuée à la revue indépendante de root, pas à la simple lecture de code.

La mission autorise seulement lectures et rédaction de ce rapport. Aucun test, build, Unity, UI, microphone, modification de source ou index Git n'est lancé par le vérificateur. La section comportementale vérifie donc les résultats **déjà produits** par l'exécutant ; elle n'est pas une nouvelle exécution des commandes du workflow.

## Goal Achievement

### Observable Truths

| # | Critère ROADMAP | Statut local | Preuve substantielle et limite |
|---|---|---|---|
| 1 | Les vivants parlent et s'entendent de jour et de nuit par défaut, même endormis. | ✓ VERIFIED localement | `VoicePermissions.CanDeliver` ne consulte ni rôle ni sommeil ; seul le contexte nocturne public et l'option ferment le principal. `StartingGamePublishesFirstNightVoicePermissions` transmet réellement sur TLS ; codec, capture et callbacks sont reliés. Nuit normale Players 6/12 à reconfirmer par la campagne finale ; parole physique non testée. |
| 2 | Chacun coupe/réactive le micro et voit son état. | ✓ VERIFIED localement | Bouton menu → `SetMicrophoneEnabled`, consentement au geste, capture active seulement après progression réelle, arrêt et purge au mute. Tests de bouton/cycle/retour tardif ; sonde graphique `233855Z-d1d41f13` avec 7 démarrages/7 arrêts par Player, clavier synthétique avec focus/volume/Échap. OS et matériel non testés. |
| 3 | Option hôte avant partie, OFF par défaut, fermeture nocturne puis reprise au jour. | ✓ VERIFIED localement | `TrySetNightVoiceSilence` verrouille hôte/salon ; snapshot bool strict. Matrice et vraie nuit silencieuse → jour dans les tests ; sonde Player avec tentative hostile `VoiceIntent` TLS rejetée, aucune capture initiale et nouvelle lecture au jour. |
| 4 | Un éliminé entend les vivants ouverts et parle aux morts sans être entendu des vivants. | ✓ VERIFIED localement | `VoicePermissions` sépare émission des morts et écoute des vivants. Test TLS mort de l'hôte avec writer retenu ; sonde `voice-ui` : lecture vivante après mort hôte, 8 nouvelles trames hôte mort→mort, 0 mort→invité vivant, zéro trame hors audience. |
| 5 | Au résultat, morts et vivants rejoignent le commun. | ✓ VERIFIED localement | Branche Result autorise chaque paire connectée distincte ; les deux Players attendent une nouvelle métadonnée consommée après résultat. Retour salon/rematch contrôle génération, purge, mute conservé et nouveau GameId. Aucun son humain écouté. |

**Score préparatoire : 5/5 vérifiés localement.** La consolidation de livraison 05-08 reste ouverte ; ce score ne valide ni les recettes physiques ni la phase 6.

### Required Artifacts

| Artefact | Implémentation attendue | Vérification |
|---|---|---|
| `Game/VoicePermissions.cs` | Matrice publique vivant/mort/nuit/résultat | Existe, substantiel, utilisé par `LobbySession.PublishVoiceAccess`. Tests de valeurs explicites et scénarios TLS. |
| `Multiplayer/VoiceCodec.cs` + `VoiceCapture.cs` | Conversion mono16k, FIR, blocs321/164 autonomes | Implémentations lues lors de `05-REVIEW`, reliées au contrôleur ; oracle FFmpeg indépendant et tests wrap/pauses/cycles. |
| `VoiceWire.cs`, `TlsTransport.cs`, `LobbySession.cs` | Identité TLS, audiences, files et générations | Routage effectif par identité de Member ; writer fiable prioritaire, purges d'epoch et fraîcheur. Tests vrais sockets et flux hostile. |
| `VoicePermission.cs`, pont `.mm`, importer, `Phase01Build.cs` | Consentement desktop et paquet natif Mac | Tokens annulables, AVFoundation atomique, exclusion Windows ; XML8/8 et contrôles packaging. Dialogue réel restant humain. |
| `VoiceController.cs` | Geste, capture, changements de périphérique et cycle session | `Tick` consomme droits, permission, SessionId et epoch ; envoie les blocs et libère l'entrée. Tests comportementaux7/7. |
| `VoicePlayback.cs` | Réception réelle AudioSource, bornes, absence d'attente callback | Bootstrap décode/enfile ; callback produit du non-zéro, refuse ancien epoch, détruit les sources. |
| `LobbyMenu.cs`, `LobbyUiPreferences.cs`, `UiStyle.cs` | Contrôles et états exacts, typographie accessible | Bouton/volume/périphérique branchés, canal recalculé ; revue CR-02 close, clavier graphique réel synthétique. Revue visuelle finale root attendue. |
| `VoiceEvidence.cs`, `GameEvidence.cs`, `game_probe.py` | Preuves avant capture et rapports honnêtes | Faux périphérique injecté avant VoiceCapture ; aucun Microphone.Start QA ; vrais TLS/callbacks. Audit des payloads et validateur strict corrigés CR-03. |
| `build.py`, paquets finaux | Deux plateformes avec empreintes cohérentes | BuildReports Mac/Windows Succeeded/0 erreur et même sourceSha256 lus ; garde bundle Windows et signature/plist Mac dans le pipeline. Livraison finale à consolider. |
| `DEMO-VOCAL`, `05-HUMAN-UAT`, `05-DELIVERY-REVIEW`, `05-08-PROGRESS` | Usage et limites exploitables par le créateur | Versions provisoires lues : paquets candidats, blocage, reprise et sept essais pending explicites. Elles ne déclarent pas le plan terminé ; aucun SUMMARY08 final n'est attendu avant les preuves restantes. |

Les chemins abrégés des composants sont sous `Unity/Assets/Scripts/Multiplayer`, sauf indication. Les documents de livraison en cours ne sont pas assimilés à des stubs logiciels.

### Key Link Verification

| De → vers | Appel réel au snapshot `4c5de91` | Statut |
|---|---|---|
| Menu → contrôleur | `LobbyMenu.cs:236`, `1708`, `1717` : SetMicrophoneEnabled / SelectDevice | ✓ WIRED |
| Contrôleur → permission/capture/envoi | `VoiceController.cs:90`, `102–159` : RequestAtUserGesture, Tick, TrySendVoice | ✓ WIRED |
| Règles publiques → audiences | `LobbySession.cs:223–228`, `797` : VoicePermissions et PermissionChanging | ✓ WIRED |
| Host option → snapshot/permissions | `LobbyMenu.cs:1366` → `LobbySession.TrySetNightVoiceSilence:655` → ResetVoice | ✓ WIRED |
| Réception → codec → AudioSource | `MultiplayerBootstrap.cs:78–79`, `114–122` : events, Reset, DecodeBlock, Enqueue | ✓ WIRED |
| Volume → lecture seule | `LobbyMenu.cs:317`, `1680–1686` : préférence → SetVolume ; pas de mutation de permission | ✓ WIRED |
| Fin/fermeture → libération | `MultiplayerBootstrap.Shutdown:127–132`, contrôleur Stop ; assertions Guest HostClosed | ✓ WIRED |
| QA → capture de production | Bootstrap sous `--qa-game` et scénario voice-* → VoiceEvidence.CreateController | ✓ WIRED, aucun branchement QA en lancement normal |
| Rapports → archive/manifeste | `game_probe.py` valide schéma, processus, témoins, empreinte ; `build.py` contrôle contenu et source | ✓ WIRED ; campagne finale à relier au paquet final |

## Requirements Coverage

| Exigence | Critère | État logiciel local | Preuve décisive |
|---|---:|---|---|
| VOICE-01 — vivants jour/nuit même endormis | 1 | ✓ SATISFIED localement ; humain restant | Matrice sans rôle/sommeil ; première nuit TLS ; vraie AudioSource ; banc12. |
| VOICE-02 — mute/réactivation/état | 2 | ✓ SATISFIED localement ; humain restant | Geste→permission→capture, tests tardifs/cycles, UI et compteur starts/stops ; clavier Player. |
| VOICE-03 — option hôte nocturne OFF puis reprise | 3 | ✓ SATISFIED localement ; humain restant | HostOnly/strict bool, succession de nuit, attaque TLS silencieuse, callback neuf au jour. |
| VOICE-04 — mort entend vivants | 4 | ✓ SATISFIED localement ; humain restant | Mort de l'hôte par règles puis nouveau bloc vivant entendu. |
| VOICE-05 — canal mort inaudible aux vivants | 4 | ✓ SATISFIED localement ; humain restant | Destinations réseau autoritaires, témoin positif mort→mort et négatif mort→vivant. |
| VOICE-06 — commun après fin | 5 | ✓ SATISFIED localement ; humain restant | Result publie l'accès commun puis nouvelle consommation dans chaque Player. |

Les états « SATISFIED localement » de la table décrivent uniquement les preuves antérieures du comportement implémenté, **pas une satisfaction définitive**. Les six cases REQUIREMENTS restent Pending et ce rapport ne les modifie pas. Couverture locale antérieure : **6/6** ; clôture définitive : **0/6**, en attente de la consolidation08. Aucune exigence VOICE ne se réduit à l'existence d'un fichier.

### Decision Coverage

| Décision CONTEXT | Couverture |
|---|---|
| D-01 matrice | Respectée : salon/résultat commun, vivants nuit normale, morts réservés, succession nocturne, hôte soumis aux droits ; aucune voix de faction. |
| D-02 geste/confidentialité locale | Respectée dans code et fakes : OFF nouvelle session, permission au geste, attente sans timeout humain, annulation tardive, purge, pas d'enregistrement persistant. AEC non promis. |
| D-03 transport | Respectée : TLS existant, codec IMA original, auteur authentifié, queue bornée/âgée, priorité commandes, génération publique ; badge après samples audibles. |
| D-04 interface | Réglages, états distincts, ciblage bloqué pendant UI, police OS/glyphes, focus et scaling établis ; revue UI finale root en attente. |
| D-05 livraison/preuves | Preuves antérieures substantielles ; deux builds finaux présents. Campagne finale et notice/recettes/documentation08 encore à consolider. |

Pas de décision disparue identifiée. 4/5 couvertes, D-05 reste en consolidation documentaire et comportementale ; cette couverture ne transforme pas les essais humains en succès.

## Behavioral Verification

Suites complètes également lues après transmission de leurs chemins par root : `artifacts/tests/20260926T233327Z-5a7c7168/results.xml` contient **131/131** réussites, et `artifacts/tests/20260926T233338Z-a7b17758/results.xml` **141/141**, chacune sans échec, inconclusive ni skipped. Elles précèdent les derniers ajustements QA de cadrage et ne sont pas présentées comme rejouées sur le futur paquet. Ces totaux incluent des régressions des phases antérieures ; ne pas les additionner aux filtres historiques ci-dessous comme tests uniques.

Les XML suivants ont été **lus directement**. Tous portent `Passed`, zéro failed et zéro skipped. Ils sont des exécutions historiques ciblées, non une suite relancée au snapshot final ; les corrections ultérieures et leurs limites sont tracées dans `05-REVIEW`.

| Preuve sous `artifacts/tests/` | Résultat | Ce qu'elle établit |
|---|---:|---|
| `20260926T195348Z-ce048590/results.xml` | 3/3 | Codec : valeurs FFmpeg entrantes, refus de bloc, export oracle sortant. |
| `20260926T200118Z-9e1d56c6/results.xml` | 2/2 | AudioSource non nulle, caps et reset ; callback réel. |
| `20260926T205514Z-a54c39da/results.xml` | 2/2 | Matrice vivants/morts/résultat + succession nocturne tous rôles. |
| `20260926T212030Z-97206869/results.xml` | 8/8 | Consentement, tokens, attente humaine et import/plist. |
| `20260926T222405Z-e509d687/results.xml` | 7/7 | Geste, arrêt, permission tardive, SessionId et HostClosed avec Result. |
| `20260926T225055Z-f05f9fde/results.xml` | 11/11 | FIR, fréquences/canaux, wrap, pause300ms/fraîcheur200ms,80cycles. |
| `20260926T225236Z-dd6ef33c/results.xml` | 11/11 | Réseau réel, générations, auteur, droits et writer retardé. |
| `20260926T225627Z-eab1b74a/results.xml` | 1/1,30,78s | Banc12 TLS/30s avec12sources avant capture et11distantes, vote et transition. |
| `20260926T225213Z-2df13a9e/results.xml` | 1/1 | Mix borné et80redémarrages. |
| `20260926T230734Z-4c45be2e/results.xml` | 1/1 | CR-01, rejeu du lancement sans révocation injustifiée. |
| `20260926T231000Z-a515aa85/results.xml` | 1/1 | CR-02, texte canal nuit→jour ; assertions focus finales renforcées ensuite. |

Les 48 exécutions ciblées de cette table se chevauchent fonctionnellement ; elles ne sont pas présentées comme 48 comportements indépendants ni comme la suite finale complète. Le résumé du banc corrigé `be7385d` donne p95 **146,5 ms** sur1 254 paires auteur/epoch/séquence effectivement jouées, ACK vote max69,4ms et transition2Pump ; c'est une mesure locale synthétique, pas une promesse Internet ni une mesure d'intelligibilité.

Rapports Players déjà examinés : `artifacts/game/20260926T233855Z-d1d41f13/voice-ui/` ; chacun reçoit et consomme dans une vraie AudioSource, 3 829/0 trames autorisées/interdites QA hôte et223/0 invité,8mort→mort,0mort→vivant, clavier et reset détaillés vrais. Cette sonde précède le paquet final et n'est pas sa campagne. Les Players des scénarios6/12 produisent **deux** sources réelles ; les autres présences TLS ne produisent pas chacune une voix. La charge12sources est le test distinct05-07.

Build intermédiaire lu par le vérificateur : `artifacts/builds/20260926T234157Z-2d0a1cc7`. Les deux BuildReports : Succeeded/0erreur, Unity6000.3.17f1/Mono. Manifeste Mac ARM64 archive `ba5608e383dfbe9635df3117f36fc712abab2d86aa224079fe88e068110d3a0b` ; Windows x64 archive `e21df085dafbf8997af7d51750d41ac293b9e9262821a450952f151b42d074b8`. Même `sourceSha256` : `3a8b1ad12341ee249c242e9a1e2b2d58d18d79e6887633751a78f781ee8e3900`. Le contenu/signature et la campagne finale doivent encore être rapprochés du rapport DELIVERY ; aucune exécution Windows n'est inférée d'un BuildReport.

### Test Quality Audit

| Groupe de tests | Exigences | Actifs au code final | Ignorés repérés | Assertions et oracle | Verdict |
|---|---|---:|---:|---|---|
| VoicePermissionsTests | 01,03–06 | 2 | 0 | Valeurs attendues explicites ; mutation d'état public, tests tous rôles/nuit. | Substantiel, complété par TLS. |
| VoicePermissionTests | 02 | 8 | 0 | Backend fake, tokens et comptes de demandes ; OS réel distinct. | Substantiel localement. |
| VoiceCaptureTests / Lifecycle | 01,02 | 11/7 | 0 | Signaux mathématiques, événements du vrai menu, TLS/callback, arrêt/purge. | Comportemental. |
| VoiceNetworkTests | 01–06 | 12 | 0 | Octets, auteur, audiences, positif et négatif, writer retenu ; CR-01 ajouté. | Comportemental. |
| VoicePlaybackTests / Stress | 01–06 | 3/2 | 0 | Callback réel, bornes, séquences/epochs corrélés ; mix manuel identifié séparément. | Comportemental ciblé. |
| VoiceUiTests | 02–06 | 12 | 0 | Volume, focus, hauteur, état, badge après consommation, snapshot strict. | UI fonctionnelle, pas validation des pixels. |
| VoiceCodecTests + oracle Python | 01 | 3 | 0 | FFmpeg crée les données entrantes et décode les sorties C# ; export C# seul ne constitue pas son oracle. | Non circulaire avec contrôle externe. |

Scan des sources de tests vocales committées : aucun Ignore/Explicit ou test désactivé détecté. Les fakes vides de Stop/permission appartiennent aux sources synthétiques et ne sont pas des stubs de production. Le défaut de preuve CR-03 (booléen sans mesure) a été corrigé et relu : témoins vocaux, génération, auteurs, lecture post-transition, reset et clavier sont maintenant exercés. La revue `05-REVIEW` clôt CR-01/02/03 au snapshot4c5de91, zéro ouvert. Aucun nouvel audit général ne remplace cette revue.

## Human Verification Required

| Essai humain | Action et attendu | Pourquoi restant |
|---|---|---|
| Consentement et capture Mac/Windows | Ouvrir les vrais Players : aucun micro avant geste ; autoriser/refuser, changer/débrancher le périphérique et réessayer ; état fidèle. | Backend fake et packaging ne prouvent ni popup OS ni capture physique. |
| Conversation à deux casques | Parler, mute/réactiver, régler le volume ; vérifier intelligibilité, niveau, absence d'écho gênant et reprise fraîche. | Aucun humain n'a écouté les signaux synthétiques. AEC/réduction de bruit non implémentées. |
| Audiences et transitions en écoute humaine | Nuit normale/silencieuse, jour, mort, succession et résultat ; les destinataires doivent correspondre à D-01. | Les octets et callbacks sont contrôlés localement ; perception réelle et matériel restent à essayer. |
| Runtime Windows et parcours interface | Lancer le paquet x64, contrôler police/glyphes, texte100/150%, clavier physique, réglages/jeu/ciblage sans geste parasite. | Cross-build n'est pas une exécution Windows ; gestes et avis du créateur non supposés. |
| Réseau réel | Invitation vers hôte joignable, routeur/pare-feu, délai et pertes entre machines ; fermeture propre. | Boucle locale TLS ne valide ni Internet ni NAT automatique, qui n'est pas fourni. |
| Appréciation esthétique | Examiner lisibilité/hiérarchie et typographie dans le Player actuel. | Inspection agent Apple Design distincte de l'accord esthétique du créateur. |

La recette mixte entre amis à6 et12 relève de **PLAY-01/phase6** ; elle n'est ni commencée ni déclarée vérifiée par cette phase. Les recettes physiques ci-dessus restent des limites de validation de VOICE, sans reporter une implémentation logicielle manquante à la phase6. `05-HUMAN-UAT` est désormais la liste canonique, avec sept essais pending préparés par root ; ce fichier n’a pas été modifié par le vérificateur.

## Gaps Summary

Aucun gap logiciel nouveau démontré dans le périmètre relu. **Conclusion définitive suspendue à la campagne finale et aux documents08**, pas à une confirmation supplémentaire du créateur. Aucun plan correctif supplémentaire proposé à ce stade. Ne pas marquer cette vérification complète avant le signal final de l'orchestrateur.

## Verification Metadata

- Approche : goal-backward, cinq critères ROADMAP, six exigences, must-haves des huit plans.
- Source code relue :4c5de91 ; revue production et deltas antérieurs réutilisée, puis liens décisifs reconfirmés.
- Exécution du vérificateur : zéro test/build/Player ; XML et JSON statiques lus, sources committées consultées.
- Revue visuelle : preuves décrites dans05-TYPOGRAPHY-REVIEW et05-UI-REVIEW ; root termine navigation/canaux/provenance. Aucune PNG inspectée dans cette mission.
- Statut provisoire : `awaiting_environment`, `verification_complete:false` ; **ni `passed` ni `human_needed` final**. Root a récupéré ce rapport après sa préparation et conserve les réserves de la mission indépendante.

## Complément de root — paquet candidat et attente graphique

Root a contrôlé directement les XML131/141 puis construit les deux cibles sur le delta QA `2d3d0fd`. Le candidat `artifacts/builds/20260927T034018Z-93c23df3` passe `build.py --verify-artifacts` ; source commune `2151629b4a865eb77f88712c36e03129d55c7399a4cc1b957a504dd0caf228fb`. Archives et limites détaillées dans05-08-PROGRESS. Ce contrôle d’archives n’est pas une preuve d’exécution graphique.

Le replay root précédent n’a atteint ni invitation ni rapport (`Host Player invitation deadline`) ; CUA indique le Mac verrouillé. Déverrouillage demandé au créateur. Le nouveau cadrage et les sondes manquantes ne sont pas validés, et le vérificateur n’a pas inspecté ce delta après compilation. L’index Git, Unity et ce document sont rendus à root ; aucune mission ne continue en arrière-plan.
