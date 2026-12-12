---
phase: 3
slug: terminer-une-premi-re-partie-villageois-et-loups-garous
status: approved
reviewed_at: 2026-09-26
shadcn_initialized: false
preset: none
created: 2026-09-26
---

> **Mise à jour prioritaire du 28 septembre 2026 :** ce document ne prescrit plus aucun skill de design. Les maquettes validées remplacent les anciens choix esthétiques de l’agent. Les références à des paragraphes de l’ancien skill sont caduques ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.


> **Recadrage prioritaire du créateur — 26 septembre 2026 :** les descriptions de fiche/liste/panneau de vote ci-dessous sont remplacées par le ciblage direct des personnages et les compteurs au-dessus de leur tête. Voir `../../DECISION-VOTE-DANS-LA-SCENE.md`. Modification non encore implémentée ; les validations précédentes restent historiques.


# Phase 3 — Contrat UI : première partie Villageois et Loups-Garous

> Contrat fonctionnel et visuel pour Unity UGUI, à vérifier après livraison des composants de phase 2. Choix de l’agent dans la délégation du 26 septembre 2026 ; aucune approbation esthétique personnelle du créateur ni validation en Player n’est présumée. Toute conception, exécution et revue de cette interface applique obligatoirement la référence visuelle validée, adapté au clavier/souris Mac et Windows et à la DA médiévale stylisée.

## Design System

| Property | Value |
|---|---|
| Tool | Unity 6000.3 UGUI existant et Input System ; réutiliser panneaux, champs, boutons, statut et préférences de phase 2 |
| Preset | Non applicable : projet Unity, aucun `components.json` ni shadcn |
| Component library | UGUI natif et composants projet réutilisables |
| Icon library | Aucune ; toute information porte un libellé textuel |
| Font | Police de phase 2 (`LegacyRuntime.ttf` provisoire), glyphes français à vérifier en Player |

La vue assise et le cercle restent visibles hors panneaux. Une barre discrète « phase · temps restant · état personnel » et un panneau d’action contextuel remplacent l’écran d’attente du salon. Un seul CTA dominant par panneau ; carte de rôle personnelle consultable puis refermable, jamais épinglée ni révélée dans une annonce commune. L’écran de résultat occupe une couche dédiée et n’avance pas seul. Aucun nouveau décor, ciel, asset final, écran web ou contrôle vocal dans cette phase.

## Spacing Scale

Unités UGUI à l’échelle 1 du `CanvasScaler` de phase 2, référence 1280 × 720.

| Token | Value | Usage |
|---|---:|---|
| xs | 4 px | Écarts internes |
| sm | 8 px | Libellé et donnée |
| md | 16 px | Contrôles et lignes de vote |
| lg | 24 px | Marges de panneau |
| xl | 32 px | Groupes |
| 2xl | 48 px | Zones principales |
| 3xl | 64 px | Marge externe normale |

Exceptions héritées : cible/focus minimum 44 × 44 px, bouton primaire haut de 52 px, contour de focus 2 px (3 px en contraste renforcé), gouttière externe minimale 24 px. Panneaux et listes défilent verticalement si la fenêtre ou le texte agrandi l’exigent ; aucune cible ni action n’est tronquée. Le panneau d’action se limite à 560 px de large ; liste des 12 cibles défilante, libellés fixes hors liste. Le chat et le vote restent accessibles sans masquer le statut de phase ni le compte à rebours.

## Typography

Reprendre exactement les quatre tailles et les deux poids de phase 2, avec réglage local 100/125/150 % appliqué à tous les textes, chronomètre inclus.

| Role | Size | Weight | Line Height |
|---|---:|---:|---:|
| Aide / étiquette | 14 px | 400 ou 700 | 1.5 |
| Corps / champ / bouton | 16 px | 400 ou 700 | 1.5 |
| Titre de section / statut | 20 px | 700 | 1.3 |
| Titre d’écran | 28 px | 700 | 1.2 |

Noms à 24 caractères visibles maximum, suffixe stable et non secret si homonymes ; les noms des cibles ne se terminent pas en ellipse. Alignement à gauche et hauteurs UGUI recalculées à l’échelle du texte. Le temps restant a une étiquette « Temps restant » ; aucun sens dépend de sa taille ou couleur seule.

## Color

Répartition cible des surfaces visibles, héritée de phase 2.

| Role | Value | Usage |
|---|---|---|
| Dominant (60 %) | charbon `#171B1E` | Panneaux opaques, voile nocturne provisoire |
| Secondary (30 %) | ardoise `#293136` | Carte, liste de cibles, canaux |
| Accent (10 %) | ambre `#E4AD59` | CTA courant, focus, choix confirmé, statut connecté confirmé |
| Destructive | `#E48777` | Quitter/fermer une partie et erreur bloquante |
| Texte primaire | ivoire `#F6F0E4` | Contenu et commandes |
| Texte secondaire | `#CBD3D0` | Aide et attente |

