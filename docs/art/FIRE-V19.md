> **Décision prioritaire du 28 septembre 2026 :** obligation Apple Design retirée pour tous les agents. Les mentions de ce skill ci-dessous sont historiques et ne doivent plus être exécutées. Les maquettes validées priment sur les anciens choix de style ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.

# Feu vivant — expérience v19

Demande du créateur : remplacer le feu fixe, trop low poly, par un feu animé et crédible. Autorisation « vas-y tente l'expérience » après la recherche.

Références de technique (inspiration, aucun asset téléchargé) :
- https://realtimevfx.com/t/stylized-zelda-camp-fire-breakdown/9613 : flammes, braises, fumée séparées.
- https://realtimevfx.com/t/sketch-10-jqarlsson/4235/16 : sprites animés et foyer.
- https://docs.unity3d.com/6000.0/Documentation/Manual/PartSysTexSheetAnimModule.html : séquence de textures et décalage de départ.

Source originale : `tools/blender/build_fire_atlas.py`, source Blender `art/blender/phase01/fire-v19/fire-v19.blend`, atlas `Unity/Assets/Art/Textures/Fire/fire-flipbook.png`. Le détail de la génération est décrit dans le README de la source. Aucun pack acheté ni simulation de fluide exécutée dans le jeu.

Le composant `CampfireVfx` masque les cinq anciens cônes et conserve les pierres/bûches. Quatre systèmes de particules : flammes avec fondu entre images, fumée peu opaque qui grandit en montant, étincelles, braises au pied. Les bûches prennent une teinte carbonisée. Les sprites font face à chaque caméra pour fonctionner autour du cercle ; leur naissance et leur disparition sont progressives. La lumière existante reçoit un facteur de variation continu et borné à partir de son intensité publique, sans accumulation au fil des images.

Référence de fonctionnement : `docs/REFERENCE-LOUPGAROU.md` → `docs/reference-plugin/04-visibilite-chats-et-interactions.md` §§1–2,5. Adaptation artistique Unity ; préserver sièges, avatars autorisés et ciblage direct. Aucun collider de particule, aucune lecture des rôles ni commande des masques de visibilité. Contrôle prévu : diff, absence des anciens cônes dans le Player, vidéo jour/nuit, vues du cercle à 6 et 12.

Apple Design concerne seulement l'interface et la typographie ; il ne détermine pas cet effet. Aucune nouvelle interface. Le jugement esthétique du créateur, l'essai physique Windows et les étapes 01-06/05-08 restent ouverts.


## Livraison et contrôles

Builds Mac/Windows `20260927T151417Z-1e917e97`, empreinte source commune vérifiée `dafe607b2793f3a1c0b9930a8c39610c9e90bf84bb87d7ec45b087f1fa7fd67a`. Premier essai Mac `20260927T151042Z-dd5932c8` capturé dans `village-preview-v19` ; correction de l’ordre des images du flipbook et du brillant des bûches après inspection.

Tests lumière : 2/2 PlayMode verts, `artifacts/tests/20260927T151234Z-4c19788c/results.xml`, avant les derniers ajustements purement visuels/QA. Contrôle Player : `oldVisible=0 layers=4 colliders=0`. Lumière calculée depuis l'état public, pas depuis un rôle ou une visibilité privée.

La source Blender est un atlas analytique original avec générateur embarqué, pas une simulation de fluide. Les pierres et la géométrie des bûches restent celles du prototype ; cet essai porte sur le feu animé. Windows compilé/empaqueté, non exécuté physiquement.

Captures finales : `artifacts/art/village-preview-v19-final/`. Deux vidéos `fire-Day.mp4` / `fire-Night.mp4` : 201 images chacune, durée mesurée 20,0012 s, intervalle maximal 109 ms ; lecture 10 Hz, sans accélération. Inspection des vues jour/nuit et des quatre captures de côté (trois exploitables, `fire-side-0` masquée par un banc/avatar à la position QA) ; flammes et étincelles lisibles, fumée très discrète, visages en face visibles. Les vues `fire-side-*` utilisent une caméra QA temporaire, distincte de la vue jouable (le corps local peut y apparaître). La base lumineuse reste forte et les pierres/bûches géométriquement simples ; pas d'approbation esthétique revendiquée.
