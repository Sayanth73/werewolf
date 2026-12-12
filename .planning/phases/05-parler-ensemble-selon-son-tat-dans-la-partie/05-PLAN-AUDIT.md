> **Décision prioritaire du 28 septembre 2026 :** obligation Apple Design retirée pour tous les agents. Les mentions de ce skill ci-dessous sont historiques et ne doivent plus être exécutées. Les maquettes validées priment sur les anciens choix de style ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.

# Audit des plans de la phase 05

Date : 26 septembre 2026. Portée : planification uniquement, huit plans séquentiels, aucune implémentation vocale, aucun lancement Unity ou accès microphone par le planificateur. Les fichiers PLAN et cet audit sont seuls produits ; ROADMAP/STATE/PROJECT et l'index Git restent à l'orchestrateur.

## Sources et découverte

Référence obligatoire lue : `docs/REFERENCE-LOUPGAROU.md` et `docs/reference-plugin/04-visibilite-chats-et-interactions.md` §§1–6,8,10. Comportements à conserver : visions/texte/voix indépendants ; morts et écoute distincte ; Murmures anonymes et chats secrets restent textuels ; sélection par visée/clic et compteur ; aucun son d'action secrète. Les permissions VOIP sont un ajout Unity approuvé (05-CONTEXT D-01), pas une règle découverte dans le plugin.

Apple Design a été lu personnellement par le planificateur. Chaque tâche UI impose lecture personnelle aux exécutants/relecteurs, hiérarchie et tokens hérités04, contrôle immédiat, transitions interruptibles, focus clavier et accessibilité. Les plans exigent inspection de vrais Players et PNG100/150% et960×540/150%, sans confondre test fonctionnel et validation esthétique.

Découverte ciblée suffisante, sans recherche générique ni nouvelle dépendance : 05-TECHNICAL-NOTES et05-CODEC-ORACLE contiennent les recherches primaires du jour ; les vraies APIs ont été lues dans TlsTransport, LobbyProtocol, LobbySession, MultiplayerBootstrap, LobbyUiPreferences, GameProjection, GameState, UiStyle, Phase01Build et les outils/tests réseau existants. Le mapping reconfirmé en tête de05-PATTERNS prévaut sur sa carte historique. Sources de production1ddbb78 ;38856ba modifie seulement le cadrage QA ; clôture04 et SUMMARY annoncés par l'orchestrateur dans3895ec7. Les preuves04 actuelles couvrent5/5 critères localement, cinq recettes humaines restent pending. Aucun manque04 ne justifie une réduction du vocal.

Mode MVP=true, TDD=true, recherche automatique=false, un plan à la fois. La première tranche est volontairement nommée **banc synthétique local**, avec vrai codec et vraie AudioSource ; elle ne satisfait pas à elle seule VOICE-01. La suivante ajoute les vraies connexions TLS. Les plans03–06 rendent les permissions, le consentement OS, le microphone réel au geste et les réglages accessibles. Aucune exigence n'est déclarée complète sur un test du seul banc.

## Contrats proposés, distincts des APIs déjà présentes

Les nouvelles classes VoiceCodec, VoicePlayback, VoiceWire, VoicePermissions, VoicePermission, VoiceCapture, VoiceController et VoiceEvidence n'existent pas avant exécution. Leurs signatures sont dans les PLAN concernés. Le pont AVFoundation est original, aucune dépendance supplémentaire. L'API existante est ReadUpstream (pas ReadHost), version10 (pas6), FrameType.ChatAck17 ; version11 introduit les trois trames18–20.

