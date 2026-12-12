> **Décision prioritaire du 28 septembre 2026 :** obligation Apple Design retirée pour tous les agents. Les mentions de ce skill ci-dessous sont historiques et ne doivent plus être exécutées. Les maquettes validées priment sur les anciens choix de style ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.

# Phase 2 — Revue UI

## Verdict final ciblé — 26 septembre 2026

**Score actuel : 22/24.** Les deux WARNING encore ouverts lors de la relecture intermédiaire sont fermés sur la source `63fab6a`. L'historique **15/24 → 19/24 → 22/24** est conservé ci-dessous ; les recommandations des deux sections historiques ne sont plus ouvertes.

| Pilier | Score final | Constat justificatif |
|---|---:|---|
| Copywriting | **4/4** | Libellés de retry, fermeture, attente et états observés conformes aux textes de phase 2 ; aucun nouvel écart dans la portée ciblée. |
| Visuels | **4/4** | `host-salon.png` montre l'action destructrice lisible ; `client-salon.png` et `client-salon-bas.png` montrent le lancement désactivé neutre et la vraie sortie distinguée. |
| Couleur | **3/4** | Couleurs source conformes ; texte charbon `#171B1E` sur corail `#E48777` donne environ **6,63:1** à l'état normal, au-dessus de 4,5:1 (`LobbyMenu.cs:608`, `626`). La répartition surfacique 60/30/10 et le contraste de tous les états ne sont pas mesurés dans les captures disponibles. |
| Typographie | **4/4** | Interlignes, tailles et message d'erreur à 150 % vérifiés lors de la relecture intermédiaire, sans régression ciblée constatée. |
| Espacement | **4/4** | Panneau d'attente court, rythme 16 et accès aux sorties compactes déjà vérifiés ; les nouvelles captures gardent ces actions atteignables. |
| Experience Design | **3/4** | `unavailable: true` rend « Lancer la partie » non interactif avant la composition de l'ordre de focus (`LobbyMenu.cs:560`, `610`, `629-630`). `MoveFocus()` filtre aussi les contrôles non interactifs (`190-195`) et `Rebuild()` restaure uniquement depuis cet ordre (`442-445`). `client-salon-bas.png` montre le focus sur « Quitter le salon ». Seule reste la déviation mineure du fondu de présence décrit plus bas. |

**Fermeture des deux constats :**

1. **Contraste destructif — FERMÉ.** Le bouton « Fermer le salon » conserve le fond corail et prend le texte charbon, visibles dans `host-captures/host-salon.png`. Le ratio des tokens à l'état normal passe d'environ 2,30:1 à 6,63:1. Les variantes survol/pression (`LobbyMenu.cs:612-615`) ne sont pas mesurées sur des captures dédiées ; cela ne rouvre pas le défaut initial.
2. **Focus du lancement désactivé — FERMÉ.** Le bouton est créé `unavailable`, reste neutre et ne rejoint ni `focusOrder` ni `initialFocus` (`LobbyMenu.cs:560`, `602-630`). Le filtre de Tab et la restauration de sélection ne peuvent donc pas le choisir par ce chemin ; `client-captures/client-salon.png` montre son état neutre, et `client-salon-bas.png` le focus sur « Quitter le salon ».

**Preuves de cette dernière vérification :** `LobbyMenuTests` **10/10** dans `artifacts/tests/20260926T061241Z-85d6dc4a/results.xml` ; deux Players Mac avec `passed: true` et PIDs distincts dans `artifacts/multiplayer/20260926T061345Z-15764e6e/result.json` ; trois captures nommées ci-dessus. Build Mac/Windows dans `artifacts/builds/20260926T061301Z-dcfd587a/`. J'ai relu ces artefacts et le code sans lancer Unity, Player, test ni build. Le build Windows n'est pas une exécution Windows, et ces preuves automatisées ne valent pas acceptation humaine ou esthétique. Aucun BLOCKER ni WARNING actif dans la portée des deux corrections ; le fondu de présence demeure une déviation mineure non bloquante.

---

## Relecture intermédiaire après corrections — 26 septembre 2026

**Verdict intermédiaire : 19/24**, contre **15/24 lors de l'audit initial conservé plus bas**. Base corrigée : source `4cd534f`, bilan `02-UI-FIXES.md` au commit `66d55d8`, captures de deux Players Mac `artifacts/multiplayer/20260926T060836Z-2bdc2dfa/` (`result.json` : `passed: true`) et suite `LobbyMenuTests` **10/10** dans `artifacts/tests/20260926T060731Z-570f6af1/results.xml`. Cette relecture n'a lancé ni Unity ni Player ; elle compare le code et les captures existantes. L'audit initial ci-dessous reste un historique et ses constats corrigés ne sont plus des recommandations actives.

