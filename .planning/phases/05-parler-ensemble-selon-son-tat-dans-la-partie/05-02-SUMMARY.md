---
phase: 05-parler-ensemble-selon-son-tat-dans-la-partie
plan: "02"
subsystem: multiplayer-audio
tags: [tls, voice, audio, unity, bounded-queues]
requires:
  - phase: 05-01
    provides: IMA-WAV codec and Unity AudioSource playback
provides:
  - Bounded binary voice intent, access and projection contracts
  - Reliable TLS writer priority over expendable audio
  - Lobby-only authenticated voice routing into the real AudioSource callback
affects: [05-03, 05-04, 05-08]
tech-stack:
  added: []
  patterns: [separate audio admission, TLS-member identity, generation revocation, nonblocking audio callback]
key-files:
  created:
    - Unity/Assets/Scripts/Multiplayer/VoiceWire.cs
    - Unity/Assets/Tests/PlayMode/VoiceNetworkTests.cs
  modified:
    - Unity/Assets/Scripts/Multiplayer/TlsTransport.cs
    - Unity/Assets/Scripts/Multiplayer/LobbyProtocol.cs
    - Unity/Assets/Scripts/Multiplayer/LobbySession.cs
    - Unity/Assets/Scripts/Multiplayer/MultiplayerBootstrap.cs
    - Unity/Assets/Scripts/Multiplayer/VoicePlayback.cs
    - Unity/Assets/Tests/PlayMode/LobbyTransportTests.cs
    - Unity/Assets/Tests/PlayMode/VoicePlaybackTests.cs
key-decisions:
  - Voice remains salon-only and fails closed on game start until the 05-03 permission matrix.
  - The TLS writer gives pending reliable frames priority; an already-started TLS write cannot be preempted.
  - The playback ring retains recent immutable blocks under saturation and the audio callback skips a contended gate without waiting.
patterns-established:
  - VoiceIntent carries epoch, sequence and codec block only; the authority derives the author from its TLS member.
  - Voice queues have separate caps, freshness and admission from reliable game events.
requirements-addressed: [VOICE-01, VOICE-02]
requirements-completed: []
duration: 27min
completed: 2026-09-26
---

# Phase 05 Plan 02: Transport vocal salon — Summary

**Un signal IMA-WAV synthétique traverse deux sessions TLS et atteint le callback d’une vraie AudioSource Unity, avec identité liée au membre TLS et files audio séparées des commandes.**

## Référence et comportement préservé

`docs/REFERENCE-LOUPGAROU.md`, puis `docs/reference-plugin/04-visibilite-chats-et-interactions.md` §§1–6,8,10 : visibilité des avatars, canaux textuels et informations privées restent distincts ; les morts et les observateurs n’obtiennent aucun indice d’action secrète par ce transport. Le plugin ne définit pas de vocal : le salon tous-vers-tous est l’adaptation Unity D-01 de `05-CONTEXT.md`. Le vote par visée/clic et la Sorcière Vie/Mort → premier clic sans confirmation n’ont pas été modifiés. Vérification correspondante : tests des trames au socket et `GameChatNetworkTests` 10/10, plus absence de changement dans les scripts de vote et de pouvoirs.

## Livraison

- `VoiceWire` impose 176 octets pour une intention sans auteur déclaré, 192 pour une projection signée par l’autorité, et un accès fiable borné à onze identifiants audibles. Epoch, séquence, en-tête codec, direction et tailles sont validés. Protocole TLS version 11 ; format d’invitation WW2 inchangé.
- `TlsPeer` conserve les envois fiables et leur prédicat évalué sous writer avant allocation de séquence. Une file audio distincte limite à quatre blocs par auteur et quarante-quatre par peer, abandonne le plus vieux et tout bloc âgé de plus de 100 ms. Une commande en attente passe avant le prochain bloc audio ; une écriture TLS déjà commencée reste non préemptable.
- `LobbySession` admet au plus 60 blocs/s par membre avec burst six, reçoit les intentions dans une file distincte de `Queue`, borne les files d’entrée à quatre blocs par auteur et quarante-huit au total, et draine au plus vingt-quatre blocs dans deux millisecondes après les événements critiques, l’horloge et les commandes. L’hôte fournit l’auteur depuis `Member.Id`, exclut l’émetteur des destinataires et purge les générations aux entrées, départs, transitions, resets et fermetures. Le vocal de partie demeure fermé jusqu’à 05-03.
- `MultiplayerBootstrap` relie les blocs reçus au décodeur puis à `VoicePlayback`, et arrête la lecture à la fermeture. Une source synthétique est injectée seulement par les tests ; aucun microphone, autorisation OS, nouveau paquet ou service n’est introduit.

## Tests et commits