**Accent réservé à :** CTA principal du panneau courant, contour de focus, sélection de vote **confirmée par l’autorité**, statut connecté confirmé. L’état « envoi en cours » reste ivoire/ardoise avec texte, sans simuler une sélection ambre. Nuit : assombrir la scène 3D sans assombrir les panneaux et annonces publics ; texte public et menu restent lisibles. Contraste cible sur rendus Player : 4,5:1 pour texte courant, 3:1 pour grands textes et contours essentiels. En contraste renforcé, panneaux opaques, texte secondaire ivoire, focus 3 px ; couleur toujours doublée d’un mot.

## Copywriting Contract

Texte visible en français, direct et cohérent avec le moment du jeu. Les durées affichées sont des estimations synchronisées ; seule l’autorité ferme un tour.

| Element | Copy |
|---|---|
| Salon hôte | « Composition : {v} Villageois · {l} Loups-Garous » ; « {n}/12 joueurs présents » ; CTA « Lancer la partie » |
| Salon invité | « En attente du lancement par l’hôte » |
| Lancement bloqué | « Il faut 6 à 12 joueurs connectés et une composition valide pour lancer la partie. » |
| Carte personnelle | « Votre rôle : {rôle} » ; « Votre camp : {camp} » ; pour un loup seulement « Autres loups : {noms} » ; « Fermer la carte » / « Voir ma carte » |
| Statuts publics | « Première nuit » ; « Les loups se réveillent » ; « Aube » ; « Élection du Capitaine » ; « Vote du village » ; « Départage du Capitaine » ; « Succession du Capitaine » ; « Temps restant : {mm:ss} » |
| Sommeil | « Vous dormez. Le tour continue. » ; aucune identité, cible, compteur ou activité secrète |
| Scrutin | « Choisissez une cible » ; « Choix en cours d’envoi… » ; « Votre choix confirmé : {nom} » ; aide « Choisissez une autre personne pour changer ; choisissez à nouveau {nom} pour annuler. » |
| Annulation du vote | « Annulation en cours d’envoi… » puis « Aucun choix enregistré » après accusé/snapshot ; si refus « Votre choix n’a pas changé. Le tour est peut-être terminé. » |
| Observation | « Vote en cours : {état public reçu} » ; « Vous observez ce vote » si sans droit d’agir |
| Résolution | « {nom} est éliminé. Rôle : {rôle}. » ; si aucune élimination « Personne n’est éliminé. » |
| Chat vide / lecture seule | « Aucun message dans ce canal » ; « Les messages apparaîtront ici. » ; « Lecture seule pendant cette phase » |
| Envoyer un chat | « Votre message » ; « Envoyer le message » ; « Envoi en cours… » ; n’ajouter au fil qu’après confirmation de l’hôte |
| Chat — droits révoqués | « Message non envoyé : vous ne pouvez plus écrire dans ce canal pendant cette phase. » ; conserver le brouillon local sans le diffuser ; inviter à choisir un canal autorisé |
| Chat — trop long | « Raccourcissez votre message à 240 caractères. » ; compteur près du champ ; corriger sans perdre le brouillon |
| Chat — débit limité | « Patientez avant d’envoyer un autre message. » ; garder le brouillon ; action « Envoyer le message » réactivée après le délai autorisé, aucun renvoi automatique |
| Erreur action | « Ce choix n’a pas été retenu. Le tour ou les cibles ont changé ; consultez la liste mise à jour. » |
| Résultat | « Victoire du Village » / « Victoire des Loups-Garous » / « Égalité : aucun camp ne survit » ; « Gagnants » ; « Survivants » ; états « Vivant », « Éliminé », « Déconnecté » |
| Retour | Hôte : « Retourner au salon » ; invité : « Quitter la partie » ; aucun redémarrage automatique |
| Hôte perdu | « La partie est interrompue : l’hôte s’est déconnecté. Aucun résultat n’a été attribué. » ; « Retour à l’accueil » |
| Départ actif | « Quitter la partie ? Votre personnage sera éliminé et vous ne pourrez pas la rejoindre de nouveau. » ; « Rester dans la partie » / « Quitter la partie » |

Le résultat distingue explicitement gagnants et survivants : les morts du camp vainqueur figurent parmi les gagnants. Une abstention, un tirage ou une expiration sont annoncés seulement après résolution autoritaire, sans inventer vote ou victoire. Ne jamais afficher une « action réussie » après le seul clic local.

## Recadrage prioritaire — interaction de scène 03-07

