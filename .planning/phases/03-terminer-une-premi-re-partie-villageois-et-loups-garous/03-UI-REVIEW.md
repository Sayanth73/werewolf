> **Décision prioritaire du 28 septembre 2026 :** obligation Apple Design retirée pour tous les agents. Les mentions de ce skill ci-dessous sont historiques et ne doivent plus être exécutées. Les maquettes validées priment sur les anciens choix de style ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.

# Phase 03 — UI Review

**Audit :** 26 septembre 2026  
**Base :** `03-UI-SPEC.md` établi techniquement sous délégation, sans validation esthétique humaine, et skill `apple-design` adapté à Unity UGUI  
**Code relu :** blob final `824c1dd` ; `a3e427e` et `6378a69` conservés comme historique d'audit  
**Captures relues :** PNG Mac Player `artifacts/game/20260926T115228Z-6e7ecb10/` (scénarios six, twelve, ui, permissions, host-loss), comparés aux deux runs précédents  
**État :** audit automatique final sur le contrat ; recettes physiques et avis esthétique humain distincts

## Verdict final sur le build `824c1dd`

Les cinq `result.json` des scénarios six, twelve, ui, permissions et host-loss déclarent `passed: true` avec le même hash de build exécuté `b476c997440ee6b67b438e1e098303951f8761268e0b93ee9035462107f0dc56`. Il s'agit de Players Mac et de sessions TLS QA avec horloge injectée, pas de six ou douze humains. Le scénario permissions déclare `privateBytesCorrect`, `privateBytesAbsent` et `deadBytesAbsent` vrais ; cette preuve réseau ne se déduit pas des captures de carte expurgées. Le garde `.planning/ui-reviews/.gitignore` protège les PNG ; aucun serveur web ou Playwright n'est requis pour ce Player Unity.

| Pilier | Score final | Constat précis |
|---|---:|---|
| 1. Copywriting | **3/4** | Sommeil, chat vide/lecture seule, succession, sortie et interruption suivent le contrat ; « Résultat » reste répété dans HUD et panneau. |
| 2. Visuels | **3/4** | CTA lancement, cibles et sorties sont visibles au premier écran à 100/150 % ; le doublon de titre final ajoute encore du bruit. |
| 3. Couleur | **3/4** | Accent réservé au CTA courant, au focus et au choix confirmé ; copie, canaux et cibles non confirmées sont ardoise. Ratio perceptif complet non mesuré. |
| 4. Typographie | **3/4** | Quatre tailles, deux poids et échelle réelle 100/150 % lisibles ; double titre final et noms longs non éprouvés visuellement. |
| 5. Espacement | **3/4** | À 150 %, vote et succession montrent au moins trois cibles ; salon 12 garde lancement visible pendant le défilement des présences. Les listes longues demandent naturellement du scroll. |
| 6. Experience Design | **3/4** | Sorties accessibles, chat lecture seule explicite, interruption sans faux verdict, focus/scroll soutenus par code/tests ; recette clavier/souris physique encore ouverte. |

**Total final : 18/24.** Aucun BLOCKER UI démontré dans les états capturés. Les écarts restants sont des **WARNING mineurs** ou des limites de preuve humaine, sans empêcher de passer à la suite des phases autorisées. Cette note ne valide ni la direction artistique finale ni l'usage réel à plusieurs machines.

### Trois recommandations classées

1. **WARNING mineur — Éviter le double titre « Résultat ».** `six/host-captures/resultat-100.png` et `resultat-150.png` montrent le HUD « Résultat » puis le même titre dans le panneau (`LobbyMenu.cs:477-480`, `GamePresenter.cs:92-105`). Conserver le repère HUD et faire de l'issue « Victoire du Village » le titre utile du panneau, sans déplacer « Retourner au salon ».
2. **Recette humaine — Vérifier le parcours physique clavier/souris Mac et Windows.** Refaire vote à 150 %, liste de douze, chat défilé, retour résultat et Échap/Tab/Maj+Tab/Entrée/Espace ; les tests programmatiques et les captures ne prouvent pas le ressenti du focus, de la pression immédiate ou du fondu interruptible. Consigner dans `03-HUMAN-UAT` sans retarder les travaux autonomes indépendants.
3. **Recette humaine — Vérifier les états privés et longs sur les appareils réels.** Les cartes conservées sont volontairement masquées ; contrôler en personne la lisibilité des noms de 24 caractères/homonymes, la carte individuelle et le contraste des états survol/pressé/focus, sans publier de capture de secret. Le protocole projeté a sa preuve automatisée séparée.

