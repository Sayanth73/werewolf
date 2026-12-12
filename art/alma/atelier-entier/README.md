# Reconstruire les deux poses d’Alma

Partir de ce dossier dans une copie complète de `art/alma`. Installer Python 3.12, Node.js, Blender 4.3.2 avec les modules FBX et glTF, puis ouvrir un terminal Bash. Les scripts système utilisent les dépendances ci-dessous. Blender emploie son propre Python.

```bash
python -m venv .venv
source .venv/bin/activate
python -m pip install -r requirements.txt
npm install --no-save --no-package-lock gltf-validator@2.0.0-dev.3.10
(
  cd ../atelier-mains
  mkdir -p renders
  python construire.py vote-2 appui-2 hanche-2 prise-2 pieds-2
)
bash produire.sh
python boucles.py
blender -b -t 2 --python-exit-code 1 -P verifier_rig.py -- jeu jeuvote
blender -b -t 2 --python-exit-code 1 -P relecture.py
```

Les maillages intermédiaires sont dans `brut/`, les scènes Blender et les fichiers d’échange dans `export/`, les mesures et les journaux dans `essais/`. Les deux armatures partent des positions de repos. Les scripts convertissent les centimètres de l’atelier en mètres à la création des objets Blender.

Pour les images haute définition, installer aussi ImageMagick 7 et Intel Open Image Denoise 2.3.3. Placer `oidnDenoise` dans le PATH ou affecter son chemin complet à la variable OIDN.

```bash
python construire.py .92 1 final finalvote
python verifier.py final finalvote
bash voir.sh 810 16 final 0 face plan
bash voir.sh 568 9 final clin ouvert
bash voir.sh 880 16 finalvote table
```

Le dossier `releve/` conserve des mesures 2D de l’ancienne prise de parole. La vidéo source est privée. Ces données sont indépendantes de la reconstruction et des deux boucles d’animation.
