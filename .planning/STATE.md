---
gsd_state_version: 1.0
milestone: v1.0
milestone_name: milestone
status: verifying
stopped_at: 01-04/05 livrés localement ; retour artistique du créateur attendu, 01-06 et 05-08 ouverts
last_updated: "2026-09-28"
last_activity: 2026-09-28 -- HUD discret intégré et contrôlé dans le Player, vidéo complète disponible
progress:
  total_phases: 6
  completed_phases: 0
  total_plans: 31
  completed_plans: 29
  percent: 94
---

> **Décision prioritaire du 28 septembre 2026 :** obligation Apple Design retirée pour tous les agents. Les mentions de ce skill ci-dessous sont historiques et ne doivent plus être exécutées. Les maquettes validées priment sur les anciens choix de style ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.


# Project State

> 29 septembre : intégration Steam480 livrée, builds Mac/Windows `20260929T111432Z-135341d3`, création native salon Mac vérifiée. Recette deux comptes/deux réseaux encore ouverte. Lire `../REPRISE-IA.md` et `../docs/STEAM-TEST-GRATUIT.md` avant reprise.

> **Priorité du 29 septembre 2026 :** vraie connexion Internet intégrée pour jouer entre amis ; lire `../REPRISE-IA.md`. Steamworks/App ID à vérifier. Intégration Steam non encore réalisée ; conserver les recettes ouvertes ci-dessous.


**Statut : village et lumière 01-04/05 livrés localement à la demande du créateur. Retour artistique et recette 01-06 ouverts ; 05-08 reste ouvert. Mac de nouveau utilisable, captures réelles et paquets Mac/Windows disponibles. Maquettes validées prioritaires.**

## Project Reference

See: .planning/PROJECT.md (updated 2026-09-26)

**Core value:** Permettre à un groupe d'amis de vivre une partie complète de Loup-Garou, conviviale et riche en déduction, avec des règles fiables et des actions secrètes préservées.
**Current focus:** HUD discret intégré — retour visuel du créateur ; recettes 01-06/05-08 ouvertes

## Current Position

Phase: 01 — reprise visuelle explicitement demandée
Plan: 01-04/05 livrés ; 01-06 reste ouvert
Status: Livré localement, retour artistique attendu ; 05-08 demeure ouvert
Last activity: 2026-09-27 -- Village intégré, captures jour/nuit 6/12 et deux builds contrôlés

Progress: [█████████░] 94% des plans actuellement définis

La phase 2 conserve le statut human_needed et quatre essais dans 02-HUMAN-UAT ; cette attente ne suspend pas les phases 3–5 explicitement autorisées. Unity 6000.3.17f1 avec URP est retenu. Le créateur a confirmé un PC Windows de test ; les premiers Players viseront Windows x64 et macOS Apple silicon. Le transport TCP/TLS direct est livré ; la voix sur ce transport est cadrée pour la phase 5. Le projet Unity et le Player Mac existent depuis 01-01 ; le build Windows est produit mais n’a pas été exécuté sur Windows. Les six exigences et les 17 décisions de phase 1 sont couvertes par les plans contrôlés.


## Nouvelle priorité — 27 septembre

Le créateur demande de reprendre le village et les lumières maintenant, en conservant le personnage. Voir `DECISION-REPRISE-VILLAGE-2026-09-27.md`. Le test local de connexion de cinq instances a été montré au créateur, qui indique que cela semble fonctionner ; ce retour ne clôture pas les essais microphone/Windows/Internet de 05-08. Le Mac est de nouveau utilisable : les mentions historiques de verrouillage ci-dessous décrivent la situation antérieure.

## Livraison visuelle 01-04/05

Voir `docs/DEMO-VILLAGE.md` et les deux SUMMARY : village original Blender, personnage conservé, lumière publique raccordée au cycle, F1 local, 40 captures réelles et quatre vidéos, textes 100/150 %. Mac `20260927T080137Z-3949ea12`, Windows `20260927T080238Z-c7115479`. Le décor reste une première version à affiner artistiquement ; aucune approbation du créateur, essai physique Windows, clôture 05-08 ou phase 6 supposé.

## Performance Metrics

- Plans terminés : **5/6** phase 1, **3/3** phase 2, **7/7** phase 3 (vote direct et refonte UI inclus), **7/7** phase 4 ; aucune phase déclarée entièrement validée humainement.
- Livrables : Player Mac local, pipeline Blender/Unity, cercle 6–12, caméra et menus.
- Tests et références des builds : `01-01-SUMMARY.md`, `01-02-SUMMARY.md`, `01-03-SUMMARY.md`.
- Démo et commandes : `docs/DEMO-MAC.md`.
- 02-01 : 29 minutes, 3 tâches, 11 fichiers source/test/probe/dépendance ; 4/4 EditMode et 11/11 PlayMode, puis deux vrais Players Mac pour TLS et admission sur le build final. LOBBY-01…04 restent partielles jusqu'aux menus 02-02. Voir `02-01-SUMMARY.md`.
- 02-02 : environ 38 minutes, 3 tâches, 13 fichiers source/test/outils ; 27/27 PlayMode complet, tests ciblés verts, deux vrais Players Mac sur le build final et revue clavier native CUA. LOBBY-01…04 vérifiées ; phase 02 partielle jusqu'à 02-03. Voir `02-02-SUMMARY.md`.
- 02-03 : environ 42 minutes, 3 tâches, 7/7 EditMode et 36/36 PlayMode complets avant retouches de revue, suites ciblées vertes après celles-ci ; deux vrais Players Mac avec sièges et tête/cou visibles, douze présences via sockets QA, refus du treizième, paquets Mac/Windows réussis. Voir `02-03-SUMMARY.md` et `docs/DEMO-MULTIJOUEUR.md`.
- 03-01 : 25 minutes, 3 tâches, 14 fichiers source/test et leurs métadonnées ; EditMode 15/15, PlayMode réseau 4/4 sur sockets 6/12, LobbyMenu 10/10. Lancement, carte et places figées livrés localement ; nuit/cycle et recettes humaines encore ouverts. Voir `03-01-SUMMARY.md`.
- 03-02 : 25 minutes, 3 tâches, 13 fichiers source/test et leurs métadonnées ; GameNight 9/9, GameProjection 2/2, GameNightNetwork 2/2 (masque de scène et siège vérifiés), régressions GameStartNetwork 8/8, NetworkGaze 5/5 et LobbyMenu 10/10. Nuit, scrutin privé et aube livrés localement ; jour, résultat et recettes humaines encore ouverts. Voir `03-02-SUMMARY.md`.
- 03-03 : 15 minutes, 3 tâches, six commits de test/code/revue ; EditMode complet 42/42, PlayMode complet 52/52, puis GameDayVote 9/9 après renforcement. Élection, vote public, départage et transition nocturne finale livrés localement ; succession, résultat et recettes humaines encore ouverts. Voir `03-03-SUMMARY.md`.
- 03-04 : 28 minutes, 3 tâches, 12 fichiers source/test et deux nouveaux `.meta` ; GameEnd EditMode 9/9, GameEnd TLS PlayMode 4/4, régressions vote 9/9 et sièges 2/2. Succession, issue, départ, retour salon et revanche livrés localement ; chats, recette complète et essais humains restent ouverts. Voir `03-04-SUMMARY.md`.
- 03-05 : 27 minutes, 3 tâches, 9 fichiers source/test et cinq nouveaux `.meta` ; GameChat EditMode 5/5, GameChat TLS PlayMode 9/9 et régression GameDay TLS 2/2. Trois canaux, confidentialité des trames, révocations et interface livrés localement ; recette complète et essais humains restent ouverts. Voir `03-05-SUMMARY.md`.
- 03-06 : environ 3 h avec revue et reprises ; 3 tâches, 10 fichiers source/test/outils et deux `.meta` plus notice ; suites EditMode 56/56 et PlayMode 69/69 avant dernier correctif ciblé, puis GameFullNetwork 4/4 et GameChatNetwork 9/9. Build final Mac/Windows vérifié, cinq scénarios sur deux Players Mac graphiques + sockets TLS QA (6/12) PASS, captures inspectées. Voir `03-06-SUMMARY.md` et `docs/DEMO-PARTIE.md`. Vérification technique 5/5, 16 exigences couvertes ; code sans constat ouvert, sécurité 30/30, UI 18/24 sans bloqueur ; cinq recettes humaines ouvertes (human_needed).

