# Alma · repères de jeu facial

`courbes.csv` contient les 173 images de la prise `Nez.mp4`, lues à 30 images par seconde. Les mesures portent sur le rendu 2D. Le point de départ est l’image zéro. Dans une scène Blender qui démarre à 1, ajouter une image à `frame`. Pour une autre cadence, utiliser le temps `t` en secondes.

| Colonne | Lecture |
| --- | --- |
| `jaw_open` | Ouverture visible entre les deux lèvres, dents incluses. Le maximum vaut 1 pour 48 pixels. Calibrer séparément la rotation de la mâchoire et le déplacement des lèvres. |
| `lip_width` | Largeur des lèvres corrigée par la distance entre les yeux et ramenée entre 0 et 1. Au repos elle est proche de 0,68. |
| `rounding` | Resserrement estimé par la largeur. Le son « ou » atteint 1. Éviter de cumuler le resserrement complet avec celui de `lip_width`. |
| `smile` | Remontée moyenne des commissures entre 0 et 1, corrigée du roulis et d’une fraction de l’ouverture. |
| `asymmetry` | Décalage entre les commissures de −1 à 1. Positif quand la commissure gauche d’Alma est plus haute. |
| `blink_L`, `blink_R` | Fermeture de chaque œil estimée par la partie visible des iris. Zéro correspond à un œil ouvert et 1 à un œil fermé. Gauche et droite sont celles d’Alma. |
| `nose_x_px`, `nose_y_px` | Milieu des narines en pixels depuis le coin supérieur gauche, Y vers le bas. Ce repère suit le mouvement global de la tête. |
| `roll_deg` | Angle entre les reflets des yeux, en degrés. Positif dans le sens horaire à l’écran. Interpolation pendant les clignements. |
| `aperture_px`, `width_px` | Hauteur centrale et largeur de la fente labiale en pixels, avant normalisation. |

Les clignements culminent aux images 13–14, 79–81 et 151–152. Les grandes ouvertures apparaissent notamment aux images 30 et 104, et les lèvres se resserrent au maximum à l’image 64. Le mouvement de la tête, les ombres et la visibilité des dents influencent ces estimations. La profondeur des lèvres, la rotation exacte des os et les phonèmes ne peuvent pas se déduire directement de ces mesures.

## Reproduction et contrôle

Avec Python, NumPy, SciPy, FFmpeg et FFprobe, exécuter `python relever.py chemin/vers/Nez.mp4`. Le script vérifie la cadence, le nombre d’images et la continuité de la position du nez. Il recoupe l’ouverture et la largeur avec 13 mesures visuelles approchées, à 4 et 9 pixels près respectivement, puis vérifie plusieurs états des yeux, des commissures et des lèvres. Ces tolérances servent à détecter les erreurs de suivi sur la prise. Elles ne garantissent pas la précision de toutes les images ni celle d’une future animation.

Empreinte SHA-256 de la référence 640 × 800 utilisée
`45187cac0be15c2e596fa6bed02f2c7ffce011c75758508dc9e248e4afc93da8`