### Fermetures vérifiées

- **Vote et succession visibles à 150 %.** `six/host-captures/vote-150-contraste-mouvement-reduit.png` et `twelve/host-captures/vote-150-contraste-mouvement-reduit.png` montrent trois cibles complètes, ardoise, avant défilement ; `ui/host-captures/succession-150.png` montre l'instruction et trois successeurs. `LobbyMenu.cs:723-782` garde l'aide de vote après la liste. Les cibles font `48 × 1,5 = 72` unités de hauteur (`:915`), au-dessus des 44 prévues ; leur largeur est visible comme largement supérieure à 44.
- **Salon à douze utilisable.** `twelve/host-captures/salon-100.png` montre « 12/12 », « 9 Villageois · 3 Loups-Garous » et « Lancer la partie » ; `salon-12-bas-100.png` montre les places 6–12 et le bas de la liste sans perdre le CTA ni les sorties. `LobbyMenu.cs:690-701` place le lancement avant l'invitation et rend « Copier l'invitation » secondaire.
- **Résultat à deux échelles authentiques.** `GameEvidence.cs:274-277` impose 100 %, capture, puis 150 %, capture. Les PNG hôte `six/host-captures/resultat-100.png` et `resultat-150.png` sont visiblement distincts ; « Victoire du Village » et « Retourner au salon » restent complets sur les deux. L'invité a « Quitter la partie » dès le haut (`six/guest-captures/invite-resultat-100.png`). Les listes Gagnants/Survivants/Tous les joueurs sont distinctes dans `LobbyMenu.cs:815-845`.
- **Chat et sommeil explicites.** `ui/host-captures/chat-lecture-seule-150.png` montre « Aucun message dans ce canal. Les messages apparaîtront ici. », « Lecture seule pendant cette phase » et la sortie ; `LobbyMenu.cs:604-630` ne crée pas de champ d'écriture dans cet état et les canaux sont ardoise. `ui/host-captures/sommeil-150.png` montre en barre « Vous dormez. Le tour continue. » (`GamePresenter.cs:103-105`). `GameChatPanel.cs:44-80` distingue droits révoqués, message de plus de 240 caractères, caractères interdits et débit limité, tout en conservant le brouillon jusqu'à l'accusé.
- **Interruption lisible sans résultat fictif.** `host-loss/guest-captures/interruption-150.png` montre le message complet et « Retour à l'accueil » sans défilement. Le résultat déjà acquis reste consultable dans le scénario de fermeture après verdict ; `result.json` le distingue du scénario host-loss avant verdict.

### Limites honnêtes de la preuve

`ui/result.json` constate `successionObserved` et `chatReadOnlyObserved` vrais ; les captures montrent leur rendu, pas chaque transition d'entrée, l'envoi en attente, l'annulation/refus d'un vote ou une animation au fil des images. `permissions/result.json` porte les assertions d'octets privés ; les PNG expurgés ne valident pas la mise en page d'une carte dévoilée. Les tests de focus et la navigation du pilote restent programmatiques ; le lancement Windows réel, les microphones et les essais humains Mac/Windows relèvent de `03-HUMAN-UAT` ou des phases concernées. Le décor et les avatars sont des assets provisoires hors portée de cette revue UI, sans approbation artistique du créateur.

## Historique des deux premières passes

### Relecture des captures `6378a69` — historique, 16/24

Le second `six/result.json` déclare `passed: true`, deux Players Mac, six participants, quatre sessions TLS QA et le hash de build `f22a8b6ad4d1f6330a38114eac420d6b698962246a92ec306b7199fa6624d8ba`. `GameEvidence.cs:89-91,143-147` règle cette fois explicitement 100 % avant `vote-100.png`, puis 150 % avant `vote-150-contraste-mouvement-reduit.png`. La comparaison du vote 100/150 est donc valide. La préférence n'est pas ramenée à 100 % avant `resultat-100.png` et `resultat-150.png` (`GameEvidence.cs:171-172`) : **ces deux captures hôte montrent le même rendu à 150 %**, et leurs noms ne prouvent pas un résultat à 100 %. L'invité conserve 100 % (`GameEvidence.cs:188-190`).

