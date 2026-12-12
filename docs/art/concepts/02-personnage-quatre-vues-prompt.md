# Personnage — planche de quatre vues v1

Date : 2026-09-25.
Outil : génération d’images intégrée `image_gen`, sans recours à une API externe payante.
Référence : `01-personnage-et-feu-v1.png`, concept apprécié par le créateur.
Résultat : `02-personnage-quatre-vues-v1.png`.
Statut : proposition visuelle, en attente de retour du créateur. Image 2D, pas un modèle 3D.

## Vérification visuelle et limites

La planche comporte une face, un profil, un dos et une vue en plongée. La quatrième case porte « DESSUS », mais la projection obtenue n’est pas une vue orthographique exactement verticale. Deux tentatives identiques de correction ciblée ont été bloquées par le filtre de sortie de l’outil (catégorie « other »), sans image corrigée.

Les vues constituent des références artistiques générées ; leur cohérence géométrique n’est pas garantie. Plusieurs projections 2D n’imposent pas en général une reconstruction 3D unique, notamment pour les parties cachées. Les détails de vêtement, les proportions, l’échelle et la pose devront être harmonisés pendant la modélisation.

Le concept d’origine reste la référence artistique approuvée. Les essais Blender v01 et v02 ont été rejetés par le créateur ; cette planche ne vaut pas validation d’un asset Blender ni modification du périmètre Unity.

## Prompt initial exact

```text
Use case: stylized-concept.
Asset type: high-quality character model sheet for modeling an original 3D game character in Blender.
Primary request: Create ONE square image containing an evenly divided 2x2 grid of four different orthographic views of the EXACT SAME adult medieval villager in the supplied approved concept image.
Input image 1 is the identity, costume, material and art-direction reference, NOT the target layout. Closely preserve the appealing adult face, proportions, hair design, costume and refined visual quality. This is the same man who sits beside the fire in the reference.

Grid and camera, mandatory:
TOP LEFT: exact straight-on FRONT view, entire standing body including boots. Small label "FACE".
TOP RIGHT: exact 90-degree SIDE profile facing toward the left edge of the panel, entire standing body including boots. Small label "PROFIL".
BOTTOM LEFT: exact straight-on REAR view, entire standing body including boots, show actual back of hairstyle, vest, shirt, trousers and boots. Small label "DOS".
BOTTOM RIGHT: true vertically overhead TOP / PLAN view, camera looking straight downward onto the crown of his head and shoulders, not a high-angle three-quarter shot. Small label "DESSUS". He remains standing in the SAME pose. Correct natural top-view occlusion: do not tilt his head upward to show his face and do not flatten his whole body onto the ground.

Pose: identical neutral standing relaxed A-pose in all four projections; arms angled about 25 degrees from the body, elbows mostly straight, hands empty, fingers naturally separated, feet hip-width apart and parallel, torso and head upright. No hands in pockets, no sitting. Frontal, side and rear have the same image scale and anatomical proportions, full silhouettes centered within each cell, generous clean margins. The top view uses the same physical proportions, centered within its cell; it may naturally occupy less vertical space.

Identity: appealing stylized adult male around 30, lean average build, adult proportions approx 7 heads tall, expressive thick dark brown eyebrows, warm brown eyes, defined cheekbones, strong but subtly tapered jaw, gently prominent straight nose, short subtle stubble, warm light skin, tousled medium-short chestnut brown hair with distinctive swept locks. Subtle neutral closed-mouth expression. Preserve the sophisticated character design from reference, not a new generic villager.
Costume: ivory natural linen shirt with open collar and sleeves rolled to the elbows, worn moss/olive-green sleeveless waistcoat with small antique buttons and stitching, simple brown leather belt with rectangular aged brass buckle, dark brown cloth trousers, worn brown leather mid-calf boots with cuffs. Same garment construction, hair parting, seams, buttons, proportions and material colors in every view. Rear clothing construction is plausible and restrained; no added capes, bags, weapons, hats or armor.

Style: polished stylized 3D feature-animation quality matching the input, detailed but controlled fabric weave, stitched seams, leather grain and believable hair masses with refined strand accents, dimensional facial anatomy and natural skin shading. Not photoreal human, not toy, not clay, not wax, not stop motion, not low-poly.
Lighting: neutral soft studio lighting, consistent local colors across views, low shadow contrast, no dramatic campfire orange tint, no depth of field, no lens distortion, no perspective foreshortening in the front / side / rear views.
Background: solid warm very pale gray in all cells, thin unobtrusive grid dividers, clean technical reference presentation. No bench, fire, village, props, close-up portrait or fifth view.
Text: ONLY the four small clear French view labels specified above.
Output: high resolution square reference sheet with four clearly separate cells, sharp detailed face and costume, consistent identity in all four views.
```

## Prompt de correction exact — aucun résultat obtenu

```text
Use case: precise-object-edit.
Edit this existing 2x2 character reference sheet. Preserve the upper-left FACE panel, upper-right PROFIL panel and lower-left DOS panel completely unchanged, including their characters, dimensions, labels, backgrounds, colors, lighting and dividers.
Change ONLY the lower-right DESSUS panel camera.
It currently shows an angled elevated view with the chest visible; this is incorrect for a plan view. Replace it with a true ORTHOGRAPHIC ZENITH / PLAN VIEW, camera directly above the man, optical axis perfectly vertical, looking straight down, zero camera tilt and zero perspective convergence.
The SAME man remains standing fully upright in the same relaxed A-pose, head upright facing forward, arms angled out from his torso approximately 25 degrees, feet parallel, same costume and hair. From directly overhead we primarily see the crown of his chestnut hair, upper surfaces of shoulders and forearms/hands, and any boot toes naturally protruding beneath. The torso must be naturally occluded by head/shoulders; do NOT show the large front panels of the vest or full trouser legs. Do NOT lean the man forward, tilt his head, make him look up, lay him flat, or substitute a top-down view of a lying figure. The geometry and pose are unchanged, only the camera rotates to exact vertical.
The man faces toward the BOTTOM edge of the DESSUS panel, crown and nose arranged accordingly. Preserve natural crown hair layout matching other panels. Render the exact downward projection with no wide-angle or artistic perspective. A compact horizontal footprint centered in this panel is expected; do not fill its height by tilting the camera.
Keep the "DESSUS" label and pale gray background. No extra panels or changes elsewhere. Match original stylized 3D rendering quality, costume details and material colors.
```

