# Phase 1: Prendre place autour du feu - Context

**Gathered:** 2026-09-25
**Status:** Ready for planning

Les décisions ci-dessous proviennent du cadrage approuvé et de la discussion interactive de phase 1. Le contexte est prêt pour la planification ; aucun plan ni livrable Unity n'est encore réalisé.

<domain>
## Phase Boundary

Un testeur Windows ou macOS peut ouvrir une version autonome du jeu, découvrir une première place médiévale autour du feu et regarder autour de lui depuis son personnage assis. La scène permet de contrôler localement les configurations de 6 à 12 places et le parcours de modification Blender vers Unity.

Exigences de cette phase : **PLAT-01, PLAT-02, SCENE-01, SCENE-03, ART-01, ART-02**, selon `.planning/REQUIREMENTS.md` et `.planning/ROADMAP.md`.

Les éclairages et leur transition peuvent être prévisualisés localement pour préparer le cycle futur. Le raccordement aux règles de nuit/jour appartient à la phase 3 ; les permissions de visibilité des cinq rôles relèvent de la phase 4. Cette prévisualisation est une approche de préparation proposée, pas une décision sur l'interface finale du jeu.

Les salons, la synchronisation réseau des regards, les rôles, les votes, les chats et le vocal appartiennent aux phases suivantes. La phase 1 ne livre ni une partie complète ni une publication Steam. Le village reste un décor observé depuis une place fixe, sans exploration libre ni intérieurs visitables promis.
</domain>

<decisions>
## Implementation Decisions

### Bases conservées

- **D-01:** Unity pour Windows et macOS, avec Steam comme destination ultérieure. La version précise du moteur reste à choisir pendant la planification.
- **D-02:** DA médiévale stylisée, expressive et détaillée, à partir de la première planche approuvée. Les essais procéduraux v01 et v02 rejetés ne sont plus la référence du personnage.
- **D-03:** Conserver le personnage actuel de `art/blender/personnage-rig-v02/` comme base et le préparer pour une pose assise naturelle. Le créateur souhaite poursuivre avec ce personnage ; il n'a pas approuvé un asset Unity final ni demandé de recommencer son apparence.
- **D-04:** De 6 à 12 participants, avec exactement autant de bancs individuels et de places que de participants. En phase 1, l'effectif est configuré localement pour les essais. Le nombre 24 était un exemple, pas une capacité demandée.
- **D-05:** Conserver les sources Blender modifiables et la provenance des modèles et textures. Aucun pack ni texture de banque dans le parcours retenu. Le GLB fourni est une exception autorisée pour le prototype : il reste identifié comme base importée, jamais comme un personnage intégralement modelé de zéro.

### Ambiance lumineuse au fil de la partie

- **D-06:** La lumière suit les moments du cycle de la partie : nuit sombre, aube au réveil et jour. Le choix ne porte pas sur une ambiance fixe de crépuscule ; aucun lien avec l'heure réelle de l'ordinateur n'est demandé.
- **D-07:** Le réveil est progressif, en quelques secondes : le ciel s'éclaircit et le soleil apparaît. La durée exacte se règle dans la scène.
- **D-08:** La nuit tombe aussi progressivement en quelques secondes : le soleil descend, le ciel s'assombrit et le feu prend davantage de présence.
- **D-09:** Le feu continue à éclairer doucement le cercle pendant la nuit ; le village reste très sombre autour. L'éclairage du décor ne décide pas ce que voient les joueurs endormis ni les permissions des rôles.

### Vue depuis le siège

- **D-10:** Première personne avec corps visible : en baissant les yeux, le joueur voit ses mains, ses genoux et ses chaussures, comme réellement assis sur le banc.
- **D-11:** Caméra libre à **360°** autour de la place assise, pour regarder tout le village. Le créateur a explicitement choisi cette liberté plutôt qu'une limite fondée sur l'amplitude naturelle du cou. Ne pas remplacer ce choix par une caméra limitée à la rotation de la tête. Le joueur conserve sa place fixe.
- **D-12:** Caméra stable, qui bouge quand le joueur regarde autour de lui. La respiration et les petites animations de l'avatar ne provoquent pas de balancement automatique de l'image.
- **D-13:** Aucun repère permanent au centre de l'écran pendant l'observation. Cette décision ne tranche pas les indicateurs contextuels des votes, pouvoirs et menus futurs.

