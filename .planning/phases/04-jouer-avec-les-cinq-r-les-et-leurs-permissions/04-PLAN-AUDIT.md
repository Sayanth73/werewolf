> **Décision prioritaire du 28 septembre 2026 :** obligation Apple Design retirée pour tous les agents. Les mentions de ce skill ci-dessous sont historiques et ne doivent plus être exécutées. Les maquettes validées priment sur les anciens choix de style ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.

# Phase 04 — Audit de couverture et contrat d'exécution

**Mise à jour prioritaire du créateur, 26 septembre :** `.planning/DECISION-SORCIERE-ACTION-DIRECTE.md` remplace les mentions historiques de confirmation de potion ci-dessous. Le parcours exigé est Vie/Mort puis premier clic direct, sans dialogue supplémentaire. Les anciens PASS ne vérifient pas ce nouveau parcours ; ses tests et rendus seront contrôlés dans 04-03/05/07.

**Statut :** planification contrôlée PASS après corrections et contre-vérification ciblée ; voir 04-PLAN-CHECK.md. Aucun code, test Unity, build ou recette humaine exécuté pendant cette rédaction. Base de mapping : 4970b5d, chat final663e61c/a3e427e, état documentaire88ddb90. Livraison03-06 encore en cours au moment de rédiger ; elle est une précondition d'exécution, avec remapping explicite en04-07.

## Sources et arbitrages

AGENTS, AUTONOMY, PROJECT, STATE, ROADMAP, REQUIREMENTS et config lus ; historique03-04/05 et cadence03-TIMING relient la continuation existante au contrat04. 04-CONTEXT, PERMISSION-MATRIX et UI-SPEC/UI-CHECK priment sur les propositions plus anciennes de FIVE-ROLE-RULES. Source fonctionnelle plugin épinglée8af24d1be5ae912a33c4508a68acf2b10d46928d ; aucune copie Java/asset. Découverte niveau0 : extension des modèles, horloge/random, commandes, projections, codecs, TLS et UGUI existants ; aucune nouvelle bibliothèque ni API externe. Recherche automatique désactivée : pas de RESEARCH/VALIDATION attendu dans ce workflow, mais validation comportementale obligatoire dans chaque tâche. Aucun graphe activé ni skill local de dépôt découvert. Le skill apple-design a été lu et figure dans chaque plan et tâche UI.

Les nouvelles signatures sont des **contrats à créer**, séparées des interfaces existantes dans chaque plan. GameComposition stocke cinq compteurs immuables ; les rôles sont Villager1/Wolf2/Seer3/Witch4/LittleGirl5. Les presets et compteurs sont visibles dès04-01 mais le lancement vérifie SupportedRoles : Villager/Wolf en04-01, ajoutSeer04-02, Witch04-03, LittleGirl04-04. Le preset FiveRoles devient réellement lançable en04-04 ; aucun pouvoir simulé ni bouton mensonger. Les passages temporaires ne réduisent pas le livrable final.

SeerLastResult conserve seulement TargetId/Role/NightNumber dans la vue personnelle ; WitchView contient victime/ressources/action autorisée pour sa seule propriétaire. CommandResult.Error porte un refus ciblé à son acteur. MurmurEntry est une forme wire distincte Alias/Text/Order, sans AuthorId/MessageId source. Les choix techniques sont délégués, pas de nouvelles décisions du créateur. L'historique Murmures est purgé à révocation, option explicitement permise par D-03 ; le mapping alias reste stable jusqu'au nouveau GameId.

## Couverture multisource

COVERED signifie tâche spécifiée, pas implémentation validée.

