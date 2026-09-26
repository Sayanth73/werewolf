# Phase 2 — Revue UI

**Audit :** 26 septembre 2026  
**Référence :** `02-UI-SPEC.md` (décisions agent ; acceptation esthétique du créateur non acquise) et skill `apple-design`  
**Preuves visuelles :** captures de deux Players Mac dans `artifacts/multiplayer/20260926T054704Z-0ce05090/{host,client}-captures/` ; scénario `result.json` réussi. Captures existantes examinées, sans nouveau Player ni capture durant cet audit. Aucun serveur web de développement pertinent pour cette application Unity.  
**Base du code UI :** commit `2a0a918` ; `LobbyMenu.cs`, `LobbyUiPreferences.cs`, `MultiplayerBootstrap.cs` identiques dans le répertoire courant au moment de la revue.

---

## Scores des six piliers

| Pilier | Score | Constat principal |
|---|---:|---|
| 1. Copywriting | 3/4 | Libellés français largement conformes ; action de nouvel essai et durée du message « Invitation copiée » divergent. |
| 2. Visuels | 3/4 | Lecture claire et salon à deux régions, mais attente remplie par un grand vide et scène peu visible dans ce panneau. |
| 3. Couleur | 2/4 | Palette exacte employée ; ambre étendu aux compteurs et barres, fermeture de l'hôte sans traitement destructif. |
| 4. Typographie | 3/4 | Quatre tailles et deux poids respectés ; interligne du contrat non réglé et alignement vertical fragile sur texte long. |
| 5. Espacement | 2/4 | Gabarits et défilement fonctionnent ; rythme `12 px` hors échelle, panneau d'attente disproportionné. |
| 6. Experience Design | 2/4 | Parcours récupérables, mais erreur de code et mises à jour de présence déplacent le focus et le défilement ; animation de présence absente. |

**Total : 15/24.** Aucun blocage démontré du parcours créer → inviter → rejoindre → quitter dans les preuves disponibles. Les scores 2 signalent des écarts réels au contrat, sans les transformer en échec réseau ou en jugement sur l'art de scène différé.

---

## Trois corrections prioritaires

1. **Conserver le focus et la position de lecture lors des changements d'état.** Sur un code invalide, la capture `client-erreur-code.png` montre le pseudo sélectionné alors que le champ à corriger est l'invitation ; `Refresh()` reconstruit tout et sélectionne le premier contrôle. Cibler le champ fautif après validation et préserver le contrôle actif ainsi que le défilement lorsque la liste de présence change (`LobbyMenu.cs:215-243`, `317-379`).
2. **Réserver l'ambre aux actions et états prévus, et distinguer « Fermer le salon ».** Les compteurs et poignées de défilement sont ambre (`LobbyMenu.cs:118`, `460`, `469`) ; le bouton qui déconnecte les invités reste ardoise (`416`, `424`, `529-541`). Employer le texte ivoire pour les compteurs, une poignée neutre et la teinte destructrice pour la confirmation finale de fermeture.
3. **Faire correspondre les sorties d'erreur au contrat et rendre la confirmation de copie ponctuelle.** `ErrorText()` connaît les causes précises, mais `ConnectAsync()` revient toujours au formulaire, même pour salon plein/version incompatible, et ne présente jamais « Réessayer la connexion » (`LobbyMenu.cs:253-287`). `Invitation copiée` persiste jusque dans une nouvelle présence (`300-305`, `470`). Router chaque cause vers l'action prévue et restaurer « Connecté » après un court retour d'état sans masquer le compteur.

---

## Constats détaillés

### 1. Copywriting — 3/4

- **WARNING — Action de nouvel essai non conforme.** Le message précis « L'hôte est injoignable… » correspond au contrat, mais l'écran réaffiche « Rejoindre le salon » plutôt que « Réessayer la connexion » après l'échec (`LobbyMenu.cs:255-258`, `277-287`, `353-359`). Les cas plein et version incompatible renvoient également au formulaire au lieu de l'accueil demandé. L'utilisateur peut encore agir, mais l'étape suivante est moins explicite.
- **WARNING — Confirmation non ponctuelle.** `CopyInvitation()` fixe `status = "Invitation copiée"` (`LobbyMenu.cs:300-305`) et `BuildPresence()` continue de l'afficher après l'arrivée d'un autre joueur (`467-481`) ; la capture `host-deux-presences.png` en donne un exemple. Un retour temporaire doit céder la place à « Connecté ».
- Les titres, boutons principaux, aide d'invitation, seuil minimal, fermeture et messages d'erreur visibles suivent globalement le tableau de copie (`LobbyMenu.cs:324-375`, `467-509`). Le code complet reste copiable, et l'aperçu borné `Code prêt à copier (…)` (`495-496`) évite de disperser la capacité d'accès ; les captures QA la masquent avant photographie. Cette formulation diffère de la zone de code complet décrite dans le contrat, mais ne retire pas la fonction de partage.

