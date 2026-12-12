# Vraie ouverture de bouche — v02, 28 septembre 2026

## Demande et référence

Le créateur rejette la bouche v01 : lèvres toujours jointes, pas de dents, langue ou intérieur visibles. Il autorise explicitement le remodelage du visage dans Blender pour séparer les lèvres, construire une cavité, des dents et une langue et articuler la mâchoire.

Référence permanente : `docs/REFERENCE-LOUPGAROU.md`, « Décisions exprimées » ; `docs/reference-plugin/04-visibilite-chats-et-interactions.md`, §§1–2 (visibilité et communication distinctes), §5 (avatar à sa place), §8 (indices privés). Il s'agit d'une adaptation visuelle Unity demandée par le créateur. Le routage audio, le secret des rôles, les votes et les gestes ne changent pas. Vérification : l'activation reste celle des voix autorisées sur les avatars visibles ; aucun nouvel indicateur de rôle n'est envoyé.

## Critères à satisfaire

- Lèvres séparables avec un véritable trou dans la surface ; une déformation d'un visage fermé ne suffit pas.
- Cavité derrière les lèvres ; dents supérieures/inférieures et langue modélisées, visibles à l'ouverture.
- La mâchoire, les dents inférieures et la langue accompagnent l'ouverture ; le haut du visage conserve sa forme.
- Bouche fermée cohérente avec le personnage existant ; pas de plaque, ovale extérieur ni grimace permanente.
- Source Blender modifiable, original du personnage conservé ; quatre animations de pas et correctif v03 inchangés.
- Validation par gros plans fermée/intermédiaire/ouverte de face et de trois quarts, puis dans le Player Unity. Les tests ne constituent pas une approbation esthétique.

## Intégration prévue

Un `MouthOpen` animé par l'enveloppe vocale existante. Sous-matériaux dédiés à la cavité, aux dents et à la langue : l'importeur Unity ne doit pas leur appliquer la texture de peau. Les bords des lèvres restent distincts à l'import. Le corps local filtré ne doit pas afficher de dents/langue flottantes devant sa caméra.

## Preuves

À compléter après exécution. L'existence d'une shape key et une variation numérique de son poids ne valident pas l'ouverture : un test géométrique doit atteindre la cavité, les dents et la langue à travers les lèvres ouvertes, et vérifier leur masquage au repos. Des captures du vrai Player restent nécessaires.

## Rejet du premier candidat

Le créateur rejette explicitement le premier candidat : « l’ouverture de la bouche est horrible mais hardcore ». La capture Player confirme une ouverture en demi-disque trop grande, une dentition en perles et des raccords UV triangulaires au repos. Ce candidat n’est pas une livraison validée. Preuve conservée : `artifacts/art/articulated-mouth-v02/player-candidate/`.

Le test géométrique atteint bien cavité/dents/langue et constate leur masquage au repos (`artifacts/tests/20260928T192508Z-4062c687/results.xml`, 2/2). Cela **ne valide pas le rendu**. Deux essais précédents étaient faussés par la double application de l’échelle FBX dans la sonde ; `BakeMesh(baked, true)` compense désormais cette échelle et la hauteur réelle de bouche est contrôlée.

Reprise : conserver le visage neutre et ses UV, petite ouverture de parole, commissures ancrées, vraie continuité des lèvres, dentition discrète et jointive. Ne pas remplacer l’examen visuel par une valeur d’ouverture ou un test passé.

## Contrôles de reprise

- `artifacts/tests/mouth-regression-20260928T192709Z/results.xml` : 10/10 contrôles voix, expression et posture debout passent sur le premier FBX remodelé.
- Candidat réduit : ouverture maximale 11,06 mm, raccord UV pris dans un îlot sain et couronnes jointives. Le Player `20260928T192933Z-f61edd91` confirme la disparition des triangles noirs au repos ; preuve `artifacts/art/articulated-mouth-v02/player-revised/`.
- Le contrôle géométrique de ce candidat détecte encore une langue masquée par le plancher de la cavité, même en plongée. Cette limite déclenche une correction du volume intérieur ; ne pas considérer ce candidat comme terminé.

## Candidat corrigé présenté au créateur

- Build Mac Apple Silicon : `artifacts/builds/20260928T193627Z-9a965c12/macos`, signature et paquet contrôlés par le script de build. ZIP : `artifacts/release/articulated-mouth-v02-mac/Loup-Garou-bouche-v02-Mac.zip`. Manifest SHA256 de tous les assets (y compris non suivis par Git) dans le même dossier.
- Deux tests géométriques passent : `artifacts/tests/20260928T193606Z-02dc6118/results.xml`. Ouverte, la grille frontale atteint 81 faces de cavité, 44 de dents et 20 de langue ; fermée, aucun rayon n’atteint dents/langue (3 atteignent la fente de cavité). Le corps local filtré ne conserve aucune face orale et le mouvement reste limité au bas du visage.
- Vidéo du vrai Player : `artifacts/art/articulated-mouth-v02/player-reviewed/bouche-corrigee.mp4`, 24 s, 1280×720, 24 i/s, voix synthétique enregistrée. États fermé, moitié, maximum, repos ; voix de 8 à environ17 s ; trois-quarts à18–22s. Captures fermée/demi/ouverte/trois-quarts examinées localement.
- La couture triangulaire du candidat rejeté est supprimée. L’ouverture centrale est ramenée de27,87 à11,06mm. Les dents sont des couronnes plus jointives ; le volume de cavité entoure maintenant la langue, qui suit la mâchoire.
- Limites : contour encore stylisé, un seul blendshape piloté par l’énergie vocale, aucune articulation phonémique. La vidéo utilise une voix enregistrée et ne remplace pas une recette avec microphones humains. **Avis esthétique du créateur encore ouvert** : son rejet du premier candidat demeure consigné et ne vaut pas approbation de celui-ci.

La visibilité et les droits vocaux de la référence04 §§1–2,5,8 sont conservés : aucune modification de routage, de rôles, de vote ou des destinataires de l’audio. Aucune phase ni recette humaine clôturée.