| SOURCE | ID | Obligation | Plan/tâche | Statut |
|---|---|---|---|---|
| GOAL | phase04 | Groupe choisit cinq types, utilise pouvoirs sans secrets tiers | 01–07 | COVERED |
| GOAL | succès1 | Composition optionnelle, valide et expliquée | 01.1–3,04.2,07.1 | COVERED |
| GOAL | succès2 | Voyante privée, autre vivant, aucune révélation automatique | 02.1–3 | COVERED |
| GOAL | succès3 | Deux potions uniques, une par nuit, abstention/délais | 03.1–3 | COVERED |
| GOAL | succès4 | Petite Fille anonyme et droits révoqués | 04.1–3,06.1–2 | COVERED |
| GOAL | succès5 | Vue autorisée, aucun son/animation/indicateur secret | 02.2,03.2,05.1–3,06.1–2 | COVERED |
| REQ | LOBBY-05 | Effectifs parmi cinq types, règles et lancement hôte | 01,04.2,06,07 | COVERED |
| REQ | ROLE-03 | Consultation Voyante | 02,06,07 | COVERED |
| REQ | ROLE-04 | Pouvoirs Sorcière | 03,06,07 | COVERED |
| REQ | ROLE-05 | Espionnage textuel Petite Fille | 04,06,07 | COVERED |
| REQ | TEXT-02 | Lecture/écriture distinctes et révocations | 04,06,07 | COVERED |
| REQ | SCENE-02 | Visibilité rôle/phase/état | 02,03,05,06,07 | COVERED |
| REQ | SECRET-02 | Pas d'effets secrets vers non autorisés | 02–07 | COVERED |
| CONTEXT | D-01.a | Total6–12, ≥1loup/Village, spéciaux0–1, sans obligation des cinq | 01.1–3 | COVERED |
| CONTEXT | D-01.b | Presets2loups6–8/3pour9–12, tousspéciaux1, preset ancien | 01.2–3,04.2,07.1 | COVERED |
| CONTEXT | D-01.c | Custom inchangé sur roster ; preset ajuste ; snapshot et gel | 01.2–3 | COVERED |
| CONTEXT | D-02.a | Seer15→Wolves30→Witch30, transitions3dont finale, skips absent/mort | 02.2–3,03.2–3,06.3 | COVERED |
| CONTEXT | D-02.b | Voyante autre vivant, une/nuit, même cible autre nuit, délai | 02.1–3 | COVERED |
| CONTEXT | D-02.c | Fin immédiate succès/potion/passer ; refus/annulation restent ouverts | 02.2–3,03.2–3 | COVERED |
| CONTEXT | D-02.d | Potions lifetime, ≤1/nuit, soi et Sorcière condamnée autorisés | 03.1–3 | COVERED |
| CONTEXT | D-02.e | Victime privée même vie épuisée, tour même zéro ressource | 03.2–3 | COVERED |
| CONTEXT | D-02.f | Vraie attaque pourvie ; poison déjàcondamné refuse sanscoût ; concurrence | 03.2–3 | COVERED |
| CONTEXT | D-02.g | Dawn atomique, une mort/cible, Draw après dernières morts, pas protection | 03.2–3,06.3,07.1 | COVERED |
| CONTEXT | D-02.h | Succession unique, mêmeNightNumber/délai/ressources/action/résultat ; suspend | 02.2–3,03.2–3,06.3 | COVERED |
| CONTEXT | D-02.i | Expiration/retrait avanceunefois ; prochaine phase pleine durée à reprise | 02.2–3,03.2–3,06.3 | COVERED |
| CONTEXT | D-03.a | LireLoups pendantWolves, jamaisécrire/voiravatare/votes/compteurs | 04.1–3,05,06 | COVERED |
| CONTEXT | D-03.b | Anonyme AVANT bytes ; aucun ID réel/source/siège/nom/cible | 04.1–3,06.1–2 | COVERED |
| CONTEXT | D-03.c | Aliases1…11 uniques stables/GameId, tirage secret indépendant ; texte libre | 04.2–3 | COVERED |
| CONTEXT | D-03.d | Révocation àchaque envoi/transition/mort ; aucunrattrapagebrut | 04.2–3,06.2 | COVERED |
| CONTEXT | D-04.a | Day tous voientvivants ; Night sommeil sauf rôleactif ; morts/Girl sansvision | 02.2,03.2,05.1–2,06.1 | COVERED |
| CONTEXT | D-04.b | Masque réel, anglesfiltréshôte, queuespurge, repriseneutre | 02.2–3,03.2,05.2,06.2 | COVERED |
| CONTEXT | D-04.c | Aucun auteur/cible viaeffet/son/geste/skin/indicateur/saisie | 04.2,05.2,06.1–2 | COVERED |
| CONTEXT | D-04.d | Fondu3interruptible,permissionimmédiate,ReducedMotion,aucuneextensiontour | 05.1–3 | COVERED |
| CONTEXT | D-04.e | LocalBody personnel et caméra fixe indépendante tête, même mort | 05.2–3 | COVERED |
| CONTEXT | D-05.a | apple-design,tokens,clavier,focus,contraste,taille100/125/150 | 01.2–3,02.2–3,03.2–3,04.2,05,07.2–3 | COVERED |
| CONTEXT | D-05.b | Listes/retoursprivés,confirmationpotion/annulation,sansoptimisme | 02.2–3,03.2–3 | COVERED |
| CONTEXT | D-05.c | Dernier résultatVoyante avec nuitorigine, aprèsmort, remplacement/reset | 02.2–3,05.3,06.1–3 | COVERED |
| CONTEXT | D-05.d | MurmuresLectureseule,sansextraitinterdit,cartes pédagogiques | 02.2,03.2,04.2,05.2 | COVERED |
| CONTEXT | D-06.a | Presets/custom/hostonly/distribution6…12 | 01.1–3,07.1 | COVERED |
| CONTEXT | D-06.b | Sixaudiencesbytes snapshots+events, transitions/mort | 02.3,03.3,04.3,06.1–3 | COVERED |
| CONTEXT | D-06.c | Invalides/deadlinebeforeTick/dedup/concurrence/potions/self/abstention | 02.3,03.3,06.2–3 | COVERED |
| CONTEXT | D-06.d | Successionacteurdisparu,finimmédiate,zéropotions,résultatlisible | 02.3,03.3,05.3,06.3 | COVERED |
| CONTEXT | D-06.e | Réseaucinqrôles,2Playersdifférentsdroits,capturespreuveshonnêtes | 07.1–3 | COVERED |
| RESEARCH | absence04 | Research automatique désactivée ; aucun package nouveau | Tous, règles communes | COVERED — aucun item absent |
| RESEARCH | FIVE-ROLE RULE01–04/06–07/10/12/15 | Distribution,pouvoirs,murmures,aube,succession,victoire,bytes | 01–04,06–07 | COVERED |
| RESEARCH | RULE05/08–09/11/13 | Préserver loups/capitaine/votes/retrait/hostloss acquis03 | 06.2–3,07.1–3 | COVERED |
| RESEARCH | timing03 | Intervallefinal3,fenêtresprivées,PreDay,journalpersonnel | 02.2–3,03.2–3,05.2 | COVERED |
| UI | 04-UI-SPEC | Copie exacte,presets,total,cartes,choix/potion,murmures,focus,tailles | 01–05,07.2–3 | COVERED |
| MATRIX | six audiences | DeadCaptain liste seule ; ScenePeriod conservé ; aucune action Failed | 02.2,03.2,04.2,05.3,06.1–3 | COVERED |
| MATRIX | terminal | Commun seulResult ; dernier verdict aprèsHostClosed ; reset/rematch | 04.3,05.3,06.2,07 | COVERED |
| NEGATIVE | payload | identité source/texte/compteurs/cursors/angles/erreurs interdits | 04.1–3,06.1–2 | COVERED |
| NEGATIVE | writer | révocation serveur souswriter+purgeclient,history100/rafales/bornes | 04.3,06.2 | COVERED |
| DELIVERY | provenance | no new package ; protocole/version/borne/WW2 symétriques ; .meta | 01–04,06.2 | COVERED |
| DELIVERY | probes | vrai moteur,source finale,Mac+Windows,mêmehash,canaris avantdisque | 07.1–3 | COVERED |

