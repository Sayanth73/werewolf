> **Décision prioritaire du 28 septembre 2026 :** obligation Apple Design retirée pour tous les agents. Les mentions de ce skill ci-dessous sont historiques et ne doivent plus être exécutées. Les maquettes validées priment sur les anciens choix de style ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.

# Feu v22 — lumière mobile au sol

Retour du créateur : le petit feu v21 est en progrès, mais la lumière projetée au sol paraît trop fixe. Conserver la taille des flammes v21.

La lampe publique avait une oscillation de position de seulement 3 cm et une faible variation d’intensité. Remplacement par des variations continues irrégulières : deux fréquences de bruit pour l’intensité, déplacement horizontal borné dans le foyer (±24 cm maximum théorique), hauteur 0,46–0,66 m et portée variant au maximum de ±7 %. Intensité bornée à 58–142 % de la base v20/v21 ; pas de saut aléatoire entre images ni d’orbite répétitive. Les valeurs réelles du bruit restent généralement en deçà des bornes.

Référence : `docs/REFERENCE-LOUPGAROU.md` → `docs/reference-plugin/04-visibilite-chats-et-interactions.md` §§1–2,5. Adaptation artistique Unity de l’éclairage public ; conserver les droits de visibilité, le placement des sièges et le ciblage par avatar. Aucune donnée secrète, aucun collider, aucune modification d’interface. Apple Design hors périmètre. Le réglage public jour/nuit reste la base de l’intensité. Ce changement ne crée pas les ombres ponctuelles mobiles de la référence (désactivées dans le pipeline actuel).

Validation prévue : compilation Mac/Windows, capture réelle jour/nuit, comparaison temporelle de la luminosité sur une zone fixe de pavage. L’avis esthétique reste ouvert.

Validation réalisée : builds Mac/Windows `20260927T162457Z-cd43ceb8`, source `66618928a3175e06d2254aa31cbaa71d2364f4c5e061c699d2df7b586e288ec7`. Captures complètes jour/nuit de 201 images à 10 Hz dans `artifacts/art/village-preview-v22/`. Images nocturnes moyenne/claire/sombre inspectées depuis le banc. La zone fixe de pavage (x300,y630,100×60) passe d’un écart-type de luminance vidéo 1,24 en v21 à 6,03 en v22, avec moyenne proche (75,07 → 75,79). Cela confirme une variation visible et non une simple hausse constante de lumière ; ce n’est pas une mesure photométrique ni une validation esthétique. Mesures dans `ground-luminance-comparison.json`. Runtime : zéro ancien cône visible, quatre couches, zéro collider. Les petites flammes sont inchangées ; droits et ciblage préservés par le périmètre du diff. Pas de nouveau test de mécanique pour ce réglage visuel ; Windows compilé mais non essayé physiquement.

Retour du créateur après visionnage : « incroyable ». Version v22 du feu et de sa lumière retenue comme référence artistique à conserver ; cette validation porte sur ce foyer, pas sur tout le village.