### 2. Visuels — 3/4

- **WARNING — Attente peu structurée.** `host-attente.png` montre titre, phrase et annulation concentrés en haut d'un panneau presque entièrement vide. `Resize()` impose jusqu'à `640` unités de hauteur à l'attente (`LobbyMenu.cs:137-139`). Adapter cette hauteur au contenu renforcerait le statut actif et laisserait davantage voir la scène, sans modifier le thème.
- `host-accueil.png` place bien le choix principal dans une colonne ; `host-salon.png` sépare présences et invitation et garde les sorties visibles. Les boutons textuels n'utilisent aucune icône ambiguë (`LobbyMenu.cs:387-427`). Les captures vérifient la hiérarchie de ces états, pas la qualité finale des assets de village ou le ressenti de deux joueurs humains.

### 3. Couleur — 2/4

- **WARNING — Ambre hors usages réservés.** Les constantes correspondent exactement à charbon `#171B1E`, ardoise `#293136`, ambre `#E4AD59`, ivoire `#F6F0E4`, texte secondaire `#CBD3D0` et destructif `#E48777` (`LobbyMenu.cs:18-19`). Pourtant les compteurs (`469`) et poignées de défilement (`118`, `460`) ajoutent des accents permanents non prévus. `host-salon.png` montre compteur, statut et CTA d'invitation tous en ambre ; la proportion surfacique 60/30/10 ne peut pas être certifiée à partir d'une poignée de captures, mais la réserve d'usage est violée dans le code.
- **WARNING — Fermeture peu différenciée.** Le contrôle « Fermer le salon » utilise la même ardoise que les actions secondaires (`LobbyMenu.cs:416`, `424`, `529-549`), y compris dans la confirmation (`367-369`). Le contrat réserve `#E48777` à cette action et aux erreurs bloquantes ; la copie de confirmation existe, mais la distinction visuelle manque.
- En contraste renforcé, le texte secondaire passe à l'ivoire et le contour de focus de 2 à 3 unités (`LobbyMenu.cs:524`, `539-542`, `571-573`). Les rendus Player consultés n'établissent pas une mesure de contraste 4,5:1 ou 3:1 ; cette cible reste à vérifier sur les deux plates-formes.

### 4. Typographie — 3/4

- **WARNING — Interlignes non spécifiés dans le rendu.** `Label()` et `Button()` appliquent les tailles prévues `14/16/20/28` et les seuls poids Normal/Bold, avec facteur 100/125/150 % (`LobbyMenu.cs:329`, `467-509`, `510-549`; `LobbyUiPreferences.cs:18-28`). Aucun `Text.lineSpacing` ne règle les ratios 1,5/1,3/1,2 du contrat ; les blocs multi-lignes héritent donc du comportement UGUI. Leurs hauteurs fixes multipliées par l'échelle (`LobbyMenu.cs:514`, `533`) devraient être vérifiées avec les longs messages à 150 %.
- **WARNING mineur — Phrase d'erreur éloignée du champ.** Dans `client-erreur-code.png`, l'erreur est visible sous l'aide mais séparée du champ code par un espace important ; `ErrorLabel()` est ajouté après tous les champs (`LobbyMenu.cs:353-359`, `509`). La typographie demeure lisible, mais le lien entre champ et correction pourrait être plus immédiat.

### 5. Espacement — 2/4