| Pilier | Score lors de cette passe | Preuve et limite historique |
|---|---:|---|
| 1. Copywriting | **2/4** | Vote clarifié, mais « Résultat » reste répété dans HUD et panneau ; sommeil HUD et erreurs de chat divergent encore du contrat. |
| 2. Visuels | **3/4** | Vote à 100/150, lancement et sorties de résultat ont une priorité visible ; le résultat garde un titre redondant et les autres parcours ne sont pas photographiés. |
| 3. Couleur | **2/4** | Cibles non confirmées désormais ardoise, démontrées en PNG et code ; onglet de chat sélectionné et copie d'invitation restent des CTA ambre concurrents. |
| 4. Typographie | **3/4** | Hiérarchie du vote améliorée avec vrai 100/150, glyphes français lisibles ; résultat garde le double titre, noms longs non vérifiés. |
| 5. Espacement | **3/4** | À 150 %, trois cibles complètes apparaissent au premier écran ; sortie de résultat et lancement visibles. Liste de douze et chat long non capturés. |
| 6. Experience Design | **3/4** | Actions critiques accessibles d'emblée ; états d'envoi, refus, focus/scroll dynamiques, succession et clavier humain encore sans PNG/recette. |

**Total de cette passe : 16/24.** Aucun BLOCKER de présentation n'était encore démontré dans les écrans photographiés de cette relecture. Les scores 2 et 3 portaient des **WARNING** alors en attente des preuves finales.

**Trois priorités restantes :** (1) réserver l'ambre au lancement et à la sélection de vote confirmée, en rendant copie d'invitation et canal sélectionné secondaires ; (2) aligner sommeil et erreurs de chat sur les messages du contrat sans perdre les brouillons ; (3) démontrer dans le prochain Player le focus/scroll stable, l'accès au chat et les actions sur une liste de douze joueurs. Le double titre du résultat est une correction éditoriale secondaire : il ne cache plus l'issue ou la sortie.

### Constats fermés par preuve Player

1. **Première cible au vote — FERMÉ pour le run à six joueurs.** `vote-100.png` montre cinq boutons « Choisir » complets ; `vote-150-contraste-mouvement-reduit.png` en montre trois, tous avant défilement. `LobbyMenu.cs:723-782` regroupe les statuts à 32 px, supprime les titres de scrutin répétés et place l'aide après la liste. Ce constat ne préjuge pas d'une liste à douze ni de la navigation au clavier.
2. **Issue et retour immédiats — FERMÉ.** `resultat-100.png` côté hôte (en réalité 150 %) montre « Victoire du Village » puis « Retourner au salon ». `invite-resultat-100.png` côté invité (100 %) montre « Quitter la partie » au même niveau. `LobbyMenu.cs:815-845` place la sortie avant les listes. Le retour n'est pas épinglé pendant un défilement profond, mais il est visible sans lire les listes ; la demande prioritaire est satisfaite.
3. **Lancement dans le salon — FERMÉ à six joueurs, 100 %.** `salon-100.png` montre composition et bouton « Lancer la partie » entièrement lisibles avant l'invitation ; `LobbyMenu.cs:690-701` le construit dans cet ordre. Le 150 % du salon reste à vérifier.
4. **Cibles neutres avant confirmation — FERMÉ dans ce build.** `vote-100.png` et `vote-150-contraste-mouvement-reduit.png` montrent les cibles ardoise ; `LobbyMenu.cs:774-778` ne donne maintenant le style primaire qu'à la cible confirmée. La sélection confirmée n'est pas photographiée.

### Points matériels encore ouverts

