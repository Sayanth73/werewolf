# Phase 1 — Environnement constaté

Inventaire en lecture seule du 25 septembre 2026. Aucun éditeur lancé, module installé, projet Unity créé ni licence activée pendant la planification.

| Élément | Constat | Conséquence pour l’exécution |
|---|---|---|
| Mac de travail | Apple M5, arm64, 16 Gio de RAM ; macOS 26.5.1 (25F80) ; environ 177 Gio libres au relevé | Première cible de test macOS Apple silicon ; cela ne définit pas une configuration minimale commerciale. |
| Unity retenu | `/Applications/Unity/Hub/Editor/6000.3.17f1/Unity.app` ; version vérifiée dans `Contents/Info.plist` | Épingler le nouveau projet sur 6000.3.17f1. |
| Autre éditeur présent | 6000.5.0f1 | Pas de besoin identifié de changer de version pour cette phase. |
| Support macOS | `6000.3.17f1/Unity.app/Contents/PlaybackEngines/MacStandaloneSupport` existe | Vérifier le backend et compiler réellement pendant l’exécution ; la présence du dossier ne prouve pas un build réussi. |
| Support Windows | Aucun `WindowsStandaloneSupport` dans les PlaybackEngines des deux éditeurs | Ajouter le module **Windows Build Support (Mono)** de 6000.3.17f1 pendant l’exécution. Le `modules.json` liste `windows-mono`, téléchargement de 382 687 220 octets ; ce catalogue ne signifie pas qu’il est installé. |
| Packages intégrés 6000.3.17f1 | `com.unity.render-pipelines.universal` 17.3.0 ; `com.unity.test-framework` 1.6.0 ; `com.unity.ugui` 2.0.0 | Versions lues dans les `package.json` de `Contents/Resources/PackageManager/BuiltInPackages/`. Vérifier puis conserver le manifeste et le verrou du projet créé. |
| Input System | Pas présent parmi les packages intégrés examinés | Résoudre le package officiel compatible à la création, selon `01-RESEARCH.md` ; conserver sa version exacte dans le verrou. |
| Unity Hub et Blender | Applications présentes dans `/Applications/` | Aucun achat d’outil supplémentaire prévu par ce plan. |
| Licence Unity | État non vérifié | Un éventuel blocage d’activation devra être constaté au premier lancement, sans lire ni publier de secrets de licence. |
| Projet Unity | Aucun dossier `Assets/Packages/ProjectSettings` de projet à la racine du dépôt | Initialisation à réaliser, jamais présentée comme déjà livrée. |
| Test Windows | **Le créateur confirme avoir accès à un PC Windows.** | Prévoir un vrai lancement sur ce PC ; relever OS, architecture, matériel et résultat lors de la recette. Ne pas inventer ses caractéristiques. |

Sources : `sw_vers`, `uname -m`, `sysctl`, espace disque, inventaire des applications, `Info.plist`, `modules.json` et `package.json` locaux ; réponse du créateur dans cette tâche.

Les preuves PLAT-01/02 seront des lancements de Players autonomes sur chaque OS, éditeur fermé et sans dépendance à Unity Editor. Il n’est pas nécessaire de désinstaller Unity du Mac de travail. Une archive générée sur Mac ne prouve pas à elle seule le fonctionnement Windows. Windows ARM et macOS Intel ne sont pas implicitement qualifiés par ces deux premiers essais ; les noter comme non testés tant qu’aucune preuve n’existe.
