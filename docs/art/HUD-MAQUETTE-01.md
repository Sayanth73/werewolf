> **Décision prioritaire du 28 septembre 2026 :** obligation Apple Design retirée pour tous les agents. Les mentions de ce skill ci-dessous sont historiques et ne doivent plus être exécutées. Les maquettes validées priment sur les anciens choix de style ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.

# Maquette HUD 01 — proposition, pas implémentation

Capture support : `artifacts/art/village-preview-v22/fire-Day-100.png`. Maquette raster via imagegen intégré, destinée à discuter tailles et emplacements, sans changer Unity. Conserver village, personnages, feu et lumière existants.

Proposition : vote diurne, fil bas gauche, carte personnelle Sorcière haut droite, phase/temps en haut, pseudos et compteurs sur les personnages, repère de sa cible. Petit rappel « Vous recevez 1 vote » proposé en bas au centre pour rendre ses propres voix consultables en première personne ; ce placement reste à valider. Pas de potions affichées hors tour Sorcière. Pas de skin Maire/Loup créé dans cette maquette de disposition.

Référence : `docs/REFERENCE-LOUPGAROU.md` et `docs/reference-plugin/04-visibilite-chats-et-interactions.md` §§4–5 : carte privée, statut Capitaine public, informations de vote réservées aux audiences autorisées. Aucun rôle secret des autres exposé. Apple Design : typographie système, hiérarchie sobre, contraste et petites surfaces pour préserver la scène. L'image générée ne valide ni interactions, ni rendu Unity, ni accessibilité à 150 %.

Le fond provient du jeu ; la superposition et les éventuels écarts du fond sont issus d'une génération d'image. Ne pas présenter cette proposition comme une capture du HUD implémenté.

Image livrée : `docs/art/concepts/hud-v01/vote-du-village.png`. Prompt : `docs/art/concepts/hud-v01/prompt.txt`. Inspection : cinq lignes de fil lisibles, carte privée Sorcière, compteurs 1/2 et marqueur de choix au-dessus des avatars, retour local sur les voix reçues. La génération a légèrement réinterprété le fond ; elle sert à valider la disposition et non à proposer une modification artistique du village. Le skin Maire de Lina n'est pas représenté dans cette première proposition. Aucune approbation présumée, aucune modification Unity.