### Village autour de la place

- **D-14:** Cercle de feu au cœur du village, sur une place entourée de maisons, avec une auberge et des ruelles laissant deviner un village plus grand.
- **D-15:** Place intime, encadrée par les maisons. La profondeur du village reste perceptible à travers les ruelles et les espaces entre les façades ; l'intimité de la place ne signifie pas un village minuscule.
- **D-16:** Sol de pavés anciens et irréguliers, avec un peu d'herbe entre les pierres et sur les bords.
- **D-17:** Maisons à colombages, avec poutres apparentes, enduit clair et soubassements en pierre.

### Choix à résoudre pendant la planification

Ces points sont des décisions techniques ou des réglages encore ouverts, pas de nouvelles préférences artistiques validées :

- Version Unity, rendu adapté aux plateformes, organisation du projet, formats d'export et préparation des matériaux.
- Dimensions, rayon du cercle à 6 et à 12, hauteur des yeux, champ de vision, sensibilité et amplitude verticale. Conserver les choix D-04 et D-10 à D-13 lors de ces réglages.
- Traduire le regard à 360° en une pose plausible de l'avatar, sans rotation impossible du cou, sans traverser le corps avec la caméra et sans perdre la stabilité de la vue. La synchronisation du regard entre joueurs est livrée en phase 2, conformément à SCENE-04.
- Préparer une pose assise confortable depuis le rig debout ; conserver l'apparence du personnage et examiner les déformations des vêtements. Ne pas assimiler l'existence du squelette à une animation prête pour le jeu.
- Sélectionner la version de maillage adaptée, vérifier les animations exportables et mesurer le coût réel de 6 à 12 avatars dans la scène. Aucun objectif de performance chiffré n'a encore été convenu.
- Définir la distribution de test et disposer de preuves de lancement sur Windows et macOS. Une compilation seule ne valide pas le lancement sur la plateforme cible.
- Déterminer le découpage des premiers éléments du décor : feu, banc, sol et façades proches avant enrichissement du reste du village. Les bâtiments précis, leurs dimensions et les plans finaux de placement restent à concevoir dans cette direction.

Aucune délégation générale des décisions produit n'a été exprimée : les réponses « ta reco » valident les options présentées dans leur contexte.
</decisions>

<canonical_refs>
## Canonical References

**Les agents de planification et d'exécution doivent lire ces références avant leur travail.** Les chemins sont relatifs à la racine du dépôt.

### Périmètre et progression

- `.planning/PROJECT.md` — cadrage approuvé, plateformes, expérience, provenance du personnage et limites.
- `.planning/REQUIREMENTS.md` — 41 exigences approuvées ; les six exigences de phase 1 et SCENE-04 pour l'intégration ultérieure du regard.
- `.planning/ROADMAP.md` — limites et critères de succès des six phases.
- `docs/REFERENCE-LOUPGAROU.md` — index de la référence du plugin ; distingue règles, anomalies et ajouts propres au projet. Le décor de phase 1 ne modifie pas ces règles.

### Direction artistique et création

- `docs/art/ASSET-WORKFLOW.md` — sources Blender, production originale, exception du GLB importé et historique des essais rejetés.
- `docs/art/VILLAGE-BRIEF.md` — village, bancs adaptés à l'effectif et propositions de construction modulaire ; les décisions D-14 à D-17 précisent la direction retenue.
- `docs/art/concepts/01-personnage-et-feu-prompt.md` et `docs/art/concepts/01-personnage-et-feu-v1.png` — première planche, direction artistique approuvée, en particulier le personnage assis autour du feu.
- `docs/art/concepts/03-village-et-place-prompt.md` et `docs/art/concepts/03-village-et-place-v1.png` — proposition d'ambiance, pas un modèle 3D ni un plan de placement exact. Le concept montre cinq bancs clairement visibles ; D-04 et SCENE-03 gouvernent les quantités réelles.

