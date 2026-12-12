# Ambiance sonore v01 — 29 septembre 2026

Demande : ajouter effets et musique, commencer par feu/village/transitions. Implémentation initiale originale synthétisée, sans banque ni service payant. Avis artistique à recueillir ; ne pas qualifier ces sons d'enregistrements réalistes.

## Référence conservée

docs/REFERENCE-LOUPGAROU.md puis docs/reference-plugin/04-visibilite-chats-et-interactions.md §§1–5,8,10 : sélection secrète inaudible aux voisins, retours de pouvoir privés. `VillageSoundscape` lit uniquement la GameView du destinataire. L'ambiance dépend de `ScenePeriod`, jamais du rôle actif ou du réveil des autres. Les pas/vêtements des avatars ne sont pas ajoutés dans cette passe afin de ne pas introduire d'indices nocturnes.

## Implémentation

- Feu et vent continus, oiseaux espacés le jour, insectes la nuit.
- Deux compositions originales modales de48s, instruments synthétiques doux. Mélange jour/nuit sur4s, démarrage progressif.
- Musique abaissée à30% de son niveau lorsqu'une voix autorisée est effectivement parlée/lue, retour progressif. Voix inchangée.
- Sons locaux : propre vote modifié dans le même tour, résultat Voyante et consommation de potion reçus dans sa propre vue. Transitions publiques et début de partie ; bref signal des nouvelles morts publiques en journée. Aucun son spatialisé de pouvoir d'un autre joueur.
- Réglages persistants : voix (existant), musique45% par défaut, effets/ambiance65%. Réglages accessibles dans Accessibilité et panneau audio existant, même composition/style. Possibilité de couper chaque catégorie.
- Sources audio2D pour cette première passe ; placement spatial du feu à travailler ultérieurement si nécessaire.

## Sources et contrôles

`tools/audio/generate_soundscape.py`, graine290926, génère12 WAV mono22050Hz dans `Unity/Assets/Resources/Audio/`. Total9,3Mo. Rapport durées/crêtes/RMS `art/audio/asset-report.json`, aucun échantillon écrêté, fondus courts aux raccords.

`art/audio/soundscape-preview.mp3` : montage sonore de26s, jour vers nuit, baisse de musique simulée à6–9s. Ce n'est PAS une capture du mix réel du Player et n'inclut pas de microphone humain.

Test PlayMode `VillageSoundscapeTests` passé :12 clips disponibles,7 sources, coupure musique/effets indépendante de la voix, réactivation effets sans musique. Résultat `artifacts/tests/20260929T203227Z-b8836796/results.xml`. Pas de validation esthétique/auditive par le créateur, ni de test de mixage avec plusieurs micros humains. Les recettes Steam distantes restent ouvertes.

## Livraison vérifiée

Build Mac et Windows : `artifacts/builds/20260929T203312Z-5d10def2/`. Les deux archives passent `tools/unity/build.py --verify-artifacts`. Mac : `macos/WerewolfPhase01.tar.gz` ; Windows : `windows/WerewolfPhase01.zip`.

Le nouveau Player Mac démarre et crée un salon Steam privé : `artifacts/audio-v01/smoke.json`, initialized=true, hosted=true, state=Joined. Aucun test Windows exécuté ni essai Internet entre amis. Le contrôle graphique du panneau audio n'a pas pu être achevé (accès fenêtre indisponible) : lisibilité et clavier aux différentes échelles restent à vérifier, sans prétendre à une fidélité visuelle validée.
