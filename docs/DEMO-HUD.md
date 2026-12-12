> **Personnage animé — essai du 28 septembre :** le raccourci ouvre maintenant le build Mac `20260928T095720Z-2794a1c7`, qui conserve ce HUD et ajoute l’assise corrigée et un Idle36s. Voir `docs/art/SEATED-LIFE-2026-09-28.md`.

> **Version visuelle corrigée — 28 septembre :** utiliser désormais `artifacts/builds/20260928T092627Z-cd20ba83/macos/WerewolfPhase01.app` (le raccourci est mis à jour). Captures réelles `artifacts/art/hud-v05/`. Carte illustrée, flacons, cadres fins, texte régulier, chat avec accents et chevrons distincts. Détails : `docs/art/HUD-CORRECTION-MAQUETTE-2026-09-28.md`. La vidéo et les builds décrits plus bas concernent l'ancienne version v03.

> **Décision prioritaire du 28 septembre 2026 :** obligation Apple Design retirée pour tous les agents. Les mentions de ce skill ci-dessous sont historiques et ne doivent plus être exécutées. Les maquettes validées priment sur les anciens choix de style ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.

# Démo HUD discret — 28 septembre 2026

## Version à ouvrir

Build final : `artifacts/builds/20260928T083530Z-654be410`.

- Mac Apple Silicon : `macos/WerewolfPhase01.app` ; raccourci `artifacts/release/hud-preview/Ouvrir-le-jeu.command`.
- Windows x64 : paquet dans `windows/`. Compilation réussie, pas d'essai physique Windows sur cette livraison.
- SHA-256 archive Mac : `95035b64ed07f380abc5bbefc51976a0054fabe46e2ff2898aaf508bfb4f7ac2`.
- SHA-256 archive Windows : `808b74ab148aa7255ab309b487bb7eb16f100d7bf98027e83d839e68708d4a35`.
- SHA-256 des sources compilées : `3bc7330f8a3e07cddb6a8e7fa994534dc3cded7cfab1413941046d799c23fc9f`.

## Parcours

Créer/rejoindre un salon comme auparavant. En partie, la scène reste visible : rôle en haut à droite, phase/minuteur en haut, événements et conversation en bas à gauche. Les votes se font directement sur les joueurs ; les voix reçues et la cible choisie ont leurs repères.

`T` ouvre la saisie ; `/` prépare une commande. Entrée envoie ; Échap referme la saisie. Quand le chat est ouvert, molette/Page précédente/Page suivante parcourent son historique. `/loup message`, `/village message` et `/morts message` suivent les permissions du serveur. `/couple message` affiche une indisponibilité explicite : aucun couple n'existe dans le périmètre actuel, aucun message ne bascule en public.

Sorcière : Vie/Mort/Passer, puis clic distinct sur une cible admissible. Vie vise la victime des loups ; Mort un vivant admissible, soi compris. Pas de confirmation. Voyante : résultat privé dans le fil. Échap hors saisie ouvre le menu volontaire ; `M` conserve le contrôle du micro. Les réglages de texte et contraste restent disponibles.

## Preuves

Captures réelles : `artifacts/art/hud-v03/{witch,wolf,seer}/`. Les trois `result.txt` indiquent Passed ; chaque parcours utilise six sessions TLS locales automatisées.

- `witch/village-votes-100.png` et `village-votes-150-small.png` : compteurs, maire, fil de votes et annulation.
- `witch/witch-choice-100.png`, `witch-choice-150.png`, `witch-target-100.png`, `witch-used-100.png` : choix puis action directe.
- `wolf/wolves-100.png` : allié rouge, apparence nocturne et message privé.
- `seer/seer-result-100.png` : vision privée sans grande fenêtre.

Voir `docs/art/HUD-INTEGRATION-2026-09-28.md` pour les itérations, les limites visuelles et les tests. Les illustrations des cartes et les apparences 3D restent provisoires ; cette livraison ne prétend pas reproduire les maquettes pixel pour pixel.

## Référence conservée

`docs/REFERENCE-LOUPGAROU.md` puis référence04 §§1–5 : informations privées, canaux et visibilité par destinataire. Référence01 « Votes/Capitaine » : vote, changement, annulation et succession ; référence02 « Voyante/Sorcière » : pouvoirs inchangés. Apple Design appliqué aux interfaces/typographie, avec inspection du Player à 100/150 %. Le décor, le sol, les nuages et le foyer v22 sont conservés.

## Dernière validation

PlayMode final après les derniers ajustements : **144/144**, zéro échec, `artifacts/tests/20260928T084003Z-52daa993/results.xml`. EditMode **138/138** sur la passe de commandes (`20260928T081214Z-337dac37`). Les trois parcours Mac v03 passent ensuite, et une partie complète rejoint le résultat Village avec convergence des six participants.

Vidéo : `artifacts/movies/20260928-hud-v03/partie-complete.mp4` — 1 min 55, vrai framebuffer du Player, six participants automatisés, horloge accélérée, sans audio. `result.json` confirme consultation Voyante, soin de première nuit, élection, élimination d'un loup et poison de seconde nuit ; `video.json` décrit l'enregistrement. Des images du début, du jeu et du résultat ont été inspectées. Ce film n'est pas un essai humain du vocal ou d'Internet.