Exclusions explicites et non lacunes : RULE14/vocal et options silence→phase5 ; rôles autres que les cinq, transformations et exceptions plugin associées→hors jalon ; village/ciel/rig/yeux→01-04…06 après5 ; essai12humains/Windowsruntime/Internet/artistique→recettes ouvertes et phase6. Le tableau de vivants par rôle du plugin n'est pas une nouvelle obligation de cette phase : le contrat approuvé exige composition publique de salon, révélations publiques à la mort et verdict existants. Les propositions anciennes « pseudo stable par tour » et absence de presets sont remplacées par D-01/D-03 (stable par partie et presets fixés).

## Dépendances et budget

Toutes les vagues sont séquentielles conformément au dépôt et aux fichiers partagés ; aucune exécution Unity concurrente. Dépendance externe03-06 satisfaite par gate orchestrateur avant04-01, pas par un identifiant de plan d'autre phase dans depends_on.

| Plan/vague | Tâche | Needs | Creates | Checkpoint |
|---|---|---|---|---|
| 01/1 | 1 | API03livrée | Contrats+RED composition | non |
| 01/1 | 2 | 01.1 | Édition/publication/lancement effectifs | non |
| 01/1 | 3 | 01.2 | Frontières roster/custom/clavier vérifiées | non |
| 02/2 | 1 | 01 | Contrats/RED unitaire consultation | non |
| 02/2 | 2 | 02.1 | Voyante UI→TLS complète avec succession | non |
| 02/2 | 3 | 02.2 | Délais/résultat/queues testés | non |
| 03/3 | 1 | 02 | Contrats/RED unitaire sauvetage | non |
| 03/3 | 2 | 03.1 | Sorcière UI→TLS complète+aube atomique | non |
| 03/3 | 3 | 03.2 | Ressources longues/concurrence/reprise | non |
| 04/4 | 1 | 03 | DTO anonyme/RED projection et codec | non |
| 04/4 | 2 | 04.1 | Murmures+cinquième rôle réellementjouable | non |
| 04/4 | 3 | 04.2 | Corrélations/révocations/charge testées | non |
| 05/5 | 1 | 04 | Contrats rendus/focus | non |
| 05/5 | 2 | 05.1 | Fondu/accessibilité multiétats | non |
| 05/5 | 3 | 05.2 | Interruption/caméra/retour vérifiés | non |
| 06/6 | 1 | 05 | Matrice bytes6audiences | non |
| 06/6 | 2 | 06.1 | Races writer/codec/replay consolidées | non |
| 06/6 | 3 | 06.2 | Reprise sixaudiences consolidée | non |
| 07/7 | 1 | 06+APIs03-06réelles | E2E6/12étendu | non |
| 07/7 | 2 | 07.1 | Probe/capturespréexpurgées | non |
| 07/7 | 3 | productionfinale | Suites/builds/probes/notice/recettesouvertes | non |

