# Contrôle IK du villageois — Blender 5.2.2

Le rig actuel conserve exactement la pose debout lors du passage FK → IK. Avec les quatre chaînes activées sur la pose de repos, les articulations restent aux mêmes coordonnées et la dérive maximale mesurée sur 8 674 sommets du mesh dense est inférieure à 0,01 mm. Les contrôles atteignent les cibles des poses test avec une erreur d'environ 0,05 mm.

| Chaîne | Angle actuel | Tête du pôle au repos (m) | Articulation avec contrôles animés (m) |
| --- | ---: | --- | --- |
| Bras L | −54,129° | (0,48949 ; −0,48380 ; 1,14993) | (0,3785 ; −0,0334 ; 1,1194) |
| Bras R | −125,871° | (−0,48949 ; −0,48380 ; 1,14993) | (−0,3785 ; −0,0334 ; 1,1194) |
| Jambe L | −61,770° | (0,35185 ; −0,47786 ; 0,52612) | (0,1397 ; −0,4440 ; 0,8569) |
| Jambe R | −118,230° | (−0,35185 ; −0,47786 ; 0,52612) | (−0,1400 ; −0,0250 ; 0,5200), au repos |

La pose test place les deux mains devant la poitrine, lève le pied gauche et garde le droit au sol. Pour obtenir une flexion naturelle, les pôles suivent le geste : `CTRL_Coude.L/R` à (±0,38 ; −0,03 ; 1,12) et `CTRL_Genou.L` à (0,14 ; −0,45 ; 0,86). Si seules les poignées bougent et que les pôles restent au repos, les articulations partent vers l'avant et l'extérieur ; c'est le comportement normal de ces pôles placés pour assurer la continuité FK → IK.

La cinématique des articulations et la conservation du repos sont validées. Sur cette pose volontairement forte, le gilet s'étire encore aux épaules : c'est une limite de pondération et de déformation du prototype, indépendante du calcul IK.

Le rendu [posed-controls-front.png](posed-controls-front.png) montre la pose obtenue. Les mesures détaillées et les essais d'angles sont dans [ik-metrics.json](ik-metrics.json). Le script [check_villager_ik_v2.py](../../../../tools/blender/check_villager_ik_v2.py) recharge le `.blend` principal en mémoire et ne l'enregistre jamais.
