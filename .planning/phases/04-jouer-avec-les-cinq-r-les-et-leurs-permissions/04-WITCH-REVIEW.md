---
phase: 04-jouer-avec-les-cinq-r-les-et-leurs-permissions
plan: "03"
status: verified_locally
reviewed: 2026-09-26
---

> **Décision prioritaire du 28 septembre 2026 :** obligation Apple Design retirée pour tous les agents. Les mentions de ce skill ci-dessous sont historiques et ne doivent plus être exécutées. Les maquettes validées priment sur les anciens choix de style ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.


# Revue de la Sorcière

Parcours vérifié localement sur l’autorité, TLS et deux Players Mac. Ce document ne vaut pas recette humaine ni approbation esthétique.

Références : `docs/REFERENCE-LOUPGAROU.md`, chapitre02 § Sorcière et conventions communes ; chapitre04 §§2/4/5 ; `04-CONTEXT` D02/D04/D05/D06, `04-PERMISSION-MATRIX` et `04-UI-SPEC`. Décision créateur prioritaire : `DECISION-SORCIERE-ACTION-DIRECTE.md`. Skill lu : `/Users/sayanth/.agents/skills/apple-design/SKILL.md`.

## Contrat à vérifier

| Périmètre | Comportement conservé ou adaptation explicite | Preuve attendue |
|---|---|---|
| Geste demandé | Fenêtre Vie/Mort → choix local → premier clic admissible envoie ; aucune confirmation. Le geste du choix est consommé jusqu’au relâchement, sans temporisation ajoutée. | InputSystem et Player, pas seulement appel de commande. |
| Vie | Seulement la vraie victime des loups, soi inclus si victime. Aucun coût sans vraie attaque. | Autorité + parcours cible reçue. |
| Mort | Vivant, soi inclus ; refus sans coût si déjà condamné, correction d’anomalie déclarée dans CONTEXT. | Autorité, effet à l’aube et cause publique Night commune aux attaques et au poison. |
| Ressources | Une vie et une mort par partie, au plus une par nuit ; refus/retour avant clic ne consomme pas. Tour et connaissance de victime conservés après épuisement. | Échéance avant Tick, deux intentions, retransmission, nuits successives, reset. |
| Cycle | Après Loups, transition3 s puis maximum30 s ; action acceptée/passer clôture, tous décès de l’aube avant victoire. | Succession avant/après action, acteur perdu, reprise expirée, Draw. |
| Secret | WitchView pour la propriétaire ; annonce collective WolfResult déjà reçue conservée pendant Witch, indépendante du sauvetage. Aucun compteur de vote pendant le pouvoir. | Projections/octet tiers au calendrier public identique ; rendu du dormeur. |
| Apple Design | Choix lisible, ciblage et délai explicites, retours immédiats, clavier cohérent, mouvement interruptible. | Inspection Player100/150% et petite fenêtre ; captures privées expurgées avant écriture. |

La recette humaine Windows/Internet et l’avis esthétique restent distincts des vérifications locales. Les trois constats matériels ci-dessous sont corrigés ; aucun constat ouvert à cette clôture locale.

## Preuves du parcours et application d’Apple Design

- Autorité : `163553Z-06b07562`, 17/17 cas Sorcière ; codec Voyante après extension du format : `163656Z-f901585e`, 9/9.
- Parcours de production TLS et scène : `171616Z-86869d49`, 2/2 GameWitchNetworkTests après renforcement c7a5cec : deux intentions TLS en attente avant un même Pump, première seule acceptée, seconde sans consommation. Le test Editor de vie appelle le callback du vrai bouton sous touche maintenue puis injecte le clic de scène ; il caractérise ce routage. Les Players ci-dessous prouvent le geste clavier naturel complet, sans appel direct du bouton.
- Régression d’admission : `170412Z-b37b244d`, 10/10 GameCompositionTests. Régression menus après dernière correction de défilement : `171155Z-fa1d537e`, 10/10 LobbyMenuTests.
- Build final Mac `artifacts/builds/20260926T171241Z-6870ca77/macos`, source `c25eabb`, archive SHA-256 `5bcc373108fd06ebab272765f942d0a8e3027bc79ac75e08b68e9cb6cc922984`.
- Vie hôte, sur ce build : `artifacts/game/20260926T171344Z-ac22485d/witch-host`, PASS. Mort invité à960×540 et interaction en texte150% : `artifacts/game/20260926T171315Z-5ea76281/witch-guest`, PASS. Chaque scénario utilise deux Players graphiques et quatre autres sessions TLS QA. Vérification de la Sorcière absente de la projection du dormeur pendant Witch, annonce des loups stable avant l’aube, clavier maintenu sans pouvoir, Échap gratuit, choix répété, un clic distinct accepté puis résultat commun à l’aube.
- Root a inspecté choix, visée et dormeur à100/150%, dont le rendu960×540. Le menu conserve une navigation et un chrono fixes ; la zone défilante permet de lire ressources et actions en grand texte. Le réticule, le pouvoir actif, la cible et Échap sont lisibles, sans compteur de scrutin. Retour immédiat au choix, aucune confirmation ; le garde consomme uniquement le geste d’ouverture. Les captures remplacent la cible secrète avant écriture. La direction artistique du village et les déformations du personnage restent celles du prototype différé, pas des éléments approuvés ici.