- **WARNING — Accent sur des commandes concurrentes.** `LobbyMenu.cs:611-612` donne toujours `primary`/ambre au canal de chat sélectionné ; `:700` donne le même style à « Copier l'invitation » dans le salon alors que « Lancer la partie » est déjà le CTA principal. `salon-100.png` montre les deux surfaces ambre. Garder « Lancer la partie » dominant, traiter la copie comme action secondaire ardoise, et distinguer sélection du canal et focus sans inventer un second CTA principal. Les prochains correctifs de l'exécuteur sont à relire en Player.
- **WARNING — Titre final dupliqué.** `resultat-100.png` hôte et `invite-resultat-100.png` invité montrent « Résultat » dans le HUD et en tête de panneau. `LobbyMenu.cs:477-480` et `GamePresenter.cs:92-105` produisent ces deux couches. Conserver le HUD pour état global et l'issue comme en-tête utile du panneau, ou réduire l'un des intitulés.
- **WARNING — Sommeil HUD trop elliptique.** `sommeil-100.png` dit « Vous dormez » ; le texte « Le tour continue » n'apparaît que dans le menu (`LobbyMenu.cs:723`, `GamePresenter.cs:103-105`). Le contrat explicite la continuité du tour. Le correctif annoncé par l'exécuteur n'est pas présent dans ce build.
- **WARNING — Chat : messages et priorité d'accès à vérifier.** `GameChatPanel.cs:44-46,72-77` diverge encore des formulations de refus du contrat. Aucun PNG de chat ouvert, lecture seule, attente/refus ni vingt messages n'est fourni ; `BuildChat()` vient après les cibles et les listes de résultat (`LobbyMenu.cs:809,845`), de sorte que son accessibilité pratique à douze joueurs reste indéterminée. Ne pas conclure à un problème de flux à partir du seul ordre de code ; exiger une capture et une recette de navigation.

### Preuves restant à obtenir

Une capture salon à 150 %, un résultat hôte vraiment à 100 %, des listes complètes à douze joueurs, la sélection de vote confirmée/annulée/refusée, les canaux de chat et la succession sont nécessaires pour fermer ces constats. Les captures fixes ne démontrent ni pressé immédiat, ni stabilité du focus et du scroll lors d'un changement de phase, ni fluidité du fondu ; la recette native clavier/souris Mac et Windows reste distincte. La carte privée est expurgée : aucune conclusion visuelle sur sa mise en page ou sa fuite à l'écran n'est tirée. L'art de scène différé n'entre pas dans ce score.

## Historique de la première passe — `a3e427e`, score 11/24

Le rapport `six/result.json` atteste deux Players Mac distincts, quatre sessions TLS QA, six participants, `passed: true` et le hash de build `39d9f1357ae466aa63257faeb55bd117a23f8b60b527ab9229e432116d45a3fa`. Il atteste le scénario automatisé, pas une validation ergonomique. La préférence QA 150 % persistait : `vote-100.png` et `vote-150-contraste-mouvement-reduit.png` montrent **tous deux 150 %**. Leur nom ne fournit aucune preuve à 100 %. Le fichier `resultat-150.png` ne constitue pas non plus une comparaison de tailles indépendante. Les cartes privées ont été expurgées dans les PNG conservés ; l'image avant expurgation a été rejetée et supprimée. Leur écran noir ne permet d'évaluer ni mise en page de la carte ni confidentialité du programme complet.

Le garde de stockage `.planning/ui-reviews/.gitignore` est en place avant toute éventuelle nouvelle capture. Aucun Playwright MCP n'est disponible. Les ports web 3000 et 5173 ne répondent pas ; un service répond sur 8080 sans lien établi avec le Player Unity, donc aucune capture web n'a été faite. Le présent audit utilise les PNG Player déjà produits.

## Scores de la première passe (historique)

| Pilier | Score | Constat déterminant |
|---|---:|---|
| 1. Copywriting | **2/4** | « Vote du village » revient dans le HUD et deux fois dans le panneau ; plusieurs messages de chat divergent du contrat. |
| 2. Visuels | **2/4** | Le vote montre surtout des statuts, aucune cible au premier écran ; le résultat masque la sortie sous les listes. |
| 3. Couleur | **2/4** | Le code rend toutes les cibles du vote ambre avant sélection et le chat sélectionné ambre, malgré l'accent réservé. |
| 4. Typographie | **2/4** | Tailles/poids déclarés respectés dans le code, mais trois niveaux de titre identiques et des blocs fixes gonflent la lecture à 150 %. |
| 5. Espacement | **1/4** | L'empilement des hauteurs et écarts évacue les actions critiques du premier écran à 1280 × 720. |
| 6. Experience Design | **2/4** | Votes et sortie exigent une recherche dans un long défilement ; état de perte hôte, confirmation et restauration du focus sont mieux couverts par le code. |