- 04-01 : composition publique hôte/invités, validation des effectifs, presets et zone de lancement fixe livrés. Composition EditMode 10/10, PlayMode TLS/UI 3/3 ; démarrage 15/15 et 8/8. Revue indépendante sans constat, source ae3d6dd, SUMMARY4093509. LOBBY-05 reste partielle jusqu’à activation éprouvée des cinq rôles.

### Correctif 03-07 livré localement

Le ciblage par caméra/clic, changement/annulation et compteurs n/N/%/choix sont livrés. La refonte Apple Design utilise UiStyle partagé, HUD compact, salon à lancement/navigation fixes, discussion séparée avec composeur stable, texte adapté et mouvement interruptible. Sources finales364a686/a955e76, puis577b1d9 pour la seule largeur des libellés de navigation. Root et relecteur ont inspecté les rendus100/150% et960×540 ; l’avis esthétique du créateur reste ouvert.

EditMode69/69 (`144450Z-80ac9e27`) et PlayMode78/78 (`145503Z-e1566d9d`) ; après le seul correctif de largeur, LobbyMenu10/10 (`150420Z-05cf9586`). Sept scénarios sur deux Players Mac et4/10 sessions TLS QA passent dans `artifacts/game/20260926T145741Z-995f5fc5`, dont vote direct6/12 ; contrôle12 à960×540 également vert (`145910Z-d3a75b23`). Ce sont des Players pilotés localement, pas6/12 personnes ni un essai Windows/Internet.

Paquet Mac courant : `artifacts/builds/20260926T150445Z-81a5eab6/macos`, archive SHA52eba1412ab79283ab7116a1f9189f4bcb1c1bf0966d86178f84db168a63af07. Il ajoute uniquement577b1d9 au build métiercbb3bf ; le probeUI impacté est rejoué à960×540/150% dans `150508Z-523d4632`. Le Commun en lecture seule et le libellé Réglages entier sont inspectés dans la capture finale. Les suites métier antérieures restent explicitement associées à leur build ; elles ne sont pas présentées comme sept nouvelles exécutions du paquet52eba.

Voir03-07-SUMMARY,03-UI-REFONTE-REVIEW,03-VOTE-SCENE-CODE-REVIEW et `docs/DEMO-VOTE-SCENE.md`. VOTE-01 est vérifiée localement ; les cinq recettes humaines mises à jour restent pending. À la clôture03-07, aucun pouvoir04-02 ni vocal Unity n’était encore implémenté. 04-02 est livré et revu localement : RED métier `151142Z-b1149004`, EditMode9/9 `154122Z-25d930d0`, PlayMode3/3 `155506Z-ea56443d`. Les deux Players prouvent Espace hôte et Entrée invité, résultat privé stable et réouverture sans nouvelle commande. Captures100/150% et960×540 inspectées ; aucune approbation esthétique ou recette humaine présumée. Build Mac `154429Z-e328e51d`, archive SHA a68b6a3756bc894465c0fdee92695af1bc7f1b4401db95a11179b528d4bdca95. Voir `04-02-SUMMARY.md` et `04-SEER-REVIEW.md` pour les périmètres et limites ; aucun constat matériel ouvert.

Préparation indépendante du vocal : générateur de vecteurs synthétiques FFmpeg suivi `tools/unity/voice_codec_oracle.py` (`d5912ae`), notes05-CODEC-ORACLE. Aucun microphone activé ; cela ne valide pas le futur codec C#.

### Livraison04-07

Les sept plans04 sont livrés localement. Campagne107EditMode/103PlayMode verts sur9483255, puis10tests menus après correctif du titre ;15sondes Players sur1ddbb78. Dernier38856ba ne modifie que le cadrageQA de composition : six/douze à960×540 rejoués jusqu’au verdict/reset, captures des cinq compteurs inspectées100/150 par root et vérificateur indépendant. Build Mac/Windows192211Z-59a9fb89 vérifié ; notice `docs/DEMO-CINQ-ROLES.md` et04-07-SUMMARY donnent hashes et périmètres exacts. Vérification5/5, sept exigences locales, cinq recettes04-HUMAN-UAT ouvertes. Aucun Windows runtime, Internet, micro humain ou avis esthétique présumé. Vocal05 planifié en huit tranches contrôlées ; exécution05-01, aucune capture micro effectuée.

### Livraison05-01

Codec IMA-WAV et lecture AudioSource synthétique livrés en0b7034e/81b40e3/674f09f, SUMMARY97d6b44. Oracle FFmpeg dans les deux sens : PCM identique, NRMSE0,01370 ;3tests EditMode et2PlayMode verts, XML contrôlés par root. Revue ciblée root : publication SPSC, buffers8×11, reset de génération, silence, exclusion locale et callback réel. Référence plugin04 §§1–6,8,10 : aucun droit texte/vue ni indice d'action secrète ajouté ; vocal reste adaptation Unity. Ce banc ne valide pas encore réseau, microphone ou conversation humaine. VOICE-01 reste partielle ; poursuivre05-02.

### Livraison05-02

Transport vocal de salon livré, protocole11, files audio séparées, priorité fiable et callback AudioSource. Revue root : trois écarts corrigés en4ad07d6/9f32104 (anti-rejeu par epoch,24opérations/2ms globales avec rotation des auteurs, ancienneté entrée200ms), addendumcdbc7c8. VoiceNetwork8/8, Transport13/13, Playback3/3 et Chat10/10 ; XML contrôlés par root. Le playback abandonne l'ancien son sous saturation et ne bloque pas le callback sur verrou. Référence plugin04 §§1–6,8,10 : droits texte/vue et actions secrètes conservés, ajout vocal distinct. Aucune capture microphone ; voix encore fermée en partie avant05-03. Exigences VOICE non déclarées complètes.

