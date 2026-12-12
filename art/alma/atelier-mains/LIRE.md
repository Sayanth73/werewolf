# Alma · Contrôle des gestes

Cette étude documente les mains et les appuis avant leur raccordement au corps reconstruit. La [scène complète](../README.md) intègre la seconde version des gestes. Les rendus de détail des deux versions sont dans [rendus/etudes](../rendus/etudes/).

## Périmètre

La version « Avant » reconstruit les bras avec les points et rayons des anciennes courbes, dans le repère utilisé par le personnage. La reconstruction retrouve 252 144 triangles pour les deux bras debout et 248 444 pour les bras au vote. La profondeur mesurée sur les sommets de l’anse retrouve 15,06 mm. Le contact le plus bas sur la table retrouve −0,066 mm, au poignet. Cela ne prouve pas l’identité de tous les sommets.

Le tablier de fond est un volume témoin. La ceinture, l’anse et les semelles utilisent les courbes de construction de la première étude. Les accessoires sont limités aux zones nécessaires aux contrôles. Pour chaque angle, la caméra et les lampes sont identiques entre les deux prises. Les scènes utilisent des couleurs d’étude. Les ongles et le relief des articulations sont plus détaillés dans la seconde prise.

## Vérifications

- Le vote distingue le pouce de la paume et montre les trois doigts repliés de face et de dessous.
- Pour l’appui, le contrôle examine la peau dans un rayon horizontal de 14,5 mm autour du centre de chaque ongle et mesure son point bas par rapport au plan du plateau. On vérifie séparément le niveau de l’avant-bras. Cela ne modélise pas la pression de la peau sur le bois ni les creux entre lattes.
- Pour la prise, le contrôle échantillonne les sommets, les milieux d’arêtes et les centres des triangles de l’anse. Les valeurs négatives indiquent un enfoncement dans la main. L’écart résiduel est inférieur à 0,1 mm dans cette pose. Il reste à contrôler les collisions et le déplacement de la lanterne sur une séquence.
- Pour la hanche, la phalange distale suit la ceinture. Le contact complet dépendra du vêtement final.
- Les deux semelles portent au talon et à l’avant du pied. Le bout reste relevé.
- Pour chaque main corrigée, la surface de peau forme une seule composante fermée, sans arête partagée par plus de deux faces ni tunnel parasite. Chaque ongle est une surface distincte. Ces critères ne valident ni les déformations ni le coût dans Unity.

À contrôler sur Alma entière avant tout passage au squelette, en plus des quatre contacts, la zone de recouvrement du visage par la main et la lanterne autour de 70° dans la rotation debout. Les poses sont fixes. Les cinq scènes isolées ne constituent pas un personnage jouable.

## Régénération

Le repère de travail est en centimètres avec X vers la droite de l’image de face, Y vers le spectateur, Z vers le haut. Le script Blender convertit les dimensions en mètres et corrige le sens des faces. Les positions sont celles de la scène d’étude. Pour le vote, le sol est à 28 cm et le plateau à 102,5 cm. La pose debout a son sol à zéro. Le modèle GLB de chaque étude contient une portion du bras et les accessoires locaux utiles.

Python utilise NumPy, SciPy, scikit-image, VTK et Pillow. Rendu avec Blender 4.3.2, ImageMagick et Open Image Denoise 2.3.3. La variable OIDN désigne le chemin de oidnDenoise.

```sh
mkdir -p renders sources mobile
python construire.py
python controle.py
python securiser.py
bash voir.sh 808 14 vote-1 appui-1 prise-1 hanche-1 pieds-1
bash voir.sh 808 16 vote-2 appui-2 prise-2 hanche-2 pieds-2
cp renders/*.jpg sources/*.glb mobile/
python securiser.py --final
```
