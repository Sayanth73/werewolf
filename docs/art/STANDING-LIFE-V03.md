# Correction du retour brusque en fin de rotation — v03

## Demande et référence

Le créateur juge v02 meilleure mais voit un retour bref à la pose précédente, puis au bon emplacement. Corriger ce défaut sans reprendre la direction artistique. Référence : `docs/REFERENCE-LOUPGAROU.md`, puis `docs/reference-plugin/04-visibilite-chats-et-interactions.md` §§1–2,5. Préserver emplacement logique fixe, rotations et confidentialité. Il s'agit d'un raccord d'animation de la démo hors ligne, pas d'un changement de règle ou de réseau.

## Reproduction et cause

Le film v02 montre le défaut aux images259–261 : l'image260 présente un retour de la tête/du buste et une torsion des jambes. Le fichier `artifacts/art/standing-life-v02/player/frames/timing.csv` donne90° puis−89,996° puis90° pour BodyYaw.

Dans `tools/blender/build_standing_life_v2.py`, la branche finale de `turn_pose` renvoyait l'angle Blender, alors que tous les autres échantillons renvoyaient l'angle Unity opposé. La géométrie FBX était correcte ; la dernière valeur de la courbe JSON avait le mauvais signe sur les quatre rotations. Son interpolation envoyait le calcul de regard et le pôle des genoux dans la mauvaise direction juste avant la fin.

Les anciens tests vérifiaient le départ/la fin du clip et les pieds. Ils ne comparaient pas chaque image de l'orientation du corps à sa courbe ; l'IK pouvait préserver les chevilles malgré la torsion. Le nouveau test `BodyNeverRollsBackAtTurnBoundaries` reproduit l'erreur à24fps : écart179,996° sur la rotation vers95°, frame47. Preuve rouge : `artifacts/tests/20260928T123825Z-7a17918b/results.xml`. Une première tentative de sonde utilisait WaitForEndOfFrame, non pris en charge dans le Test Runner batch ; elle a été remplacée par yield null avant reproduction concluante.

## Correction

- Retourner `unity_angle` dans la branche terminale de l'exporteur.
- Corriger les quatre valeurs terminales dans le contrat source et la ressource Unity, ainsi que leurs échantillons descriptifs. Les FBX/poses/bras restent inchangés.
- Refuser à l'import les courbes qui ne se terminent pas sur l'angle annoncé, dont le temps n'avance pas ou qui repartent en arrière.
- Contrôle de régression sur500images, plusieurs rotations dans les deux sens et leurs retours au repos.

Six tests PlayMode réussis : `artifacts/tests/20260928T123933Z-ad2a51fc/results.xml`. Aucun changement de scène, d'interface, de rôles, de visibilité ou de parcours réseau. La recette finale comprend encore un film Player et une nouvelle archive Mac.

## Livraison vérifiée

Build Mac Apple Silicon `20260928T124023Z-61d51ed1`, signature locale validée par le script de build ; ZIP `artifacts/release/standing-demo-mac-v03/Demo-personnages-debout-v03-Mac.zip`, intégrité unzip vérifiée. Film Player réel36s : `artifacts/art/standing-life-v03/player/personnage-debout.mp4`.

Images259,260,261 inspectées à nouveau : la pose conserve sa direction au lieu de se retourner brièvement. Sur864images, variation maximale du lacet entre images : 179.996° avant, 4.683° après. Preuve `artifacts/art/standing-life-v03/continuity-check.json`. L'ancien saut90→−89,996→90 est remplacé par90→90→90.

Le film et le test de régression confirment la correction de ce raccord précis. Ils ne constituent pas une validation esthétique de toute l'animation ni une intégration réseau. Sources et nouvelle preuve restent séparées des livraisons précédentes ; empreintes Unity dans `artifacts/art/standing-life-v03/source-files.json`.