### Livraison05-03

Permissions publiques et option silence nocturne livrées, protocole12. VoicePermissions2/2, VoiceUi3/3 et VoiceNetwork10/10 ; régressions transport13/chat10/nuit2 vertes. Mort par commandes loup/village, hôte mort, absence de payload mort chez vivant, writer retenu, première nuit silencieuse/aube, résultat/retour/revanche éprouvés. Correctif49c45d1 : départ salon réautorise les restants ; addendum2e8e920 et XML final210242Z-728ce1bf contrôlés par root. Référence plugin04 §§1–6,8,10, voix adaptée selon05-CONTEXT : public Alive/Connected/période uniquement, votes privés sans epoch vocal. Revue root des gardes et du diff sans constat restant. Le contrôle UI reprend Apple Design mais son rendu Player100/150/960 reste à inspecter avant validation visuelle ; aucun micro activé. Poursuivre05-04.

### Livraison05-04

Consentement desktop, pont AVFoundation original et paquet Mac livrés. Revue root corrigée en1039649 : signature ad hoc après plist, attente humaine sans timeout2s, tokens uniques et état natif atomique conditionnel.8/8 tests, XML212030Z-97206869. Paquet212112Z-bcd94f42 contrôlé à nouveau par root via --verify-player (plist, codesign strict, bundle arm64) ; archive SHA8bc95f616e2050e72b24e495fd18b22eeb1d513715530abfc4a0d13419cadc25. Le premier paquet211347Z est invalidé par sa signature, ne pas le livrer. L'attente2s reste réservée au démarrage de capture05-05, jamais au choix du dialogueOS. Référence plugin04 §§1–6,8,10, ajout vocalD02/D05 sans effet de sélection secrète. Aucun popup ni capture réelle ; statut natif seulement lu dans un processus Python, pas preuve d'autorisation du Player. Contrôle visuel du nouveau vocal reste05-08. Poursuivre05-05.

### Livraison05-05

Capture circulaire, conversion mono16k avec filtre FIR, contrôleur et bouton micro livrés. Revue root corrigée en fba56c6 : libération du clip natif, détection de curseur figé, complétions tardives après mute/device/epoch invalidées. XML finaux214628Z-5a73795c (7/7 capture),215043Z-6bb8d1df (7/7 cycle),215058Z-38c642c9 (3/3 UI) inspectés par root ; chaîne synthétique→codec→TLS→callback AudioSource réelle, nouveau salon OFF, nuit silencieuse/jour et HostClosed après Result éprouvés. Purge locale par génération, réception préservée. Référence plugin04 §§1–6,8,10, matrice VOIP adaptation D01/D02 ; aucun script de pouvoir modifié. Apple Design appliqué aux composants ; rendu réel encore à inspecter en05-08, aucun micro physique ni popup. SUMMARY90bd560. VOICE01/02 restent partiellement couvertes jusqu'à livraison05-08. Poursuivre05-06.

### Livraison05-06

Périphérique, volume, états et indicateur de voix autorisée livrés. Revue root : réessai en un clic et libellés dynamiques sans chevauchement corrigés d8ac298,11/11 VoiceUi et7/7 cycle ;10/10 menu,8/8permission,2/2matrice,10/10réseau inspectés. Rappel typographique explicite27sept inscrit dans AGENTS : police OS (Helvetica Neue sur Mac), rôles avant150%, glyphes français. Build Mac223048Z-cbef82be et deux sondes Sorcière réelles1280×720/960×540 PASS après correction déclarationmicroUnity, placementHUD et contrôle strict des dimensionsPNG. Voir05-TYPOGRAPHY-REVIEW pour captures effectivement ouvertes et preuves invalidées. Référence plugin04 §§1–6,8,10, action directe Sorcière conservée. La revue complète des nouveaux étatsvocaux/erreurs reste05-08, aucun mic physique ni avis esthétique acquis. Poursuivre05-07.

### Livraison05-07

Douze sessions TLS et onze voix distantes éprouvées30s, capture limitée aux200ms frais après pause. Root a contrôlé le diff et les XML : Network11/11, Capture11/11, charge et80reprises lecteurs PASS. La revue a corrigé la corrélation des séquences après rafale et la publication atomique des métadonnéescallback enbe7385d ; preuve finale225627Z-eab1b74a :1254observations, p95146,5ms, ACKmax69,4ms, transition2Pump, writer301,4ms, reprise1,6ms. SUMMARY03f00c4 conserve les mesures précédentes avec leur source et les limites. Référence plugin04 §§1–6,8,10 : aucune règle texte/vue/action secrète modifiée, voix adaptationD01. Aucun micro physique ni preuveInternet. Poursuivre05-08 : Players, paquets et revue visuelle finale.

### Livraison05-08 en cours

Les suites complètes **131 EditMode / 141 PlayMode** passent, XML contrôlés par root. Revue indépendante 05-REVIEW : trois constats clos sur 4c5de91. Les sondes vocales durcies prouvent callbacks réels, audiences, clavier et reset sur deux Players Mac. Treize scénarios de la campagne `234241Z-885963ae` passent, puis le cadrage QA de composition cinq rôles échoue après acceptation de la composition.

Root a repris Git/Unity et conservé/corrigé le helper QA en **2d3d0fd**. Paquets candidats Mac/Windows **20260927T034018Z-93c23df3** construits et vérifiés (source commune, archives, consentement/signature Mac). Aucun changement de mécanique de jeu. La relance graphique reste ouverte : replay précédent = `Host Player invitation deadline`, aucun rapport ; CUA confirme Mac verrouillé et demande un déverrouillage manuel. Le créateur a été sollicité ; aucun succès n’est supposé et aucun contournement n’est lancé.

Voir **05-08-PROGRESS.md** pour preuves, hashes et commandes exactes ; `docs/DEMO-VOCAL.md` pour les candidats. 05-UI-REVIEW et 05-VERIFICATION restent provisoires, 05-DELIVERY-REVIEW incomplet. Les sept recettes 05-HUMAN-UAT sont pending. Ne pas créer un SUMMARY de plan terminé ni cocher VOICE avant les sondes et revues restantes. Aucun Windows exécuté, micro humain, Internet ou avis esthétique présumé.

## Accumulated Context

### Decisions

- 2026-09-26, correction explicite du créateur : Sorcière = fenêtre Vie/Mort puis clic direct sur avatar admissible, aucune confirmation supplémentaire. Vie ne vise que la victime loup, Mort tout vivant admissible. Cette décision remplace l’ancien choix de confirmation de l’agent ; voir DECISION-SORCIERE-ACTION-DIRECTE.

- 2026-09-26 : les admissions réussies n'épuisent pas le quota de cinq échecs d'authentification par adresse en 30 secondes, pour accepter douze amis sous une même adresse NAT ; les commandes ont un budget distinct par pair.
- 2026-09-26 : le Player hôte continue le traitement réseau en arrière-plan ; les préférences UI du pilote QA sont isolées des préférences persistantes du joueur.
- 2026-09-26 : les snapshots révisés déterminent les avatars et sièges ; le regard distant est échantillonné depuis SeatedView à 10 Hz, identifié par la connexion hôte et interpolé selon le temps monotone plafonné.