Le contrat `03-VOTE-SCENE-PATTERNS.md` et D-08 remplacent toutes mentions historiques de liste/panneau de vote de cette fiche, y compris sa description générale et ses métriques de liste. La scène porte les scrutins : repère contextuel, visée caméra/clic gauche, compteurs tête `n voix / N · p %` et marqueur personnel confirmé. N désigne les votants admissibles du scrutin, jamais le nombre de bulletins ou de cibles. Menu/chat/carte restent leurs propres surfaces. Appliquer obligatoirement référence visuelle validée, sans agrandir le périmètre artistique.

Tab/Maj+Tab parcourt les personnages admissibles visibles dans le champ ; flèches orientent la caméra assise, Entrée/Espace active ; mouvement souris reprend la visée centrale. Aucun focus sur personnage caché/hors champ. Un propriétaire de l'activation : LobbyMenu. Un clic de reprise du pointeur ou fermeture d'écran n'envoie rien. Soi se sélectionne en regardant son corps à plus de60° uniquement si autorisé ; pitch contextuel75° et sortie sans saut. Autre cible change, même cible annule ; refus/absence de cible ne modifie pas le bulletin. Retour pressé immédiat, espacement strict>200ms, un pending ; ambre/choix/compteurs seulement d'après la projection reçue.

Compteurs de jour accessibles aux observateurs morts ; aucune action pour eux sauf succession. Compteurs de loups exclusivement pour leurs destinataires, aucune marque de leur activité chez dormeurs/Petite Fille. Labels suivent Head/bounds, noms homonymes distingués par siège public, 100/125/150 %, texte+contour, opacité/contraste/mouvement réduit hérités. Purger avant tout fondu lors d'une révocation. Départage/succession diurne ciblent la scène ; succession nocturne conserve uniquement le sélecteur de décision de l'ex-Capitaine, tous avatars masqués. Les bulletins nominatifs autorisés restent consultables sans bouton en secondaire.

Copies : « Visez une personne et cliquez pour voter » ; « Tab : cible visible · Flèches : regarder · Entrée : choisir » ; « Votre choix confirmé : {nom} » ; « Ce choix n'a pas été retenu. Le tour ou les cibles ont changé. ». Les copies d'envoi/annulation existantes restent valides. Aucun réticule permanent hors action, aucune fiche affichée automatiquement à l'ouverture d'un vote. Les sign-offs historiques ci-dessous ne valident pas ce recadrage : revue technique et captures neuves03-07, validation artistique personnelle toujours distincte.

## Interaction & State Contract

| État | Contrat UGUI et comportement |
|---|---|
| Salon avant partie | L’hôte voit le preset seul autorisé : 2 loups pour 6–8, 3 pour 9–12, autres Villageois ; effectifs calculés depuis les connectés. CTA disponible uniquement si 6–12 connectés et validation autoritaire. Invités voient la composition publique, sans bouton de lancement. Désactiver le CTA et afficher « Lancement en cours… » durant une requête ; une double activation ne produit pas deux parties. |
| Attribution et carte | Ouvrir la carte personnelle sur le client destinataire uniquement ; refermer au bouton/Échap et la rouvrir depuis « Voir ma carte ». L’affichage n’altère pas la caméra ni les droits ; aucune liste globale de rôles avant le résultat. |
| Barre publique | Phase et temps restant synchronisés, mis à jour sans saut visuel inventé. Annonces d’aube/mort et résultat viennent des snapshots autoritaires. Au passage jour/nuit, la surcouche sombre change en fondu interruptible ; panneaux publics et statut restent lisibles. |
| Vote dans la scène | Contrat03-07 ci-dessus et PATTERNS : viser/clic sur avatar admissible visible, compteurs tête, marqueur personnel, clavier ; aucune liste de boutons de scrutin. Publics observables par morts, loups réservés à leurs participants. |
| Envoi / réponse | Retour pressé immédiat ; état « envoi » local sans modifier résultat confirmé. Accusé/snapshot seul actualise bulletin, compteurs et choix. Refus, expiration, mort ou déconnexion retirent la sélection devenue invalide et expliquent le changement. Une nouvelle intention utilise un nouvel identifiant ; le même envoi retransmis ne bascule pas vers une annulation. |
| Capitaine | Élection puis élimination dans la scène. Départage : ciblage uniquement au Capitaine vivant, ex æquo reçus et30s ; autres observent. Succession diurne : scène pour ancien Capitaine connecté même mort ; nocturne : sélecteur exceptionnel sans avatars,30s. Fin autoritaire supprime toute action. |
| Canaux | Onglets « Commun », « Morts », « Loups » seulement si droit de lecture ; « Commun » reste lisible aux morts. Le champ d’écriture n’existe/est actif que selon droit courant, avec « Lecture seule » explicite. Un refus retire immédiatement le champ/action devenue interdite. Aucun aperçu, badge ou notification de canal secret pour destinataire exclu. |
| Canaux au résultat | Tous les connectés retrouvent « Commun » en lecture/écriture ; « Morts » et « Loups » sont fermés et leurs vues purgées. Si l'hôte se déconnecte après réception du verdict, garder le résultat consultable mais désactiver tout envoi et permettre la sortie. |
| Mort / déconnexion | Caméra fixe sur son siège ; jour : morts voient les vivants ; nuit : morts et autres dormeurs voient la scène masquée. Un siège déconnecté reste vacant. Mort ou départ révoque les actions et canaux à l’instant du nouvel état reçu ; un texte public de mort ne révèle le rôle qu’au décès effectif, notamment à l’aube pour une attaque nocturne. |
| Résultat / retour | Couche finale stable : issue, gagnants, survivants, rôles révélables et états vivants/éliminés/déconnectés. Hôte seul commande le retour collectif au salon après résultat ; invité peut quitter. Perte de l’hôte affiche interruption sans gagnant et permet retour accueil. Quitter en cours de partie demande confirmation ; ne pas confirmer un simple vote réversible. |