- **WARNING — Pas d'espacement non déclaré.** Le groupe vertical principal emploie `layout.spacing = 12` (`LobbyMenu.cs:98-104`) alors que l'échelle approuvée est 4/8/16/24/32/48/64. Cette valeur se répète entre chaque composant et produit un rythme différent des deux colonnes du salon, qui utilisent 8, 16 et 32 (`400-413`, `435-448`). La remplacer par 8 ou 16 selon les groupes, puis ajuster les hauteurs de section, rendrait la grille cohérente.
- **WARNING — Panneau d'attente trop haut pour son contenu.** La hauteur fixe 640 sur desktop (`LobbyMenu.cs:137-139`) laisse une large zone inactive visible dans `host-attente.png`. Les petits écrans ont néanmoins une gouttière de 24 et un conteneur vertical défilant (`LobbyMenu.cs:83-105`, `125-139`) ; `client-salon-bas.png` et `host-accessibilite-150-bas.png` attestent que les actions du bas restent atteignables. Le contrôle clavier natif `root-native-keyboard.json` couvre aussi Retour sur formulaire compact.

### 6. Experience Design — 2/4

- **WARNING — Focus incorrect après erreur.** `BeginJoin()` appelle `Refresh()` sur invitation invalide (`LobbyMenu.cs:236-243`) ; `Refresh()` sélectionne toujours le premier contrôle (`317-379`). La capture `client-erreur-code.png` montre effectivement le pseudo sélectionné, alors que le code est erroné. Cela contrevient au retour au champ à corriger et ajoute des Tab inutiles.
- **WARNING — Perte de position lors des présences.** À chaque nouvelle révision, `Update()` appelle `Refresh()` (`LobbyMenu.cs:144-151`) ; cette méthode détruit tous les enfants, remet le défilement principal en haut et force le focus initial (`317-379`). Une arrivée pendant qu'un invité lit les actions compactes peut interrompre son parcours. Mettre à jour compteur/lignes en place, ou capturer et restaurer focus et défilement. Le fondu de présence de 120 ms prévu n'est pas implémenté ; seul le fondu global du panneau de 160/80 ms est présent (`153-160`).
- **WARNING mineur — Retour du sous-panneau d'accessibilité.** `ShowAccessibility()` mémorise seulement l'écran (`LobbyMenu.cs:306-307`) ; `Show(previousScreen)` reconstruit celui-ci en haut et sélectionne son premier bouton. Le contrat demande la restauration du déclencheur. Les préférences persistent (`LobbyUiPreferences.cs:13-28`) et les boutons restent accessibles dans `host-accessibilite-150-bas.png`.
- Les états de connexion/annulation, erreur spécifique, seuil 6 joueurs, lancement désactivé et confirmation de fermeture existent (`LobbyMenu.cs:211-287`, `361-375`, `483-493`). Le rapport Player Mac `result.json` atteste deux processus et un parcours réussi ; les captures statiques et le contrôle clavier natif cité n'attestent ni interaction humaine à deux machines, ni rendu Windows, ni mesures perceptives du fondu.

---

## Registre

Audit de registre non applicable : projet Unity UGUI, aucun `components.json` ni bloc tiers dans `02-UI-SPEC.md`.

## Fichiers examinés

- `.planning/phases/02-r-unir-ses-amis-dans-un-salon-priv/02-CONTEXT.md`, `02-UI-SPEC.md`, `02-01-PLAN.md`, `02-02-PLAN.md`, `02-03-PLAN.md`, `02-01-SUMMARY.md`, `02-02-SUMMARY.md`
- `.planning/AUTONOMY.md`, `AGENTS.md`, `/Users/sayanth/.agents/skills/apple-design/SKILL.md`
- `Unity/Assets/Scripts/Multiplayer/LobbyMenu.cs`, `LobbyUiPreferences.cs`, `MultiplayerBootstrap.cs`, `Unity/Assets/Scripts/Runtime/PreviewControls.cs`
- `artifacts/multiplayer/20260926T054704Z-0ce05090/result.json` et captures `host-accueil.png`, `host-attente.png`, `host-salon.png`, `host-deux-presences.png`, `host-accessibilite-150.png`, `host-accessibilite-150-bas.png`, `client-erreur-code.png`, `client-salon-bas.png`
- `artifacts/multiplayer/20260926T050929Z-811b1d0e/root-native-keyboard.json` (preuve de navigation native fournie par l'orchestrateur)

**Recommandations :** 3 priorités ci-dessus et 6 constats secondaires. Les essais humains Mac/Windows, la joignabilité hors loopback et l'acceptation esthétique du créateur restent distincts de cette revue UI.