- 2026-09-26 : exécution autonome des phases 2–5 expressément demandée ; ordre révisé, graphismes 01-04…06 reportés après5. Skill apple-design obligatoire pour toutes les interfaces. Voir AUTONOMY.md.

- 2026-09-25 : demande d’autonomie ; point d’arrêt proposé = démo Mac après 01-03. Revue intermédiaire de l’assise préparée sans interrompre cette tranche, avis créateur à recueillir sur la démo. Exécution séquentielle Codex dans ce checkout ; `workflow.use_worktrees=false` car le workflow GSD ne prend pas en charge l’isolation automatique des agents Codex. Sources artistiques préexistantes conservées.

Les décisions de cadrage figurent dans PROJECT.md ; les règles étudiées et leurs limites dans docs/REFERENCE-LOUPGAROU.md. Les décisions détaillées de phase 1 sont conservées dans `.planning/phases/01-prendre-place-autour-du-feu/01-CONTEXT.md` : reprendre ce document sans refaire les questions déjà traitées.

- Unity, Windows/macOS, parties privées de 6 à 12 amis, caméra à la première personne assise autour du feu sont confirmés ; Steam reste la destination ultérieure.
- Villageois, Loup-Garou, Voyante, Sorcière et Petite Fille sont retenus pour le premier jalon, avec le Capitaine. Preset de phase 3 livré ; compositions parmi les cinq types cadrées dans 04-CONTEXT sous délégation, à implémenter et éprouver.
- DA médiévale stylisée confirmée : personnages expressifs, feu chaleureux, village mystérieux. La première planche a reçu un retour positif explicite sur le personnage assis autour du feu. Un essai Blender des volumes et de la pose est produit ; les détails et assets définitifs restent à revoir.
- Le créateur veut des personnages, décors, objets et textures originaux créés dans Blender, avec sources conservées et itération sur ses retours. Voir docs/art/ASSET-WORKFLOW.md. Pas de modèles de pack ni de textures de banque dans le parcours retenu.
- Vocal des vivants ouvert jour/nuit par défaut, silence nocturne optionnel, morts à l'écoute des vivants avec vocal séparé, puis vocal commun en fin de partie ; secrets textuels.
- Référence du plugin préservée : pas de victoire à parité seule, pas de voix double du Capitaine, une potion maximum par tour de Sorcière, écoute pseudonyme de la Petite Fille sans noms ni votes réservés. Les anomalies ne sont pas automatiquement reproduites.
- GSD interactif, granularity standard, un plan à la fois, vérifications actives, pas de recherche ni d'avancement automatiques ; Astra high pour planification, Sol medium pour exécution et vérifications courantes.
- [Phase 02]: Unity Mono session certificates use verified BouncyCastle.Cryptography 2.7.0 fallback — CertificateRequest unsupported; DER PKCS12 private key and pinned SslStream passed two Player Mac proof
- [Phase 02]: Lobby authority and public presence live in LobbySession with main-thread Pump — Connection identities are assigned by the host and guests only receive bounded revisioned snapshots
- [Phase 03]: GameState.Revision reste interne ; vues et accusés ont une séquence propre au destinataire, comparée hors ServerNow.
- [Phase 03]: Les regards en attente revalident l’epoch public sous le writer TLS avant séquence et écriture.
- [Phase 03]: Un vote loup privé ne produit aucune vue chez un dormeur sans changement public. — GameView.Revision et GameWire comparent la projection autorisée hors ServerNow.
- [Phase 03]: Révoquer l’epoch des regards avant toute transition publique de permissions. — Le writer TLS abandonne une entrée retenue avant séquence et écriture, et le client refuse un ancien epoch.
- [Phase 03]: Garder l’invitation WW2 et porter le protocole de partie et de regards à la version 3. — Le format d’invitation sépare déjà son octet de format de l’octet du protocole.
- [Phase 03]: Passer le protocole de partie à la version 4 pour les bulletins publics et CaptainId ; conserver la structure WW2 de l'invitation.
- [Phase 03]: Incrémenter TurnId à chaque scrutin public pour qu'une intention différée de l'élection ne devienne pas un vote du village.
- [Phase 03]: Respecter les 3 secondes de transition finale nocturne avant l'aube ; conserver l'annonce de la cible seulement pour les loups autorisés.
- [Phase 03]: Succession avec continuation unique ClosedTurn ou InterruptedTurn ; scrutin expiré résolu à la reprise, nouvelle phase à pleine durée.
- [Phase 03]: Résultat reçu conservé après fermeture hôte ; interruption seulement avant verdict, GameId neuf et génération lifecycle au retour salon.
- [Phase 03]: Le chat utilise trois canaux projetés par destinataire et le protocole TLS version 6. — Empêcher contenus et métadonnées secrets chez les tiers, garder des pages bornées.
- [Phase 03]: Les IDs restent propres aux canaux et l’ordre des 100 messages visibles est propre au destinataire. — Aucun trou ni activité d’un canal secret ne traverse la frontière réseau.

### Pending Todos

Les essais procéduraux v01 et v02 ont été rejetés. Le GLB fourni sert désormais de base dans `art/blender/personnage-rig-v02/`, ouvert et sauvegardé dans Blender via MCP. Le mouvement tête/cou et la cinématique des membres ont été contrôlés. Les yeux ne sont pas séparés et les fortes flexions révèlent encore des étirements des vêtements ; ce rig reste un prototype.

Le brief `docs/art/VILLAGE-BRIEF.md` reprend les choix approuvés : place centrale intime, bancs adaptés aux 6–12 participants, pavés anciens, maisons à colombages, auberge et profondeur des ruelles. La lumière suit le cycle jour/nuit avec transitions progressives ; la vue assise stable à 360° montre le corps. La décision ultérieure de vote dans la scène ajoute un repère central pendant les actions admissibles. Le décor reste à créer ; les dimensions et implantations précises restent à concevoir. Les apparences spécifiques viendront plus tard ; le Chasseur reste hors du premier jalon.

### Blockers/Concerns

- 04-06 confidentialité livrée : 20 tests ciblés verts, matrice six audiences et TLS sept participants ; réponse réseau périmée bloquée après reset côté writer et client. Commits53b4af2/e25f79e, voir04-06-SUMMARY/04-PRIVACY-REVIEW. SECRET-02 vérifiée localement ; campagne complète et builds04-07 suivants.

- 04-05 présentation livrée : 21/21 tests ciblés, voile trois secondes interruptible, masquage immédiat, verdict reçu conservé hors ligne. Cinq probes du même build Mac181109Z-f66315ac passent (six/douze TLS, deux Players,100/125/150 %, petite fenêtre). Voir04-05-SUMMARY/04-PRESENTATION-REVIEW ; confidentialité transverse04-06 livrée ci-dessous.