**Navigation et accessibilité.** Une seule instance `EventSystem`/`InputSystemUIInputModule` ; Tab/Maj+Tab suivent l’ordre de lecture, Entrée/Espace activent le focus. Échap ferme la couche supérieure ou ouvre/ferme le menu, puis rend le pointeur à la caméra seulement si aucune saisie n’est active. Pendant saisie, frappe et Entrée ne dirigent ni regard ni vote. Aucun clic 3D sur cible hors action ou derrière un menu bloquant. Restaurer le focus au déclencheur après fermeture ; retirer immédiatement les éléments cachés/interdits de l’ordre Tab. Options phase 2 de mouvement réduit, contraste et taille du texte conservées en partie.

**Mouvement et feedback.** Même convention que phase 2 : pressé immédiatement, panneaux par fondu de 160 ms depuis l’opacité affichée, inversion possible à tout moment ; 80 ms ou instantané en mouvement réduit. Aucun effet, animation de regard, notification, son ou indicateur de saisie ne révèle une action de nuit aux dormeurs. Les changements de phase, de permissions et de cible se lisent en texte immédiatement, même si le fondu n’est pas terminé.

**Confidentialité vérifiable.** Afficher seulement les données contenues dans la projection propre au destinataire ; cacher un panneau ne suffit pas. Le dormeur peut connaître le nom public du tour des loups, mais ni leur identité, cible, bulletin, compteur, contenu de chat, regard ou mort en attente. La carte personnelle, partenaires loups et résultat de meute restent dans leurs vues autorisées. Tester les DTO/octets sérialisés pour loup, Villageois et mort, puis les transitions de droits. Aucun secret dans erreurs, logs, notifications système ou captures de preuve ordinaires.

## Registry Safety

| Registry | Blocks Used | Safety Gate |
|---|---|---|
| shadcn officiel | Aucun | Non applicable : Unity UGUI, absence de projet React/shadcn vérifiée le 2026-09-26 |
| Tiers | Aucun | Aucun bloc tiers déclaré ni importé dans ce contrat ; vérifié le 2026-09-26 |

## Sources & Decisions

| Source | Décisions reprises |
|---|---|
| `03-CONTEXT.md` | Presets, chronologie, scrutins, succession, morts, résultat, chats, nuit et droits |
| `.planning/REQUIREMENTS.md`, `.planning/PROJECT.md`, `.planning/AUTONOMY.md` | Partie complète, 6–12, confidentialité, délégation et limites de validation |
| `02-UI-SPEC.md`, `02-UI-CHECK.md` | UGUI, tokens, échelle, accessibilité, navigation et contrat de feedback techniquement approuvés |
| `docs/REFERENCE-LOUPGAROU.md` | Vote du Capitaine, parité non terminale et distinction lecture/écriture |
| référence visuelle validée | Hiérarchie, retour immédiat, navigation cohérente, transitions interruptibles et accessibilité |

Les liaisons aux APIs et composants réels de phase 2 seront vérifiées dans le plan technique après livraison de cette phase. Ce contrat n’affirme aucun essai humain Mac/Windows, visuel approuvé, test Internet ou test micro.

## Checker Sign-Off

- [x] Dimension 1 Copywriting: PASS
- [x] Dimension 2 Visuals: PASS
- [x] Dimension 3 Color: PASS
- [x] Dimension 4 Typography: PASS
- [x] Dimension 5 Spacing: PASS
- [x] Dimension 6 Registry Safety: PASS

**Approval:** approved — contrôle technique gsd-ui-checker, sans validation artistique personnelle du créateur.
