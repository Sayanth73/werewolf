# Démo multijoueur privée — phase 2

La démo Mac réunit des joueurs dans un salon privé autour du feu. L'hôte crée le salon, copie l'invitation dans la zone « Invitation », puis la transmet lui-même à ses amis. Un invité choisit « Rejoindre un salon », saisit son pseudo et colle le code complet. Le salon affiche les présences et leurs places ; « Voir autour du feu » libère la vue assise. Échap rouvre le salon. « Lancer la partie » reste désactivé jusqu'à la phase 3.

Le Player Mac est `artifacts/builds/20260926T055025Z-be5f458b/macos/WerewolfPhase01.app` et son archive SHA-256 est `3cf72e8fbafb0daf5343d2d7a5f98defd8a5adfcaeb1a93ecc5b34edb588993f`. Le paquet Windows x64 compilé est dans `artifacts/builds/20260926T055025Z-be5f458b/windows/` ; archive SHA-256 `301f6f8ef624bc9fd3f8d47a7a4f761696651b43b8d7d438ce5cb0396bade4fe`. Les deux `build-report.json` indiquent `Succeeded`, zéro erreur, Unity 6000.3.17f1/Mono ; `python3 tools/unity/build.py --verify-artifacts artifacts/builds/20260926T055025Z-be5f458b` a vérifié les archives et fichiers. Windows a été **compilé, pas lancé** sur un PC Windows.

Par défaut, « Adresse annoncée » propose une adresse LAN et « Port TCP » vaut 7777. Sur le même réseau, l'invité doit pouvoir atteindre cette adresse et ce port. Hors du LAN, l'hôte peut annoncer une adresse publique et rendre le port TCP joignable depuis l'extérieur ; le jeu ne configure pas la box, ne traverse pas CGNAT et ne fournit ni relais ni annuaire. Les adresses non spécifiées, multicast et broadcast sont refusées avant création. Le certificat TLS du salon est éphémère et son empreinte est épinglée dans l'invitation. Une ancienne invitation est invalide après recréation. Fermer le salon déconnecte les invités, sans migration d'hôte ni reconnexion automatique.

## Preuves locales du paquet final

- `artifacts/tests/20260926T054533Z-edf9f920/results.xml` : EditMode **7/7**. `artifacts/tests/20260926T054546Z-f190ff02/results.xml` : PlayMode **36/36** avant les dernières corrections de revue. Après celles-ci, les suites ciblées sont **NetworkSeats 2/2** (`20260926T054918Z-ef90495d`), **NetworkGaze 5/5** (`20260926T055253Z-8ddf4109`), **LobbyMenu 7/7** (`20260926T054950Z-44bc41b9`) et **SeatRing 1/1** (`20260926T055013Z-34e93e9a`), sous `artifacts/tests/`. `NetworkSeatsTests` couvre les effectifs 1, 2, 5 et 6–12, le local non zéro, les identités invalides et le remplacement ; `NetworkGazeTests` couvre les vrais os tête/cou, la socket TLS, l'ID de connexion, une trame de vue forgée, une séquence rejouée et l'immobilité des os du participant non ciblé.
- `artifacts/multiplayer/20260926T055110Z-3538615b/result.json` : deux processus Player Mac distincts, TLS épinglé. `artifacts/multiplayer/20260926T055114Z-5166556e/result.json` : deux Players, création/rejoindre par menu, code erroné, annulation/retry, fermeture hôte, réouverture et refus de l'ancienne invitation. Les captures 150 % et l'essai clavier natif antérieur sont des contrôles locaux ; l'avis esthétique et les gestes physiques du créateur restent ouverts.
- `artifacts/multiplayer/20260926T055125Z-fd3aee61/result.json` : deux vrais Players. Leurs rapports `host.json` et `client.json` ont la même révision, les mêmes ID→sièges et les mêmes positions ; l'invité observe depuis le siège 1. Le regard hôte reçu passe de −60° à +60°, avec 15° de pitch à gauche. Les [vues du regard gauche](../artifacts/multiplayer/20260926T055125Z-fd3aee61/client-captures/scene-regard-gauche.png) et [droit](../artifacts/multiplayer/20260926T055125Z-fd3aee61/client-captures/scene-regard-droite.png) montrent réellement le personnage et sa tête tournée après stabilisation. La [vue assise orientée vers l'hôte](../artifacts/multiplayer/20260926T055125Z-fd3aee61/client-captures/scene-vue-hote.png) montre le même avatar depuis la caméra normale. Départ, retour de l'invité et perte d'hôte sont observés.
- `artifacts/multiplayer/20260926T055133Z-47b70180/result.json` : **un** Player hôte et **douze sockets QA TLS** ; jalons de six et douze présences, puis refus du treizième client. Ces sockets sont des clients de test, pas des Players graphiques ni douze personnes. Les essais sur Internet/NAT et à six ou douze personnes restent à mener.

Le pilote masque le champ d'invitation avant chaque capture de menu ; les rapports et logs ne contiennent pas le code. L'invitation temporaire QA est créée en mode `0600`, hors du dépôt, puis supprimée. Le pilote recherche aussi les octets de la capacité connue dans les artefacts. Cette recherche complète le masquage de l'interface ; elle ne prétend pas lire du texte dans les pixels PNG.

## Reproduire la recette locale

```bash
python3 tools/unity/run_tests.py --platform EditMode
python3 tools/unity/run_tests.py --platform PlayMode
python3 tools/unity/build.py --target all
python3 tools/unity/multiplayer_probe.py --self-test
python3 tools/unity/multiplayer_probe.py --build-dir artifacts/builds/20260926T055025Z-be5f458b/macos --scenario all
python3 tools/unity/build.py --verify-artifacts artifacts/builds/20260926T055025Z-be5f458b
```

Le pilote `--scenario all` lance `tls`, `menu`, `scene` et `capacity`. Les scénarios `tls`, `menu` et `scene` ouvrent chacun deux vrais processus Mac ; `capacity` garde un seul Player graphique et crée des sockets TLS QA. Les tests et builds utilisent le verrou Unity commun. Les essais exploratoires ont montré une faible cadence de frames quand un Player est occulté ; l'interpolation du regard emploie le temps monotone réel écoulé, plafonné à 0,25 s par mise à jour. Cela vérifie la pose à deux Players locaux, sans mesure de performance à douze humains.