| Frontière | Contrat final prévu |
|---|---|
| Signal réseau | IMA-WAV mono16k,321 samples/164octets, état complet par bloc, nibble bas puis haut. |
| VoiceIntent | epoch int64LE + séquence uint32LE + bloc164 =176octets ; aucun auteur, destinataire ou canal choisi par client. |
| VoiceFrame | Guid auteur fourni par hôte + intention =192octets. |
| VoiceAccess | fiable, génération publique monotone, droit d'émettre et IDs effectivement audibles, max11 ; aucune donnée de rôle. |
| Génération | Compteur de session propre, jamais dérivé de révision privée et jamais remis à zéro au retour salon/nouvelle partie ; nouvelle session renouvelle l'identité. |
| Entrée | File audio distincte des commandes, max4blocs/auteur,48 au total et12KiB ; âge maximal200ms, abandon avant admission dans Queue fiable. |
| Sortie | max4blocs/auteur,44 au total et12KiB par peer ; âge maximal100ms ; prochaine commande fiable passe avant prochaine trame audio. |
| Débit et Pump | token vocal60/s burst6 distinct du budget commandes ; drain voix après critiques/horloge/commandes, round-robin, max24blocs ou2ms. |
| Lecture | max11 sources logiques,8blocs/source, prébuffer3blocs, âge maximal200ms ; silence aux trous, gain fixe1/11 puis volume local, aucune auto-écoute. |
| Capture | Boucle1s, lecture incrémentale en frames, downmix et resampling filtré continu, rejet du passé après wrap perdu ; blocs321. |
| Consentement | false à chaque SessionId, geste explicite, Mac AVFoundation, Windows diagnostic indéterminé honnête ; écoute indépendante. |
| QA | Input synthétique avant capture/resampling ; pipeline réel, samples observés au callback AudioSource ; aucune capture ambiante. |

Ces nombres sont des choix d'agent vérifiables, pas des valeurs du plugin ni des résultats déjà mesurés. Les tests07 mesurent les caps, p50/p95/max, mémoire, débit réel, drops et progression du jeu. Cibles locales proposées : p95 audio≤250ms, ACK vote≤500ms,2Pump après échéance, récupération≤500ms après blocage injecté300ms. Toute modification motivée de ces objectifs doit être documentée ; les garanties de confidentialité et de mémoire bornée ne se relâchent pas.

Routage et purge sont requis dès02/03 ; resampling, tampon de gigue et callback sûr sont opérationnels dès leur introduction01/05. Le plan07 les met sous stress et corrige d'éventuels défauts, il ne sert pas à différer leur fonctionnement.

## Dépendances et coût de contexte

| Plan | Tranche observable | Needs | Creates | Wave | Checkpoint |
|---|---|---|---|---|---|
|05-01|Un testeur éprouve un signal synthétique dans une vraie AudioSource.|Outils Unity/FFmpeg existants.|Codec croisé et lecteur borné.|1|Non|
|05-02|Deux sessions transmettent le signal synthétique par TLS.|01.|Writer prioritaire, wire et session.|2|Non|
|05-03|Les joueurs sont routés selon leur état et l'hôte règle la nuit.|02.|Matrice complète et option visible.|3|Non|
|05-04|Le consentement desktop et son intégration au paquet Mac sont vérifiables sans capture.|03.|Pont original, backend injectable, packaging et tests.|4|Non|
|05-05|Le joueur active/coupe sa capture au geste ; le pipeline est éprouvé avec input synthétique.|04.|Capture, resampling, contrôleur et raccord UI.|5|Non|
|05-06|Le joueur choisit device/volume et récupère des erreurs.|05.|Réglages et états accessibles.|6|Non|
|05-07|Les parcours restent corrects sous12 flux et retards.|01–06.|Courses, charge et mesures.|7|Non|
|05-08|Le créateur lance les paquets et examine les preuves.|01–07.|Deux Players, builds, revue, notice et UAT.|8|Non|

