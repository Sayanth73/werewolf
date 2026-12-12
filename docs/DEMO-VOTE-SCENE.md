> **Décision prioritaire du 28 septembre 2026 :** obligation Apple Design retirée pour tous les agents. Les mentions de ce skill ci-dessous sont historiques et ne doivent plus être exécutées. Les maquettes validées priment sur les anciens choix de style ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.

# Démo Mac — vote dans la scène

Le [Player Mac actuel](../artifacts/builds/20260926T150445Z-81a5eab6/macos/WerewolfPhase01.app) contient le vote par visée centrale et clic sur les personnages, les compteurs au-dessus des têtes et la refonte des menus, du chat et du HUD. Les anciennes fenêtres de Player déjà ouvertes ne se mettent pas à jour : lancer cette application pour voir ce rendu. Archive du build : SHA-256 `52eba1412ab79283ab7116a1f9189f4bcb1c1bf0966d86178f84db168a63af07`.

Pour essayer le vote, créer un salon privé, rejoindre avec un second exemplaire du Player et lancer la partie. Fermer la carte, viser le corps d'un personnage avec le repère central et cliquer. Le chiffre `n/N · %` n'apparaît qu'après la projection de la décision autoritaire ; la coche indique seulement votre choix. Cliquer un autre personnage déplace le bulletin. Après plus de 200 ms, recliquer le même personnage l'annule. `Tab` parcourt les cibles et `Entrée` ou `Espace` confirme. Les menus, la carte, le chat et la recapture du pointeur bloquent le vote. La succession nocturne du Capitaine reste un choix exceptionnel dans le menu, conformément à la [référence du plugin, § 5](reference-plugin/04-visibilite-chats-et-interactions.md).

La référence du plugin impose le cycle élection / village / loups, la modification ou annulation du bulletin et les compteurs observables selon les droits ([cycle et votes, §§ 2–4](reference-plugin/01-cycle-votes-et-victoire.md)). Le rendu lit exclusivement la projection locale : un dormeur ne voit pas le scrutin nocturne, un mort de jour peut l'observer sans voter, et le marqueur personnel n'est visible que par son auteur. La refonte suit le [contrat UI](../.planning/UI-REFONTE-2026-09-26.md) et le skill apple-design pour hiérarchie, texte, focus, mouvement réduit et cibles clavier.

## Preuves locales

La campagne Unity a produit [69/69 EditMode](../artifacts/tests/20260926T144450Z-80ac9e27/results.xml) et [78/78 PlayMode](../artifacts/tests/20260926T145503Z-e1566d9d/results.xml). Après cette campagne, le seul changement source a donné à « Réglages » sa largeur de texte dans la navigation à 150 % ; les [10/10 tests LobbyMenu](../artifacts/tests/20260926T150420Z-05cf9586/results.xml) passent sur cette révision et le Player final a été reconstruit.

Le [run complet à deux Players](../artifacts/game/20260926T145741Z-995f5fc5) a passé `six`, `twelve`, `permissions`, `ui`, `host-loss`, `vote-scene-six` et `vote-scene-twelve` sur le build antérieur au seul ajustement de largeur. Les scènes à six et douze utilisent respectivement quatre et dix sessions TLS QA supplémentaires ; les deux Players ont des PID distincts. Leurs pressions et relâchements Mouse passent par des événements Input System traités par des frames Unity ordinaires, puis le résolveur, TLS, la projection et les labels. Les rapports constatent le premier bulletin, son déplacement, son annulation et la convergence distante ; ils n'appellent pas `TryVote` directement pour ce parcours. [Capture six joueurs à 150 %](../artifacts/game/20260926T145741Z-995f5fc5/vote-scene-six/host-captures/vote-scene-first-150.png) ; [douze joueurs à 150 %](../artifacts/game/20260926T145741Z-995f5fc5/vote-scene-twelve/host-captures/vote-scene-first-150.png).

Le format [960×540 à 150 %](../artifacts/game/20260926T145910Z-d3a75b23/vote-scene-twelve) passe aussi à douze joueurs, avec contrôle d'accès clavier et de défilement ; [capture du vote](../artifacts/game/20260926T145910Z-d3a75b23/vote-scene-twelve/host-captures/vote-scene-first-150.png). Le Player final, avec la largeur de navigation corrigée, passe le [probe UI 960×540](../artifacts/game/20260926T150508Z-523d4632/ui) à deux Players : [salon](../artifacts/game/20260926T150508Z-523d4632/ui/host-captures/salon-150.png), [Discussion en lecture seule](../artifacts/game/20260926T150508Z-523d4632/ui/host-captures/chat-lecture-seule-150.png), [réglages](../artifacts/game/20260926T150508Z-523d4632/ui/host-captures/reglages-150.png). Ce dernier rapport vérifie avant masquage deux audiences différentes, mort et vivant, et le parcours clavier jusqu'aux actions fixes et à la composition. Les champs privés de la carte sont expurgés selon leurs vrais éléments UI lors des captures ; les métriques et droits sont comparés en mémoire.

Pour reproduire localement, depuis la racine du dépôt :

```sh
python3 tools/unity/run_tests.py --platform PlayMode
python3 tools/unity/build.py --target macos
python3 tools/unity/game_probe.py --self-test
python3 tools/unity/game_probe.py --build-dir artifacts/builds/20260926T150445Z-81a5eab6/macos --scenario vote-scene-six
python3 tools/unity/game_probe.py --build-dir artifacts/builds/20260926T150445Z-81a5eab6/macos --scenario vote-scene-twelve --width 960 --height 540
python3 tools/unity/game_probe.py --build-dir artifacts/builds/20260926T150445Z-81a5eab6/macos --scenario ui --width 960 --height 540
```

Le harnais QA injecte l'état de focus des deux fenêtres pour exercer le propriétaire d'input normal ; deux fenêtres ne peuvent pas posséder simultanément le focus natif. Il prouve le traitement Input System et réseau dans les Players, pas le geste physique de souris ni la bascule de focus de macOS. Les essais humains Mac/Windows, l'appréciation esthétique du créateur, le microphone et Internet restent distincts de ces preuves locales.
