# Références séparées du personnage — huit vues

Date : 2026-09-25.
Génération : outil intégré `image_gen`, un fichier par vue, sans API externe payante.
Statut : références 2D proposées, en attente de retour du créateur. Aucun modèle 3D n’a été reconstruit à partir de ces images.

## Correspondance avec les emplacements de la capture

| Emplacement | Fichier |
| --- | --- |
| Front View | [01-front-view.png](01-front-view.png) |
| Left View | [02-left-view.png](02-left-view.png) |
| Right View | [03-right-view.png](03-right-view.png) |
| Left 45° View | [04-left-45-view.png](04-left-45-view.png) |
| Right 45° View | [05-right-45-view.png](05-right-45-view.png) |
| Back View | [06-back-view.png](06-back-view.png) |
| Top View | [07-top-view.png](07-top-view.png) |
| Bottom View | [08-bottom-view.png](08-bottom-view.png) |

Les noms gauche/droite suivent les aperçus de la capture : nez vers la gauche de l’image pour Left View, vers la droite pour Right View. Les deux vues à 45° sont des trois-quarts avant.

## Limites observées

Les six vues autour du personnage représentent les directions demandées, sans calibration géométrique. Les détails de couture, cheveux, plis, dimensions et pose peuvent varier entre images générées. La face, le profil gauche et le dos ont été conservés depuis la série précédente ; les autres vues sont de nouvelles générations.

Les vues Top View et Bottom View restent des approximations de plongée/contre-plongée malgré les consignes de projection orthographique et une correction ciblée. Le dessus conserve une partie des surfaces frontales ; le dessous conserve une forte perspective et un changement apparent d’orientation des mains. Elles ne doivent pas être présentées comme des plans techniques exacts ou une preuve de cohérence 3D. Si le générateur de modèles permet de ne pas fournir certaines vues, les six vues latérales sont le point de départ le plus prudent, puis comparer l’effet des vues verticales.

Cette livraison contient huit PNG distincts, sans fusion ni découpage logiciel d’images. Aucun téléversement dans le service 3D ni dépense de crédits de ce service n’a été effectué.

## Prompts exacts des images retenues

### Front View — 01-front-view.png

```text
Use case: identity-preserve. Create ONE standalone character reference image, not a grid or contact sheet. The supplied image is a reference sheet of the same adult medieval male character; reproduce his identity, physique, hair, outfit, refined stylized 3D rendering and materials faithfully. Neutral light-gray studio background, soft neutral lighting, sharp focus, no scenery, no text, no border, no extra objects or views. Ivory linen shirt with rolled sleeves, moss green buttoned waistcoat, brown leather belt, dark brown trousers and worn cuffed brown boots. Short tousled chestnut hair, expressive eyebrows, warm light skin, slight stubble and appealing adult facial proportions. Keep the same upright relaxed A-pose with arms slightly separated from torso, empty hands, parallel feet hip-width apart. This is a technical modeling reference, no new costume or design.
Camera: exact straight-on FRONT orthographic full-body view, from hair to boot soles entirely visible with comfortable margins. Match the TOP LEFT character of the supplied sheet. Symmetric upright stance, head facing straight forward, neutral closed-mouth expression. One large centered character filling most of a portrait canvas. Preserve the garment cut, button placement and face from the reference. Output just this single front view.
```

### Left View — 02-left-view.png

```text
Use case: identity-preserve. Create ONE standalone character reference image, not a grid or contact sheet. The supplied image is a reference sheet of the same adult medieval male character; reproduce his identity, physique, hair, outfit, refined stylized 3D rendering and materials faithfully. Neutral light-gray studio background, soft neutral lighting, sharp focus, no scenery, no text, no border, no extra objects or views. Ivory linen shirt with rolled sleeves, moss green buttoned waistcoat, brown leather belt, dark brown trousers and worn cuffed brown boots. Short tousled chestnut hair, expressive eyebrows, warm light skin, slight stubble and appealing adult facial proportions. Keep the same upright relaxed A-pose with arms slightly separated from torso, empty hands, parallel feet hip-width apart. This is a technical modeling reference, no new costume or design.
Camera: exact 90-degree SIDE PROFILE orthographic full-body view, facing LEFT, from hair to boot soles entirely visible with comfortable margins. Match the TOP RIGHT character of the supplied sheet. Keep body and head strictly side-on with no three-quarter turn, standing straight. One large centered character on a portrait canvas. Preserve the hair silhouette, nose, chin, garment cut and boot profile. Output just this single side view.
```

### Right View — 03-right-view.png