## Revue indépendante de l’autorité

Relecture statique indépendante du commit `22a1ab1`, le 26 septembre, par `/root/witch_core_review` (Astra high) : aucun constat matériel démontré dans le périmètre autorité, projection, codec et `LobbySession.TryUseWitch`. Contrôles : échéance avant Tick, un pouvoir par nuit, refus sans consommation, succession conservant ressources et échéance, lot de morts avant verdict, connaissance de victime et cause publique Night. `GameWitchEdgeTests` a été lu. Cette revue n’a exécuté ni Unity ni TLS et ne couvre pas l’interface ou les pilotes Player, contrôlés séparément.

## W-01 — Cause du poison dans les données publiques — corrigé

Ouvert pendant T1 : le codec `44a38b0` ajoutait une cause publique Witch distincte, sur une recommandation initiale erronée de l’orchestrateur. Vérification directe des sources épinglées : LGGame.kill diffuse Reason.getMessage et Reason.SORCIERE réutilise le message LOUP_GAROU. Le plugin n’annonce donc pas cette distinction. Référence complétée dans chapitre01 §3. Correction demandée : conserver les raisons internes pour les règles, normaliser Night avant projection/sérialisation, puis comparer les DTO/octets tiers au même calendrier public. Aucun Player de cette version provisoire n’est présenté comme validé.

Corrigé dans `22a1ab1` : normalisation vers Night avant projection ; le codec n’expose pas Witch. Le test d’égalité des projections/octets avec cause interne différente passe dans `artifacts/tests/20260926T163553Z-06b07562/results.xml` (17/17 Sorcière). Le parcours TLS/Player reste à contrôler séparément.

## W-02 — Nouvelle victime reçue par une Sorcière morte — corrigé

Ouvert pendant T2 : première projection WitchView construite pour le seul rôle, avec WolfVictimId extrait sans garde de vie ni de phase. Une Sorcière morte pourrait alors recevoir la victime d’une nuit ultérieure. Correction demandée : limiter la connaissance de victime à sa propriétaire vivante/connectée pendant son tour autorisé (éventuellement sa continuation suspendue déjà commencée), sans confondre la consultation de ses ressources avec l’accès à de nouveaux secrets. Vérifier la morte lors d’une nouvelle attaque, la transition avant son tour et la reprise. Référence chapitre04 §§2/4 et matrice04.

Corrigé dans `22a1ab1`. RED d’assertion observé dans `20260926T163509Z-dee16c49` ; GREEN 17/17 dans `20260926T163553Z-06b07562`. La garde exige la propriétaire vivante et connectée pendant Witch, ou la succession interrompant effectivement Witch. Les ressources personnelles conservées ne donnent pas accès à une nouvelle victime.

## W-03 — Navigation clavier perdue après retour au choix — corrigé

Le premier Player `artifacts/game/20260926T170508Z-56af4758/witch-host` prouve le choix et le maintien sans commande, puis Échap sans coût, mais échoue au second parcours Tab. Cause trouvée dans `LobbyMenu.Button` : `IsInteractable()` tient compte du CanvasGroup parent encore inactif pendant la réouverture ; aucun bouton n’entrait alors dans l’ordre de focus. La correction enregistre les boutons selon leur propriété locale `interactable`, puis conserve la vérification dynamique `IsActive/IsInteractable` dans `MoveFocus`. Aucun délai n’est ajouté. Références chapitre04 §5, décision Sorcière §5 et Apple Design §§1/3/14 : retour gratuit, navigation disponible et transition interruptible. Le même parcours Player a été rejoué après reconstruction avant clôture.

Corrigé dans `a5db0fc`, puis scénario hôte PASS dans `170915Z-ae160107` et sur le build final dans `171344Z-ac22485d`. Le parcours invité à150% passe également. `c25eabb` corrige en plus le saut au bas du menu lors d’un agrandissement du texte : une zone sans débordement conserve son haut plutôt que le zéro ambigu de ScrollRect. Les captures haut/bas sont prises après restauration du layout et ont été inspectées distinctement. Cette correction ne modifie ni délai autoritaire ni règle de pouvoir.

Régression du parcours Voyante invité sur le même build final : `artifacts/game/20260926T171445Z-01a4d1b0/seer-guest`, PASS.
