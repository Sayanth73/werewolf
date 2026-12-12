# Alma dans la partie réseau

La place publique 0 utilise Alma quand le cercle réseau charge les personnages debout. L’ordre est celui des places du salon ou de la partie. Une redistribution peut changer l’occupant. Aucune condition ne dépend du rôle, du droit de vote ou du micro. La place locale reçoit un corps sans tête sur la couche 9, et la vue externe de son avatar reste sur la couche 8. Les autres places conservent leur apparence. Les scènes de démonstration hors ligne ne servent pas de preuve d’intégration.

## Sources graphiques

- [Alma debout](../../Unity/Assets/Resources/AlmaDebout.almaglb) est le GLB V17 complet, avec une extension réservée à l’importeur du projet. Une copie portant l’extension .glb est lisible dans les outils glTF. L’importeur accepte la version identifiée par son SHA-256, pas des GLB arbitraires.
- [Alma au conseil](modeles/v17/Assise.glb) est la source assise avec le mobilier. Elle reste hors du Player, dont le mode multijoueur utilise le cercle debout. Les anciens FBX et les scènes de référence sont conservés.
- Les matériaux multiplient les couleurs linéaires des sommets par les facteurs de base. Huit étoffes ont une trame ancrée sur les positions au repos. Le reflet des yeux et les lucioles gardent leurs émissions. Aucun éclairage ponctuel n’est ajouté par le personnage.
- Si Alma est capitaine, la cape suit la tête du modèle humain après son animation. Quand le destinataire voit le loup, la cape reprend le point d’attache du pilote d’origine. La décision d’afficher le loup reste propre à chaque destinataire.
- Le squelette de jeu existant continue de conduire le regard, le mouvement et le pointage. La main gauche tient la lanterne et la droite désigne une direction. Le poids de parole autorisé pilote les huit formes MouthOpen. Le clignement reprend une courbe du personnage. La lecture réseau ne rejoue pas la réplique privée et ne déduit aucun phonème de la voix.

## Vérifications

Le contrôle autonome des deux sources, des paramètres de couleur et des 111 040 sommets colorés debout se lance à la racine du dépôt.

```sh
python3 art/alma/atelier-entier/unity/alma_glb_contract.py --test
```

L’intégration requiert une vérification avec Unity 6000.3.17f1 et URP 17.3.0. Les scripts existants de lancement des Players ciblent macOS. La variable UNITY_EDITOR permet de préciser le chemin de l’éditeur. Les contrôles qui utilisent deux processus demandent un build graphique du jeu.

```sh
python3 tools/unity/run_tests.py --platform PlayMode --filter AlmaInGameTests
python3 tools/unity/run_tests.py --platform PlayMode
python3 tools/unity/build.py --target macos
python3 tools/unity/multiplayer_probe.py --build-dir "$BUILD_DIR" --scenario scene
python3 tools/unity/game_probe.py --build-dir "$BUILD_DIR" --scenario all
python3 tools/unity/game_probe.py --build-dir "$BUILD_DIR" --scenario vote-scene-six --alma-audit
python3 tools/unity/game_probe.py --build-dir "$BUILD_DIR" --scenario vote-scene-twelve --alma-audit
```

BUILD_DIR désigne le répertoire de build vérifié par les outils du dépôt. Les auto-tests --self-test de ces outils vérifient les contrôles, sans démarrer de partie.

| Référence | Comportement à préserver | Contrôle en partie |
| --- | --- | --- |
| [Chapitre 01 §4](../../docs/reference-plugin/01-cycle-votes-et-victoire.md) et [04 §5](../../docs/reference-plugin/04-visibilite-chats-et-interactions.md) | Le geste n’envoie pas de vote. L’ancre de sélection est inchangée. | Comparer les votes sur la place 0 et les autres places, à 6 puis à 12. |
| [04 §§1, 2 et 4](../../docs/reference-plugin/04-visibilite-chats-et-interactions.md) | La visibilité reste propre à chaque destinataire. | Comparer les deux vues de jour, de nuit et au retour du jour. Contrôler les yeux, le vêtement, la main, le capitaine, les partenaires loups et l’absence de lanterne isolée. |
| [04 §8](../../docs/reference-plugin/04-visibilite-chats-et-interactions.md) | Les droits de parole appartiennent à la session. | Vérifier l’ouverture de bouche, la coupure, les gestes et la révocation des droits sur les deux clients. |

Conserver les captures et relever les temps CPU/GPU et les appels de dessin aux deux effectifs. Un contrôle hors moteur ne démontre ni le rendu des couleurs, ni la fluidité, ni la confidentialité dans un Player.

## Captures en partie et mesures

L’option `--alma-audit` active deux contrôles dans les scénarios de vote. Deux Players graphiques participent à la même partie. Des sessions locales TLS complètent le cercle. Le tirage de test à douze permute deux places lors du brassage des sièges pour exercer les deux vues du même personnage. Seuls les scénarios de test avec cette option utilisent ce tirage.

| Effectif | Hôte pendant la nuit | Invité pendant la nuit | Retour du jour |
| --- | --- | --- | --- |
| 6 | Alma en vue subjective, sommeil normal | Alma humaine à distance | Corps local vu en baissant les yeux, personnage entier vu par l’invité |
| 12 | Partenaire invisible pour le dormeur | Loup visible pour son partenaire, aucune surface humaine ni lanterne | Alma humaine sur les deux clients, forme loup désactivée |

Chaque répertoire `host-captures` et `guest-captures` doit contenir `alma-night.png`, `alma-day.png` et leurs fichiers JSON. La caméra de jeu conserve les droits de visibilité du destinataire et retrouve son orientation après la mesure. Le contrôle échoue si la configuration attendue manque. Les captures de test restent locales.

Après deux images de chauffe, chaque client relève jusqu’à 30 durées d’image sur une courte fenêtre avant sa capture. Le thread principal, le GPU et les appels de dessin dépendent des compteurs disponibles. Les statistiques de temps GPU sont désactivées par défaut dans ce projet. Le fichier `result.json` donne les effectifs, médianes et 95ᵉ centiles. Une valeur `null` avec zéro échantillon signifie que la mesure manque. Ces données concernent le Player entier avec deux processus sur la même machine. La fenêtre courte aide à repérer un problème, sans établir un budget de performance ou une mesure matérielle représentative.

Comparer manuellement les huit vues et les gros plans issus du contrôle de regard séparé. Examiner les teintes et les reflets, les occultations, le retour à la silhouette humaine et le cadrage. L’intégrité des PNG et la présence de surfaces actives ne suffisent pas pour conclure à la qualité de l’image.