| Travail | Commits | Preuve |
|---|---|---|
| Contrat binaire RED/GREEN | `8c8f989`, `04ae388` | RED `artifacts/tests/20260926T200558Z-a5cb5e8a/results.xml` : assertion de décodage ; GREEN `20260926T200735Z-5087e097` |
| Priorité writer RED/GREEN | `3dee8e4`, `596cfbc` | RED `20260926T200831Z-2c79e4e4` : admission audio absente ; GREEN `20260926T201155Z-cc81d7a1` |
| Routage, saturation et lecture | `4b09fe3`, `bc7a954` | Premier parcours intégré RED `20260926T201328Z-3b2e563a` : callback sans son ; GREEN final VoiceNetworkTests 5/5 `20260926T203059Z-f8d76e76` |

Contrôles ciblés supplémentaires : `LobbyTransportTests` 13/13 (`20260926T202925Z-da38de4e`), `VoicePlaybackTests` 3/3 (`20260926T202437Z-445cf21a`), `GameChatNetworkTests` 10/10 (`20260926T202645Z-7751e535`). Les XML sont sous `artifacts/tests/`. Les tests couvrent vrai TLS local, auteur authentifié, absence d’écho local, compteur répété, direction interdite, taille/index de codec, saturation sans trou de séquence TLS, file fiable séparée, transition vers partie et callback AudioSource non nul. `GameChatNetworkTests.cs` n’a nécessité aucun changement.

## Écart corrigé pendant l’exécution

**[Règle 1 — lecture sous saturation]** Le lecteur 05-01 gardait huit blocs anciens quand le callback Unity arrivait tard ; 64/64 blocs avaient été jetés à plus de 200 ms, et aucun échantillon ne sortait. Avec l’extension de périmètre accordée par l’orchestrateur, `VoicePlayback` retient les huit blocs récents en références immuables, sans allocation dans le callback. Une prise de gate non bloquante saute un bloc lors d’une contention puis reprend au callback suivant. Le test vérifie la plage des huit dernières séquences et que deux callbacks progressent pendant que le producteur tient le gate. Commit `bc7a954` ; XML `20260926T202437Z-445cf21a` et `20260926T203059Z-f8d76e76`.

## Limites et suite

Ce plan prouve une lecture locale synthétique, pas une conversation entre personnes, une capture microphone Mac/Windows, une connexion Internet/NAT ni l’ensemble des permissions vocales vivants/morts/nuit. VOICE-01 et VOICE-02 restent ouvertes pour les plans suivants. Le futur routeur 05-03 devra remplacer la fermeture en partie par la matrice D-01, tout en gardant les mêmes epochs, files et identités TLS. Aucune approbation esthétique ou physique n’est présumée ; aucun élément visuel n’a été changé.

## Self-Check: PASSED

Les deux nouveaux fichiers source/test, ce SUMMARY et les six commits indiqués existent ; `git diff --check` est propre. Les fichiers d’art et `docs/art/ASSET-WORKFLOW.md` du checkout partagé n’ont pas été indexés.

## Addendum — revue ciblée du plan 05-02

La revue avant 05-03 a révélé trois écarts corrigés dans `LobbySession.cs` (`4ad07d6` RED, `9f32104` GREEN). La référence reste `docs/REFERENCE-LOUPGAROU.md` et `docs/reference-plugin/04-visibilite-chats-et-interactions.md` §§1–6,8,10 : cette correction ne change ni visibilité, ni droits textuels, ni votes/cibles, ni confidentialité des pouvoirs ; le vocal salon reste l’adaptation Unity D-01.

1. Un nouvel `VoiceAccess` réinitialise maintenant ensemble epoch, auteurs audibles, file audio et compteurs anti-rejeu sous `voiceGate`. Dans trois vraies sessions TLS, le premier bloc séquence 1 du nouvel epoch est reçu après l’admission d’un autre joueur ; un doublon dans ce même epoch reste refusé.
2. `Pump` partage un seul plafond de 24 opérations audio et 2 ms entre routage des intentions et livraison locale. La sélection fait tourner les auteurs dans chacune des deux files, et alterne les deux files quand elles sont occupées. Le test place des blocs groupés par douze auteurs et vérifie que les quatre premières livraisons proviennent de quatre auteurs différents ; il vérifie aussi le plafond commun quand les deux files sont pleines.
3. Chaque entrée reçoit un timestamp monotone dès l’admission réseau. Le timestamp de l’intention est conservé au routage et à l’admission locale ; toute entrée de plus de 200 ms est jetée avant transmission ou `VoiceReceived`. Le test retient successivement l’intention à l’hôte puis la projection au récepteur pendant plus de 260 ms : aucun bloc ne parvient à l’écoute.

Les trois RED ont compilé et échoué sur leurs assertions fonctionnelles : XML `20260926T203605Z-feec9711` (epoch), `20260926T203639Z-97a3b68f` (rotation) et `20260926T203708Z-52d474f3` (ancienneté). Le filtre complet `VoiceNetworkTests` est ensuite **8/8 vert**, XML `artifacts/tests/20260926T203831Z-57cd202f/results.xml`. Aucune capture micro ni campagne douze voix n’a été lancée ; VOICE-01/02 restent ouvertes pour les plans suivants.