- 04-03 Sorcière livrée et revue localement : 17/17 cas métier, 2/2 parcours TLS/scène dont deux potions concurrentes dans un même Pump, contrôles menus 10/10. Choix Vie/Mort puis premier clic, sans confirmation. Deux Players Mac prouvent le geste complet, la vie sur soi, le poison invité, Échap et le maintien sans coût, les secrets et l’aube ; captures 100/150 % et 960×540 inspectées. Build final 171241Z-6870ca77, archive SHA 5bcc373108fd06ebab272765f942d0a8e3027bc79ac75e08b68e9cb6cc922984. Voir 04-03-SUMMARY et 04-WITCH-REVIEW. Recette humaine et avis esthétique ouverts.

- Réexamen de reprise04-02 : la borne réseau trop basse des partenaires loups est corrigée dans `fab5622`. RED métier141931, puis GameStartTests18/18 (142130), compositionTLS4/4 (142141), doublon cohérent rejeté1/1 (142249). Lancement6=5Loups+1Villageois éprouvé par TLS, composition12=11Loups+1Villageois éprouvée par codec/projection. Voir addendum04-COMPOSITION-REVIEW et04-01-SUMMARY ; revue root du diff effectuée. Les builds antérieurs au correctif n'en bénéficient pas.

- Plans 01-01 à 01-03 : builds Mac et premier paquet Windows, personnage assis et cinq clips Generic, roundtrip Blender, cercle exact de 6 à 12, position optique stable, corps local et regard externe borné vérifiés par tests et captures. Les sources originales sont conservées.
- Contrôle UI natif Mac : F1 ouvre les réglages, Tab/Entrée sélectionnent 12 places, Échap ferme sans déplacement visible, Échap ouvre Pause et Entrée reprend. Essai souris natif interrompu par indisponibilité de fenêtre ; ne pas le présenter comme réussi. Recette souris/pavé tactile physiques, essai Windows réel, performance finale et avis artistique restent à recueillir.
- Preuve visuelle du regard reprise en 02-03 : deux Players, orientations tête/cou gauche/droite et caméra normale vers l’hôte. La lisibilité entre 6–12 personnes reste à éprouver.
- Le village, les moments lumineux et la recette complète restent aux plans 01-04 à 01-06, non démarrés. Le rendu des yeux fermés est différé.
- Phases 2–3 : réseau direct TLS, invitations et preset Villageois/Loups livrés ; cycle, votes et trois canaux textuels éprouvés localement. 03-06 relie deux vrais Players Mac à 4/10 sessions QA TLS, fournit builds Mac/Windows et notice, sans constituer six/douze humains, Windows exécuté ou Internet. Les rôles sont activés à mesure de leur livraison verticale en phase 4. La revue technique de phase 3 est close localement ; les recettes humaines restent ouvertes.
- Phase 02-02 : le Player Mac normal prouve menus, invitation expurgée, retry, perte d'hôte et présences à deux ; sockets réelles éprouvent six/douze et refus treize. Le clavier natif couvre Accueil→Rejoindre→Erreur→Retour. Le build Windows n'a pas été lancé ; LAN/Internet/NAT, autres gestes physiques et avis esthétique du créateur restent à éprouver.
- Phase 02-03 : siège local non zéro, mapping des places et vrais os tête/cou prouvés sur deux Players Mac ; captures gauche/droite et vue assise orientée vers l'hôte. Les corrections UI sont terminées : audit 22/24, deux derniers écarts fermés, LobbyMenuTests 10/10 et deux Players sur build 20260926T061301Z-dcfd587a. Les essais Windows réels, LAN/Internet/NAT, six/douze humains et revue artistique restent ouverts.
- Phase 4 : compositions, pouvoirs, potions, accès et présentation cadrés dans 04-CONTEXT, 04-PERMISSION-MATRIX et 04-UI-SPEC ; sept plans contrôlés, 04-01…07 livrés et vérifiés localement ;05 suivante. La cadence et les résultats privés ont une précision contrôlée dans 03-TIMING-ADDENDUM/CHECK.
- Phase 5 : droits vocaux, micro au geste, absence/refus, transport et preuves synthétiques cadrés dans 05-CONTEXT/TECHNICAL-NOTES/UI-SPEC ; mapping et plans après phase 4. La recette humaine mixte à 6 et 12 de phase 6 reste hors de cette tranche.

La liste complète des choix ouverts figure dans REQUIREMENTS.md. Ces décisions seront traitées avant les plans concernés ; elles ne constituent pas une architecture déjà approuvée.

## Deferred Items

Aucun jalon antérieur clôturé. Les autres rôles, les ressources artistiques définitives et la publication commerciale Steam sont hors de ce premier jalon, conformément aux exigences v2.

## Session Continuity

Last session: 2026-09-27
Stopped at: 05-08 paquets candidats prêts ; essais graphiques en attente du déverrouillage Mac
Resume file: .planning/phases/05-parler-ensemble-selon-son-tat-dans-la-partie/05-08-PROGRESS.md
Next action: Après déverrouillage du Mac, reprendre les sondes ciblées indiquées dans 05-08-PROGRESS, puis revues finales et livraison des phases 2–5 ; ne pas lancer phase 6. Référence plugin04 §§1–6,8,10 : préserver secrets, droits textuels et déconnexion ; voix ajout Unity selon05-CONTEXT. Vérifications : oracle indépendant, callback réel, puis TLS et permissions. DECISION-SORCIERE-ACTION-DIRECTE reste prioritaire. Aucun essai humain ni avis esthétique présumé.

### Retour artistique du 27 septembre — village habité par ses traces

Nouvelle implantation après rejet des maisons répétées : auberge, forge, boulangerie, drapier, grange, deux étals et puits, objets abandonnés sans PNJ. Ciel nuageux et horizon, plantation par enveloppes de feuillage. Sources Blender originales conservées ; personnage et jeu inchangés. Référence plugin04 §§1–2,5 et Apple Design appliqués ; revue réelle jour/nuit/6/12, UI100/150. Toitures trouées repérées puis corrigées, revue indépendante v4 close sans bloqueur visible. Mac083441Z-f05df062 / Windows083551Z-ccf9f4b0 ; détails dans docs/DEMO-VILLAGE.md et docs/art/VILLAGE-ITERATION-2026-09-27.md. L'approbation artistique,01-06,05-08 et phase6 restent ouvertes.

### Itération village dense — 27 septembre

Le créateur précise maisons mitoyennes, îlots compacts, deux ou trois passages vers la place, style cartoon ; ses deux photos sont des références d'organisation, sans copie du réalisme. Implantation v5 : trois ruelles, 41 raccords muraux mesurés, seconde rangée de toits et végétation hors passages. Mac085537Z-1e78d6e5 / Windows085801Z-89b03afa ; captures réelles v5 et vue d'ensemble QA, SeatRing1/1. Revue indépendante sans défaut bloquant visible sur les cinq vues inspectées. Référence plugin04 §§1–2,5 conservée, Apple Design appliqué aux repères et UI100/150 inspectée. Sources et limites dans docs/DEMO-VILLAGE.md. 01-06,05-08,phase6 et jugement esthétique restent ouverts.

