> **Mise à jour prioritaire du 28 septembre 2026 :** ce document ne prescrit plus aucun skill de design. Les maquettes validées remplacent les anciens choix esthétiques de l’agent. Les références à des paragraphes de l’ancien skill sont caduques ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.

# Phase 2 — Corrections de revue UI

**Portée :** corrections ciblées de `02-UI-REVIEW.md` appliquées après `02-03`, sans modifier la scène, les avatars ni le transport. la référence visuelle validée et `02-UI-SPEC.md` ont guidé la hiérarchie, les retours immédiats et la navigation.

## Corrigé

- Un code mal formé ou une erreur de connexion remet le focus sur « Code ou invitation » et fait défiler jusqu'au message complet. Un pseudo invalide revient à son champ. À 150 %, le champ et l'erreur restent visibles ensemble dans le Player compact.
- Une nouvelle révision de présence conserve le contrôle sélectionné et les positions de défilement ; le retour d'Accessibilité restaure le contrôle déclencheur. Les changements de présence restent immédiats et lisibles, sans animation supplémentaire qui retarderait l'information ; le mouvement réduit conserve son fondu de panneau court.
- « Réessayer la connexion » nomme explicitement l'action après hôte injoignable ou erreur générique. Un salon plein ou une version incompatible renvoie à l'accueil avec la raison affichée. Le test de salon plein traverse douze vraies sessions réseau avant la tentative UI treizième.
- La copie explicite conserve l'invitation complète dans le presse-papiers ; « Invitation copiée » apparaît environ deux secondes, puis « Connecté » revient sans reconstruire les contrôles ni perdre le focus.
- Le compteur et les poignées de défilement sont neutres ; l'ambre reste pour l'action principale, le focus et le statut actif. « Fermer le salon » utilise le destructif `#E48777`, y compris dans la confirmation, avec texte charbon. Les facteurs de teinte des états survolé/pressé/sélectionné maintiennent un ratio calculé d'au moins 4,9:1 contre le charbon ; le ratio normal calculé est 6,63:1.
- « Lancer la partie » désactivé possède une apparence ardoise neutre. Il n'entre ni dans la navigation Tab ni dans le choix du focus initial/restauré ; l'invité arrive sur « Quitter le salon ».
- L'attente est dimensionnée selon son contenu, avec libellés hôte « Ouverture du salon… » / « Annuler l’ouverture ». Espacements sur l'échelle déclarée ; interlignes 1,5/1,3/1,2 et hauteur calculée pour les messages longs.

## Preuves

- Tests PlayMode ciblés : **10/10**, `artifacts/tests/20260926T061241Z-85d6dc4a/results.xml`. Ils couvrent focus sur erreur, préservation du focus après arrivée, retour d'Accessibilité, retry explicite, copie complète et feedback temporaire, route du salon plein sur sockets réelles, focus initial invité et exclusion de la commande indisponible sur six pas Tab.
- Build final Mac arm64 et Windows x64 : `artifacts/builds/20260926T061301Z-dcfd587a/`. SHA-256 archives : Mac `10d78f11ba3f3a8106747b1c43e05a77677e92cd0a89c915858c2d4daac41199`, Windows `b33c7b4c690c522fb03844a53535541d6afdecd17248f458495aab6228243733`.
- Deux Players Mac du build final : `artifacts/multiplayer/20260926T061345Z-15764e6e/result.json` (`passed: true`, deux PIDs, TLS épinglé). Captures expurgées : `host-captures/host-attente.png`, `host-salon.png`, `host-deux-presences.png`, `host-accessibilite-150-bas.png`, `client-captures/client-erreur-code.png`, `client-erreur-code-150.png`, `client-salon.png`, `client-salon-bas.png`. Le salon hôte montre le libellé charbon sur le bouton destructif ; le salon invité montre le lancement neutre et le focus sur « Quitter le salon ». La capture 150 % montre l'erreur entière sur deux lignes et le champ sélectionné ; l'attente ne laisse plus un panneau de 640 unités vide.
- Le rendu a été inspecté sur les captures 1280×720 et 640×480 ; aucune invitation ni empreinte n'y est visible. Le pilote QA masque visuellement la capacité avant photographie et conserve la session réseau réelle.

## Limites

Le scénario de menus utilise les événements UGUI pour les actions QA ; il ne constitue pas un nouvel essai de clavier physique sur ce build. La preuve native précédente de navigation au clavier figure dans `artifacts/multiplayer/20260926T050929Z-811b1d0e/root-native-keyboard.json`. Le Player Windows est construit mais n'a pas été exécuté sur Windows ; l'acceptation esthétique du créateur et une mesure instrumentée de contraste restent à faire. La phase 2 et ses exigences ne sont pas clôturées par ce rapport.

**Commits source/test :** `4cd534f`, `63fab6a`.