```text
Use case: identity-preserve. Generate ONE isolated full-body image of the EXACT same adult male medieval villager from the supplied character reference images, as part of a consistent 8-view set for 3D reconstruction. Image 1 is the front identity and costume reference; image 2 is the side anatomy reference; image 3 is the rear costume reference. Preserve the same appealing adult face, brown tousled hairstyle with its parting, slight stubble, physique, olive green waistcoat with buttons, cream linen open-collar shirt with rolled sleeves, brown belt and brass buckle, dark brown trousers and brown cuffed leather boots. Same materials, proportions and neutral pale-gray background. Polished stylized 3D character art. Standing upright in the SAME relaxed A-pose, arms slightly apart, feet hip-width apart, head straight, empty hands, no acting, no props. Soft neutral diffuse studio lighting, sharp details, no strong shadows. One character, one camera view, no grid, no captions, no labels. Full body including hair and soles must fit completely inside the image with generous margins. Use orthographic camera for matching reference proportions.
Requested camera: RIGHT SIDE PROFILE. Match the side reference but observe the OPPOSITE side of his body: nose points to the RIGHT edge of the image. Head, chest, pelvis and boots are all in exact side profile. Do not simply mirror the clothing: retain correct handedness of buttons, belt and hairstyle. Portrait canvas.
```

### Left 45° View — 04-left-45-view.png

```text
Use case: identity-preserve. Generate ONE isolated full-body image of the EXACT same adult male medieval villager from the supplied character reference images, as part of a consistent 8-view set for 3D reconstruction. Image 1 is the front identity and costume reference; image 2 is the side anatomy reference; image 3 is the rear costume reference. Preserve the same appealing adult face, brown tousled hairstyle with its parting, slight stubble, physique, olive green waistcoat with buttons, cream linen open-collar shirt with rolled sleeves, brown belt and brass buckle, dark brown trousers and brown cuffed leather boots. Same materials, proportions and neutral pale-gray background. Polished stylized 3D character art. Standing upright in the SAME relaxed A-pose, arms slightly apart, feet hip-width apart, head straight, empty hands, no acting, no props. Soft neutral diffuse studio lighting, sharp details, no strong shadows. One character, one camera view, no grid, no captions, no labels. Full body including hair and soles must fit completely inside the image with generous margins. Use orthographic camera for matching reference proportions.
Requested camera: LEFT 45 DEGREE view, front three-quarter. Turn the view halfway between image 1 front and image 2 left-facing profile: the nose and chest point diagonally toward the LEFT edge. View his front and the side simultaneously, at exactly 45 degrees horizontal azimuth. Camera stays at body midpoint with zero vertical tilt. His head is aligned with his body. Portrait canvas.
```

### Right 45° View — 05-right-45-view.png

```text
Use case: identity-preserve. Generate ONE isolated full-body image of the EXACT same adult male medieval villager from the supplied character reference images, as part of a consistent 8-view set for 3D reconstruction. Image 1 is the front identity and costume reference; image 2 is the side anatomy reference; image 3 is the rear costume reference. Preserve the same appealing adult face, brown tousled hairstyle with its parting, slight stubble, physique, olive green waistcoat with buttons, cream linen open-collar shirt with rolled sleeves, brown belt and brass buckle, dark brown trousers and brown cuffed leather boots. Same materials, proportions and neutral pale-gray background. Polished stylized 3D character art. Standing upright in the SAME relaxed A-pose, arms slightly apart, feet hip-width apart, head straight, empty hands, no acting, no props. Soft neutral diffuse studio lighting, sharp details, no strong shadows. One character, one camera view, no grid, no captions, no labels. Full body including hair and soles must fit completely inside the image with generous margins. Use orthographic camera for matching reference proportions.
Requested camera: RIGHT 45 DEGREE view, front three-quarter. The nose and chest point diagonally toward the RIGHT edge. View the front and opposite side simultaneously, at exactly 45 degrees horizontal azimuth. Camera stays at body midpoint with zero vertical tilt. His head is aligned with his body. Preserve actual button and hair handedness. Portrait canvas.
```

### Back View — 06-back-view.png

```text
Use case: identity-preserve. Create ONE standalone character reference image, not a grid or contact sheet. The supplied image is a reference sheet of the same adult medieval male character; reproduce his identity, physique, hair, outfit, refined stylized 3D rendering and materials faithfully. Neutral light-gray studio background, soft neutral lighting, sharp focus, no scenery, no text, no border, no extra objects or views. Ivory linen shirt with rolled sleeves, moss green buttoned waistcoat, brown leather belt, dark brown trousers and worn cuffed brown boots. Short tousled chestnut hair, expressive eyebrows, warm light skin, slight stubble and appealing adult facial proportions. Keep the same upright relaxed A-pose with arms slightly separated from torso, empty hands, parallel feet hip-width apart. This is a technical modeling reference, no new costume or design.
Camera: exact straight-on REAR orthographic full-body view, from hair to boot soles entirely visible with comfortable margins. Match the BOTTOM LEFT character of the supplied sheet. Body, head and feet all face directly away from the viewer, no visible face, no turning. Preserve the waistcoat center seam and small rear adjustment strap, shirt hem, trouser seams, rolled sleeves and back of tousled hair. One large centered character on a portrait canvas. Output just this single back view.
```

### Top View — 07-top-view.png