### Itération artistique « ajoute de l'humain » — 27 septembre

Façades en biais/retrait et profondeurs variables, raccords mitoyens conservés ; pavés ébréchés et lézardés, reprises obliques et affaissements localisés. Sources Blender originales conservées. Mac092427Z-2667756b / Windows092523Z-70e57665, même SHA source9176a0a3 ; 48 captures réelles v7, UI100/150 et SeatRing1/1 final092634Z-145141a8. Revue indépendante architecture/sol sans défaut matériel restant. Référence plugin04 §§1–2,5 : visibilité, sièges, visée/clic et compteurs conservés. Apple Design : visages lisibles, styles système et texte100/150 inspectés. Voir docs/DEMO-VILLAGE.md. L'organisation globale reste quadrangulaire ; les écarts sont locaux aux propriétés. Pas d'approbation esthétique ni de clôture01-06/05-08.

### Sol aléatoire v9 — nouvelle itération demandée

V7 encore trop parfait selon le créateur. Deux passes générées et inspectées dans les Players v8/v9 : pose sans rangées, formes et tailles différentes, pièces scindées, joints, cassures et abrasion par zones. V9 graine2709202611, 6735 pièces de pierre, sources modifiables et versions antérieures conservées. Mac102210Z-4d3210cf / Windows102457Z-c12b389b, source67021f17 commune ; 48 captures finales v9, UI100/150, SeatRing1/1 final102537Z-06d6352f. Audit géométrique de cinq graines et répétition de la graine finale, sans inventer cinq revues visuelles. Revue indépendante sans défaut matériel visible sur quatre vues. Référence plugin04 §§1–2,5 : places fixes, visibilité privée et visée/clic préservées ; Apple Design §§14–17 : hiérarchie, silhouettes, styles système et texte100/150 contrôlés. Voir docs/DEMO-VILLAGE.md pour les limites. L'avis esthétique du créateur, 01-06 et 05-08 restent ouverts.

### V11 — autres conseils de sol appliqués

Le créateur demande aussi l'application des conseils au-delà du relief : trois parcours d'usure, familles anciennes/arrondies/réparation, terre dans les joints, mousse hors passages, palette et chanfreins plus retenus, nuances de matière originales à deux échelles. 6 816 pièces, 504 278 triangles de sol ; relief v10 conservé. Mac111918Z-500a4869 et Windows112148Z-dad2d2ac, source commune690f6046 ; SeatRing1/1, source Blender rouverte, 48 captures et UI100/150 inspectées. Revue indépendante sans défaut géométrique gênant sur trois vues ; relation usure/trajets encore discrète dans ces cadrages. Référence plugin04 §§1–2,5 : sièges, visibilité privée et ciblage conservés, vérifiés par périmètre du diff et test des places. Apple Design §§16–17 : hiérarchie et inspection en situation. Voir `docs/DEMO-VILLAGE.md` pour preuves et limites. Windows non exécuté physiquement, avis esthétique et01-06/05-08 ouverts.

### V13 — terre, herbe et relief perceptibles

Après retour du créateur sur v11, deux passes réelles v12/v13 : passages de terre dégarnis, touffes originales en volume, relief accentué hors des appuis et matière procédurale de terre. La première passe a été revue puis corrigée. V13 : 6 271 pierres, 62 touffes, source Blender rouverte, SeatRing1/1 (`131749Z-edddb85c`), captures6/12 et UI100/150 inspectées par root. Mac131622Z-c4b8ab99 / Windows131712Z-316b7881, source008848d0 commune. Référence plugin04 §§1–2,5 : places, visibilité et clic préservés ; diff et test du cercle contrôlés. Apple Design §§16–17 appliqués au contrôle en contexte et à la lisibilité. Terre et herbe visibles de jour ; centre du cercle encore plus plat, contours nocturnes marqués. Voir `docs/DEMO-VILLAGE.md`. Avis artistique,01-06/05-08 et essai Windows physique ouverts.


## Ciel et arrière-fond — v14 à v16, 27 septembre

Après retour du créateur, quatre façades prolongent les rues et trois couches de relief boisé remplacent les formes isolées au loin. Trois passes du ciel capturées ; finale v16 avec volumes unifiés et palette mesurée. Sources Blender originales conservées, audit des trois ruelles et du plan lointain passé. Paquets Mac/Windows `20260927T133354Z-cbb512d1`, source `aab0082a` commune ; captures `village-preview-v16`. Root a inspecté jour/nuit/aube et UI100/150. Référence plugin04 §§1–2,5 : ciel public indépendant des masques privés, places/clic conservés ; diff et transitions contrôlés. Apple Design §§14,16–17 appliqués à la retenue et à la vérification en contexte. Les nuages restent simples ; avis artistique et01-06/05-08 ouverts. Voir `docs/DEMO-VILLAGE.md` pour preuves, tests et limites.


## Nuages v17 — 27 septembre

Quatre formes originales Blender exportées en atlas normales/couverture, intégrées au ciel public. Après correction des trous puis des volumes trop détachés, vrais Players jour/nuit/aube et UI100/150 inspectés. Mac/Windows `20260927T140655Z-7acb4b8e`, source `a10de485`, atlas audité ; 4/4 EditMode puis 2/2 PlayMode lumière verts (détails des révisions dans `docs/DEMO-VILLAGE.md`). Référence plugin04 §§1–2,5 : permissions privées, sièges et ciblage conservés, vérification par diff et tests lumineux. Apple Design §§14,16–17 : retenue, hiérarchie, contrôle dans le Player. Formes statiques encore sculpturales ; avis artistique et essais humains ouverts. Aucun changement du village/sol ni migration HDRP/ray tracing. 01-06/05-08 restent ouverts.


## V18 — nuages mobiles et clarification Apple Design

Nuages animés par dérive continue, groupes de vitesses différentes ; captures jour/nuit à vitesse réelle dans `artifacts/art/village-preview-v18/` (12 secondes, 121 images chacune). Comparaison des extrémités : mouvement visible, toits et lune fixes. Référence plugin04 §§1–2,5 préservée par le périmètre shader/QA, sans modification des permissions ni du ciblage. Voir `docs/DEMO-VILLAGE.md` pour les builds et limites. Le créateur précise qu'Apple Design concerne uniquement les interfaces/écritures, jamais le game design ou la DA 3D ; `AGENTS.md` corrigé pour tous les agents. 01-06/05-08 et avis esthétique restent ouverts.


## Feu v19 — essai animé

Flammes originales en séquence Blender, quatre systèmes de particules, bûches moins brillantes et lumière doucement variable. Deux passes Player ; finale Mac/Windows `20260927T151417Z-1e917e97`, source `dafe607b`. Captures `artifacts/art/village-preview-v19-final/`, vidéos jour/nuit de 20 secondes (201 images à 10 Hz, horodatages réels), trois angles QA exploitables et vue assise contrôlés (la quatrième vue QA est masquée par un banc/avatar). Plus aucun ancien cône visible, quatre systèmes, aucun collider ; 2/2 tests lumière verts sur la première passe. Référence plugin04 §§1–2,5 : visibilité privée et clic préservés, effet public sans dépendance aux rôles. Apple Design ne concerne pas cet effet. Voir `docs/art/FIRE-V19.md`. Pierres et formes des bûches encore simples, base lumineuse forte ; avis esthétique ouvert, Windows non essayé physiquement,01-06/05-08 ouverts.