| Pilier | Initial | Actuel | Preuve et limite actuelle |
|---|---:|---:|---|
| Copywriting | 3/4 | **4/4** | « Réessayer la connexion », retour à l'accueil pour salon plein/version incompatible, copie limitée à environ deux secondes ; `LobbyMenu.cs:273-286`, `331-337`, `412-418`. Les textes visibles correspondent au contrat dans les états inspectés. |
| Visuels | 3/4 | **3/4** | `host-attente.png` montre un panneau court et une scène plus visible ; `host-salon.png` garde ses deux régions. Le bouton désactivé « Lancer la partie » paraît toutefois brun/ambre dans `client-salon-bas.png`, presque comme une action mise en avant. |
| Couleur | 2/4 | **2/4** | Compteur ivoire et poignées neutres (`LobbyMenu.cs:129`, `528`, `537`), fermeture corail (`607`). Le libellé ivoire de ce bouton (`622`) sur `#E48777` ne donne qu'environ **2,30:1** selon les valeurs source, sous la cible de **4,5:1** du contrat pour le texte courant. |
| Typographie | 3/4 | **4/4** | Interlignes 1,5/1,3/1,2 et hauteur calculée (`LobbyMenu.cs:589-599`, `620-623`) ; l'erreur complète sur deux lignes et le champ ciblé sont visibles ensemble dans `client-erreur-code-150.png`. |
| Espacement | 2/4 | **4/4** | Rythme principal passé de 12 à 16 (`LobbyMenu.cs:110-115`), panneau d'attente à 260 (`148-150`) ; le bas d'Accessibilité à 150 % et celui du salon compact sont accessibles dans les captures finales. |
| Experience Design | 2/4 | **2/4** | Focus/scroll restaurés lors des reconstructions et au retour d'Accessibilité (`LobbyMenu.cs:339-372`, `437-445`) ; test 10/10 et erreur à 150 % visible. Mais le premier contrôle ajouté au salon invité est « Lancer la partie », enregistré comme `initialFocus` avant d'être désactivé (`560`, `624`) : la sélection initiale peut donc viser un contrôle non interactif. |

**Corrections confirmées :** focus ramené au champ de code et erreur complète visible dans `client-erreur-code-150.png` ; sauvegarde/restauration du focus et des positions de défilement par nom et occurrence lors des présences ; retour d'Accessibilité au déclencheur testé ; confirmation de copie temporisée sans reconstruction ; routes d'erreur précises ; palette recentrée ; attente raccourcie ; interlignes et hauteur des messages à 150 %. Les captures `host-deux-presences.png`, `host-accessibilite-150-bas.png` et `client-salon-bas.png` corroborent le rendu après correction. Le résultat 10/10 et le code soutiennent les comportements non observables dans une image fixe ; aucun nouvel essai de clavier physique n'a été effectué sur ce build.

**Deux corrections alors ouvertes, fermées dans le verdict final :**

1. **WARNING — Contraste du contrôle destructif.** Pour « Fermer le salon », appliquer `Charcoal` au texte lorsque `destructive == true` dans `Button()` (`LobbyMenu.cs:602-623`) ; le ratio calculé passe alors d'environ 2,30:1 à 6,63:1 sur le corail source. Vérifier ensuite le rendu Player.
2. **WARNING — Focus initial sur commande indisponible.** Ne pas enregistrer « Lancer la partie » comme focus initial côté invité, ou omettre ce bouton en phase 2 comme l'autorise le contrat (`LobbyMenu.cs:551-561`, `624`). La capture `client-salon-bas.png` montre sa mise en évidence malgré son état désactivé. L'entrée dans le salon doit choisir « Quitter le salon » ou « Voir autour du feu », puis conserver l'ordre clavier prévu.

**Déviation mineure consignée, sans porte de livraison :** le fondu de présence de 120 ms décrit dans `02-UI-SPEC.md` n'est pas implémenté (`LobbyMenu.cs:158-163`, `352-353`, `535-549`). Le changement immédiat et lisible du texte/compteur répond à la priorité de retour instantané du skill `apple-design` ; aucune animation cosmétique supplémentaire n'est exigée pour clore les corrections ciblées.

**Limites de preuve :** Mac loopback automatisé avec deux processus et captures expurgées ; build Windows `artifacts/builds/20260926T060753Z-ab0a8ca3/` construit mais non exécuté ici. Le contrôle clavier physique du build précédent ne vaut pas nouvelle recette native du build corrigé. Contraste réel, essais humains sur deux machines et avis esthétique du créateur restent à établir. La revue n'évalue pas les assets de scène différés.

---

## Audit initial — historique du 26 septembre 2026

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