### Personnage réutilisable

- `art/blender/personnage-rig-v02/README.md` — état du rig, sources Blender, limites des yeux et des vêtements, contrôles existants.
</canonical_refs>

<code_context>
## Existing Code Insights

### Reusable Assets

- `art/blender/personnage-rig-v02/personnage-squelette-complet.blend` — personnage et rig autonomes ; base Blender à préparer pour Unity.
- `art/blender/personnage-rig-v02/personnage-squelette-complet-live.blend` — session Blender conservée avec les scènes précédentes ; ne pas l'écraser pendant une préparation d'export.
- `fe0de09cab0d9897136d2a88286e35b6.glb` — personnage source fourni. Son apparence et ses textures sont importées ; la préparation dans Blender ne change pas cette provenance.
- `tools/blender/build_villager_rig_v2.py`, `tools/blender/villager_hand_rig.py`, `tools/blender/villager_rig_controls.py` — scripts de rig et de commandes existants.
- `tools/blender/check_villager_rig_v2.py`, `tools/blender/check_villager_ik_v2.py`, `tools/blender/render_villager_gaze_demo.py` — contrôles et démonstration Blender disponibles ; ils ne remplacent pas les vérifications dans Unity.

### Established Patterns

- Aucun projet Unity, contrôleur C#, prefab ou pipeline de rendu déjà implémenté à reprendre.
- Les sources artistiques et les variantes d'essais sont conservées ; l'export vers le jeu est une étape distincte.
- Le rig actuel comporte 65 os et une cible tête/cou. Les yeux ne sont pas articulés séparément ; les fortes flexions des bras peuvent étirer le gilet. Le fichier Blender lourd ne constitue pas un asset final de jeu.
- GSD interactif, un plan à la fois, avec vérification des plans et des livrables. Les recherches systématiques et l'avancement automatique sont désactivés ; recherches ciblées pour les choix techniques actuels.

### Integration Points

- Relier les sources Blender à des exports reproductibles, puis à une première scène Unity et à des distributions de test Windows/macOS.
- Préparer une disposition locale des sièges réutilisable par la phase réseau, sans introduire les salons pendant cette phase.
- Préparer les états visuels de lumière sans faire dépendre cette première scène de rôles ou de règles de jeu non encore implémentés.
</code_context>

<specifics>
## Specific Ideas

- Le créateur a particulièrement aimé le personnage assis sur le banc autour du feu dans la première planche. Les premières tentatives Blender trop simplifiées ont été rejetées : conserver cette exigence de qualité et l'apparence du personnage actuel.
- Le village doit paraître assez grand, tout en offrant une place intime. La profondeur des ruelles permet de concilier les deux choix.
- La nuit doit être une vraie nuit sombre ; le feu garde une lumière douce sur le cercle. Éviter qu'une lumière ambiante permanente transforme la nuit en crépuscule.
- La priorité de regard exprimée pour le jeu est de percevoir vers qui un autre participant regarde. La caméra locale à 360° est un choix explicite supplémentaire à concilier avec l'animation et, plus tard, la confidentialité.
</specifics>

<deferred>
## Deferred Ideas

- Les villageois aux yeux fermés et le rendu de ce que voit un joueur endormi : piste évoquée, expressément laissée pour plus tard. Ne pas choisir implicitement écran noir, paupières visibles ou autre effet.
- Pilotage des éclairages par le cycle de jeu en phase 3 ; droits de vision et prévention des fuites d'informations selon les cinq rôles en phase 4.
- Regards synchronisés en phase 2 ; articulation indépendante des yeux, clignements et expressions faciales détaillées à développer ultérieurement.
- Autres rôles et accessoires, notamment le Chasseur et son fusil ; ils restent hors du premier jalon. Les transformations de loup-garou doivent respecter les observateurs autorisés.
- Finition complète du village, ressources audio finales et publication commerciale Steam après le premier jalon de tests.
</deferred>

---

*Phase: 01-prendre-place-autour-du-feu*
*Context gathered: 2026-09-25*