## Foyer v20 — référence jqarlsson

V19 rejeté, reprise du foyer complet après accord du créateur : cinq bûches originales Blender inclinées et espacées, pierres adoucies, charbon, fissures incandescentes, double déformation des flammes et lumière relevée/adoucie. Première passe trop fermée corrigée après capture. Builds Mac/Windows `20260927T153639Z-d3918804`, source `a5e1cac92391738bf1f66b83d8e4c2b19a2128da8f855e305e2eb37ed2900c9c`, captures `village-preview-v20-final`. Référence plugin04 §§1–2,5 : effet public sans collider, siège/permissions/ciblage conservés. Deux tests lumière passent sur la première passe (`20260927T153504Z-101af22d`), puis corrections visuelles uniquement. Apple Design hors périmètre 3D. Voir `docs/art/FIRE-V20.md`. Pas d'équivalence artistique à la référence ni d'approbation présumée ; les ombres ponctuelles animées de la référence restent absentes. Windows non exécuté physiquement,01-06/05-08 ouverts.


## HUD discret — intégration du 28 septembre

Autorisation autonome consignée dans `DECISION-HUD-DISCRET-2026-09-28.md`. Scène dominante, chat/événements bas gauche, commandes privées, carte et phase compactes, potions directes, noms/compteurs, apparences locales maire/loups. Le grand écran de résultat et les menus volontaires restent disponibles. `/couple` reconnu mais indisponible, sans repli public ; aucun nouveau rôle ajouté.

Référence permanente : `docs/REFERENCE-LOUPGAROU.md` → référence04 §§1–5, référence01 Votes/Capitaine et référence02 Voyante/Sorcière ; permissions et mécaniques conservées par les projections existantes. Apple Design appliqué aux interfaces et typographie, inspection réelle à 100/150 % et 960×540. Trois itérations Player, trois parcours v03 passés avec six sessions TLS, EditMode138/138 et PlayMode final144/144 (`20260928T084003Z-52daa993`). Builds Mac/Windows `20260928T083530Z-654be410` et film complet115s, issue Village/convergence des participants. Voir `docs/DEMO-HUD.md` et `docs/art/HUD-INTEGRATION-2026-09-28.md`.

Limites : cartes à pictogrammes et skins encore provisoires ; aide secondaire de saisie tronquée à150 % pendant le choix de potion ; sélecteur de succession nocturne sans capture dédiée. Windows compilé mais non joué physiquement. Pas d'approbation esthétique présumée, de clôture01-06/05-08 ni de lancement phase6.

## Correction demandée après livraison HUD — 28 septembre

Le créateur juge le rendu fonctionnel mais très éloigné de la maquette. L’obligation Apple Design est retirée de toutes les consignes et annulée dans les documents historiques pour tout agent/sous-agent. La prochaine passe visuelle doit partir des maquettes validées et comparer réellement leur apparence au Player. Cette correction documentaire ne modifie pas le jeu. Voir `DECISION-REFERENCE-VISUELLE-2026-09-28.md`.

## Correction visuelle HUD livrée localement — 28 septembre

V05 : cartes et potions illustrées, cadres fins, texte régulier, chat allégé, compteurs et chevrons distincts. Références fonctionnelles inchangées : référence04 §§1–5 et référence02 Sorcière ; sélection puis clic direct, permissions privées conservées. Builds Mac/Windows `20260928T092627Z-cd20ba83`, trois parcours Player Mac passés, captures réelles100/150 % et petite fenêtre. PlayMode143/144 puis correction de l'attente de taille typographique et huit tests de démarrage réussis ; détails et preuves dans `docs/art/HUD-CORRECTION-MAQUETTE-2026-09-28.md`. Avis esthétique attendu ; Windows compilé seulement. Aucune clôture de phase supplémentaire.

## Assise vivante — essai local du 28 septembre

Autorisation autonome après proposition d’un personnage mieux assis et animé. Source Blender précédente conservée ; nouvelle source `art/blender/seated-life-v01/character-seated-life.blend`. Appuis corrigés, Idle36s bouclé, phases/vitesses distinctes, regard amorti. Référence04 §§1–2 et§5 : masques privés et siège fixe conservés. Tests SeatedLife2/2 puis Gaze9/9 passés. Build Mac `20260928T095720Z-2794a1c7`, film réel36s `artifacts/art/seated-life-v01/player-final/personnage-vivant.mp4`, détails `docs/art/SEATED-LIFE-2026-09-28.md`. Fenêtre de revue artistique ouverte : pas encore de visage animé ni gestes vocaux, pas de nouvelle clôture de phase.

## Retour assise et passe v02

La v01 est rejetée comme encore mal assise/peu propre. V02 abaisse et rétrécit le banc, recule et abaisse le bassin, détend le buste vers le dossier. Référence04 §5 conservée (siège fixe, rotation). Tests SeatedLife2/2 ; vrai profil Unity inspecté. Démo Mac `20260928T113322Z-e09fcce2` ; détails `docs/art/SEATED-LIFE-V02.md`. Avis esthétique toujours ouvert.

## Prototype debout demandé — 28 septembre

Le créateur préfère une station debout à l'assise v02 et autorise tête/buste accompagnant le regard, petits pas et posture vivante. Prototype hors ligne distinct livré : Blender `standing-life-v01`, appuis procéduraux Unity, caméra debout. Référence04 §5 : ancre logique fixe ; §§1–2 : aucun changement de permissions privées. Trois tests PlayMode réussis, film réel36s, build Mac Apple Silicon `20260928T120020Z-2001bd73`. Voir `docs/art/STANDING-LIFE-2026-09-28.md`. Regard des avatars de démonstration scénarisé ; pas encore de conversion multijoueur. Avis esthétique attendu, aucune phase supplémentaire clôturée.

## Bras et rotations debout v02 — 28 septembre

Après recherche approuvée, le créateur autorise la correction des bras rigides et des pas mécaniques. V02 ajoute posture relâchée/asymétrique, variations de repos et quatre clips Blender de rotation avec préparation du bassin et réaction des bras. Référence04 §§1–2,5 : station fixe et confidentialité conservées ; adaptation visuelle Unity hors ligne. Cinq tests PlayMode finaux réussis, film réel36s et avant/après ; build Mac Apple Silicon `20260928T122634Z-76926c8f`, ZIP `artifacts/release/standing-demo-mac-v02/Demo-personnages-debout-v02-Mac.zip`. Détails `docs/art/STANDING-LIFE-V02.md`. Avis esthétique ouvert, pas de nouvelle conversion multijoueur ou clôture de phase.

## Correction retour brusque debout v03 — 28 septembre