**Total provisoire : 11/24.** Le score 1 de l'espacement classe l'absence de cible visible au premier écran du vote comme **BLOCKER de présentation** à corriger avant livraison. Cela ne signifie pas que l'action est impossible après défilement. Les autres scores 2 classent leurs écarts en **WARNING**. Les scores ne seront clos qu'après comparaison avec des captures corrigées, notamment à 100 % réel et à 150 % réel.

## Trois corrections prioritaires

1. **BLOCKER — Faire apparaître une cible de vote et son action dès le premier écran à 150 %.** `BuildGameMenu()` ajoute un titre de phase au titre du panneau, puis le répète au scrutin ; les statuts et leurs hauteurs occupent tout le panneau visible. Garder un seul titre dans le panneau, regrouper phase personnelle/Capitaine/compteur dans un bloc compact, placer les cibles avant l'aide secondaire, et garder la liste défilante avec focus visible. Vérifier une ligne « Choisir {nom} » intégralement visible sans défilement à 1280 × 720.
2. **WARNING — Garder l'issue et le retour toujours visibles au résultat.** Les captures hôte et invité montrent « Victoire du Village » et les gagnants, mais ni « Survivants » ni « Retourner au salon »/« Quitter la partie ». Fixer un bandeau compact « issue + sortie » hors de la liste ; faire défiler seulement gagnants, survivants, tous les joueurs et historique. Garder la distinction gagnants/survivants et rendre la sortie disponible au clavier.
3. **WARNING — Rendre le lancement lisible dès que six joueurs sont réunis.** Dans `salon-100.png`, le panneau droit atteint le bord après l'invitation et ne montre qu'un fragment ambre du CTA ; la composition 6/12 est pourtant valide. Replacer « Lancer la partie » dans une zone d'action visible, en dehors du défilement de l'invitation, puis vérifier son libellé et sa cible complète en Player à 100 % et 150 % réels.

## Constats détaillés

### 1. Copywriting — 2/4

- **WARNING — Titres répétés.** Le HUD affiche « Vote du village » et le panneau deux autres fois dans `vote-100.png` (qui est en réalité à 150 %). `LobbyMenu.cs:477-480` crée le titre d'écran, `:723` et `:752` recréent `PhaseTitle` ; `GamePresenter.cs:99-105` fournit le statut HUD. La répétition cache la question concrète « qui choisir ? ». Garder un intitulé de panneau et laisser le HUD porter temps et phase.
- **WARNING — Sommeil formulé différemment selon la surface.** `sommeil-100.png` n'affiche que « Vous dormez » dans la barre ; le contrat demande « Vous dormez. Le tour continue. ». Le code donne la phrase complète seulement si le menu est ouvert (`LobbyMenu.cs:724`, `GamePresenter.cs:103-105`). Ajouter la suite courte dans le HUD ou une annonce visible, sans révéler de données privées.
- **WARNING — Messages de chat moins guidants que le contrat.** `GameChatPanel.cs:44-46,72-77` emploie « Lecture seule : vous ne pouvez pas écrire ici », « Message invalide ou trop long » et « Trop de messages. Attendez… ». Le contrat distingue droits révoqués, 240 caractères et délai, avec formulations/action ciblées. Rendre les messages conformes et garder le brouillon ; le maintien du brouillon est couvert par le code et les tests antérieurs, non par un PNG de ce run.
- Les libellés de résultat, de l'hôte perdu et de retour visibles sont cohérents avec le contrat (`invite-hote-ferme-100.png`, `invite-resultat-100.png`).

### 2. Visuels — 2/4

- **WARNING — Hiérarchie du vote inversée.** Les captures du vote montrent panneau latéral noir très haut, titres et statuts séparés par de grands blancs, puis « Aucun choix enregistré » au bord inférieur. Aucun choix n'est visible. La scène reste visible à droite, conformément au contrat, mais la surface d'action ne donne pas immédiatement une action. Réduire les répétitions et conserver la première ligne de vote dans le premier viewport.
- **WARNING — Résultat sans issue opérationnelle visible.** `resultat-100.png` et `invite-resultat-100.png` montrent le vainqueur et quatre gagnants ; la sortie se trouve après `Survivants`, `Tous les joueurs` et `BuildChat()` dans `LobbyMenu.cs:827-842`. Sur douze joueurs, cette distance augmente. Épingler une sortie et une phrase d'issue à hauteur du titre.
- **WARNING — Salon lancé visuellement ambigu.** `salon-100.png` montre le fond ambre du bouton de lancement en bas du viewport droit, sans libellé visible. `LobbyMenu.cs:690-701` place présence, composition, invitation, copie et aide avant ce bouton dans un scroll interne. Mettre l'action sous le résumé de composition et hors contenu défilant.
- **Point positif observé.** L'écran de perte hôte présente un message complet, une action « Retour à l'accueil » clairement visible et une zone de clic large (`invite-hote-ferme-100.png`). Son panneau pourrait être plus court, mais cela ne gêne pas le parcours.