Chaque plan a2–3 tâches. La scission demandée par le checker isole05-04 (11 entrées frontmatter,6 surfaces substantielles, coût visé30–40%) de05-05 (10 entrées,6 surfaces substantielles, coût visé35–45%). Bundle généré et .meta ne comptent pas comme sous-systèmes autonomes mais restent explicitement listés.05-04 a ses tests VoicePermissionTests RED/GREEN et sa revue ABI/consentement/packaging ;05-05 a ses tests VoiceCaptureTests/VoiceCaptureLifecycleTests RED/GREEN et sa revue capture/lifecycle/geste. Aucun RED n'est laissé à résoudre dans un autre plan. Les autres plans restent dans leur périmètre initial.05-08 regroupe livraison et documents pour éviter un plan ne faisant que reconstruire. Les fichiers partagés imposent le séquencement ; aucun parallélisme Git/Unity.


Tâches de comportement marquées tdd=true ; signatures de contrat seules si nécessaires avant tests compilants. Le RED doit être une assertion sémantique ; runner normal avec XML inspecté, pas --expect-failure réservé à CampfireSmokeTests. Chaque plan consigne RED/GREEN et refactor éventuel. Revue de discipline TDD en08, sans checkpoint humain artificiel. Les vérifications de scénarios sont bornées, le startup Unity peut dépasser60s ; campagne complète une fois en08, filtres ciblés auparavant.

## Audit multisource obligatoire

COVERED signifie « couvert par des tâches exécutables », jamais « déjà implémenté ou vérifié ».