Retour créateur : pose qui revient en arrière en fin de virage. Cause prouvée dans trois images et le CSV v02 : dernier échantillon de lacet JSON avec signe Blender au lieu d'Unity. Exporteur et quatre valeurs corrigés ; garde d'import et régression image par image ajoutés. Six tests PlayMode réussis ; film Player36s sans le saut reproduit. Build Mac Apple Silicon `20260928T124023Z-61d51ed1`, ZIP v03 ; voir `docs/art/STANDING-LIFE-V03.md`. Référence04 §§1–2,5 préservée (ancre fixe, confidentialité), aucune nouvelle mécanique ni clôture de phase.


## 28 septembre — parole et gestes v01

Demande autonome du créateur : bouche liée à la voix et gestes pointer/oui/non. Les avatars réseau sont désormais debout (mouvements v03 conservés), commandes P/Y/N hors chat/menu, aucune action de vote. Voix dérivée uniquement des blocs autorisés réellement lus, arrêt sur coupure/permissions. Référence plugin : chapitre04 §§1–2,5–6,8 ; adaptations Unity explicitement distinguées. Voir `docs/art/AVATAR-SOCIAL-V01.md` pour source Blender, contrôles, preuves et limites. Bouche du maillage fourni encore fermée : déformation discrète de lèvre/menton, pas phonèmes ni cavité réaliste. Aucune approbation artistique ou essai humain micro/Internet/Windows supposé.

## 28 septembre — bouche réellement ouverte, reprise v02

Le créateur rejette la déformation fermée v01 et autorise un remodelage Blender avec cavité/dents/langue. Il rejette ensuite explicitement le premier candidat v02 (ouverture trop grande, dentition artificielle). Une reprise plus discrète est présentée : lèvres raccordées, ouverture11mm, couronnes jointives, cavité volumétrique avec langue entraînée par la mâchoire. Source et preuve Player dans `docs/art/ARTICULATED-MOUTH-V02.md`. Référence04 §§1–2,5,8 : permissions/visibilité conservées ; adaptation visuelle Unity. Deux contrôles géométriques passent sur le dernier asset ; la vidéo et le buildMac sont des candidats de revue, **pas une approbation esthétique**. Aucun phonème ni nouvelle recette humaine validée.

## 28 septembre — reprise faciale v03 dans Blender

La seconde présentation v02 est également rejetée. Après recherche, le créateur autorise une reconstruction locale des lèvres depuis le visage original fermé, avec revue Blender avant nouvelle intégration. Source `art/blender/face-retopology-v03/character-face-v03.blend`, poses neutre/ouverture/A/O/M, cavité/dents/gencives/langue et couleur reprojetée. Contrôles argile et texturés face/trois-quarts ; pli des commissures en O encore marqué. Voir `docs/art/FACE-RETOPOLOGY-V03.md`. Aucun fichier Unity remplacé dans cette passe ; avis esthétique attendu. Référence04 §§1–2,5,8 préservée, aucune phase ni recette humaine supplémentaire clôturée.

## 28 septembre — correction faciale v04

Le créateur demande de réparer le candidat v03. Transport des joues sur le volume original, correction du sourire résiduel dans O et levée spatiale de la lèvre supérieure remplacent les déformations responsables du pli. Contrôle des quatre poses à cinq poids : aucune inversion frontale des faces cutanées ; pose neutre, nez et corps conservés. Source et preuves : `docs/art/FACE-RETOPOLOGY-V04.md`. Toujours une revue Blender, aucun remplacement Unity, aucune validation esthétique présumée. Référence04 §§1–2,5,8 inchangée.

### Reprise suivante — intégration autorisée

Après présentation, le créateur trouve le candidat « pas mal » et autorise son essai dans le jeu. V04 intégré au prefab debout : six matériaux, atlas dédié, `MouthOpen` sur l’enveloppe vocale existante. A/O/M restent disponibles sans analyse phonétique. Langue intérieure ajustée après échec de visibilité, puis trois tests buccaux réussis ; neuf autres contrôles voix/gestes/posture passent dans la recette groupée. Voir `docs/art/FACE-RETOPOLOGY-V04.md`. Ancien FBX conservé, aucune phase supplémentaire clôturée.

Player final Mac `20260928T205140Z-823ce779`, ZIP `artifacts/release/face-v04-mac/Loup-Garou-visage-v04-Mac.zip`. Import des normales de blendshapes corrigé après défaut observé dans le premier Player. Vidéo réelle 24 s dans `artifacts/art/face-retopology-v04/player-final/`, repos/ouverture/trois-quarts inspectés. Voix enregistrée seulement, avis esthétique Unity attendu.

## Essai autonome de groupe — 28 septembre

Sur demande du créateur, démo distincte avec six avatars, trois voix synthétiques locales, six répliques, regards/gestes/petits pas et caméra automatique. Boucle 33 s, sans micro ni réseau. Build `20260928T210819Z-84997723`, ZIP `artifacts/release/social-crowd-v01-mac/Demo-six-personnages-Mac.zip`. Voir `docs/art/SOCIAL-CROWD-DEMO-V01.md`. Activée seulement par `WEREWOLF_SOCIAL_DEMO`, aucune nouvelle mécanique ni clôture de phase. Référence04 §§1–2,5,8 préservée.

### Essai social jouable — 28 septembre, suite
- Le créateur précise : incarner un personnage, micro et gestes, rotation sur place uniquement ; cinq interlocuteurs scénarisés.
- Démo Mac isolée livrée : build `20260928T212429Z-e6e9e6b3`, voir `docs/art/SOCIAL-PLAYABLE-DEMO-V01.md`. Caméra à hauteur des yeux corrigée, contrôle conservé pendant les répliques, micro local, P/Y/N et M.
- Test PlayMode ciblé passé ; vue réelle et pointage inspectés, micro démarré. Qualité vocale humaine à apprécier. Ref04 §§1–2,5,8 conservée ; aucune modification des règles ou droits du jeu normal.

### Deux parties filmées — 29 septembre
- Demande : parties complètes POV Loup-Garou et Sorcière. Livrées dans `docs/DEMO-PARTIES-ROLES.md`, vidéos `artifacts/art/role-movies-v01/wolf-final/partie-complete.mp4` et `witch-retry/partie-complete.mp4` (~2 min chacune).
- Six participants locaux TLS, horloge QA accélérée, sans audio. Résultats Passed et convergence des six ; captures vote/potions/résultat inspectées. Sources normales de règles et projections privées utilisées (ref01 §§2–5, ref02 Sorcière, ref03 §2, ref04 §§1–5).
- Les captures initiales échouées pendant verrouillage du Mac ne sont pas livrées. Aucune modification des règles ou des délais TLS pour masquer l'incident.


## Complément autonome — audio v02, 30 septembre 2026

Livraison technique et graphique des réglages, voir `docs/art/AUDIO-V02.md` :35 sons synthétisés,17 tests audio/menu passés, builds Mac/Windows vérifiés, Player Mac contrôlé100/150%. Référence plugin04 §§1–5,8,10 préservée ; aucune validation humaine sonore, Windows exécuté ou recette Internet nouvelle. Les phases et recettes encore ouvertes restent ouvertes.