### 3. Couleur — 2/4

- **WARNING — Ambre sur chaque cible avant confirmation.** `LobbyMenu.cs:786-790` transmet `primary: true` à chaque bouton de cible tant qu'aucune commande n'est en attente. `Button()` peint chaque primaire en ambre (`:912-913`). Le contrat réserve l'ambre au CTA courant, au focus et à la sélection **confirmée** par l'autorité ; une liste de six à douze cibles ne doit pas devenir une colonne de CTA ambre. Garder les cibles neutres, réserver l'accent à la seule sélection confirmée et à un CTA de groupe si nécessaire.
- **WARNING — Canal sélectionné confondu avec CTA.** `LobbyMenu.cs:611-612` rend l'onglet de chat sélectionné `primary`, donc ambre ; la réserve du contrat ne prévoit pas ce rôle. Utiliser un état de sélection textuel/ardoise avec focus ambre distinct ; vérifier que l'accès aux autres canaux reste explicite.
- **Limite de preuve.** Les captures visibles confirment charbon/ardoise/ivoire et le bouton corail de fermeture du salon. Elles ne démontrent ni la répartition surfacique 60/30/10, ni les ratios de tous les états survol/pression/contraste. Ne pas attribuer un succès de contraste renforcé au seul PNG étiqueté « contraste » : son état et son échelle n'ont pas été isolés.

### 4. Typographie — 2/4

- **WARNING — Tailles correctes mais niveaux sémantiques brouillés.** `LobbyMenu.cs:883-905,929-933` applique les quatre tailles 14/16/20/28, les poids normal/gras, les interlignes 1,5/1,3/1,2 et l'échelle de préférence ; `GamePresenter.cs:67-68` échelonne le chronomètre. Cependant `vote-100.png` montre le 28 px de titre, puis deux 20 px pour le même nom de phase. Une hiérarchie typographique fonctionnelle exige un seul titre et une question d'action plus proche des cibles.
- **WARNING — Agrandissement sans recomposition du rythme.** `Label()` impose `height * TextScale` puis augmente éventuellement selon la hauteur du texte (`LobbyMenu.cs:887,901-904`) ; `Button()` fait pareil (`:912`). Les captures de vote et de résultat à 150 % gardent donc de grands blocs verticaux ; revoir l'ordre et les hauteurs préférées après regroupement, sans réduire la taille demandée par l'utilisateur. Le « 100 » des fichiers ne permet pas de vérifier le rendu 100 %.
- Les glyphes français visibles (accents, apostrophes) sont correctement rendus dans les écrans inspectés. Les noms longs, doublons et 12 joueurs n'ont pas de capture de lecture complète.

### 5. Espacement — 1/4

- **BLOCKER — Premier écran du scrutin sans action.** Le viewport principal est borné à 640 unités (`LobbyMenu.cs:160-163`), avec marge de 24 et pas vertical de 16 (`:106-125`). Avant la première cible, le code ajoute titre 50, phase 50, éveil 55, Capitaine 42, titre de vote 46, compteur 42, choix 44, aide 48 et plusieurs écarts ; à 150 %, la somme excède déjà la hauteur utile. Le PNG confirme qu'aucune cible n'apparaît à 720 px. Réduire les régions répétées et rendre la liste des cibles le principal contenu défilant.
- **WARNING — Trois listes de résultat avant sortie.** `LobbyMenu.cs:817-842` empile outcome, gagnants, survivants, tous les joueurs et chat avant la commande finale. Ce flux n'est pas adapté à six joueurs et empirera à douze. Isoler les actions et rendre la lecture des listes facultative.
- **WARNING — Lancement caché dans le scroll interne du salon.** Le panneau d'invitation a une hauteur de 420 et des marges de 16 (`LobbyMenu.cs:565-572,640-651`) ; l'ordre `:690-701` relègue le bouton après plusieurs blocs. `salon-100.png` coupe visiblement son texte à six joueurs. L'action de démarrer appartient dans le pied visible de la colonne.
- Les valeurs de base 8/16/24/32 et les cibles de boutons 48/52 multipliées par l'échelle suivent les tokens (`LobbyMenu.cs:110,125,567,912`) ; le problème est leur composition à l'écran.