Plans01–04 : trois lots, contrats/test puis parcours complet puis frontières ; cible contextuelle10–15% +20–25% +10–15%, plafond~50%. Chaque tâche modifie au plus cinq fichiers de production logiques ; les tâches 02.2, 03.2 et 04.2 ajoutent en plus leur fixture réseau. Les .meta accompagnent les nouveaux fichiers. Plans05–06 : présentations/matrice communes, cible35–45%. Plan07 : fixtures déjà livrées et preuves, cible40–50%. Les longues listes de fichiers par plan reflètent les mêmes fichiers revisités entre les trois tâches, pas trois nouveaux sous-systèmes. Tous les pouvoirs sont corrects avant leur activation dans leur propre plan ;06 ne reporte aucune logique indispensable.

## Vérification Nyquist et livraison

Chaque tâche contient automated, behavior, acceptance_criteria, read_first, done. Tests ciblés créés dans la première tâche du même plan, avec contrats compilables et .meta ; aucune commande n'est déclarée verte avant exécution. RED = assertion métier fraîche ; pas erreurcompilation/presence/reflection/timeout ; un comportement déjà livré conserve la mentionGREEN.

Les suites ciblées utilisent run_tests.py et leurs noms de fixture précis. Les étapes de lancement Unity ont un coût fixe : chaque scénario est borné et les fixtures lourdes sont séparables, sans promesse artificielle d'une durée complète inférieure à60s ; un processus en cours est suivi sans attendre silencieusement. La suite complète n'est lancée qu'une fois quand code+revues sont figés, puis buildall et probes sur les bins finaux. Les preuves dynamiques portent des run IDs dans artifacts ; aucune capture non expurgée ni dump privé n'est committé.

Aucune approbation humaine requise pour les choix courants déjà délégués. Les recettes esthétiques/physiques absentes restent human_needed sans bloquer la tranche autorisée. Aucun achat, service public, compte ou abonnement. Aucun code de phase04 n'est exécuté au stade de cette planification.

## Contrôle structurel réalisé

Le 26 septembre 2026, les sept fichiers passent `gsd-sdk query frontmatter.validate --schema plan` et `gsd-sdk query verify.plan-structure` : valid=true, aucune erreur ni avertissement, trois tâches par plan. Un contrôle complémentaire compte 21 tâches, vérifie leurs sept champs opérationnels, les sept exigences exactes, les blocs threat_model et l'obligation apple-design ; les cinq fichiers de production au plus sont séparés des fixtures de test dans le budget. Ce contrôle documentaire ne remplace ni gsd-plan-checker, ni exécution des tests, ni revue des livrables03-06. Les plans sont laissés non committés pour la revue et le commit ciblé de l'orchestrateur.

## Corrections du contrôle indépendant

Le premier passage a trouvé un blocage de séquençage commun à 04-02/03/04 : leurs tests RED exigeaient un lancement TLS d’un rôle encore volontairement interdit par SupportedRoles, et parfois une UI absente. L’orchestrateur a déplacé ces RED vers GameRules/GameChat/projection avec une fixture interne clairement identifiée et des contrats compilables. Les tests UGUI/TLS complets sont créés dans la tâche 2 après livraison et activation du rôle. Aucun bypass de production, fausse preuve réseau ou réduction de périmètre n’est autorisé. Les blocs fichiers, critères, vérifications et règles communes sont alignés.

Le warning 04-07.3 est corrigé : le bloc automated contient aussi le probe réel sur le Player final et build.py --verify-artifacts, avec chemins exacts à résoudre depuis le rapport de build. Ces chemins ne sont pas des valeurs devinées. Contre-vérification indépendante PASS le 26 septembre 2026 : les quatre écarts sont clos et les plans concernés sont structurellement valides. Exécution conditionnée à la livraison et revue de 03-06.
