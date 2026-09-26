---
phase: 05-parler-ensemble-selon-son-tat-dans-la-partie
plan: "01"
subsystem: audio
tags: [unity, ima-wav, adpcm, ffmpeg, audio-source, tdd]
requires:
  - phase: 04-jouer-avec-les-cinq-r-les-et-leurs-permissions
    provides: Partie et permissions existantes à préserver
provides:
  - Codec IMA-WAV original, blocs autonomes mono 16 kHz de 321 échantillons
  - Lecture synthétique Unity par AudioSource et AudioClip streaming, 11 flux maximum
  - Oracle FFmpeg indépendant dans les deux sens
affects: [05-02, 05-03, 05-04, 05-05, 05-06, 05-07, 05-08]
tech-stack:
  added: []
  patterns: [blocs audio autonomes, génération de révocation, tampon SPSC borné]
key-files:
  created:
    - Unity/Assets/Scripts/Multiplayer/VoiceCodec.cs
    - Unity/Assets/Scripts/Multiplayer/VoicePlayback.cs
    - Unity/Assets/Tests/EditMode/VoiceCodecTests.cs
    - Unity/Assets/Tests/PlayMode/VoicePlaybackTests.cs
  modified:
    - tools/unity/voice_codec_oracle.py
key-decisions:
  - "L'encodeur choisit l'indice IMA initial qui minimise l'erreur de chaque bloc autonome."
  - "La lecture attend trois blocs, plafonne à huit par émetteur et abandonne les blocs vieux de plus de 200 ms."
patterns-established:
  - "Le callback PCM lit des buffers préalloués publiés atomiquement ; le changement de génération rend les anciens buffers muets."
requirements-completed: []
duration: 12min
completed: 2026-09-26
---

# Phase 05 Plan 01: Codec et lecture synthétique

**Le codec IMA-WAV mono 16 kHz produit des blocs autonomes compatibles avec FFmpeg, puis une vraie AudioSource Unity consomme le signal synthétique depuis un tampon borné.**

## Référence de fonctionnement

`docs/REFERENCE-LOUPGAROU.md` et `docs/reference-plugin/04-visibilite-chats-et-interactions.md` §§1–6, 8 et 10 : visibilité, canaux de lecture/écriture et votes restent séparés de la voix ; les actions secrètes ne doivent pas créer d'indice sonore. Le vocal est l'adaptation Unity D-01/D-03/D-05 de `05-CONTEXT.md`, absente du plugin. Vérification : le diff ne touche ni vote, ni Sorcière, ni texte, ni scène ; seuls des signaux numériques synthétiques entrent dans ce banc local. Les permissions de la future voix seront vérifiées dans les plans suivants.

## Tâches et commits

1. **RED synthétique** — `0b7034e` : contrats et tests compilants. XML PlayMode `artifacts/tests/20260926T195146Z-bd2dfe79/results.xml` : assertion AudioSource manquante ; XML EditMode `artifacts/tests/20260926T195159Z-5aa4155d/results.xml` : trois assertions codec en échec. Aucun test absent ni erreur de compilation.
2. **GREEN codec** — `81b40e3` : prédicteur et indice IMA saturés, validation stricte des blocs 164/256 octets, oracle indépendant.
3. **GREEN lecture** — `674f09f` : callback d'AudioClip streaming attaché à AudioSource, buffers préalloués de huit blocs pour onze émetteurs, démarrage à trois blocs, limite de 200 ms, anti-doublon, trou rendu en silence, gain fixe 1/11, reset par génération et Stop.

Les quatre nouveaux scripts/tests ont leurs `.meta` Unity. Aucun paquet n'a été ajouté.

## Vérification

- Oracle entrant régénéré par `python3 tools/unity/voice_codec_oracle.py` : six blocs FFmpeg de 256 octets, 505 échantillons chacun ; décodage C# octet pour octet. Les trois hashes WAV et PCM du manifeste correspondent à `05-CODEC-ORACLE.md`.
- EditMode `VoiceCodecTests` : 3/3, XML `artifacts/tests/20260926T195348Z-ce048590/results.xml`.
- Oracle sortant `python3 tools/unity/voice_codec_oracle.py --verify-encoded artifacts/voice-preflight/csharp-encoded` : 49 blocs C# de 164 octets, 15 729 échantillons FFmpeg identiques au décodeur C# (`87a91ec455a0dd7152cf6fd3aa084bbe0250ea2a10f2daa786f0045fe53844d0`), NRMSE 0,01370 (seuil 0,08), ratio RMS hors premier bloc 1,00006 (plage 0,8–1,2). Comparaison directe à l'index 0, sans décalage d'échantillon.
- PlayMode `VoicePlaybackTests` : 2/2, XML final `artifacts/tests/20260926T200118Z-9e1d56c6/results.xml`. Le callback réel a consommé un ton non nul ; reset rend le silence ; buffer8, onze sources, refus de doublon et ancienne génération, exclusion du local, destruction de la source après Stop sont vérifiés.
- Revue ciblée : `git diff --check` propre ; aucun nouveau point d'entrée réseau, microphone, UI ou fichier de scène. Les fichiers d'art préexistants n'ont pas été indexés.

## Écarts et limites

**[Règle 1 — test]** Le premier test de borne utilisait par erreur une génération 2 alors qu'Initialize crée la génération 1 : il passait sans rien enfiler. Corrigé avant le dernier GREEN ; l'assertion vérifie désormais exactement 8 blocs et 11 sources.

**[Règle 3 — moteur audio]** La première attente PlayMode était trop brève : Unity précharge plusieurs callbacks silencieux au démarrage du clip. Le test attend désormais le callback réellement consommateur et maintient des blocs synthétiques pendant l'attente, sans invoquer directement la méthode de décodage audio. Le Stop Unity détruit le composant à la frame suivante ; le test attend cette frame.

Ce plan ne capture aucun micro, n'ouvre aucun socket vocal et ne prouve ni intelligibilité humaine ni qualité réseau. VOICE-01 reste partielle jusqu'aux autres plans et à la recette humaine Mac/Windows. Aucun jugement esthétique ou physique du créateur n'est inféré.

## Self-Check: PASSED

Fichiers du plan présents ; commits `0b7034e`, `81b40e3`, `674f09f` visibles dans Git ; XML GREEN et résultat oracle présents. Aucun stub empêchant l'objectif local ; aucun nouveau point de confiance réseau.