| SOURCE | ID | Élément à couvrir | Plans / tâches | Status |
|---|---|---|---|---|
|GOAL|G1|Parler en vocal intégré pendant toute la partie.|01→08, chaîne complète05-T1/T2 puis preuve Player08.|COVERED|
|GOAL|G2|Droits vivants, morts et nuit convenus.|03,07,08.|COVERED|
|GOAL|SC1|Vivants jour/nuit même endormis.|03,07,08.|COVERED|
|GOAL|SC2|Mute/reprise et état visible.|04–05,06,08.|COVERED|
|GOAL|SC3|Option hôte OFF, nuit puis retour jour.|03,04–05,08.|COVERED|
|GOAL|SC4|Mort écoute les vivants et parle aux morts.|03,07,08.|COVERED|
|GOAL|SC5|Tous réunis en fin.|03,06,08.|COVERED|
|REQ|VOICE-01|Vivants jour/nuit et sommeil.|01,02,03,04–05,07,08.|COVERED|
|REQ|VOICE-02|Désactiver/réactiver et état visible.|02,04–05,06,07,08.|COVERED|
|REQ|VOICE-03|Silence hôte avant lancement, OFF puis verrouillé.|03,06,07,08.|COVERED|
|REQ|VOICE-04|Mort reçoit les vivants si ouverts.|03,06,07,08.|COVERED|
|REQ|VOICE-05|Morts inaudibles aux vivants.|03,06,07,08.|COVERED|
|REQ|VOICE-06|Commun final.|03,06,07,08.|COVERED|
|CONTEXT|D-01a|Salon et Result tous hors soi, matrice complète.|02,03.|COVERED|
|CONTEXT|D-01b|Sommeil/rôle ignorés, pas de canal vocal loup.|03,07.|COVERED|
|CONTEXT|D-01c|Option OFF, hôte seul, figée, morts préservés.|03.|COVERED|
|CONTEXT|D-01d|Succession nocturne conserve contexte, hôte mort ordinaire.|03,07,08.|COVERED|
|CONTEXT|D-02a|Microfalse par session et écoute indépendante.|04–05,06.|COVERED|
|CONTEXT|D-02b|Consentement au geste et états précis Mac/desktop.|04–05,06,08.|COVERED|
|CONTEXT|D-02c|Mute/reprise, changement device, volume, absence/refus/panne.|04–05,06.|COVERED|
|CONTEXT|D-02d|Déconnexion/accueil/quitter libèrent tout ; résultat ne réactive pas.|04–05,07.|COVERED|
|CONTEXT|D-02e|Aucun enregistrement/transcription/externe, QA synthétique ; casque sans AEC.|01,04–05,06,08.|COVERED|
|CONTEXT|D-03a|Même TLS, auteur lié à la connexion, tailles/rythmes bornés.|02.|COVERED|
|CONTEXT|D-03b|IMA original, mono16k, boucles/capture et conversion.|01,04–05.|COVERED|
|CONTEXT|D-03c|Jitter borné, mix/gain, pas d'auto-écoute/son permanent.|01,02,07.|COVERED|
|CONTEXT|D-03d|Priorité commandes, files séparées entrée ET sortie, client lent.|02,07.|COVERED|
|CONTEXT|D-03e|Epoch public et purges de toutes couches, aucune cible/potion privée.|03,07.|COVERED|
|CONTEXT|D-03f|Indicateur seulement flux audibles, parole volontaire commune permise.|06,07.|COVERED|
|CONTEXT|D-04a|Skill individuel, base04, statut permanent et préférence/capacité séparées.|03,04–05,06,08.|COVERED|
|CONTEXT|D-04b|Option expliquée, mort/fin calmes sans canal de rôle.|03,06.|COVERED|
|CONTEXT|D-04c|Erreurs récupérables, clavier/focus et état pas seulement couleur.|06,08.|COVERED|
|CONTEXT|D-05a|Matrice, mute, hôte mort, vie sans micro, Result sans rallumage.|03–07.|COVERED|
|CONTEXT|D-05b|Octets/queues interdits absents, anciennes générations, rafales.|02,03,07.|COVERED|
|CONTEXT|D-05c|Deux oracles, synthétique vraiTLS et deux Players AudioSource.|01,02,08.|COVERED|
|CONTEXT|D-05d|Charge12, débits/mémoire/latence/drops, votes/transitions.|07,08.|COVERED|
|CONTEXT|D-05e|Builds Mac/Windows, paquet permission, recette humaine distincte.|04–05,08.|COVERED|
|CONTEXT|D-05f|Notice, liens locaux, preuves ; pas phase6 ou01graphismes.|08 et suivi orchestrateur.|COVERED|
|RESEARCH|R1|RESEARCH.md absent ; notes primaires ciblées sont la source technique.|TECHNICAL-NOTES et CODEC-ORACLE mappés ci-dessous.|COVERED|
|RESEARCH|R2|Mac AVFoundation, callback arbitrary queue, pas Unity desktop présumé.|04–05,08.|COVERED|
|RESEARCH|R3|Pont original reproductible, description usage, architecturearm64.|04–05,08.|COVERED|
|RESEARCH|R4|GetData en frames,0/0caps, taux/canaux obtenus, resampling continu.|04–05,07.|COVERED|
|RESEARCH|R5|IMA-WAV≠DVI4 ;164/321 ; FFmpeg encoder refuse164.|01.|COVERED|
|RESEARCH|R6|Décodeur C# contre6blocs256 et encodeur321 décodéFFmpeg.|01,08.|COVERED|
|RESEARCH|R7|Windows Startnull ne distingue pas panne/refus : état honnête/aide.|04–05,06,08.|COVERED|
|RESEARCH|R8|API finales protocole11/borne20, ReadUpstream, writer/priorité.|02.|COVERED|
|RESEARCH|R9|PermissionChanging et reset/HostClosed après résultat.|03,04–05,07.|COVERED|
|RESEARCH|R10|UI réelle720/48/44 et InputOwner04, pas anciennes fiches/52.|03,04–05,06,08.|COVERED|
|UI|U1|Copies, palette, contraste, typographie, focus, tailles et erreurs.|06,08.|COVERED|
|UI|U2|Captures réelles100/150 et960×540/150, micro simulé seulement.|08.|COVERED|
|PLUGIN|P1|Chapitre04 §§1–6 : vision/texte/voix, morts, anonymat, visée/clic.|03,06,07, campagne07.|COVERED|
|PLUGIN|P2|Chapitre04 §8 : aucun son de sélection/action secrète.|01,03,06,07,08.|COVERED|
|PLUGIN|P3|Chapitre04 §10 : vocal identifié comme adaptation Unity.|Tous plans et notice07.|COVERED|

