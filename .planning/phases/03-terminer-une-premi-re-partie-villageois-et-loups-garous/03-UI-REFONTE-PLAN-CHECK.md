> **Décision prioritaire du 28 septembre 2026 :** obligation Apple Design retirée pour tous les agents. Les mentions de ce skill ci-dessous sont historiques et ne doivent plus être exécutées. Les maquettes validées priment sur les anciens choix de style ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.

# Contrôle du contrat de refonte UI — 26 septembre 2026

**Verdict : FLAG — contrat exploitable, deux preuves matérielles à préciser avant de déclarer la refonte vérifiée.** Ce contrôle est documentaire : les trois captures existantes ont été inspectées, aucun nouveau rendu ni test Unity n'a été produit. Il ne donne aucun PASS esthétique et ne vaut pas approbation du créateur.

## Portée et conformité déjà cadrée

- **Salon.** La capture `artifacts/game/20260926T114251Z-2e281b56/ui/host-captures/salon-100.png` montre plusieurs défilements et la discussion rejetée sous le bas du panneau. Les clauses 4 et 8 demandent un en-tête fixe avec lancement, des sections courtes, moins de scrolls et l'accès aux canaux à 100/150 %. Cela répond au défaut visible. Référence : `docs/reference-plugin/04-visibilite-chats-et-interactions.md` §§1–3, notamment le chat commun d'attente ; Apple Design §§15–16, hiérarchie et wayfinding.
- **Chat.** La capture `.../ui/host-captures/chat-lecture-seule-150.png` a le haut du contenu coupé et les actions occupent une grande part de l'écran. Les clauses 5 et 8 prévoient navigation compacte, historique lisible, droit courant distinct, brouillon conservé et contrôle à 150 %. Le texte interdit qu'un onglet accorde un droit nouveau, conforme au plugin `04` §3 (lecture et écriture séparées) ; Apple Design §16, simplicité et accès clair aux sorties.
- **Vote.** La capture `artifacts/game/20260926T131328Z-51b03a4d/vote-scene-six/host-captures/vote-scene-first-150.png` place le retour de cible sur le buste et affiche un compteur nu. La clause 7 déplace le retour en bord inférieur, conserve le réticule central, le clic réel et les compteurs ancrés au-dessus des têtes. Elle exclut le panneau principal de noms et garde n/N, pourcentage et choix personnel : plugin `04` §5 et `01` §4 ; Apple Design §§1,12,16, feedback direct et lisibilité sur fond variable.
- **Secrets et règles.** Les clauses 5–7 gardent succession nocturne exceptionnelle, annonces des dormeurs et votes réservés. Le contrat cite `04` §§1–5 et `01` §§1,4,5, identifie salons/UGUI comme adaptation Unity et interdit une refonte de l'autorité. Cela conserve l'attribution privée, le Capitaine sans double voix, les canaux et les résultats documentés.

## Écarts matériels du plan de vérification

### FLAG-01 — La fenêtre étroite n'a pas de recette ni capture attribuée

**Emplacement :** `.planning/UI-REFONTE-2026-09-26.md:24-30,38,42-44`

La clause 8 exige explicitement une fenêtre étroite sans chevauchement, mais l'étape C demande des captures à 100 et 150 % sans prévoir une largeur étroite ni des assertions de navigation/scroll propres à ce cas. Or la capture de chat à 150 % est déjà coupée à 1280×720 ; un test sur la seule résolution de référence peut laisser le lancement du salon, le canal lisible ou le retour hors d'accès sur une fenêtre plus petite.

**À préciser dans l'exécution :** au minimum un état salon et un état chat/menu de partie à 150 % dans une fenêtre étroite représentative, avec preuve que lancement, onglets autorisés, saisie ou statut lecture seule, retour et réglages restent accessibles au clavier et à la souris. Référence : plugin `04` §§1,3 (droits de chat indépendants de la vue) ; Apple Design §§14,16, *Flexibility* et *Wayfinding*.

### FLAG-02 — L'absence de fuite par le style n'est pas vérifiée entre destinataires

**Emplacement :** `.planning/UI-REFONTE-2026-09-26.md:9-11,23,27-30,38`

La consigne « aucune association rôle/joueur révélée par le style » est juste, et l'étape C demande des captures expurgées. L'expurgation protège les artefacts publiés ; elle ne prouve pas qu'un dormeur, une Petite Fille, un mort de nuit ou un villageois ne voit jamais un badge, une couleur, un onglet ou un marqueur réservé aux loups. La recette C mentionne « scène vote/sommeil » sans comparer des vues simultanées de destinataires aux permissions différentes avant et après changement de phase. Un style commun peut révéler une information même lorsque le texte privé est absent.

**À préciser dans l'exécution :** capturer et comparer les mêmes transitions sur deux Players de rôles/droits différents : vote loup visible seulement à la meute, Petite Fille limitée au chat pseudonymisé sans compteur, dormeur/mort nocturne sans cible ni activité de vote, mort de jour observateur sans action, avatar public sans code couleur de rôle. Vérifier révocation immédiate avant transition visuelle et conserver les captures expurgées. Référence : plugin `04` §§1–5, surtout matrice §2, Petite Fille §3, secret des apparences §4 et destinataires §5 ; Apple Design §§14,16, *Responsibility* et lisibilité sans signal parasite.

## Décision de suite

Les deux précisions peuvent être ajoutées à la recette C sans élargir la refonte ni changer les règles. Le plan peut partir en exécution après leur intégration. Le verdict visuel reste **à établir sur les nouveaux rendus réels** à 100/150 %, y compris mouvement réduit et contraste renforcé ; les captures historiques ne le démontrent pas.

## Traitement par l'orchestrateur

Les deux précisions ont été ajoutées à la sectionC du contrat dans `e4ca457` : fenêtre960×540/150% avec commandes accessibles et captures ; comparaison des éléments rendus de destinataires aux droits différents avant expurgation, plus masque adapté à la position réelle de la carte. Les FLAG documentaires sont traités ; leur exécution et le verdict visuel restent ouverts. Petite Fille réelle sera reprise en04-04/06, elle n'est pas simulée comme rôle déjà livré dans03-07.
