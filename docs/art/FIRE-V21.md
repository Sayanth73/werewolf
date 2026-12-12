> **Décision prioritaire du 28 septembre 2026 :** obligation Apple Design retirée pour tous les agents. Les mentions de ce skill ci-dessous sont historiques et ne doivent plus être exécutées. Les maquettes validées priment sur les anciens choix de style ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.

# Feu v21 — flammes compactes

Retour du créateur : toutes les flammes sont trop hautes, le feu paraît trop grand. Correction ciblée de leur volume, sans reconstruire le foyer.

Hauteur des particules 0,40–0,62 au lieu de 0,85–1,25 (environ moitié). Largeur 0,30–0,44 au lieu de 0,46–0,65. Émetteur abaissé de 0,43 à 0,34 ; vitesse de montée 0,05–0,10 au lieu de 0,12–0,23, durée 0,55–0,95 s au lieu de 0,7–1,3 s. Rayon et turbulence réduits pour garder les flammes parmi les bûches. Animation de texture et déformations conservées.

Référence : `docs/REFERENCE-LOUPGAROU.md`, puis `docs/reference-plugin/04-visibilite-chats-et-interactions.md` §§1–2,5. Effet public seulement, ni collider ni changement des permissions de visibilité ou du ciblage. Vérification : diff limité aux paramètres de particules, compilation et capture du Player depuis les bancs. Apple Design hors périmètre de cet effet 3D. Le résultat reste soumis au jugement esthétique du créateur.

Vérification locale : builds Mac/Windows réussis `20260927T161937Z-ab26ecdb`, source `b6baad2f8779092364155df2d5daddf59539f08171dec935c8d70860db89c5b6`. Capture réelle complète `artifacts/art/village-preview-v21/`, vidéos jour/nuit de 201 images à 10 Hz et vues depuis les bancs. Premier lancement fermé prématurément, seconde prise complète réussie. Images jour/nuit inspectées : flammes proches du sommet des bûches, volume nettement réduit ; avatars en face dégagés. Log runtime : anciens cônes visibles 0, quatre couches, colliders 0. Windows non essayé physiquement. Aucun test de mécanique supplémentaire pour cette correction de paramètres visuels.