Aucun élément MISSING. Exclusions explicites : AEC/Opus/relais/NAT automatique, publication Steam, dépenses, nouveaux rôles, graphismes01-04…06, réalisation des parties humaines mixtes6/12 de phase6. Les procédures et recettes humaines du vocal sont livrées, leur réussite n'est jamais inventée. Pas de package-manager install : le gate Package Legitimacy Audit est non applicable ; les menaces supply chain restent inscrites (outils déjà installés, pont source original).

## Atteignabilité et risques résiduels

| Élément | Chemin concret | Vérification |
|---|---|---|
|Option nuit|Salon hôte → TrySetNightVoiceSilence → snapshot → matrice.|03 testsUI/TLS et08 captures.|
|Micro|Contrôle permanent → VoiceController → permission → Microphone → codec → session.|05 pipeline injecté puis UAT matériel.|
|Réglages|Menu/Réglages audio → device/volume → controller/playback.|06 tests navigation et08 Player.|
|Morts/Result|GameRules → PermissionChanging → nouveaux droits → purges → nouvelles frames.|03/07 sockets et samples callback.|
|PermissionMac|Scriptclang → bundleimporter → Player → plist/architecture.|04 pont et paquet ciblé,08 paquet final.|
|QA|--qa-game → GameEvidence/VoiceEvidence → sessions réelles existantes.|08 self-test puis vrais probes, manifest et comparaison des deux Players.|

TCP conserve le head-of-line et ne permet pas d'annuler une écriture commencée ; priorité et abandon réduisent l'attente sans promettre une qualité commerciale. Les epochs empêchent de rejouer une frame obsolète après connaissance de la nouvelle frontière, pas de retirer un son déjà entendu. L'hôte de session demeure digne de confiance selon phase02 ; aucune promesse de protection contre l'opérateur qui contrôle son propre processus. Aucun son secret du moteur n'est introduit. Mémoire/callback bornés et absence de paquets/audio interdits sont des gates stricts. Qualité acoustique, microphones réels, runtime Windows, réseau Internet et avis esthétique restent pending jusqu'à preuve.

Révision1 : trois constats du checker traités sans retrait de portée :
- scope_sanity : ancien05-04 scindé en05-04 consentement/interop/packaging et05-05 capture/raccord UI, dépendances et résumés renumérotés jusqu'à08.
- task_completeness :05-08 T1 vérifie seulement le runner. T2 contient les commandes voice-six, voice-twelve, voice-ui, all et les variantes de présentation1280/960 sur DIR_DU_BUILD_FINAL. Son done exige deux PID distincts, rapports cohérents et samples effectivement consommés par les callbacks AudioSource ; enqueue ou self-test seuls sont insuffisants.
- pattern_compliance : aucun segment read_first « ; . » isolé ;01/02 et nouvelles tranches04/05 ont des lectures concrètes.03 T1 exige GameRules.cs, GameProjection.cs et GameState.cs.

La cartographie utilise l'API réelle ReadUpstream. La correction documentaire ReadHost→ReadUpstream a été signalée à root, propriétaire de05-PATTERNS ; le contrôle ciblé final ne trouve plus ReadHost dans ce fichier. Le planificateur ne l'a pas modifié.

Validation structurelle effectuée après révision : les huit plans passent frontmatter.validate --schema plan et verify.plan-structure, sans erreur ni warning. Comptes de tâches :3,3,2,2,2,2,3,3. Couverture VOICE-01…06 et D-01…D-05 conservée ; aucune exécution de plan, aucun test Unity ou accès micro par le planificateur. Constats restants estimés :0/3 ; le plan-checker confirme la résolution contradictoire avant exécution.
