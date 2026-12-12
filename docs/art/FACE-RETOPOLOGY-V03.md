# Visage v03 — étude Blender, 28 septembre 2026

Le créateur rejette aussi la seconde présentation v02. Il autorise une reprise après recherche sur les lèvres, la topologie et les expressions. Cette étude repart du personnage fermé `art/blender/standing-life-v02/character-standing-life-v02.blend`, pas du visage v02 déformé. Le résultat reste soumis à son avis esthétique.

## Périmètre et référence

Consulter `docs/REFERENCE-LOUPGAROU.md` puis `docs/reference-plugin/04-visibilite-chats-et-interactions.md` §§1–2,5,8 : visibilité des personnages, informations privées, interactions et canaux demeurent identiques. Le visage animé est une adaptation visuelle Unity ; le plugin ne prescrit pas sa géométrie. Cette passe travaille exclusivement dans Blender : aucun export Unity, changement de règles, destinataire vocal ou comportement de vote. La synchronisation micro existante ne constitue pas une synchronisation phonétique.

## Travail réalisé

- Découpe précise de la zone des lèvres dans le maillage d’origine ; contour de 101 sommets et sept boucles raccordées. Les triangles sélectionnés approximativement produisaient des raccords irréguliers : ils ont été remplacés par une découpe polygonale explicite.
- Lèvres avec épaisseur, commissures, transition vers la peau, cavité, gencives, couronnes dentaires supérieures/inférieures et langue.
- Couleur reprojetée depuis les UV du personnage original dans un atlas local, intégré au fichier Blender. Le personnage reste dérivé du GLB fourni, pas une création intégrale depuis zéro.
- Formes modifiables `Basis`, `JawOpen`, `Viseme_A`, `Viseme_O`, `Viseme_M`. La rotation mandibulaire est intégrée aux formes ; aucun nouveau rig facial complet n’est revendiqué.
- Le champ de contraction O s’arrête sous le nez pour éviter le pincement observé au premier contrôle. La fermeture M est limitée pour éviter le croisement des lèvres.

## Sources et livrables

- Source modifiable : `art/blender/face-retopology-v03/character-face-v03.blend`.
- Génération reproductible : `tools/blender/build_face_retopology_v03.py`.
- Mise en scène de revue : `tools/blender/render_face_review_v03.py`.
- Images et film : `artifacts/art/face-retopology-v03/`.
- Film final de revue : `textured-mouth-poses.mp4`, vérifié H.264, 1280×720, 24 images/s, 288 images, 12 secondes, silencieux. Face puis trois-quarts ; expressions séparées par un retour au repos.
- Scène de revue animée, ouvrable dans Blender : `artifacts/art/face-retopology-v03/face-review-animation.blend`. La source du personnage demeure séparée pour préserver son animation corporelle originale.
- Données de construction : `art/blender/face-retopology-v03/retopology-report.json`.

## Contrôles et limites

Contrôle géométrique local : aucune face du raccord cutané signalée inversée dans sa projection frontale au repos. Ce contrôle ne prouve pas l’absence de collision dans toutes les combinaisons d’expressions. Revue en argile et texturée, de face et de trois quarts, avec retour au neutre entre poses. Les rendus servent à juger les volumes avant intégration ; ils ne prouvent pas le rendu Unity, la parole humaine ou la qualité de la synchronisation réseau.

L’intérieur de bouche est volontairement simple ; ces formes sont un début de jeu d’expressions, pas une couverture de tous les phonèmes. Le contrôle final montre encore un pli horizontal trop marqué aux commissures en O ; le pincement du nez a été supprimé, mais cette pose n’est pas considérée finale. Préserver le personnage et son identité au repos reste prioritaire. Aucun remplacement dans le jeu avant présentation de cette étude au créateur.

## Recherche utilisée

- [Reallusion — Face Topology Guide](https://wiki.reallusion.com/Content_Dev:CC_Face_Topology_Guide) : boucles des lèvres, intérieur et déformation.
- [Blender Studio — Stylized Character Workflow](https://studio.blender.org/training/stylized-character-workflow/5e5407ec8faf011a381510d7/) : préparation de la topologie faciale.
- [Blender Studio — Mouth Open Corrective Shape Keys](https://studio.blender.org/training/facial-rigging/mouth-open-corrective-shape-keys/) : contrôle de l’ouverture par formes correctives.
- [Blender — Baking](https://docs.blender.org/manual/id/3.3/render/cycles/baking.html) : transfert des détails vers une nouvelle surface. Ici, reprojection locale par rayons et interpolation des UV dans le script, sans prétendre avoir utilisé un bake Cycles.