### 6. Experience Design — 2/4

- **WARNING — Choix et sortie exigent un parcours de scroll non signalé.** Les scrollbars existent mais les contrôles essentiels ne sont pas au premier écran du vote/résultat. Le code conserve focus et positions lors des reconstructions (`LobbyMenu.cs:444-460,537-545`) et filtre les non interactifs dans le parcours Tab (`:205-213,934-935`), mais le PNG ne prouve ni le focus initial sur une cible ni sa stabilité durant les mises à jour du scrutin. Vérifier ces points par navigation native après correction.
- **WARNING — Retours d'action à confronter au Player.** `GameChatPanel.cs:47-80` attend l'accusé avant de confirmer un message et conserve le brouillon lors des refus ; le scrutin affiche un état d'envoi puis la sélection confirmée (`LobbyMenu.cs:769-790`). Ce sont des propriétés de code/tests antérieurs, pas des états capturés dans les dix PNG. Capturer au moins attente, confirmation, annulation et refus avant de conclure au retour immédiat et à l'agence du joueur.
- **État hôte perdu observé.** `invite-hote-ferme-100.png` donne une explication sans résultat fictif et une sortie immédiate ; `LobbyMenu.cs:170-174,531-533` en fournit la route. La carte expurgée ne vérifie pas les droits privés. Aucune capture ne montre le chat, la succession du Capitaine, un scrutin à douze cibles, les listes en bas de résultat, ni le comportement au clavier/souris humain.
- **Mouvement.** `GamePresenter.cs:79-86` fait évoluer le voile depuis son opacité courante, 160 ms ou 80 ms si mouvement réduit, ce qui est interruptible dans le code. Une image fixe ne prouve ni fluidité ni perception réduite ; ce point reste à voir en Player.

## Vérifications à la relecture finale

1. Captures réelles 100 % et 150 % avec réglage montré ou journal de préférence ; vote avec une cible et CTA complets avant défilement, résultat avec issue et sortie visibles, salon à six joueurs avec « Lancer la partie » lisible.
2. Navigation Tab/Maj+Tab, Entrée/Espace, Échap et scroll à 150 % pendant les mises à jour du vote ; focus revenu au déclencheur après carte et accessibilité. Mesurer les cibles à au moins 44 × 44 px.
3. Captures/chat et états d'envoi, refus, lecture seule, résultat de six et douze joueurs, succession ; vérifier contraste des états normaux/focus et du mode renforcé. Distinguer ces recettes d'un test réseau automatisé.
4. Conserver séparément le lancement Windows réel, la recette Mac/Windows humaine et l'avis esthétique du créateur ; aucun des trois n'est acquis par ce run Mac automatisé.

## Registry Safety

Non applicable : projet Unity UGUI, `03-UI-SPEC.md` ne déclare aucun bloc tiers et `components.json` est absent.

## Fichiers et preuves examinés

- `AGENTS.md`, `.planning/AUTONOMY.md`, `03-CONTEXT.md`, `03-UI-SPEC.md`, `03-01` à `03-05-SUMMARY.md`, `02-UI-REVIEW.md`, skill `apple-design`.
- Blobs `a3e427e` : `Unity/Assets/Scripts/Multiplayer/LobbyMenu.cs`, `GamePresenter.cs`, `GameChatPanel.cs`, `LobbyUiPreferences.cs`.
- `artifacts/game/20260926T113132Z-52eb14e4/six/result.json` et les dix PNG hôte/invité des sous-dossiers `host-captures` et `guest-captures`.

**Recommandations historiques de `a3e427e` :** les trois priorités et constats de cette première passe sont conservés pour traçabilité ; leur statut courant est donné dans la relecture `6378a69` en tête de rapport. Aucune acceptation esthétique du créateur ni validation UI finale n'est présumée.