```text
Render a TRUE TOP ORTHOGRAPHIC VIEW of this same clothed standing game character. This should look like pressing Numpad 7 in Blender: camera directly above, looking exactly vertically down, no tilt or perspective. The reference photos define the character but NOT the camera. Neutral upright A-pose. Main visible shape: TOP OF THE HAIR in the middle, two shoulder tops, upper surfaces of the outstretched arms and hands left and right. The head and shoulders occlude the vertical torso below them. The front of the waistcoat and belt are hidden from this camera. No portrait, no tilted aerial view. View direction is parallel to the character's upright spine. Keep the polished stylized 3D appearance, brown swept hair, olive green waistcoat, ivory rolled linen sleeves and brown boots. Character faces image bottom. Square canvas, uniform light gray background, soft neutral ambient illumination. One compact horizontal silhouette with ample background.
```

### Bottom View — 08-bottom-view.png

```text
Render a TRUE BOTTOM ORTHOGRAPHIC VIEW of this same clothed standing game character, as in the bottom viewport of Blender. Camera is directly vertically underneath him, looking exactly straight up; no perspective and no tilt. The character is upright in his relaxed A-pose, feet on an invisible floor, all his original clothes and brown boots on. The two boot SOLES are flat parallel shapes viewed directly from below, toes toward image TOP, heels toward image bottom. Correct visibility and occlusion along the vertical axis: soles occlude the legs above, the underside of body/arms/hands is visible ONLY where its outline protrudes beyond the soles. The palms and outlying arms appear at the left and right. Most of his head and face is occluded by his body. Do not bend or recline the character and do not produce a dramatic low-angle full-height portrait. Uniform light gray background, square canvas, soft ambient illumination, polished stylized 3D materials matching the references. Compact horizontal silhouette, generous margins. The requested change is CAMERA orientation only.
```

## Premiers essais des vues verticales non retenus

### Dessus

```text
Use case: identity-preserve. Generate ONE isolated full-body image of the EXACT same adult male medieval villager from the supplied character reference images, as part of a consistent 8-view set for 3D reconstruction. Image 1 is the front identity and costume reference; image 2 is the side anatomy reference; image 3 is the rear costume reference. Preserve the same appealing adult face, brown tousled hairstyle with its parting, slight stubble, physique, olive green waistcoat with buttons, cream linen open-collar shirt with rolled sleeves, brown belt and brass buckle, dark brown trousers and brown cuffed leather boots. Same materials, proportions and neutral pale-gray background. Polished stylized 3D character art. Standing upright in the SAME relaxed A-pose, arms slightly apart, feet hip-width apart, head straight, empty hands, no acting, no props. Soft neutral diffuse studio lighting, sharp details, no strong shadows. One character, one camera view, no grid, no captions, no labels. Full body including hair and soles must fit completely inside the image with generous margins. Use orthographic camera for matching reference proportions.
Requested camera: TOP VIEW, strict orthographic projection directly vertically down onto the crown of his head. Camera position is on the vertical line through his spine, above the head, pointing down parallel to the spine, zero tilt, no perspective. Unlike an angled aerial portrait, the upright vertical front of the waistcoat is not exposed to the camera. The image mostly shows crown of hair, top edges of shoulders, outlying tops of arms and hands, boot tips only if naturally visible, with geometric occlusion of torso and legs. He faces toward the image bottom. A compact horizontal shape, centered on square pale-gray canvas. Do not bend the head or torso. Keep his same neutral standing pose.
```

### Dessous

```text
Use case: identity-preserve. Generate ONE isolated full-body image of the EXACT same adult male medieval villager from the supplied character reference images, as part of a consistent 8-view set for 3D reconstruction. Image 1 is the front identity and costume reference; image 2 is the side anatomy reference; image 3 is the rear costume reference. Preserve the same appealing adult face, brown tousled hairstyle with its parting, slight stubble, physique, olive green waistcoat with buttons, cream linen open-collar shirt with rolled sleeves, brown belt and brass buckle, dark brown trousers and brown cuffed leather boots. Same materials, proportions and neutral pale-gray background. Polished stylized 3D character art. Standing upright in the SAME relaxed A-pose, arms slightly apart, feet hip-width apart, head straight, empty hands, no acting, no props. Soft neutral diffuse studio lighting, sharp details, no strong shadows. One character, one camera view, no grid, no captions, no labels. Full body including hair and soles must fit completely inside the image with generous margins. Use orthographic camera for matching reference proportions.
Requested camera: BOTTOM VIEW, underside orthographic projection. Imagine the fully clothed upright character floating above a camera located directly under his feet. Remove the floor. The camera points EXACTLY straight UP, parallel to his upright body's vertical axis. The bottoms of both brown boot soles are the most prominent central forms, with natural occlusion of the body above; projecting hands and undersides of arms are visible to either side, and any other body surfaces only where geometry permits. This is the bottom orthographic view of the same standing character, not a low-angle front portrait. Do not rotate the character or bend his legs to show shoe soles. Pale gray background, square image. Keep sensible anatomical occlusion.
```

